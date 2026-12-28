namespace Tesselware.AudioProfiles.Infrastructure;

using Tesselware.AudioProfiles.Domain;

public interface IAudioController
{
    Task SetDefaultVolumeAsync(int volumePercent, CancellationToken cancellationToken = default);
    Task SetDefaultMuteAsync(bool muted, CancellationToken cancellationToken = default);
    Task SetSessionVolumeAsync(AudioSessionSnapshot session, int volumePercent, CancellationToken cancellationToken = default);
    Task SetSessionMuteAsync(AudioSessionSnapshot session, bool muted, CancellationToken cancellationToken = default);
}
