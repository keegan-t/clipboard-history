using System.Windows.Interop;
using ClipboardHistory.Helpers;

namespace ClipboardHistory.Services;

public class HotkeyService : IDisposable
{
    private HwndSource? _hwndSource;
    private bool _registered;
    private int _id;

    public event EventHandler? HotkeyPressed;

    public bool Register(uint modifiers, uint virtualKey, int id = NativeMethods.HOTKEY_ID)
    {
        _id = id;
        var parameters = new HwndSourceParameters("HotkeyHelper")
        {
            Width = 0,
            Height = 0,
            WindowStyle = unchecked((int)0x80000000) // WS_POPUP
        };
        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);

        _registered = NativeMethods.RegisterHotKey(
            _hwndSource.Handle,
            _id,
            modifiers,
            virtualKey);

        return _registered;
    }

    public void Unregister()
    {
        if (_hwndSource != null && _registered)
        {
            NativeMethods.UnregisterHotKey(_hwndSource.Handle, _id);
            _registered = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == _id)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Unregister();
        _hwndSource?.Dispose();
    }
}