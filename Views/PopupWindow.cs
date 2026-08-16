using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ClipboardHistory.Helpers;
using ClipboardHistory.ViewModels;

namespace ClipboardHistory.Views;

/// <summary>Shared behavior for the hotkey popups: sit near the cursor, close on focus loss.</summary>
public abstract class PopupWindow : Window
{
    /// <summary>Distance kept between the popup and the mouse cursor.</summary>
    internal const double CursorGap = 8;

    /// <summary>Distance kept between the popup and the edge of the work area.</summary>
    internal const double EdgeGap = 4;

    private bool _isClosing;

    /// <summary>Cursor position in physical pixels, set by App before the window is shown.</summary>
    internal NativeMethods.POINT ScreenCursorPt { get; set; }

    /// <summary>Set by a subclass when the selection should be pasted rather than only copied.</summary>
    protected bool PasteAfterClose { get; set; }

    /// <summary>Holding Shift means "copy to the clipboard but don't paste".</summary>
    protected static bool IsShiftDown => (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

    protected PopupWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SizeToContent = SizeToContent.Height;
        Background = Brushes.Transparent;

        // Hidden for the first frame so the window is never seen at its pre-clamp position.
        Opacity = 0;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        // ActualWidth and ActualHeight are only valid now, so this is the earliest we can place it.
        ClampToScreen();
        Opacity = 1;

        // Activate() alone gets refused when the hotkey came from a tool like AutoHotkey.
        ForegroundHelper.Force(this);

        if (DataContext is IPopupViewModel vm)
            vm.RequestClose += (_, _) => CloseOnce();

        OnPopupReady();
    }

    /// <summary>Called once the popup is positioned and visible. Override to set initial focus.</summary>
    protected virtual void OnPopupReady()
    {
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (IsLoaded && IsVisible)
            CloseOnce();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (PasteAfterClose)
            _ = PasteAsync();
    }

    /// <summary>The view model and focus loss can both close the window, so ignore the second one.</summary>
    internal void CloseOnce()
    {
        if (_isClosing) return;
        _isClosing = true;
        Close();
    }

    /// <summary>Waits for focus to return to the previous window before the keystroke lands.</summary>
    private static async Task PasteAsync()
    {
        // ConfigureAwait keeps this off the dispatcher, which is busy closing this window.
        await Task.Delay(150).ConfigureAwait(false);
        NativeMethods.SendCtrlV();
    }

    private void ClampToScreen()
    {
        double scale = ScreenHelper.GetDipScale(this);
        var work = ScreenHelper.GetWorkArea(ScreenCursorPt, scale);

        // Prefer sitting above the cursor, drop below when there isn't room.
        double cursorY = ScreenCursorPt.Y / scale;
        double above = cursorY - ActualHeight - CursorGap;
        Top = above >= work.Top ? above : cursorY + CursorGap;

        if (Left + ActualWidth > work.Right) Left = work.Right - ActualWidth - EdgeGap;
        if (Top + ActualHeight > work.Bottom) Top = work.Bottom - ActualHeight - EdgeGap;
        if (Left < work.Left) Left = work.Left + EdgeGap;
        if (Top < work.Top) Top = work.Top + EdgeGap;
    }
}
