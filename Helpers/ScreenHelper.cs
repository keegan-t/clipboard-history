using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace ClipboardHistory.Helpers;

/// <summary>Monitor geometry for placing windows, converted from physical pixels to WPF units.</summary>
internal static class ScreenHelper
{
    public static NativeMethods.POINT GetCursorPosition()
    {
        NativeMethods.GetCursorPos(out var point);
        return point;
    }

    /// <summary>Scale for a rendered window, using the DPI of the monitor it landed on.</summary>
    public static double GetDipScale(Visual visual)
    {
        var source = PresentationSource.FromVisual(visual);
        return source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
    }

    /// <summary>Scale for a window that has not rendered yet. Only correct on a single-DPI setup.</summary>
    public static double GetSystemDipScale() => NativeMethods.GetDpiForSystem() / 96.0;

    /// <summary>Work area of the monitor nearest the given point, in WPF units.</summary>
    public static Rect GetWorkArea(NativeMethods.POINT physicalPoint, double dipScale)
    {
        var monitor = NativeMethods.MonitorFromPoint(physicalPoint, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        NativeMethods.GetMonitorInfo(monitor, ref info);

        var work = info.rcWork;
        return new Rect(
            work.Left / dipScale,
            work.Top / dipScale,
            (work.Right - work.Left) / dipScale,
            (work.Bottom - work.Top) / dipScale);
    }
}
