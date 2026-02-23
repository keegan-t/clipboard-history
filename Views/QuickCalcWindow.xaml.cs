using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using ClipboardHistory.Helpers;
using ClipboardHistory.ViewModels;

namespace ClipboardHistory.Views;

public partial class QuickCalcWindow : Window
{
    private bool _isClosing;
    private bool _pasteAfterClose;
    internal NativeMethods.POINT ScreenCursorPt { get; set; }

    public QuickCalcWindow()
    {
        InitializeComponent();
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        ClampToScreen();
        Opacity = 1;
        ExpressionBox.Focus();

        if (DataContext is QuickCalcViewModel vm)
            vm.RequestClose += (_, _) =>
            {
                _isClosing = true;
                Close();
            };
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (_pasteAfterClose)
            _ = PasteAsync();
    }

    private static async Task PasteAsync()
    {
        await Task.Delay(150).ConfigureAwait(false);
        NativeMethods.SendCtrlV();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (DataContext is not QuickCalcViewModel vm) return;

        switch (e.Key)
        {
            case Key.Down:
                vm.UseResultCommand.Execute(null);
                ExpressionBox.CaretIndex = ExpressionBox.Text.Length;
                e.Handled = true;
                break;
            case Key.Enter:
                _pasteAfterClose = (Keyboard.Modifiers & ModifierKeys.Shift) == 0;
                vm.IsPaste = _pasteAfterClose;
                vm.ConfirmCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Escape:
                vm.CancelCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    private void ClampToScreen()
    {
        var src = PresentationSource.FromVisual(this);
        double dpi = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;

        var pt = new NativeMethods.POINT { X = (int)(Left * dpi), Y = (int)(Top * dpi) };
        var monitor = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var monInfo = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        NativeMethods.GetMonitorInfo(monitor, ref monInfo);

        double workLeft = monInfo.rcWork.Left / dpi;
        double workTop = monInfo.rcWork.Top / dpi;
        double workRight = monInfo.rcWork.Right / dpi;
        double workBottom = monInfo.rcWork.Bottom / dpi;

        // Position above cursor if there's room, otherwise below - uses actual measured height
        double cursorY = ScreenCursorPt.Y / dpi;
        Top = cursorY - ActualHeight - 8 >= workTop
            ? cursorY - ActualHeight - 8
            : cursorY + 8;

        if (Left + ActualWidth > workRight) Left = workRight - ActualWidth - 4;
        if (Top + ActualHeight > workBottom) Top = workBottom - ActualHeight - 4;
        if (Left < workLeft) Left = workLeft + 4;
        if (Top < workTop) Top = workTop + 4;
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (!_isClosing && IsLoaded && IsVisible)
        {
            _isClosing = true;
            Close();
        }
    }
}