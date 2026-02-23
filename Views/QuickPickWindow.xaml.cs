using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ClipboardHistory.Data;
using ClipboardHistory.Helpers;
using ClipboardHistory.ViewModels;

namespace ClipboardHistory.Views;

public partial class QuickPickWindow
{
    private bool _isClosing;
    private bool _pasteAfterClose;
    internal NativeMethods.POINT ScreenCursorPt { get; set; }

    public QuickPickWindow()
    {
        InitializeComponent();
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        // Refine position now that ActualWidth/ActualHeight are known
        ClampToScreen();
        Opacity = 1;

        // Keep window focus for immediate arrow key navigation;
        // typing a printable character will auto-focus the search box
        Focus();

        // Return focus to the window when search is cleared
        SearchBox.TextChanged += (_, _) =>
        {
            if (string.IsNullOrEmpty(SearchBox.Text))
                Focus();
        };

        if (DataContext is QuickPickViewModel vm)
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
        // ConfigureAwait(false) runs on thread pool - doesn't wait for the WPF dispatcher
        await Task.Delay(150).ConfigureAwait(false);
        NativeMethods.SendCtrlV();
    }

    private void ExecuteSelection(ClipboardEntry? entry, bool paste)
    {
        if (DataContext is not QuickPickViewModel vm || entry == null) return;
        _pasteAfterClose = paste;
        vm.IsPaste = paste;
        vm.ConfirmSelectionCommand.Execute(entry);
    }

    private void ClampToScreen()
    {
        // Convert WPF DIPs → physical pixels to find the right monitor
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

    private void ListBoxItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ClipboardEntry entry })
            ExecuteSelection(entry, paste: (Keyboard.Modifiers & ModifierKeys.Shift) == 0);
    }

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        base.OnPreviewTextInput(e);
        if (!SearchBox.IsKeyboardFocused && !string.IsNullOrEmpty(e.Text))
            SearchBox.Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (DataContext is not QuickPickViewModel vm) return;

        switch (e.Key)
        {
            case Key.Enter:
                ExecuteSelection(vm.SelectedEntry, paste: (Keyboard.Modifiers & ModifierKeys.Shift) == 0);
                e.Handled = true;
                break;
            case Key.Escape:
                vm.CancelCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Up when vm.Entries.Count > 0:
            {
                var idx = vm.Entries.IndexOf(vm.SelectedEntry!);
                if (idx > 0) vm.SelectedEntry = vm.Entries[idx - 1];
                EntryList.ScrollIntoView(vm.SelectedEntry);
                e.Handled = true;
                break;
            }
            case Key.Down when vm.Entries.Count > 0:
            {
                var idx = vm.Entries.IndexOf(vm.SelectedEntry!);
                if (idx < vm.Entries.Count - 1) vm.SelectedEntry = vm.Entries[idx + 1];
                EntryList.ScrollIntoView(vm.SelectedEntry);
                e.Handled = true;
                break;
            }
            case Key.Tab:
                if (vm.IsRecentTab) vm.SwitchToPinnedCommand.Execute(null);
                else vm.SwitchToRecentCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    private void EntryList_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var sv = FindVisualChild<ScrollViewer>(EntryList);
        if (sv == null) return;
        e.Handled = true;
        if (e.Delta > 0) sv.LineUp();
        else sv.LineDown();
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) return match;
            var result = FindVisualChild<T>(child);
            if (result != null) return result;
        }

        return null;
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        // Close when focus moves away (guard against double-close)
        if (!_isClosing && IsLoaded && IsVisible)
        {
            _isClosing = true;
            Close();
        }
    }
}