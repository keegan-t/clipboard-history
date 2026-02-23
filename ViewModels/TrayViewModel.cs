using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipboardHistory.ViewModels;

/// <summary>
/// DataContext for the system tray icon and its context menu.
/// </summary>
public partial class TrayViewModel : ObservableObject
{
    public event EventHandler? ShowMainWindowRequested;
    public event EventHandler? ShowQuickPickRequested;
    public event EventHandler? ShowSettingsRequested;
    public event EventHandler? ExitRequested;

    [RelayCommand]
    private void ShowMainWindow() => ShowMainWindowRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ShowQuickPick() => ShowQuickPickRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ShowSettings() => ShowSettingsRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void Exit() => ExitRequested?.Invoke(this, EventArgs.Empty);
}