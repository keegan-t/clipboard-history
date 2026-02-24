using System.Windows.Media.Imaging;
using ClipboardHistory.Data;
using ClipboardHistory.Models;
using Microsoft.EntityFrameworkCore;

namespace ClipboardHistory.Services;

public class ClipboardStorageService
{
    private readonly ImageStorageService _imageStorage;
    private AppSettings _settings;

    public ClipboardStorageService(AppSettings settings, ImageStorageService imageStorage)
    {
        _settings = settings;
        _imageStorage = imageStorage;
    }

    public void UpdateSettings(AppSettings settings) => _settings = settings;

    /// <returns>The saved entry, or null if skipped (e.g. duplicate).</returns>
    public async Task<ClipboardEntry?> AddTextEntryAsync(string text, string? sourceApp)
    {
        if (string.IsNullOrEmpty(text)) return null;

        using var db = new AppDbContext();

        // Skip if identical to the most recent text entry
        var latest = await db.Entries
            .Where(e => e.EntryType == ClipboardEntryType.Text)
            .OrderByDescending(e => e.CreatedAt)
            .FirstOrDefaultAsync();
        if (latest?.TextContent == text) return null;

        var entry = new ClipboardEntry
        {
            EntryType = ClipboardEntryType.Text,
            TextContent = text,
            SourceApp = sourceApp,
            CreatedAt = DateTime.UtcNow,
            SizeBytes = System.Text.Encoding.UTF8.GetByteCount(text)
        };
        db.Entries.Add(entry);
        await db.SaveChangesAsync();
        await EnforceTextLimitAsync(_settings.MaxTextEntries);
        return entry;
    }

    /// <returns>The saved entry, or null if skipped (duplicate).</returns>
    public async Task<ClipboardEntry?> AddImageEntryAsync(BitmapSource bitmap, string? sourceApp)
    {
        var hash = ComputeImageHash(bitmap);

        using var db = new AppDbContext();

        // Skip if identical to the most recent image entry (pixel-accurate hash comparison)
        var latest = await db.Entries
            .Where(e => e.EntryType == ClipboardEntryType.Image)
            .OrderByDescending(e => e.CreatedAt)
            .FirstOrDefaultAsync();
        if (latest?.ImageHash == hash)
            return null;

        var path = _imageStorage.SaveImage(bitmap);
        var fileInfo = new System.IO.FileInfo(path);
        long sizeBytes = fileInfo.Exists ? fileInfo.Length : 0;

        var entry = new ClipboardEntry
        {
            EntryType = ClipboardEntryType.Image,
            ImagePath = path,
            SourceApp = sourceApp,
            CreatedAt = DateTime.UtcNow,
            SizeBytes = sizeBytes,
            ImageWidth = bitmap.PixelWidth,
            ImageHeight = bitmap.PixelHeight,
            ImageHash = hash
        };
        db.Entries.Add(entry);
        await db.SaveChangesAsync();
        await EnforceImageLimitAsync(_settings.MaxImageEntries);
        return entry;
    }

    public async Task<List<ClipboardEntry>> GetRecentAsync(int count)
    {
        using var db = new AppDbContext();
        return await db.Entries
            .OrderByDescending(e => e.CreatedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<ClipboardEntry>> GetAllAsync(int maxDisplay = 100)
    {
        using var db = new AppDbContext();
        return await db.Entries
            .OrderByDescending(e => e.CreatedAt)
            .Take(maxDisplay)
            .ToListAsync();
    }

    public async Task<List<ClipboardEntry>> SearchAsync(string query, int maxResults = 100)
    {
        var pattern = $"%{EscapeLike(query)}%";
        using var db = new AppDbContext();
        return await db.Entries
            .Where(e => (e.TextContent != null && EF.Functions.Like(e.TextContent, pattern, "\\")) ||
                        (e.SourceApp != null && EF.Functions.Like(e.SourceApp, pattern, "\\")))
            .OrderByDescending(e => e.CreatedAt)
            .Take(maxResults)
            .ToListAsync();
    }

    public async Task<List<ClipboardEntry>> GetPinnedAsync()
    {
        using var db = new AppDbContext();
        return await db.Entries
            .Where(e => e.IsPinned)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<ClipboardEntry>> SearchPinnedAsync(string query, int maxResults = 100)
    {
        var pattern = $"%{EscapeLike(query)}%";
        using var db = new AppDbContext();
        return await db.Entries
            .Where(e => e.IsPinned &&
                        ((e.TextContent != null && EF.Functions.Like(e.TextContent, pattern, "\\")) ||
                         (e.SourceApp != null && EF.Functions.Like(e.SourceApp, pattern, "\\"))))
            .OrderByDescending(e => e.CreatedAt)
            .Take(maxResults)
            .ToListAsync();
    }

    public async Task SetPinnedAsync(int id, bool isPinned)
    {
        using var db = new AppDbContext();
        var entry = await db.Entries.FindAsync(id);
        if (entry == null) return;
        entry.IsPinned = isPinned;
        await db.SaveChangesAsync();
    }

    public async Task DeleteEntryAsync(int id)
    {
        using var db = new AppDbContext();
        var entry = await db.Entries.FindAsync(id);
        if (entry == null) return;

        if (entry.IsImage && entry.ImagePath != null)
            _imageStorage.DeleteImage(entry.ImagePath);

        db.Entries.Remove(entry);
        await db.SaveChangesAsync();
    }

    public async Task ClearAllAsync()
    {
        using var db = new AppDbContext();
        var entries = await db.Entries.ToListAsync();
        foreach (var entry in entries)
        {
            if (entry.IsImage && entry.ImagePath != null)
                _imageStorage.DeleteImage(entry.ImagePath);
        }

        db.Entries.RemoveRange(entries);
        await db.SaveChangesAsync();
    }

    private static string EscapeLike(string query) =>
        query.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string ComputeImageHash(BitmapSource bitmap)
    {
        int stride = (bitmap.PixelWidth * bitmap.Format.BitsPerPixel + 7) / 8;
        byte[] pixels = new byte[bitmap.PixelHeight * stride];
        bitmap.CopyPixels(pixels, stride, 0);
        return Convert.ToHexString(System.Security.Cryptography.MD5.HashData(pixels));
    }

    private async Task EnforceTextLimitAsync(int maxEntries)
    {
        using var db = new AppDbContext();
        var count = await db.Entries.CountAsync(e => e.EntryType == ClipboardEntryType.Text && !e.IsPinned);
        if (count <= maxEntries) return;

        var toDelete = await db.Entries
            .Where(e => e.EntryType == ClipboardEntryType.Text && !e.IsPinned)
            .OrderBy(e => e.CreatedAt)
            .Take(count - maxEntries)
            .ToListAsync();

        db.Entries.RemoveRange(toDelete);
        await db.SaveChangesAsync();
    }

    private async Task EnforceImageLimitAsync(int maxEntries)
    {
        using var db = new AppDbContext();
        var count = await db.Entries.CountAsync(e => e.EntryType == ClipboardEntryType.Image && !e.IsPinned);
        if (count <= maxEntries) return;

        var toDelete = await db.Entries
            .Where(e => e.EntryType == ClipboardEntryType.Image && !e.IsPinned)
            .OrderBy(e => e.CreatedAt)
            .Take(count - maxEntries)
            .ToListAsync();

        foreach (var entry in toDelete)
        {
            if (entry.ImagePath != null)
                _imageStorage.DeleteImage(entry.ImagePath);
        }

        db.Entries.RemoveRange(toDelete);
        await db.SaveChangesAsync();
    }
}