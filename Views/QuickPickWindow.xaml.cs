using System.Windows;
using System.Windows.Input;
using ClipboardHistory.Data;
using ClipboardHistory.Helpers;
using ClipboardHistory.ViewModels;

namespace ClipboardHistory.Views;

public partial class QuickPickWindow
{
    public QuickPickWindow()
    {
        InitializeComponent();
    }

    protected override void OnPopupReady()
    {
        // The window keeps focus so arrow keys work right away. Typing jumps to the search box.
        Focus();

        // Clearing the search box hands navigation back to the window.
        SearchBox.TextChanged += (_, _) =>
        {
            if (string.IsNullOrEmpty(SearchBox.Text))
                Focus();
        };
    }

    private void ExecuteSelection(ClipboardEntry? entry, bool paste)
    {
        if (DataContext is not QuickPickViewModel vm || entry == null) return;

        PasteAfterClose = paste;
        vm.IsPaste = paste;
        vm.ConfirmSelectionCommand.Execute(entry);
    }

    private void ListBoxItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ClipboardEntry entry })
            ExecuteSelection(entry, paste: !IsShiftDown);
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
                ExecuteSelection(vm.SelectedEntry, paste: !IsShiftDown);
                break;
            case Key.Escape:
                vm.CancelCommand.Execute(null);
                break;
            case Key.Up when vm.Entries.Count > 0:
                MoveSelection(vm, -1);
                break;
            case Key.Down when vm.Entries.Count > 0:
                MoveSelection(vm, +1);
                break;
            case Key.Tab:
                if (vm.IsRecentTab) vm.SwitchToPinnedCommand.Execute(null);
                else vm.SwitchToRecentCommand.Execute(null);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void MoveSelection(QuickPickViewModel vm, int offset)
    {
        // IndexOf returns -1 when nothing is selected, so moving down lands on the first item.
        int index = vm.Entries.IndexOf(vm.SelectedEntry!) + offset;
        if (index >= 0 && index < vm.Entries.Count)
            vm.SelectedEntry = vm.Entries[index];

        EntryList.ScrollIntoView(vm.SelectedEntry);
    }

    private void EntryList_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        => EntryList.ScrollOneItemPerNotch(e);
}
