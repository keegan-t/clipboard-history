using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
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

    private static readonly TimeSpan ArmPollInterval = TimeSpan.FromMilliseconds(40);

    // Gives up waiting for the keys after two seconds so a stuck modifier can't wedge us.
    private const int MaxArmTicks = 50;

    private bool _isClosing;

    // Activation lost before the launch keys are released is the hotkey letting go, not the
    // user clicking away.
    private bool _canDismiss;

    private DispatcherTimer? _armTimer;
    private int _armTicks;
    private OutsideClickWatcher? _outsideClicks;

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

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        if (PresentationSource.FromVisual(this) is HwndSource source)
            source.AddHook(WndProc);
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
        ArmDismissalOnceKeysAreReleased();

        // The reliable dismissal path. Activation is only a backstop for things the mouse
        // can't tell us about, such as Alt+Tab.
        _outsideClicks = new OutsideClickWatcher(this, CloseOnce);
        _outsideClicks.Start();
    }

    /// <summary>Delays dismissal until the keys that opened the popup have been let go.</summary>
    private void ArmDismissalOnceKeysAreReleased()
    {
        // Releasing the hotkey shifts the foreground, which arrives as WA_INACTIVE about fifty
        // milliseconds after opening and looks exactly like a click somewhere else.
        _armTimer = new DispatcherTimer(DispatcherPriority.Input) { Interval = ArmPollInterval };
        _armTimer.Tick += (_, _) =>
        {
            _armTicks++;
            if (NativeMethods.AnyModifierHeld() && _armTicks < MaxArmTicks) return;

            StopArmTimer();

            // Reclaim the activation the key release took away, unless we still hold it.
            if (!IsActive)
                ForegroundHelper.Force(this);

            _canDismiss = true;
        };
        _armTimer.Start();
    }

    private void StopArmTimer()
    {
        _armTimer?.Stop();
        _armTimer = null;
    }

    /// <summary>Called once the popup is positioned and visible. Override to set initial focus.</summary>
    protected virtual void OnPopupReady()
    {
    }

    /// <summary>Backstop that catches dismissal by Alt+Tab, which the mouse watcher cannot see.</summary>
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        bool lostActivation = msg == NativeMethods.WM_ACTIVATE
                              && (wParam.ToInt64() & 0xFFFF) == NativeMethods.WA_INACTIVE;

        if (lostActivation && _canDismiss)
            CloseOnce();

        return IntPtr.Zero;
    }


    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        StopArmTimer();

        _outsideClicks?.Dispose();
        _outsideClicks = null;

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
