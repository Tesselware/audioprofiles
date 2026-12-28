using System.Collections.ObjectModel;
using Tesselware.AudioProfiles.Domain;
using Tesselware.AudioProfiles.Infrastructure;

namespace Tesselware.AudioProfiles.Application;

public sealed class MainViewModel : ObservableObject
{
    private readonly IReadOnlyAudioStateProvider _audioStateProvider;
    private readonly IThemeService _themeService;
    private readonly IAudioController _audioController;
    private readonly IProfileStore _profileStore;
    private readonly IHistoryStore _historyStore;
    private readonly IUserPreferencesStore _preferencesStore;
    private readonly ProfileTransferService _profileTransfer = new();
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private readonly List<AudioProfileDefinition> _profileDefinitions = new();
    private string _currentSection = "overview";
    private bool _isLoading;
    private bool _isWriting;
    private string? _errorMessage;
    private AudioStateSnapshot? _snapshot;
    private AudioDeviceSnapshot? _defaultDevice;
    private UserPreferences _preferences = new();

    public MainViewModel(IReadOnlyAudioStateProvider audioStateProvider, IThemeService themeService, IAudioController? audioController = null, IProfileStore? profileStore = null, IHistoryStore? historyStore = null, IUserPreferencesStore? preferencesStore = null)
    {
        _audioStateProvider = audioStateProvider ?? throw new ArgumentNullException(nameof(audioStateProvider));
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));
        _audioController = audioController ?? new WindowsCoreAudioController();
        _profileStore = profileStore ?? new InMemoryProfileStore();
        _historyStore = historyStore ?? new InMemoryHistoryStore();
        _preferencesStore = preferencesStore ?? new InMemoryUserPreferencesStore();

        Devices = new ObservableCollection<AudioDeviceSnapshot>();
        Sessions = new ObservableCollection<AudioSessionSnapshot>();
        Profiles = new ObservableCollection<AudioProfileSnapshot>();
        History = new ObservableCollection<HistoryEntry>();

        NavigateOverviewCommand = new RelayCommand(_ => Navigate("overview"));
        NavigateProfilesCommand = new RelayCommand(_ => Navigate("profiles"));
        NavigateDevicesCommand = new RelayCommand(_ => Navigate("devices"));
        NavigateHistoryCommand = new RelayCommand(_ => Navigate("history"));
        NavigateSettingsCommand = new RelayCommand(_ => Navigate("settings"));
        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsLoading && !IsWriting);
        ToggleThemeCommand = new RelayCommand(_ => ToggleTheme());
        SavePreferencesCommand = new AsyncRelayCommand(SavePreferencesAsync);
        UndoLastCommand = new AsyncRelayCommand(UndoLastAsync, () => CanUndo && !IsWriting);
        ApplyProfileCommand = new AsyncParameterCommand(parameter => ApplyProfileWithConfirmationAsync(parameter as string ?? string.Empty, _ => true));
        _themeService.ThemeChanged += HandleThemeChanged;
    }

    public ObservableCollection<AudioDeviceSnapshot> Devices { get; }
    public ObservableCollection<AudioSessionSnapshot> Sessions { get; }
    public ObservableCollection<AudioProfileSnapshot> Profiles { get; }
    public ObservableCollection<HistoryEntry> History { get; }

    public RelayCommand NavigateOverviewCommand { get; }
    public RelayCommand NavigateProfilesCommand { get; }
    public RelayCommand NavigateDevicesCommand { get; }
    public RelayCommand NavigateHistoryCommand { get; }
    public RelayCommand NavigateSettingsCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand ToggleThemeCommand { get; }
    public AsyncRelayCommand SavePreferencesCommand { get; }
    public AsyncRelayCommand UndoLastCommand { get; }
    public AsyncParameterCommand ApplyProfileCommand { get; }
    public event EventHandler? PreferencesSaved;

    public string CurrentSection
    {
        get => _currentSection;
        private set
        {
            if (!SetProperty(ref _currentSection, value)) return;
            OnPropertyChanged(nameof(IsOverviewVisible));
            OnPropertyChanged(nameof(IsProfilesVisible));
            OnPropertyChanged(nameof(IsDevicesVisible));
            OnPropertyChanged(nameof(IsHistoryVisible));
            OnPropertyChanged(nameof(IsSettingsVisible));
            OnPropertyChanged(nameof(CurrentSectionTitle));
        }
    }

    public string CurrentSectionTitle => CurrentSection switch
    {
        "profiles" => "Профили",
        "devices" => "Устройства",
        "history" => "История",
        "settings" => "Настройки",
        _ => "Обзор"
    };

    public bool IsOverviewVisible => CurrentSection == "overview";
    public bool IsProfilesVisible => CurrentSection == "profiles";
    public bool IsDevicesVisible => CurrentSection == "devices";
    public bool IsHistoryVisible => CurrentSection == "history";
    public bool IsSettingsVisible => CurrentSection == "settings";

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (!SetProperty(ref _isLoading, value)) return;
            RefreshCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(LoadingLabel));
        }
    }

    public bool IsWriting
    {
        get => _isWriting;
        private set
        {
            if (!SetProperty(ref _isWriting, value)) return;
            RefreshCommand.RaiseCanExecuteChanged();
            UndoLastCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(WritingLabel));
        }
    }

    public string LoadingLabel => IsLoading ? "Читаем Windows Core Audio" : string.Empty;
    public string WritingLabel => IsWriting ? "Применяем изменение" : string.Empty;

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (!SetProperty(ref _errorMessage, value)) return;
            OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public string? ErrorMessageForUi { set => ErrorMessage = value; }

    public AudioDeviceSnapshot? DefaultDevice
    {
        get => _defaultDevice;
        private set
        {
            if (!SetProperty(ref _defaultDevice, value)) return;
            OnPropertyChanged(nameof(DefaultDeviceName));
            OnPropertyChanged(nameof(DefaultDeviceVolume));
            OnPropertyChanged(nameof(DefaultDeviceVolumeLabel));
            OnPropertyChanged(nameof(DefaultDeviceStatus));
            OnPropertyChanged(nameof(IsDefaultDeviceMuted));
        }
    }

    public string DefaultDeviceName => DefaultDevice?.Name ?? "Устройство не выбрано";
    public int DefaultDeviceVolume => DefaultDevice?.VolumePercent ?? 0;
    public string DefaultDeviceVolumeLabel => $"{DefaultDeviceVolume}%";
    public bool IsDefaultDeviceMuted => DefaultDevice?.IsMuted ?? false;
    public string DefaultDeviceStatus => IsDefaultDeviceMuted ? "Звук выключен" : "Звук включён";
    public int ActiveSessionsCount => Sessions.Count(session => session.IsActive);
    public int ConnectedDevicesCount => Devices.Count(device => device.IsConnected);
    public int ProfilesCount => Profiles.Count;
    public int HistoryCount => History.Count;
    public bool CanUndo => History.Any(entry => !entry.IsUndo && entry.Changes.Count > 0);
    public string ActiveSessionsLabel => ActiveSessionsCount == 1 ? "активная сессия" : "активных сессий";
    public string ConnectedDevicesLabel => ConnectedDevicesCount == 1 ? "устройство подключено" : "устройства подключены";
    public string ProfilesLabel => ProfilesCount == 1 ? "профиль" : "профилей";
    public string HistoryLabel => HistoryCount == 1 ? "запись" : "записей";
    public string LastUpdatedLabel => _snapshot is null ? "Снимок ещё не загружен" : $"Обновлено {_snapshot.CapturedAt.ToLocalTime():HH:mm:ss}";
    public string SourceLabel => _snapshot?.Source == "local-snapshot" ? "Локальный снимок" : _snapshot?.Source ?? "Ожидает загрузки";
    public bool IsDarkTheme => string.Equals(_themeService.CurrentTheme, ThemeService.DarkTheme, StringComparison.OrdinalIgnoreCase);
    public string ThemeButtonLabel => IsDarkTheme ? "Светлая тема" : "Тёмная тема";
    public string ThemeGlyph => IsDarkTheme ? "☼" : "☾";

    public bool HotkeysEnabled { get => _preferences.HotkeysEnabled; set { if (_preferences.HotkeysEnabled == value) return; _preferences = _preferences with { HotkeysEnabled = value }; OnPropertyChanged(); } }
    public bool MinimizeToTray { get => _preferences.MinimizeToTray; set { if (_preferences.MinimizeToTray == value) return; _preferences = _preferences with { MinimizeToTray = value }; OnPropertyChanged(); } }
    public bool LaunchAtLogin { get => _preferences.LaunchAtLogin; set { if (_preferences.LaunchAtLogin == value) return; _preferences = _preferences with { LaunchAtLogin = value }; OnPropertyChanged(); } }
    public bool ConfirmWrites { get => _preferences.ConfirmWrites; set { if (_preferences.ConfirmWrites == value) return; _preferences = _preferences with { ConfirmWrites = value }; OnPropertyChanged(); } }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _preferences = await _preferencesStore.LoadAsync(cancellationToken).ConfigureAwait(true);
        _themeService.ApplyTheme(_preferences.Theme);
        RaisePreferenceProperties();
        await RefreshAsync(cancellationToken).ConfigureAwait(true);
        await LoadHistoryAsync(cancellationToken).ConfigureAwait(true);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var snapshot = await _audioStateProvider.LoadAsync(cancellationToken).ConfigureAwait(true);
            _snapshot = snapshot;
            ReplaceCollection(Devices, snapshot.Devices);
            ReplaceCollection(Sessions, snapshot.Sessions);
            DefaultDevice = snapshot.Devices.FirstOrDefault(device => device.Id == snapshot.DefaultOutputDeviceId) ?? snapshot.Devices.FirstOrDefault(device => device.IsDefault);
            _profileDefinitions.Clear();
            _profileDefinitions.AddRange(await _profileStore.LoadAsync(cancellationToken).ConfigureAwait(true));
            ReplaceCollection(Profiles, _profileDefinitions.Select(profile => profile.ToSnapshot()));
            RaiseSnapshotProperties();
        }
        catch (OperationCanceledException) { ErrorMessage = "Обновление отменено."; }
        catch (AudioDataException exception) { ErrorMessage = exception.Message; }
        catch (Exception exception) { ErrorMessage = $"Не удалось прочитать аудиосостояние. {exception.Message}"; }
        finally { IsLoading = false; }
    }

    public Task SetDefaultVolumeAsync(int volumePercent, CancellationToken cancellationToken = default)
        => ExecuteWriteAsync("Изменение громкости устройства", async () =>
        {
            var before = DefaultDevice ?? throw new InvalidOperationException("Основное устройство не найдено.");
            await _audioController.SetDefaultVolumeAsync(volumePercent, cancellationToken).ConfigureAwait(true);
            return new AudioChange { TargetType = "endpoint", TargetId = before.Id, TargetName = before.Name, BeforeVolumePercent = before.VolumePercent, AfterVolumePercent = Math.Clamp(volumePercent, 0, 100), BeforeMuted = before.IsMuted, AfterMuted = before.IsMuted };
        }, cancellationToken);

    public Task SetDefaultMuteAsync(bool muted, CancellationToken cancellationToken = default)
        => ExecuteWriteAsync(muted ? "Выключение звука устройства" : "Включение звука устройства", async () =>
        {
            var before = DefaultDevice ?? throw new InvalidOperationException("Основное устройство не найдено.");
            await _audioController.SetDefaultMuteAsync(muted, cancellationToken).ConfigureAwait(true);
            return new AudioChange { TargetType = "endpoint", TargetId = before.Id, TargetName = before.Name, BeforeVolumePercent = before.VolumePercent, AfterVolumePercent = before.VolumePercent, BeforeMuted = before.IsMuted, AfterMuted = muted };
        }, cancellationToken);

    public Task ToggleDefaultMuteAsync(CancellationToken cancellationToken = default)
        => SetDefaultMuteAsync(!IsDefaultDeviceMuted, cancellationToken);

    public Task SetSessionVolumeAsync(AudioSessionSnapshot session, int volumePercent, CancellationToken cancellationToken = default)
        => ExecuteWriteAsync($"Изменение громкости {session.AppName}", async () =>
        {
            await _audioController.SetSessionVolumeAsync(session, volumePercent, cancellationToken).ConfigureAwait(true);
            return new AudioChange { TargetType = "session", TargetId = session.Id, TargetName = session.AppName, BeforeVolumePercent = session.VolumePercent, AfterVolumePercent = Math.Clamp(volumePercent, 0, 100), BeforeMuted = session.IsMuted, AfterMuted = session.IsMuted };
        }, cancellationToken);

    public Task ToggleSessionMuteAsync(AudioSessionSnapshot session, CancellationToken cancellationToken = default)
        => ExecuteWriteAsync(session.IsMuted ? $"Включение звука {session.AppName}" : $"Выключение звука {session.AppName}", async () =>
        {
            var muted = !session.IsMuted;
            await _audioController.SetSessionMuteAsync(session, muted, cancellationToken).ConfigureAwait(true);
            return new AudioChange { TargetType = "session", TargetId = session.Id, TargetName = session.AppName, BeforeVolumePercent = session.VolumePercent, AfterVolumePercent = session.VolumePercent, BeforeMuted = session.IsMuted, AfterMuted = muted };
        }, cancellationToken);

    public async Task<bool> ApplyProfileWithConfirmationAsync(string profileId, Func<string, bool> confirm, CancellationToken cancellationToken = default)
    {
        var profile = _profileDefinitions.FirstOrDefault(item => item.Id == profileId);
        if (profile is null) return false;
        var plan = BuildProfilePlan(profile);
        if (plan.Count == 0) { ErrorMessage = $"Профиль «{profile.Name}» не нашёл активных приложений для изменения."; return false; }
        var description = string.Join(Environment.NewLine, plan.Take(6).Select(change => $"• {change.TargetName}: {change.BeforeVolumePercent}% → {change.AfterVolumePercent}%"));
        var prompt = $"Профиль «{profile.Name}» изменит {plan.Count} аудиосессий.{Environment.NewLine}{Environment.NewLine}{description}{Environment.NewLine}{Environment.NewLine}Применить изменения?";
        if (_preferences.ConfirmWrites && !confirm(prompt)) return false;
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(true);
        IsWriting = true;
        try
        {
            foreach (var change in plan)
            {
                var session = Sessions.First(item => item.Id == change.TargetId);
                await _audioController.SetSessionVolumeAsync(session, change.AfterVolumePercent, cancellationToken).ConfigureAwait(true);
                await _audioController.SetSessionMuteAsync(session, change.AfterMuted, cancellationToken).ConfigureAwait(true);
            }
            await AppendHistoryAsync(new HistoryEntry { Action = $"Применён профиль «{profile.Name}»", Changes = plan }, cancellationToken).ConfigureAwait(true);
            await RefreshAsync(cancellationToken).ConfigureAwait(true);
            return true;
        }
        finally { IsWriting = false; _writeGate.Release(); }
    }

    public AudioProfileDefinition? GetProfileDefinition(string profileId)
        => _profileDefinitions.FirstOrDefault(profile => profile.Id == profileId);

    public async Task SaveProfileAsync(AudioProfileDefinition profile, CancellationToken cancellationToken = default)
    {
        var index = _profileDefinitions.FindIndex(item => item.Id == profile.Id);
        if (index >= 0) _profileDefinitions[index] = profile;
        else _profileDefinitions.Add(profile);
        await _profileStore.SaveAsync(_profileDefinitions, cancellationToken).ConfigureAwait(true);
        ReplaceCollection(Profiles, _profileDefinitions.Select(item => item.ToSnapshot()));
        OnPropertyChanged(nameof(ProfilesCount));
        OnPropertyChanged(nameof(ProfilesLabel));
    }

    public async Task DeleteProfileAsync(string profileId, CancellationToken cancellationToken = default)
    {
        var index = _profileDefinitions.FindIndex(item => item.Id == profileId);
        if (index < 0) return;
        _profileDefinitions.RemoveAt(index);
        await _profileStore.SaveAsync(_profileDefinitions, cancellationToken).ConfigureAwait(true);
        ReplaceCollection(Profiles, _profileDefinitions.Select(item => item.ToSnapshot()));
        OnPropertyChanged(nameof(ProfilesCount));
        OnPropertyChanged(nameof(ProfilesLabel));
    }

    public Task ExportProfilesAsync(string path, CancellationToken cancellationToken = default)
        => _profileTransfer.ExportAsync(_profileDefinitions, path, cancellationToken);

    public async Task ImportProfilesAsync(string path, CancellationToken cancellationToken = default)
    {
        var imported = await _profileTransfer.ImportAsync(path, cancellationToken).ConfigureAwait(true);
        foreach (var profile in imported)
        {
            var index = _profileDefinitions.FindIndex(item => item.Id == profile.Id);
            if (index >= 0) _profileDefinitions[index] = profile;
            else _profileDefinitions.Add(profile);
        }
        await _profileStore.SaveAsync(_profileDefinitions, cancellationToken).ConfigureAwait(true);
        ReplaceCollection(Profiles, _profileDefinitions.Select(item => item.ToSnapshot()));
        OnPropertyChanged(nameof(ProfilesCount));
        OnPropertyChanged(nameof(ProfilesLabel));
    }

    private async Task ExecuteWriteAsync(string action, Func<Task<AudioChange>> operation, CancellationToken cancellationToken)
    {
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(true);
        IsWriting = true;
        try
        {
            var change = await operation().ConfigureAwait(true);
            await AppendHistoryAsync(new HistoryEntry { Action = action, Changes = new[] { change } }, cancellationToken).ConfigureAwait(true);
            await RefreshAsync(cancellationToken).ConfigureAwait(true);
        }
        finally { IsWriting = false; _writeGate.Release(); }
    }

    private async Task UndoLastAsync()
    {
        var entry = History.FirstOrDefault(item => !item.IsUndo && item.Changes.Count > 0);
        if (entry is null) return;
        await _writeGate.WaitAsync().ConfigureAwait(true);
        IsWriting = true;
        try
        {
            foreach (var change in entry.Changes)
            {
                if (change.TargetType == "endpoint")
                {
                    await _audioController.SetDefaultVolumeAsync(change.BeforeVolumePercent).ConfigureAwait(true);
                    await _audioController.SetDefaultMuteAsync(change.BeforeMuted).ConfigureAwait(true);
                }
                else if (Sessions.FirstOrDefault(item => item.Id == change.TargetId) is { } session)
                {
                    await _audioController.SetSessionVolumeAsync(session, change.BeforeVolumePercent).ConfigureAwait(true);
                    await _audioController.SetSessionMuteAsync(session, change.BeforeMuted).ConfigureAwait(true);
                }
            }
            await AppendHistoryAsync(new HistoryEntry { Action = $"Отменено: {entry.Action}", IsUndo = true, Changes = entry.Changes.Select(change => change with { BeforeVolumePercent = change.AfterVolumePercent, AfterVolumePercent = change.BeforeVolumePercent, BeforeMuted = change.AfterMuted, AfterMuted = change.BeforeMuted }).ToArray() }).ConfigureAwait(true);
            await RefreshAsync().ConfigureAwait(true);
        }
        finally { IsWriting = false; _writeGate.Release(); }
    }

    private List<AudioChange> BuildProfilePlan(AudioProfileDefinition profile)
    {
        var plan = new List<AudioChange>();
        foreach (var rule in profile.Rules.Where(item => item.IsEnabled))
        {
            foreach (var session in Sessions.Where(session => Matches(rule, session)))
            {
                if (plan.Any(change => change.TargetId == session.Id)) continue;
                plan.Add(new AudioChange { TargetType = "session", TargetId = session.Id, TargetName = session.AppName, BeforeVolumePercent = session.VolumePercent, AfterVolumePercent = Math.Clamp(rule.VolumePercent, 0, 100), BeforeMuted = session.IsMuted, AfterMuted = rule.IsMuted });
            }
        }
        return plan;
    }

    private static bool Matches(AudioProfileRule rule, AudioSessionSnapshot session)
    {
        var value = rule.MatchType.Equals("appName", StringComparison.OrdinalIgnoreCase) ? session.AppName : session.ProcessName;
        return value.Contains(rule.MatchValue, StringComparison.OrdinalIgnoreCase);
    }

    private async Task AppendHistoryAsync(HistoryEntry entry, CancellationToken cancellationToken = default)
    {
        await _historyStore.AppendAsync(entry, cancellationToken).ConfigureAwait(true);
        History.Insert(0, entry);
        while (History.Count > 100) History.RemoveAt(History.Count - 1);
        OnPropertyChanged(nameof(HistoryCount));
        OnPropertyChanged(nameof(HistoryLabel));
        OnPropertyChanged(nameof(CanUndo));
        UndoLastCommand.RaiseCanExecuteChanged();
    }

    private async Task LoadHistoryAsync(CancellationToken cancellationToken)
    {
        ReplaceCollection(History, await _historyStore.LoadAsync(cancellationToken).ConfigureAwait(true));
        OnPropertyChanged(nameof(HistoryCount));
        OnPropertyChanged(nameof(HistoryLabel));
        OnPropertyChanged(nameof(CanUndo));
        UndoLastCommand.RaiseCanExecuteChanged();
    }

    private async Task SavePreferencesAsync()
    {
        await _preferencesStore.SaveAsync(_preferences).ConfigureAwait(true);
        PreferencesSaved?.Invoke(this, EventArgs.Empty);
    }
    private void ToggleTheme() { _themeService.ToggleTheme(); _preferences = _preferences with { Theme = _themeService.CurrentTheme }; }
    private void Navigate(string section) => CurrentSection = section;
    private void HandleThemeChanged(object? sender, EventArgs eventArgs) { OnPropertyChanged(nameof(IsDarkTheme)); OnPropertyChanged(nameof(ThemeButtonLabel)); OnPropertyChanged(nameof(ThemeGlyph)); }
    private void RaisePreferenceProperties() { OnPropertyChanged(nameof(HotkeysEnabled)); OnPropertyChanged(nameof(MinimizeToTray)); OnPropertyChanged(nameof(LaunchAtLogin)); OnPropertyChanged(nameof(ConfirmWrites)); }
    private void RaiseSnapshotProperties() { OnPropertyChanged(nameof(ActiveSessionsCount)); OnPropertyChanged(nameof(ConnectedDevicesCount)); OnPropertyChanged(nameof(ProfilesCount)); OnPropertyChanged(nameof(ActiveSessionsLabel)); OnPropertyChanged(nameof(ConnectedDevicesLabel)); OnPropertyChanged(nameof(ProfilesLabel)); OnPropertyChanged(nameof(LastUpdatedLabel)); OnPropertyChanged(nameof(SourceLabel)); }
    private static void ReplaceCollection<T>(ObservableCollection<T> target, IEnumerable<T> items) { target.Clear(); foreach (var item in items) target.Add(item); }
}
