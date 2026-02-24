using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClipboardHistory.Data;
using ClipboardHistory.Services;

namespace ClipboardHistory.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ClipboardStorageService _storage;
    private readonly ClipboardMonitorService _monitor;
    private readonly ImageStorageService _imageStorage;
    private const int MaxDisplayEntries = 100;
    private List<ClipboardEntry> _allEntries = [];

    [ObservableProperty] private ObservableCollection<ClipboardEntry> _entries = [];

    [ObservableProperty] private string _searchText = string.Empty;

    [ObservableProperty] private ClipboardEntry? _selectedEntry;

    [ObservableProperty] private int _totalCount;

    [ObservableProperty] private bool _isRecentTab = true;

    [ObservableProperty] private bool _isPinnedTab;

    public event EventHandler<ClipboardEntry>? EntryCopied;

    public MainViewModel(ClipboardStorageService storage, ClipboardMonitorService monitor, ImageStorageService imageStorage)
    {
        _storage = storage;
        _monitor = monitor;
        _imageStorage = imageStorage;
        _monitor.EntryAdded += OnEntryAdded;
        _ = LoadEntriesAsync();
    }

    partial void OnSearchTextChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            _ = IsRecentTab ? LoadEntriesAsync() : LoadPinnedEntriesAsync();
    }

    [RelayCommand]
    private async Task SwitchToRecent()
    {
        IsRecentTab = true;
        IsPinnedTab = false;
        SearchText = string.Empty;
        await LoadEntriesAsync();
    }

    [RelayCommand]
    private async Task SwitchToPinned()
    {
        IsRecentTab = false;
        IsPinnedTab = true;
        SearchText = string.Empty;
        await LoadPinnedEntriesAsync();
    }

    private async Task LoadEntriesAsync()
    {
        _allEntries = await _storage.GetAllAsync(maxDisplay: MaxDisplayEntries);
        TotalCount = _allEntries.Count;
        Entries = new ObservableCollection<ClipboardEntry>(_allEntries);
    }

    private async Task LoadPinnedEntriesAsync()
    {
        var pinned = await _storage.GetPinnedAsync();
        Entries = new ObservableCollection<ClipboardEntry>(pinned);
    }

    [RelayCommand]
    private async Task PerformSearch()
    {
        if (IsPinnedTab)
        {
            if (string.IsNullOrWhiteSpace(SearchText))
                await LoadPinnedEntriesAsync();
            else
                Entries = new ObservableCollection<ClipboardEntry>(await _storage.SearchPinnedAsync(SearchText));
            return;
        }

        if (string.IsNullOrWhiteSpace(SearchText))
        {
            await LoadEntriesAsync();
            return;
        }

        Entries = new ObservableCollection<ClipboardEntry>(await _storage.SearchAsync(SearchText));
    }

    private void OnEntryAdded(object? sender, ClipboardEntry_Args e)
    {
        _allEntries.Insert(0, e.Entry);
        if (_allEntries.Count > MaxDisplayEntries)
            _allEntries.RemoveAt(_allEntries.Count - 1);
        TotalCount = _allEntries.Count;

        if (IsRecentTab && string.IsNullOrWhiteSpace(SearchText))
        {
            Entries.Insert(0, e.Entry);
            if (Entries.Count > MaxDisplayEntries)
                Entries.RemoveAt(Entries.Count - 1);
        }

        EntryCopied?.Invoke(this, e.Entry);
    }

    [RelayCommand]
    private async Task DeleteEntry(ClipboardEntry? entry)
    {
        if (entry == null) return;

        if (IsPinnedTab)
        {
            // In Pinned tab: unpin the entry, don't delete it from history
            await _storage.SetPinnedAsync(entry.Id, false);
            entry.IsPinned = false;
            Entries.Remove(entry);
            // Sync state in recent backing store if the entry is still there
            var inRecent = _allEntries.FirstOrDefault(e => e.Id == entry.Id);
            if (inRecent != null) inRecent.IsPinned = false;
        }
        else
        {
            // In Recent tab: full delete
            await _storage.DeleteEntryAsync(entry.Id);
            _allEntries.Remove(entry);
            Entries.Remove(entry);
            TotalCount = _allEntries.Count;
        }
    }

    [RelayCommand]
    private async Task PinEntry(ClipboardEntry? entry)
    {
        if (entry == null) return;
        bool newPinned = !entry.IsPinned;
        await _storage.SetPinnedAsync(entry.Id, newPinned);
        entry.IsPinned = newPinned;
    }

    public void ClearEntries()
    {
        _allEntries.Clear();
        Entries.Clear();
        TotalCount = 0;
    }

    [RelayCommand]
    private void CopyEntry(ClipboardEntry? entry)
    {
        if (entry == null) return;
        _monitor.SuppressNextUpdate();

        if (entry.IsText && entry.TextContent != null)
            Clipboard.SetText(entry.TextContent);
        else if (entry.IsImage && entry.ImagePath != null)
        {
            var bmp = _imageStorage.LoadImage(entry.ImagePath);
            if (bmp != null) Clipboard.SetImage(bmp);
        }

        entry.IsCopied = true;
        EntryCopied?.Invoke(this, entry);
        _ = Task.Delay(1000).ContinueWith(_ =>
            Application.Current.Dispatcher.Invoke(() => entry.IsCopied = false));
    }

    public void Cleanup()
    {
        _monitor.EntryAdded -= OnEntryAdded;
    }
}