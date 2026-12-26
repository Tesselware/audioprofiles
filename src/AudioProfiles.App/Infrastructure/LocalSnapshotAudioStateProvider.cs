using System.IO;
using System.Text.Json;
using Tesselware.AudioProfiles.Domain;

namespace Tesselware.AudioProfiles.Infrastructure;

public interface IReadOnlyAudioStateProvider
{
    Task<AudioStateSnapshot> LoadAsync(CancellationToken cancellationToken = default);
}

public sealed class AudioDataException : Exception
{
    public AudioDataException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public sealed class LocalSnapshotAudioStateProvider : IReadOnlyAudioStateProvider
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    private readonly string _filePath;
    private readonly TimeSpan _readDelay;

    public LocalSnapshotAudioStateProvider(string filePath, TimeSpan? readDelay = null)
    {
        _filePath = filePath;
        _readDelay = readDelay ?? TimeSpan.FromMilliseconds(280);
    }

    public async Task<AudioStateSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(_readDelay, cancellationToken).ConfigureAwait(false);

        if (!File.Exists(_filePath))
        {
            throw new AudioDataException($"Локальный снимок не найден: {_filePath}");
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            var snapshot = await JsonSerializer.DeserializeAsync<AudioStateSnapshot>(stream, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);

            Validate(snapshot);
            return snapshot!;
        }
        catch (AudioDataException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            throw new AudioDataException("Локальный снимок имеет неверный формат JSON.", exception);
        }
        catch (IOException exception)
        {
            throw new AudioDataException("Не удалось прочитать локальный снимок аудиосостояния.", exception);
        }
    }

    private static void Validate(AudioStateSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            throw new AudioDataException("Локальный снимок пуст.");
        }

        if (string.IsNullOrWhiteSpace(snapshot.SchemaVersion))
        {
            throw new AudioDataException("У локального снимка отсутствует версия схемы.");
        }

        if (snapshot.Devices.Count == 0)
        {
            throw new AudioDataException("Локальный снимок не содержит аудиоустройств.");
        }
    }
}
