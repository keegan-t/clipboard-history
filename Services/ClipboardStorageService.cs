using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media.Imaging;
using ClipboardHistory.Data;
using ClipboardHistory.Models;
using Microsoft.EntityFrameworkCore;

namespace ClipboardHistory.Services;

public class ClipboardStorageService
{
    private readonly ImageStorageService _imageStorage;

    // SettingsWindow edits this object in place, so new limits land here with no extra wiring.
    private readonly AppSettings _settings;

    public ClipboardStorageService(AppSettings settings, ImageStorageService imageStorage)
    {
        _settings = settings;
        _imageStorage = imageStorage;
    }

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
            SizeBytes = Encoding.UTF8.GetByteCount(text)
        };
        db.Entries.Add(entry);
        await db.SaveChangesAsync();
        await EnforceLimitAsync(ClipboardEntryType.Text, _settings.MaxTextEntries);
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
        var fileInfo = new FileInfo(path);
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
        await EnforceLimitAsync(ClipboardEntryType.Image, _settings.MaxImageEntries);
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

    public async Task<List<ClipboardEntry>> GetPinnedAsync()
    {
        using var db = new AppDbContext();
        return await db.Entries
            .Where(e => e.IsPinned)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();
    }

    /// <summary>Matches the query against entry text and the name of the source application.</summary>
    public async Task<List<ClipboardEntry>> SearchAsync(string query, bool pinnedOnly = false, int maxResults = 100)
    {
        var pattern = $"%{EscapeLike(query)}%";

        using var db = new AppDbContext();
        IQueryable<ClipboardEntry> entries = db.Entries;
        if (pinnedOnly)
            entries = entries.Where(e => e.IsPinned);

        return await entries
            .Where(e => (e.TextContent != null && EF.Functions.Like(e.TextContent, pattern, "\\")) ||
                        (e.SourceApp != null && EF.Functions.Like(e.SourceApp, pattern, "\\")))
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

        DeleteImageFiles([entry]);
        db.Entries.Remove(entry);
        await db.SaveChangesAsync();
    }

    public async Task ClearAllAsync()
    {
        using var db = new AppDbContext();
        var entries = await db.Entries.ToListAsync();

        DeleteImageFiles(entries);
        db.Entries.RemoveRange(entries);
        await db.SaveChangesAsync();
    }

    /// <summary>Removes the PNG files behind any image entries.</summary>
    private void DeleteImageFiles(IEnumerable<ClipboardEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.IsImage && entry.ImagePath != null)
                _imageStorage.DeleteImage(entry.ImagePath);
        }
    }

    private static string EscapeLike(string query) =>
        query.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    // MD5 is only used to tell two clipboard images apart, never for anything security related.
    private static string ComputeImageHash(BitmapSource bitmap)
    {
        int stride = (bitmap.PixelWidth * bitmap.Format.BitsPerPixel + 7) / 8;
        byte[] pixels = new byte[bitmap.PixelHeight * stride];
        bitmap.CopyPixels(pixels, stride, 0);
        return Convert.ToHexString(MD5.HashData(pixels));
    }

    /// <summary>Trims the oldest unpinned entries of one type down to the limit.</summary>
    private async Task EnforceLimitAsync(ClipboardEntryType type, int maxEntries)
    {
        using var db = new AppDbContext();

        var unpinned = db.Entries.Where(e => e.EntryType == type && !e.IsPinned);
        var surplus = await unpinned.CountAsync() - maxEntries;
        if (surplus <= 0) return;

        var expired = await unpinned
            .OrderBy(e => e.CreatedAt)
            .Take(surplus)
            .ToListAsync();

        DeleteImageFiles(expired);
        db.Entries.RemoveRange(expired);
        await db.SaveChangesAsync();
    }
}