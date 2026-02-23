using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ClipboardHistory.Data;
using ClipboardHistory.Helpers;

namespace ClipboardHistory.Views;

public partial class ToastWindow : Window
{
    public ToastWindow(ClipboardEntry entry)
    {
        InitializeComponent();
        DataContext = entry;
    }

    // Returns the work area of the monitor that currently contains the cursor,
    // in WPF device-independent pixels.
    private Rect GetActiveMonitorWorkArea()
    {
        NativeMethods.GetCursorPos(out var cursor);
        var hMonitor = NativeMethods.MonitorFromPoint(cursor, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        NativeMethods.GetMonitorInfo(hMonitor, ref info);

        // Scale physical pixels → WPF DIPs using this window's presentation source
        var source = PresentationSource.FromVisual(this);
        double sx = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
        double sy = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

        return new Rect(
            info.rcWork.Left * sx,
            info.rcWork.Top * sy,
            (info.rcWork.Right - info.rcWork.Left) * sx,
            (info.rcWork.Bottom - info.rcWork.Top) * sy);
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        // Position at bottom-right of whichever monitor the cursor is on
        var workArea = GetActiveMonitorWorkArea();
        Left = workArea.Right - ActualWidth - 16;
        Top = workArea.Bottom - ActualHeight - 16;

        // Slide in (Y: 10 → 0)
        SlideTransform.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(10, 0, new Duration(TimeSpan.FromMilliseconds(220)))
                { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });

        // Fade in → hold → fade out → close
        var fade = new DoubleAnimationUsingKeyFrames();
        fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        fade.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180)),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        fade.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2000))));
        fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2350)),
            new CubicEase { EasingMode = EasingMode.EaseIn }));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }
}