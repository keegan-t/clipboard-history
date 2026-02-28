using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using ClipboardHistory.Models;
using ClipboardHistory.Services;

namespace ClipboardHistory.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings; // shared reference - mutated on Save
    private readonly SettingsService _settingsService;
    private readonly ClipboardStorageService _storageService;

    [ObservableProperty] private int _maxTextEntries;
    [ObservableProperty] private int _maxImageEntries;
    [ObservableProperty] private int _quickPickCount;
    [ObservableProperty] private bool _launchOnStartup;
    [ObservableProperty] private bool _showTextToast;
    [ObservableProperty] private bool _showColorToast;
    [ObservableProperty] private bool _showImageToast;

    public event EventHandler? RequestClose;
    public event EventHandler? HistoryCleared;

    public SettingsViewModel(AppSettings settings, SettingsService settingsService,
        ClipboardStorageService storageService)
    {
        _settings = settings;
        _settingsService = settingsService;
        _storageService = storageService;
        MaxTextEntries = settings.MaxTextEntries;
        MaxImageEntries = settings.MaxImageEntries;
        QuickPickCount = settings.QuickPickCount;
        LaunchOnStartup = GetStartupEnabled();
        ShowTextToast = settings.ShowTextToast;
        ShowColorToast = settings.ShowColorToast;
        ShowImageToast = settings.ShowImageToast;
    }

    [RelayCommand]
    private void Save()
    {
        // Mutate the shared object so App and all services see the new values
        _settings.MaxTextEntries = MaxTextEntries;
        _settings.MaxImageEntries = MaxImageEntries;
        _settings.QuickPickCount = QuickPickCount;
        _settings.ShowTextToast = ShowTextToast;
        _settings.ShowColorToast = ShowColorToast;
        _settings.ShowImageToast = ShowImageToast;
        _settingsService.Save(_settings);
        _storageService.UpdateSettings(_settings);
        SetStartupEnabled(LaunchOnStartup);
        RequestClose?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel()
    {
        RequestClose?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task ClearAll()
    {
        var result = MessageBox.Show(
            "Clear all clipboard history? This cannot be undone.",
            "Clear History",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        await _storageService.ClearAllAsync();
        HistoryCleared?.Invoke(this, EventArgs.Empty);
    }

    // ── Startup registry ─────────────────────────────────────────────────────

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "ClipboardHistory";

    private static bool GetStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(AppName) != null;
    }

    private static void SetStartupEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key == null) return;

        if (enabled)
        {
            var exePath = Environment.ProcessPath ?? "";
            key.SetValue(AppName, $"\"{exePath}\"");
        }
        else
        {
            key.DeleteValue(AppName, throwOnMissingValue: false);
        }
    }
}