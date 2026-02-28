using System.IO;
using System.Windows;
using System.Windows.Controls;
using ClipboardHistory.Data;
using ClipboardHistory.Helpers;
using ClipboardHistory.Models;
using ClipboardHistory.Services;
using ClipboardHistory.ViewModels;
using ClipboardHistory.Views;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.EntityFrameworkCore;

namespace ClipboardHistory;

public partial class App
{
    private AppSettings _settings = new();
    private SettingsService _settingsService = new();
    private ImageStorageService _imageStorage = new();
    private ClipboardStorageService? _storageService;
    private ClipboardMonitorService? _clipboardMonitor;
    private HotkeyService? _hotkeyService;
    private HotkeyService? _calcHotkeyService;
    private TaskbarIcon? _trayIcon;
    private TrayViewModel? _trayViewModel;
    private ToastWindow? _toastWindow;
    private QuickPickWindow? _quickPickWindow;
    private QuickCalcWindow? _quickCalcWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Without this, WPF shuts down as soon as no windows are visible
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // 1. Ensure app data directories exist
        EnsureDirectories();

        // 2. Create / migrate database
        using (var db = new AppDbContext())
        {
            db.Database.EnsureCreated();
            // Add columns introduced after initial schema (safe to run on existing DBs)
            try
            {
                db.Database.ExecuteSqlRaw("ALTER TABLE Entries ADD COLUMN ImageWidth INTEGER NOT NULL DEFAULT 0");
            }
            catch
            {
            }

            try
            {
                db.Database.ExecuteSqlRaw("ALTER TABLE Entries ADD COLUMN ImageHeight INTEGER NOT NULL DEFAULT 0");
            }
            catch
            {
            }

            try
            {
                db.Database.ExecuteSqlRaw("ALTER TABLE Entries ADD COLUMN IsPinned INTEGER NOT NULL DEFAULT 0");
            }
            catch
            {
            }

            try
            {
                db.Database.ExecuteSqlRaw("ALTER TABLE Entries ADD COLUMN ImageHash TEXT");
            }
            catch
            {
            }
        }

        // 3. Load user settings
        _settings = _settingsService.Load();

        // 4. Create services
        _storageService = new ClipboardStorageService(_settings, _imageStorage);
        _clipboardMonitor = new ClipboardMonitorService(_storageService);
        _hotkeyService = new HotkeyService();

        // 5. Create and show main window
        var mainVm = new MainViewModel(_storageService, _clipboardMonitor, _imageStorage);
        mainVm.EntryCopied += (_, entry) => ShowCopiedToast(entry);
        var mainWindow = new MainWindow { DataContext = mainVm };
        MainWindow = mainWindow;
#if DEBUG
        mainWindow.Show();
#endif

        // 6. Set up system tray
        SetupTrayIcon();

        // 7. Register global hotkeys
        _hotkeyService.Register(NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, NativeMethods.VK_V);
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;

        _calcHotkeyService = new HotkeyService();
        _calcHotkeyService.Register(NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, NativeMethods.VK_C,
            NativeMethods.HOTKEY_ID_CALC);
        _calcHotkeyService.HotkeyPressed += (_, _) => ShowQuickCalcWindow();

        // 8. Start clipboard monitoring
        _clipboardMonitor.Start();

        // App is now running silently in the tray
    }

    private void SetupTrayIcon()
    {
        _trayViewModel = new TrayViewModel();
        _trayViewModel.ShowMainWindowRequested += (_, _) => ShowMainWindow();
        _trayViewModel.ShowQuickPickRequested += (_, _) => ShowQuickPickWindow();
        _trayViewModel.ShowSettingsRequested += (_, _) => ShowSettingsWindow();
        _trayViewModel.ExitRequested += (_, _) => ExitApp();

        var contextMenu = new System.Windows.Controls.ContextMenu();

        var miOpen = new System.Windows.Controls.MenuItem
            { Header = "Open History", Command = _trayViewModel.ShowMainWindowCommand };
        var miPick = new System.Windows.Controls.MenuItem
            { Header = "Quick Pick", Command = _trayViewModel.ShowQuickPickCommand };
        var miSettings = new System.Windows.Controls.MenuItem
            { Header = "Settings", Command = _trayViewModel.ShowSettingsCommand };
        var miExit = new System.Windows.Controls.MenuItem { Header = "Exit", Command = _trayViewModel.ExitCommand };

        contextMenu.Items.Add(miOpen);
        contextMenu.Items.Add(miPick);
        contextMenu.Items.Add(CreateMenuSeparator());
        contextMenu.Items.Add(miSettings);
        contextMenu.Items.Add(CreateMenuSeparator());
        contextMenu.Items.Add(miExit);

        System.Drawing.Icon? appIcon = null;
        var iconStream = GetResourceStream(new Uri("pack://application:,,,/Resources/Icons/app.ico"))?.Stream;
        if (iconStream != null)
            appIcon = new System.Drawing.Icon(iconStream);

        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "Clipboard History",
            Icon = appIcon ?? System.Drawing.SystemIcons.Application,
            MenuActivation = Hardcodet.Wpf.TaskbarNotification.PopupActivationMode.RightClick,
            DoubleClickCommand = _trayViewModel.ShowMainWindowCommand,
            ContextMenu = contextMenu
        };
    }

    private void OnHotkeyPressed(object? sender, EventArgs e) => ShowQuickPickWindow();

    private void ShowQuickCalcWindow()
    {
        if (_clipboardMonitor == null) return;

        if (_quickCalcWindow != null && _quickCalcWindow.IsVisible)
        {
            _quickCalcWindow.Activate();
            return;
        }

        NativeMethods.GetCursorPos(out var screenPt);

        var vm = new QuickCalcViewModel(_clipboardMonitor);
        _quickCalcWindow = new QuickCalcWindow { DataContext = vm, Opacity = 0 };
        _quickCalcWindow.Closed += (_, _) => _quickCalcWindow = null;

        PositionWindowNearPoint(_quickCalcWindow, screenPt);

        _quickCalcWindow.Show();
        _quickCalcWindow.Activate();
    }

    public void ShowMainWindow()
    {
        if (MainWindow == null) return;
        MainWindow.Show();
        MainWindow.WindowState = WindowState.Normal;
        MainWindow.Activate();
    }

    private void ShowQuickPickWindow()
    {
        if (_storageService == null || _clipboardMonitor == null) return;

        // Guard against key-repeat firing multiple hotkey events (e.g. when remapped via AHK)
        if (_quickPickWindow != null && _quickPickWindow.IsVisible)
        {
            _quickPickWindow.Activate();
            return;
        }

        NativeMethods.GetCursorPos(out var screenPt);

        var vm = new QuickPickViewModel(_storageService, _clipboardMonitor, _settings, _imageStorage);
        vm.EntryCopied += (_, entry) => ShowCopiedToast(entry);
        _quickPickWindow = new QuickPickWindow { DataContext = vm, Opacity = 0 };
        _quickPickWindow.Closed += (_, _) => _quickPickWindow = null;

        PositionWindowNearPoint(_quickPickWindow, screenPt);

        _quickPickWindow.Show();
        _quickPickWindow.Activate();
    }

    private static void PositionWindowNearPoint(Window win, NativeMethods.POINT screenPt)
    {
        // Get work area of the monitor the point sits on (physical pixels)
        var monitor = NativeMethods.MonitorFromPoint(screenPt, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var monInfo = new NativeMethods.MONITORINFO
            { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        NativeMethods.GetMonitorInfo(monitor, ref monInfo);

        // Convert physical pixels → WPF device-independent pixels using system DPI
        // (window has no PresentationSource yet; ClampToScreen() refines with per-window DPI later)
        double dpi = NativeMethods.GetDpiForSystem() / 96.0;
        double wx = screenPt.X / dpi + 8;

        double workLeft = monInfo.rcWork.Left / dpi;
        double workRight = monInfo.rcWork.Right / dpi;

        // Clamp horizontally using known fixed width
        if (wx + win.Width > workRight) wx = workRight - win.Width - 4;
        if (wx < workLeft) wx = workLeft + 4;

        // Set a rough initial Top; ClampToScreen() will correct it using ActualHeight
        win.WindowStartupLocation = WindowStartupLocation.Manual;
        win.Left = wx;
        win.Top = screenPt.Y / dpi + 8;

        // Store cursor point so ClampToScreen() can position above/below with actual height
        if (win is QuickPickWindow qpw) qpw.ScreenCursorPt = screenPt;
        else if (win is QuickCalcWindow qcw) qcw.ScreenCursorPt = screenPt;
    }

    public void ShowSettingsWindow()
    {
        if (_storageService == null) return;

        var vm = new SettingsViewModel(_settings, _settingsService, _storageService);
        vm.HistoryCleared += (_, _) =>
        {
            if (MainWindow is MainWindow mw && mw.DataContext is MainViewModel mainVm)
                mainVm.ClearEntries();
        };
        var win = new SettingsWindow { DataContext = vm, Owner = MainWindow };
        win.Show();
    }

    private void ExitApp()
    {
        // Mark main window so OnClosing doesn't cancel the shutdown
        if (MainWindow is MainWindow mw)
            mw.IsReallyClosing = true;

        _hotkeyService?.Unregister();
        _calcHotkeyService?.Unregister();
        _clipboardMonitor?.Stop();
        _trayIcon?.Dispose();

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _calcHotkeyService?.Dispose();
        _clipboardMonitor?.Dispose();
        _trayIcon?.Dispose();
        base.OnExit(e);
    }

    private void ShowCopiedToast(ClipboardEntry entry)
    {
        if (entry.IsImage && !_settings.ShowImageToast) return;
        if (entry.IsText && entry.ColorHex != null && !_settings.ShowColorToast) return;
        if (entry.IsText && entry.ColorHex == null && !_settings.ShowTextToast) return;

        _toastWindow?.Close();
        _toastWindow = new ToastWindow(entry);
        _toastWindow.Closed += (_, _) => _toastWindow = null;
        _toastWindow.Show();
    }

    private static System.Windows.Controls.Separator CreateMenuSeparator()
    {
        // Set Template directly (local value) so WPF's menu theme style can't override it
        var borderFactory = new FrameworkElementFactory(typeof(Border));
        borderFactory.SetValue(Border.HeightProperty, 1.0);
        borderFactory.SetValue(Border.BackgroundProperty, new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb(0x40, 0x40, 0x40)));

        return new System.Windows.Controls.Separator
        {
            Margin = new Thickness(8, 4, 8, 4),
            Template = new ControlTemplate(typeof(System.Windows.Controls.Separator))
            {
                VisualTree = borderFactory
            }
        };
    }

    private static void EnsureDirectories()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        Directory.CreateDirectory(Path.Combine(appData, "ClipboardHistory"));
        Directory.CreateDirectory(Path.Combine(appData, "ClipboardHistory", "Images"));
    }
}