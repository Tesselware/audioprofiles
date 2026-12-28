namespace Tesselware.AudioProfiles.Infrastructure;

public interface IAudioController
{
    Task SetDefaultVolumeAsync(int volumePercent, CancellationToken cancellationToken = default);
    Task SetDefaultMuteAsync(bool muted, CancellationToken cancellationToken = default);
}
