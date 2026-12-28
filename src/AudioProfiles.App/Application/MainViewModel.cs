using System.Collections.ObjectModel;
using Tesselware.AudioProfiles.Domain;
using Tesselware.AudioProfiles.Infrastructure;

namespace Tesselware.AudioProfiles.Application;

public sealed class MainViewModel : ObservableObject
{
    private readonly IReadOnlyAudioStateProvider _audioStateProvider;
    private readonly IThemeService _themeService;
    private readonly IAudioController _audioController;
    private string _currentSection = "overview";
    private bool _isLoading;
    private string? _errorMessage;
    private AudioStateSnapshot? _snapshot;
    private AudioDeviceSnapshot? _defaultDevice;

    public MainViewModel(IReadOnlyAudioStateProvider audioStateProvider, IThemeService themeService, IAudioController? audioController = null)
    {
        _audioStateProvider = audioStateProvider ?? throw new ArgumentNullException(nameof(audioStateProvider));
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));
        _audioController = audioController ?? new WindowsCoreAudioController();

        Devices = new ObservableCollection<AudioDeviceSnapshot>();
        Sessions = new ObservableCollection<AudioSessionSnapshot>();
        Profiles = new ObservableCollection<AudioProfileSnapshot>();

        NavigateOverviewCommand = new RelayCommand(_ => Navigate("overview"));
        NavigateProfilesCommand = new RelayCommand(_ => Navigate("profiles"));
        NavigateDevicesCommand = new RelayCommand(_ => Navigate("devices"));
        NavigateSettingsCommand = new RelayCommand(_ => Navigate("settings"));
        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsLoading);
        ToggleThemeCommand = new RelayCommand(_ => _themeService.ToggleTheme());

        _themeService.ThemeChanged += HandleThemeChanged;
    }

    public ObservableCollection<AudioDeviceSnapshot> Devices { get; }
    public ObservableCollection<AudioSessionSnapshot> Sessions { get; }
    public ObservableCollection<AudioProfileSnapshot> Profiles { get; }

    public RelayCommand NavigateOverviewCommand { get; }
    public RelayCommand NavigateProfilesCommand { get; }
    public RelayCommand NavigateDevicesCommand { get; }
    public RelayCommand NavigateSettingsCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand ToggleThemeCommand { get; }

    public string CurrentSection
    {
        get => _currentSection;
        private set
        {
            if (!SetProperty(ref _currentSection, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsOverviewVisible));
            OnPropertyChanged(nameof(IsProfilesVisible));
            OnPropertyChanged(nameof(IsDevicesVisible));
            OnPropertyChanged(nameof(IsSettingsVisible));
            OnPropertyChanged(nameof(CurrentSectionTitle));
        }
    }

    public string CurrentSectionTitle => CurrentSection switch
    {
        "profiles" => "Профили",
        "devices" => "Устройства",
        "settings" => "Настройки",
        _ => "Обзор"
    };

    public bool IsOverviewVisible => CurrentSection == "overview";
    public bool IsProfilesVisible => CurrentSection == "profiles";
    public bool IsDevicesVisible => CurrentSection == "devices";
    public bool IsSettingsVisible => CurrentSection == "settings";

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(LoadingLabel));
            }
        }
    }

    public string LoadingLabel => IsLoading ? "Читаем локальный снимок" : string.Empty;

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public string? ErrorMessageForUi { set => ErrorMessage = value; }

    public AudioDeviceSnapshot? DefaultDevice
    {
        get => _defaultDevice;
        private set
        {
            if (SetProperty(ref _defaultDevice, value))
            {
                OnPropertyChanged(nameof(DefaultDeviceName));
                OnPropertyChanged(nameof(DefaultDeviceVolume));
                OnPropertyChanged(nameof(DefaultDeviceVolumeLabel));
                OnPropertyChanged(nameof(DefaultDeviceStatus));
                OnPropertyChanged(nameof(IsDefaultDeviceMuted));
            }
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
    public string ActiveSessionsLabel => ActiveSessionsCount == 1 ? "активная сессия" : "активных сессий";
    public string ConnectedDevicesLabel => ConnectedDevicesCount == 1 ? "устройство подключено" : "устройства подключены";
    public string ProfilesLabel => ProfilesCount == 1 ? "профиль" : "профиля";

    public string LastUpdatedLabel => _snapshot is null
        ? "Снимок ещё не загружен"
        : $"Обновлено {_snapshot.CapturedAt.ToLocalTime():HH:mm}";

    public string SourceLabel => _snapshot?.Source == "local-snapshot"
        ? "Локальный снимок"
        : _snapshot?.Source ?? "Ожидает загрузки";

    public bool IsDarkTheme => string.Equals(_themeService.CurrentTheme, ThemeService.DarkTheme, StringComparison.OrdinalIgnoreCase);
    public string ThemeButtonLabel => IsDarkTheme ? "Светлая тема" : "Тёмная тема";
    public string ThemeGlyph => IsDarkTheme ? "☼" : "☾";

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
        => await RefreshAsync(cancellationToken).ConfigureAwait(true);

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
            ReplaceCollection(Profiles, snapshot.Profiles);
            DefaultDevice = snapshot.Devices.FirstOrDefault(device => device.Id == snapshot.DefaultOutputDeviceId)
                ?? snapshot.Devices.FirstOrDefault(device => device.IsDefault);

            OnPropertyChanged(nameof(ActiveSessionsCount));
            OnPropertyChanged(nameof(ConnectedDevicesCount));
            OnPropertyChanged(nameof(ProfilesCount));
            OnPropertyChanged(nameof(ActiveSessionsLabel));
            OnPropertyChanged(nameof(ConnectedDevicesLabel));
            OnPropertyChanged(nameof(ProfilesLabel));
            OnPropertyChanged(nameof(LastUpdatedLabel));
            OnPropertyChanged(nameof(SourceLabel));
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = "Обновление отменено.";
        }
        catch (AudioDataException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось прочитать аудиосостояние. Проверьте локальный снимок и повторите попытку.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task SetDefaultVolumeAsync(int volumePercent)
    {
        await _audioController.SetDefaultVolumeAsync(volumePercent);
        await RefreshAsync();
    }

    public async Task ToggleDefaultMuteAsync()
    {
        await _audioController.SetDefaultMuteAsync(!IsDefaultDeviceMuted);
        await RefreshAsync();
    }

    private void Navigate(string section) => CurrentSection = section;

    private void HandleThemeChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ThemeButtonLabel));
        OnPropertyChanged(nameof(ThemeGlyph));
    }

    private static void ReplaceCollection<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
