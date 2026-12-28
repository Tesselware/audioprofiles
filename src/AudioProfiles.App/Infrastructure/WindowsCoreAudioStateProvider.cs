using System.Diagnostics;
using NAudio.CoreAudioApi;
using Tesselware.AudioProfiles.Domain;

namespace Tesselware.AudioProfiles.Infrastructure;

public sealed class WindowsCoreAudioStateProvider : IReadOnlyAudioStateProvider
{
    public Task<AudioStateSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Capture(cancellationToken), cancellationToken);
    }

    private static AudioStateSnapshot Capture(CancellationToken cancellationToken)
    {
        using var enumerator = new MMDeviceEnumerator();
        using var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        var devices = new List<AudioDeviceSnapshot>();
        var sessions = new List<AudioSessionSnapshot>();

        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (device)
            {
                devices.Add(new AudioDeviceSnapshot
                {
                    Id = device.ID,
                    Name = device.FriendlyName,
                    Kind = "playback",
                    IsDefault = string.Equals(device.ID, defaultDevice.ID, StringComparison.OrdinalIgnoreCase),
                    IsConnected = device.State == DeviceState.Active,
                    VolumePercent = (int)Math.Round(device.AudioEndpointVolume.MasterVolumeLevelScalar * 100),
                    IsMuted = device.AudioEndpointVolume.Mute
                });

                var sessionManager = device.AudioSessionManager;
                var collection = sessionManager.Sessions;
                for (var index = 0; index < collection.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    using var session = collection[index];
                    var processName = ResolveProcessName(session.GetProcessID);
                    var isActive = session.State.ToString().Contains("Active", StringComparison.OrdinalIgnoreCase);
                    var appName = string.IsNullOrWhiteSpace(processName) ? "Системная сессия" : processName;
                    sessions.Add(new AudioSessionSnapshot
                    {
                        Id = $"{device.ID}:{index}:{session.GetProcessID}",
                        AppName = appName,
                        ProcessName = processName,
                        DeviceId = device.ID,
                        ProcessId = (int)session.GetProcessID,
                        SessionIndex = index,
                        VolumePercent = (int)Math.Round(session.SimpleAudioVolume.Volume * 100),
                        IsMuted = session.SimpleAudioVolume.Mute,
                        IsActive = isActive,
                        ActivityLabel = isActive ? "Активно" : "Ожидает"
                    });
                }
            }
        }

        return new AudioStateSnapshot
        {
            SchemaVersion = "1.1",
            Source = "windows-core-audio",
            CapturedAt = DateTimeOffset.UtcNow,
            DefaultOutputDeviceId = defaultDevice.ID,
            Devices = devices,
            Sessions = sessions,
            Profiles = Array.Empty<AudioProfileSnapshot>()
        };
    }

    private static string ResolveProcessName(uint processId)
    {
        if (processId == 0) return string.Empty;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }
}
