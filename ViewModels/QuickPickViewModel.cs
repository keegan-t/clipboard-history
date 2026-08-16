using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClipboardHistory.Data;
using ClipboardHistory.Models;
using ClipboardHistory.Services;

namespace ClipboardHistory.ViewModels;

public partial class QuickPickViewModel : ObservableObject, IPopupViewModel
{
    private readonly ClipboardStorageService _storage;
    private readonly ClipboardMonitorService _monitor;
    private readonly AppSettings _settings;
    private readonly ImageStorageService _imageStorage;

    private const int SearchResultLimit = 50;
    private List<ClipboardEntry> _allEntries = [];

    [ObservableProperty] private ObservableCollection<ClipboardEntry> _entries = [];
    [ObservableProperty] private ClipboardEntry? _selectedEntry;
    [ObservableProperty] private bool _isRecentTab = true;
    [ObservableProperty] private bool _isPinnedTab;
    [ObservableProperty] private string _searchText = string.Empty;

    public event EventHandler? RequestClose;
    public event EventHandler<ClipboardEntry>? EntryCopied;

    // Set by the window before executing a selection so the VM can suppress the toast
    public bool IsPaste { get; set; }

    public QuickPickViewModel(ClipboardStorageService storage, ClipboardMonitorService monitor, AppSettings settings, ImageStorageService imageStorage)
    {
        _storage = storage;
        _monitor = monitor;
        _settings = settings;
        _imageStorage = imageStorage;
        _ = LoadRecentAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = ApplyFilterAsync();

    private async Task LoadRecentAsync()
    {
        _allEntries = await _storage.GetRecentAsync(_settings.QuickPickCount);
        Show(_allEntries);
    }

    private async Task LoadPinnedAsync()
    {
        _allEntries = await _storage.GetPinnedAsync();
        Show(_allEntries);
    }

    private async Task ApplyFilterAsync()
    {
        // An empty box falls back to the unfiltered list already in memory.
        Show(string.IsNullOrWhiteSpace(SearchText)
            ? _allEntries
            : await _storage.SearchAsync(SearchText, pinnedOnly: IsPinnedTab, maxResults: SearchResultLimit));
    }

    /// <summary>Replaces the visible list and selects the top item, ready for Enter.</summary>
    private void Show(List<ClipboardEntry> entries)
    {
        Entries = new ObservableCollection<ClipboardEntry>(entries);
        SelectedEntry = Entries.FirstOrDefault();
    }

    [RelayCommand]
    private async Task SwitchToRecent()
    {
        IsRecentTab = true;
        IsPinnedTab = false;
        SearchText = string.Empty;
        await LoadRecentAsync();
    }

    [RelayCommand]
    private async Task SwitchToPinned()
    {
        IsRecentTab = false;
        IsPinnedTab = true;
        SearchText = string.Empty;
        await LoadPinnedAsync();
    }

    [RelayCommand]
    private void ConfirmSelection(ClipboardEntry? entry)
    {
        var target = entry ?? SelectedEntry;
        if (target == null) return;

        _monitor.SuppressNextUpdate();

        if (target.IsText && target.TextContent != null)
            Clipboard.SetText(target.TextContent);
        else if (target.IsImage && target.ImagePath != null)
        {
            var bmp = _imageStorage.LoadImage(target.ImagePath);
            if (bmp != null) Clipboard.SetImage(bmp);
        }

        if (!IsPaste)
            EntryCopied?.Invoke(this, target);
        RequestClose?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel()
    {
        RequestClose?.Invoke(this, EventArgs.Empty);
    }
}