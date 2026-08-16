using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClipboardHistory.Helpers;

namespace ClipboardHistory.Views;

/// <summary>A text box that records the next key combination pressed into it.</summary>
public class HotkeyBox : TextBox
{
    public static readonly DependencyProperty HotkeyProperty = DependencyProperty.Register(
        nameof(Hotkey), typeof(HotkeyDefinition), typeof(HotkeyBox),
        new FrameworkPropertyMetadata(
            null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnHotkeyChanged));

    public HotkeyDefinition? Hotkey
    {
        get => (HotkeyDefinition?)GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    public HotkeyBox()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        IsUndoEnabled = false;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        // Swallow everything so Tab, Space and friends can be captured rather than acted on.
        e.Handled = true;

        // Alt combinations arrive as Key.System with the real key in SystemKey.
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (IsModifier(key)) return;

        if (key == Key.Escape)
        {
            Hotkey = null;
            return;
        }

        // Without a modifier the shortcut would fire on an ordinary keystroke anywhere.
        if (Keyboard.Modifiers == ModifierKeys.None) return;

        Hotkey = new HotkeyDefinition(Keyboard.Modifiers, key);
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        SelectAll();
    }

    private static void OnHotkeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (HotkeyBox)d;
        box.Text = (e.NewValue as HotkeyDefinition)?.ToString() ?? "Not set";
    }

    private static bool IsModifier(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin
            or Key.System;
}
