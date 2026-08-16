using System.IO;
using System.Text.Json;
using ClipboardHistory.Models;

namespace ClipboardHistory.Services;

public class SettingsService
{
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>Falls back to defaults when the file is missing or unreadable.</summary>
    public AppSettings Load()
    {
        if (!File.Exists(AppPaths.Settings))
            return new AppSettings();

        try
        {
            var json = File.ReadAllText(AppPaths.Settings);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
        => File.WriteAllText(AppPaths.Settings, JsonSerializer.Serialize(settings, WriteOptions));
}