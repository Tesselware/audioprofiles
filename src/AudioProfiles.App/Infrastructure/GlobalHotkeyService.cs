using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Tesselware.AudioProfiles.Infrastructure;

public enum HotkeyAction
{
    VolumeUp,
    VolumeDown,
    ToggleMute
}

public sealed class GlobalHotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const int HotkeyVolumeUp = 7101;
    private const int HotkeyVolumeDown = 7102;
    private const int HotkeyMute = 7103;
    private readonly Window _window;
    private readonly Action<HotkeyAction> _onAction;
    private HwndSource? _source;
    private bool _registered;

    public GlobalHotkeyService(Window window, Action<HotkeyAction> onAction)
    {
        _window = window;
        _onAction = onAction;
    }

    public bool Register()
    {
        if (_registered) return true;
        var helper = new WindowInteropHelper(_window);
        if (helper.Handle == IntPtr.Zero) return false;
        _source = HwndSource.FromHwnd(helper.Handle);
        _source?.AddHook(WindowMessageHook);
        _registered = RegisterHotKey(helper.Handle, HotkeyVolumeUp, ModControl | ModAlt, 0x26)
            && RegisterHotKey(helper.Handle, HotkeyVolumeDown, ModControl | ModAlt, 0x28)
            && RegisterHotKey(helper.Handle, HotkeyMute, ModControl | ModAlt, 0x4D);
        return _registered;
    }

    public void Dispose()
    {
        var handle = new WindowInteropHelper(_window).Handle;
        if (handle != IntPtr.Zero)
        {
            UnregisterHotKey(handle, HotkeyVolumeUp);
            UnregisterHotKey(handle, HotkeyVolumeDown);
            UnregisterHotKey(handle, HotkeyMute);
        }

        _source?.RemoveHook(WindowMessageHook);
        _source = null;
        _registered = false;
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey)
        {
            var action = wParam.ToInt32() switch
            {
                HotkeyVolumeUp => HotkeyAction.VolumeUp,
                HotkeyVolumeDown => HotkeyAction.VolumeDown,
                HotkeyMute => HotkeyAction.ToggleMute,
                _ => (HotkeyAction?)null
            };
            if (action is not null)
            {
                _onAction(action.Value);
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
