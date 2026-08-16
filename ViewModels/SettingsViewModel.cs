using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using ClipboardHistory.Helpers;
using ClipboardHistory.Models;
using ClipboardHistory.Services;

namespace ClipboardHistory.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings; // shared reference - mutated on Save
    private readonly SettingsService _settingsService;
    private readonly ClipboardStorageService _storageService;

    // Re-registers the hotkeys and reports back any the system refused.
    private readonly Func<IReadOnlyList<string>> _applyHotkeys;

    [ObservableProperty] private HotkeyDefinition? _quickPickHotkey;
    [ObservableProperty] private HotkeyDefinition? _quickCalcHotkey;
    [ObservableProperty] private string? _hotkeyError;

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
        ClipboardStorageService storageService, Func<IReadOnlyList<string>> applyHotkeys)
    {
        _settings = settings;
        _settingsService = settingsService;
        _storageService = storageService;
        _applyHotkeys = applyHotkeys;

        QuickPickHotkey = Parse(settings.QuickPickHotkey, AppSettings.DefaultQuickPickHotkey);
        QuickCalcHotkey = Parse(settings.QuickCalcHotkey, AppSettings.DefaultQuickCalcHotkey);

        MaxTextEntries = settings.MaxTextEntries;
        MaxImageEntries = settings.MaxImageEntries;
        QuickPickCount = settings.QuickPickCount;
        LaunchOnStartup = GetStartupEnabled();
        ShowTextToast = settings.ShowTextToast;
        ShowColorToast = settings.ShowColorToast;
        ShowImageToast = settings.ShowImageToast;
    }

    /// <summary>Falls back to the default when settings.json holds something unparseable.</summary>
    private static HotkeyDefinition? Parse(string? text, string fallback)
    {
        if (HotkeyDefinition.TryParse(text, out var hotkey)) return hotkey;
        return HotkeyDefinition.TryParse(fallback, out var standard) ? standard : null;
    }

    /// <summary>Registers the chosen hotkeys, putting the old ones back if either is refused.</summary>
    private bool TryApplyHotkeys()
    {
        if (QuickPickHotkey is null || QuickCalcHotkey is null)
        {
            HotkeyError = "Both shortcuts need a key combination.";
            return false;
        }

        if (QuickPickHotkey == QuickCalcHotkey)
        {
            HotkeyError = "The two shortcuts have to differ.";
            return false;
        }

        var previousPick = _settings.QuickPickHotkey;
        var previousCalc = _settings.QuickCalcHotkey;

        _settings.QuickPickHotkey = QuickPickHotkey.ToString();
        _settings.QuickCalcHotkey = QuickCalcHotkey.ToString();

        var rejected = _applyHotkeys();
        if (rejected.Count == 0)
        {
            HotkeyError = null;
            return true;
        }

        _settings.QuickPickHotkey = previousPick;
        _settings.QuickCalcHotkey = previousCalc;
        _applyHotkeys();

        HotkeyError = $"{string.Join(" and ", rejected)} already in use by another application.";
        return false;
    }

    [RelayCommand]
    private void Save()
    {
        // Hotkeys go first: a combination the system refuses should not be written to disk.
        if (!TryApplyHotkeys()) return;

        // Mutate the shared object so App and all services see the new values
        _settings.MaxTextEntries = MaxTextEntries;
        _settings.MaxImageEntries = MaxImageEntries;
        _settings.QuickPickCount = QuickPickCount;
        _settings.ShowTextToast = ShowTextToast;
        _settings.ShowColorToast = ShowColorToast;
        _settings.ShowImageToast = ShowImageToast;
        _settingsService.Save(_settings);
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