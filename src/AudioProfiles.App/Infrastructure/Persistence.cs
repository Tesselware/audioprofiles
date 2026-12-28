using System.Text.Json;
using Tesselware.AudioProfiles.Domain;

namespace Tesselware.AudioProfiles.Infrastructure;

public interface IProfileStore
{
    Task<IReadOnlyList<AudioProfileDefinition>> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(IReadOnlyList<AudioProfileDefinition> profiles, CancellationToken cancellationToken = default);
}

public interface IHistoryStore
{
    Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default);
    Task AppendAsync(HistoryEntry entry, CancellationToken cancellationToken = default);
}

public interface IUserPreferencesStore
{
    Task<UserPreferences> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(UserPreferences preferences, CancellationToken cancellationToken = default);
}

public abstract class LocalJsonStoreBase
{
    protected static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    protected static string DataRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Tesselware",
        "AudioProfiles");

    protected static async Task<T?> ReadAsync<T>(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return default;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<T>(stream, SerializerOptions, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw new AudioDataException($"Локальные данные повреждены: {Path.GetFileName(path)}.", exception);
        }
        catch (IOException exception)
        {
            throw new AudioDataException($"Не удалось прочитать локальные данные: {Path.GetFileName(path)}.", exception);
        }
    }

    protected static async Task WriteAtomicAsync<T>(string path, T value, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer.SerializeAsync(stream, value, SerializerOptions, cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporaryPath, path, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}

public sealed class JsonProfileStore : LocalJsonStoreBase, IProfileStore
{
    private readonly string _path = Path.Combine(DataRoot, "profiles.json");

    public async Task<IReadOnlyList<AudioProfileDefinition>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var profiles = await ReadAsync<List<AudioProfileDefinition>>(_path, cancellationToken).ConfigureAwait(false);
        if (profiles is { Count: > 0 })
        {
            return profiles;
        }

        var defaults = CreateDefaults();
        await SaveAsync(defaults, cancellationToken).ConfigureAwait(false);
        return defaults;
    }

    public Task SaveAsync(IReadOnlyList<AudioProfileDefinition> profiles, CancellationToken cancellationToken = default)
        => WriteAtomicAsync(_path, profiles, cancellationToken);

    private static List<AudioProfileDefinition> CreateDefaults()
    {
        var now = DateTimeOffset.UtcNow;
        return new List<AudioProfileDefinition>
        {
            new()
            {
                Id = "profile-focus",
                Name = "Фокус",
                Description = "Музыка тише, уведомления приглушены",
                Accent = "teal",
                Rules = new[]
                {
                    new AudioProfileRule { MatchType = "processName", MatchValue = "fjord", VolumePercent = 34 },
                    new AudioProfileRule { MatchType = "processName", MatchValue = "northstar", VolumePercent = 18 },
                    new AudioProfileRule { MatchType = "processName", MatchValue = "canvas-editor", VolumePercent = 0, IsMuted = true }
                },
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = "profile-meeting",
                Name = "Встреча",
                Description = "Голосовой канал и микрофон готовы",
                Accent = "violet",
                Rules = new[]
                {
                    new AudioProfileRule { MatchType = "processName", MatchValue = "orbit-meet", VolumePercent = 72 },
                    new AudioProfileRule { MatchType = "processName", MatchValue = "fjord", VolumePercent = 12, IsMuted = true }
                },
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = "profile-evening",
                Name = "Вечер",
                Description = "Тихий профиль для позднего времени",
                Accent = "amber",
                Rules = new[]
                {
                    new AudioProfileRule { MatchType = "processName", MatchValue = "fjord", VolumePercent = 26 },
                    new AudioProfileRule { MatchType = "processName", MatchValue = "northstar", VolumePercent = 16 },
                    new AudioProfileRule { MatchType = "processName", MatchValue = "orbit-meet", VolumePercent = 44 },
                    new AudioProfileRule { MatchType = "processName", MatchValue = "canvas-editor", VolumePercent = 0, IsMuted = true }
                },
                CreatedAt = now,
                UpdatedAt = now
            }
        };
    }
}

public sealed class JsonHistoryStore : LocalJsonStoreBase, IHistoryStore
{
    private const int MaxEntries = 100;
    private readonly string _path = Path.Combine(DataRoot, "history.json");

    public async Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
        => await ReadAsync<List<HistoryEntry>>(_path, cancellationToken).ConfigureAwait(false)
            ?? Array.Empty<HistoryEntry>();

    public async Task AppendAsync(HistoryEntry entry, CancellationToken cancellationToken = default)
    {
        var entries = (await LoadAsync(cancellationToken).ConfigureAwait(false)).ToList();
        entries.Insert(0, entry);
        if (entries.Count > MaxEntries)
        {
            entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);
        }

        await WriteAtomicAsync(_path, entries, cancellationToken).ConfigureAwait(false);
    }
}

public sealed class JsonUserPreferencesStore : LocalJsonStoreBase, IUserPreferencesStore
{
    private readonly string _path = Path.Combine(DataRoot, "preferences.json");

    public async Task<UserPreferences> LoadAsync(CancellationToken cancellationToken = default)
        => await ReadAsync<UserPreferences>(_path, cancellationToken).ConfigureAwait(false) ?? new UserPreferences();

    public Task SaveAsync(UserPreferences preferences, CancellationToken cancellationToken = default)
        => WriteAtomicAsync(_path, preferences, cancellationToken);
}
