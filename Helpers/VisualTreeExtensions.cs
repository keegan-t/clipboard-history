using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ClipboardHistory.Helpers;

internal static class VisualTreeExtensions
{
    /// <summary>Depth-first search for the first child of type T.</summary>
    public static T? FindVisualChild<T>(this DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) return match;

            var descendant = child.FindVisualChild<T>();
            if (descendant != null) return descendant;
        }

        return null;
    }

    /// <summary>Scrolls one item per notch. WPF's default of three lines overshoots badly here.</summary>
    public static void ScrollOneItemPerNotch(this ItemsControl list, MouseWheelEventArgs e)
    {
        var scrollViewer = list.FindVisualChild<ScrollViewer>();
        if (scrollViewer == null) return;

        e.Handled = true;
        if (e.Delta > 0) scrollViewer.LineUp();
        else scrollViewer.LineDown();
    }
}
