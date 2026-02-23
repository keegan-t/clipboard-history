using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClipboardHistory.Data;
using ClipboardHistory.Helpers;
using ClipboardHistory.ViewModels;

namespace ClipboardHistory;

public partial class MainWindow
{
    // Set to true before calling Close() to allow the app to actually exit
    public bool IsReallyClosing { get; set; }

    public MainWindow()
    {
        InitializeComponent();
        Icon = new BitmapImage(new Uri("pack://application:,,,/Resources/Icons/app.ico"));
    }

    // Apply dark title bar once the window handle exists
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        int dark = 1;
        NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
    }

    // Hide to tray instead of closing, unless we're really exiting
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!IsReallyClosing)
        {
            e.Cancel = true;
            Hide();
        }
    }

    // Clicking anywhere outside the search box clears its focus
    private void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!SearchBox.IsMouseOver)
            Keyboard.ClearFocus();
    }

    // Left-clicking an entry copies it to the clipboard
    private void ListBoxItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem { DataContext: ClipboardEntry entry } && DataContext is MainViewModel vm)
            vm.CopyEntryCommand.Execute(entry);
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        (Application.Current as App)?.ShowSettingsWindow();
    }

    // Scroll exactly one item per wheel notch
    private void HistoryList_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var sv = FindVisualChild<ScrollViewer>(HistoryList);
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
}