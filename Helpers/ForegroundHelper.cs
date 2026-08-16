using System.Windows;
using System.Windows.Interop;

namespace ClipboardHistory.Helpers;

internal static class ForegroundHelper
{
    /// <summary>
    /// Brings a window to the front even when Windows would refuse SetForegroundWindow.
    /// </summary>
    /// <remarks>
    /// Windows only lets a process take the foreground if it received the last input event.
    /// A hotkey pressed for real grants us that, but a hotkey synthesised by another tool
    /// (AutoHotkey and friends) is credited to that tool instead, so Activate() gets denied
    /// and the popup shows up without focus. Briefly attaching to the current foreground
    /// thread's input queue makes the system treat us as the same input context, which lifts
    /// the restriction for the one call.
    /// </remarks>
    public static void Force(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == IntPtr.Zero || foreground == hwnd)
        {
            NativeMethods.SetForegroundWindow(hwnd);
            return;
        }

        uint foregroundThread = NativeMethods.GetWindowThreadProcessId(foreground, out _);
        uint ownThread = NativeMethods.GetCurrentThreadId();

        if (foregroundThread == ownThread)
        {
            NativeMethods.SetForegroundWindow(hwnd);
            return;
        }

        NativeMethods.AttachThreadInput(foregroundThread, ownThread, true);
        try
        {
            NativeMethods.SetForegroundWindow(hwnd);
        }
        finally
        {
            NativeMethods.AttachThreadInput(foregroundThread, ownThread, false);
        }
    }
}
