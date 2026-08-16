using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ClipboardHistory.ViewModels;
using Hardcodet.Wpf.TaskbarNotification;
using DrawingIcon = System.Drawing.Icon;

namespace ClipboardHistory.Views;

/// <summary>The tray icon and its menu, built in code so the separators can be styled.</summary>
internal sealed class AppTrayIcon : IDisposable
{
    private static readonly Color SeparatorColor = Color.FromRgb(0x40, 0x40, 0x40);

    private readonly TaskbarIcon _icon;

    public AppTrayIcon(TrayViewModel viewModel)
    {
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem { Header = "Open History", Command = viewModel.ShowMainWindowCommand });
        menu.Items.Add(new MenuItem { Header = "Quick Pick", Command = viewModel.ShowQuickPickCommand });
        menu.Items.Add(CreateSeparator());
        menu.Items.Add(new MenuItem { Header = "Settings", Command = viewModel.ShowSettingsCommand });
        menu.Items.Add(CreateSeparator());
        menu.Items.Add(new MenuItem { Header = "Exit", Command = viewModel.ExitCommand });

        _icon = new TaskbarIcon
        {
            ToolTipText = "Clipboard History",
            Icon = LoadAppIcon() ?? System.Drawing.SystemIcons.Application,
            MenuActivation = PopupActivationMode.RightClick,
            DoubleClickCommand = viewModel.ShowMainWindowCommand,
            ContextMenu = menu
        };
    }

    public void ShowWarning(string title, string message)
        => _icon.ShowBalloonTip(title, message, BalloonIcon.Warning);

    public void Dispose() => _icon.Dispose();

    private static DrawingIcon? LoadAppIcon()
    {
        var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Resources/Icons/app.ico"))?.Stream;
        return stream == null ? null : new DrawingIcon(stream);
    }

    /// <summary>WPF's menu theme beats any implicit style, so set the template as a local value.</summary>
    private static Separator CreateSeparator()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(FrameworkElement.HeightProperty, 1.0);
        border.SetValue(Border.BackgroundProperty, new SolidColorBrush(SeparatorColor));

        return new Separator
        {
            Margin = new Thickness(8, 4, 8, 4),
            Template = new ControlTemplate(typeof(Separator)) { VisualTree = border }
        };
    }
}
