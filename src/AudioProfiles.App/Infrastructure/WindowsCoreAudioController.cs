using NAudio.CoreAudioApi;
using Tesselware.AudioProfiles.Domain;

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

    public Task SetSessionVolumeAsync(AudioSessionSnapshot session, int volumePercent, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDevice(session.DeviceId);
        using var sessions = device.AudioSessionManager.Sessions;
        using var audioSession = FindSession(sessions, session);
        audioSession.SimpleAudioVolume.Volume = Math.Clamp(volumePercent, 0, 100) / 100f;
        return Task.CompletedTask;
    }

    public Task SetSessionMuteAsync(AudioSessionSnapshot session, bool muted, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDevice(session.DeviceId);
        using var sessions = device.AudioSessionManager.Sessions;
        using var audioSession = FindSession(sessions, session);
        audioSession.SimpleAudioVolume.Mute = muted;
        return Task.CompletedTask;
    }

    private static AudioSessionControl FindSession(SessionCollection sessions, AudioSessionSnapshot target)
    {
        if (target.SessionIndex >= 0 && target.SessionIndex < sessions.Count)
        {
            var indexed = sessions[target.SessionIndex];
            if (indexed.GetProcessID == target.ProcessId)
            {
                return indexed;
            }
            indexed.Dispose();
        }

        for (var index = 0; index < sessions.Count; index++)
        {
            var candidate = sessions[index];
            if (candidate.GetProcessID == target.ProcessId)
            {
                return candidate;
            }
            candidate.Dispose();
        }

        throw new InvalidOperationException("Аудиосессия больше недоступна.");
    }
}
