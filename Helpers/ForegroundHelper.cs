using System.Windows;
using System.Windows.Interop;

namespace ClipboardHistory.Helpers;

internal static class ForegroundHelper
{
    /// <summary>Brings a window to the front even when Windows would refuse SetForegroundWindow.</summary>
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

        // Only the process that received the last input event may take the foreground, which
        // rules us out when a remapper synthesized the hotkey. Sharing its queue lifts that.
        NativeMethods.AttachThreadInput(foregroundThread, ownThread, true);
        try
        {
            NativeMethods.SetForegroundWindow(hwnd);
            NativeMethods.BringWindowToTop(hwnd);

            // These two only work on a window sharing the calling thread's input queue,
            // which is what the attach above buys us.
            NativeMethods.SetActiveWindow(hwnd);
            NativeMethods.SetFocus(hwnd);
        }
        finally
        {
            NativeMethods.AttachThreadInput(foregroundThread, ownThread, false);
        }
    }
}
