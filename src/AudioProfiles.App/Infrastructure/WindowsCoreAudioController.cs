using NAudio.CoreAudioApi;

namespace Tesselware.AudioProfiles.Infrastructure;

public sealed class WindowsCoreAudioController : IAudioController
{
    public Task SetDefaultVolumeAsync(int volumePercent, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(volumePercent, 0, 100) / 100f;
        return Task.CompletedTask;
    }

    public Task SetDefaultMuteAsync(bool muted, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        device.AudioEndpointVolume.Mute = muted;
        return Task.CompletedTask;
    }
}
