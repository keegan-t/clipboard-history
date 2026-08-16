using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ClipboardHistory.Data;
using ClipboardHistory.Helpers;

namespace ClipboardHistory.Views;

public partial class ToastWindow : Window
{
    private const double ScreenMargin = 16;

    public ToastWindow(ClipboardEntry entry)
    {
        InitializeComponent();
        DataContext = entry;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        // Bottom-right of whichever monitor the cursor is on
        var workArea = ScreenHelper.GetWorkArea(ScreenHelper.GetCursorPosition(), ScreenHelper.GetDipScale(this));
        Left = workArea.Right - ActualWidth - ScreenMargin;
        Top = workArea.Bottom - ActualHeight - ScreenMargin;

        // Slide up into place from 10px below.
        SlideTransform.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(10, 0, new Duration(TimeSpan.FromMilliseconds(220)))
                { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });

        // Fade in, hold, fade out, then close.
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