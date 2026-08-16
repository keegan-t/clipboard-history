using System.Windows;
using ClipboardHistory.Data;
using ClipboardHistory.Helpers;
using ClipboardHistory.Models;
using ClipboardHistory.Services;
using ClipboardHistory.ViewModels;
using ClipboardHistory.Views;

namespace ClipboardHistory;

public partial class App
{
    private readonly SettingsService _settingsService = new();
    private readonly ImageStorageService _imageStorage = new();
    private readonly HotkeyService _hotkeys = new();

    private AppSettings _settings = new();
    private ClipboardStorageService? _storageService;
    private ClipboardMonitorService? _clipboardMonitor;
    private ToastPresenter? _toasts;
    private AppTrayIcon? _trayIcon;
    private QuickPickWindow? _quickPickWindow;
    private QuickCalcWindow? _quickCalcWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Without this, WPF shuts down as soon as no windows are visible
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        AppPaths.EnsureCreated();
        SchemaUpdater.Apply();

        _settings = _settingsService.Load();
        _storageService = new ClipboardStorageService(_settings, _imageStorage);
        _clipboardMonitor = new ClipboardMonitorService(_storageService);
        _toasts = new ToastPresenter(_settings);

        var mainVm = new MainViewModel(_storageService, _clipboardMonitor, _imageStorage);
        mainVm.EntryCopied += (_, entry) => _toasts.Show(entry);
        var mainWindow = new MainWindow { DataContext = mainVm };
        MainWindow = mainWindow;
#if DEBUG
        mainWindow.Show();
#endif

        SetupTrayIcon();
        RegisterHotkeys();

        _clipboardMonitor.Start();
    }

    private void SetupTrayIcon()
    {
        var trayVm = new TrayViewModel();
        trayVm.ShowMainWindowRequested += (_, _) => ShowMainWindow();
        trayVm.ShowQuickPickRequested += (_, _) => ShowQuickPickWindow();
        trayVm.ShowSettingsRequested += (_, _) => ShowSettingsWindow();
        trayVm.ExitRequested += (_, _) => ExitApp();

        _trayIcon = new AppTrayIcon(trayVm);
    }

    private void RegisterHotkeys()
    {
        const uint ctrlAlt = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;

        // Warn instead of leaving the user with a shortcut that silently does nothing.
        var taken = new List<string>();
        if (!_hotkeys.Register(ctrlAlt, NativeMethods.VK_V, ShowQuickPickWindow))
            taken.Add("Ctrl+Alt+V (Quick Pick)");
        if (!_hotkeys.Register(ctrlAlt, NativeMethods.VK_C, ShowQuickCalcWindow))
            taken.Add("Ctrl+Alt+C (Quick Calc)");

        if (taken.Count > 0)
            _trayIcon?.ShowWarning(
                "Hotkey unavailable",
                $"{string.Join(" and ", taken)} is already in use by another application.");
    }

    public void ShowMainWindow()
    {
        if (MainWindow == null) return;

        MainWindow.Show();
        MainWindow.WindowState = WindowState.Normal;
        MainWindow.Activate();
    }

    public void ShowSettingsWindow()
    {
        if (_storageService == null) return;

        var vm = new SettingsViewModel(_settings, _settingsService, _storageService);
        vm.HistoryCleared += (_, _) =>
        {
            if (MainWindow is MainWindow { DataContext: MainViewModel mainVm })
                mainVm.ClearEntries();
        };

        new SettingsWindow { DataContext = vm, Owner = MainWindow }.Show();
    }

    private void ShowQuickPickWindow()
    {
        if (_storageService == null || _clipboardMonitor == null || _toasts == null) return;

        if (TryReuse(ref _quickPickWindow)) return;

        var vm = new QuickPickViewModel(_storageService, _clipboardMonitor, _settings, _imageStorage);
        vm.EntryCopied += (_, entry) => _toasts.Show(entry);

        _quickPickWindow = new QuickPickWindow { DataContext = vm };
        _quickPickWindow.Closed += (_, _) => _quickPickWindow = null;
        ShowPopupAtCursor(_quickPickWindow);
    }

    private void ShowQuickCalcWindow()
    {
        if (_clipboardMonitor == null) return;

        if (TryReuse(ref _quickCalcWindow)) return;

        _quickCalcWindow = new QuickCalcWindow { DataContext = new QuickCalcViewModel(_clipboardMonitor) };
        _quickCalcWindow.Closed += (_, _) => _quickCalcWindow = null;
        ShowPopupAtCursor(_quickCalcWindow);
    }

    /// <summary>
    /// Handles a second hotkey press while a popup is already up.
    /// </summary>
    /// <remarks>
    /// A popup that is visible but not active never took the foreground, so it receives no
    /// key presses and Escape cannot close it. Activate() would be refused a second time for
    /// the same reason it failed the first, so the window is thrown away and rebuilt instead.
    /// </remarks>
    /// <returns>True if the existing window was reused and nothing more needs doing.</returns>
    private static bool TryReuse<T>(ref T? popup) where T : PopupWindow
    {
        if (popup is not { IsVisible: true }) return false;

        if (popup.IsActive)
        {
            popup.Activate();
            return true;
        }

        popup.CloseOnce();
        popup = null;
        return false;
    }

    private static void ShowPopupAtCursor(PopupWindow popup)
    {
        var cursor = ScreenHelper.GetCursorPosition();

        // No PresentationSource yet, so the system DPI is the best guess available.
        // The popup re-clamps itself once it can measure its own height.
        double scale = ScreenHelper.GetSystemDipScale();
        var work = ScreenHelper.GetWorkArea(cursor, scale);

        double left = cursor.X / scale + PopupWindow.CursorGap;
        if (left + popup.Width > work.Right) left = work.Right - popup.Width - PopupWindow.EdgeGap;
        if (left < work.Left) left = work.Left + PopupWindow.EdgeGap;

        popup.Left = left;
        popup.Top = cursor.Y / scale + PopupWindow.CursorGap;
        popup.ScreenCursorPt = cursor;

        popup.Show();
        popup.Activate();
    }

    private void ExitApp()
    {
        // Let the main window close for real instead of hiding to the tray
        if (MainWindow is MainWindow mw)
            mw.IsReallyClosing = true;

        _hotkeys.UnregisterAll();
        _clipboardMonitor?.Stop();
        _trayIcon?.Dispose();

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeys.Dispose();
        _clipboardMonitor?.Dispose();
        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}
