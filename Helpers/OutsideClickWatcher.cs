using System.Windows;
using System.Windows.Interop;

namespace ClipboardHistory.Helpers;

/// <summary>Calls back when the mouse is pressed anywhere outside a window.</summary>
internal sealed class OutsideClickWatcher : IDisposable
{
    // Dismissing on lost activation breaks when the hotkey that opened the popup is still held.
    // The hook is global, so it only lives while a popup is on screen.
    private readonly Window _window;
    private readonly Action _onOutsideClick;

    // Held in a field so the GC cannot collect the delegate while Windows still calls it.
    private readonly NativeMethods.HookProc _callback;

    private IntPtr _hook;

    public OutsideClickWatcher(Window window, Action onOutsideClick)
    {
        _window = window;
        _onOutsideClick = onOutsideClick;
        _callback = OnMouseEvent;
    }

    public void Start()
    {
        if (_hook != IntPtr.Zero) return;

        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_MOUSE_LL, _callback, NativeMethods.GetModuleHandle(null), 0);
    }

    public void Dispose()
    {
        if (_hook == IntPtr.Zero) return;

        NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    private IntPtr OnMouseEvent(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && IsButtonDown(wParam.ToInt32()))
        {
            var data = System.Runtime.InteropServices.Marshal
                .PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

            // Never close from inside the hook itself; let the message finish first.
            if (!IsInsideWindow(data.pt))
                _window.Dispatcher.BeginInvoke(_onOutsideClick);
        }

        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static bool IsButtonDown(int message) =>
        message is NativeMethods.WM_LBUTTONDOWN
                or NativeMethods.WM_RBUTTONDOWN
                or NativeMethods.WM_MBUTTONDOWN
                or NativeMethods.WM_NCLBUTTONDOWN;

    /// <summary>Compares against the window rect in physical pixels, which is what the hook reports.</summary>
    private bool IsInsideWindow(NativeMethods.POINT point)
    {
        var hwnd = new WindowInteropHelper(_window).Handle;
        if (hwnd == IntPtr.Zero) return false;
        if (!NativeMethods.GetWindowRect(hwnd, out var rect)) return false;

        return point.X >= rect.Left && point.X < rect.Right &&
               point.Y >= rect.Top && point.Y < rect.Bottom;
    }
}
