using System.IO;

namespace ClipboardHistory;

/// <summary>Every file the app owns lives in one folder under %APPDATA%.</summary>
internal static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ClipboardHistory");

    public static string Images { get; } = Path.Combine(Root, "Images");

    public static string Database { get; } = Path.Combine(Root, "history.db");

    public static string Settings { get; } = Path.Combine(Root, "settings.json");

    /// <summary>Creates the folders on first run and does nothing after that.</summary>
    public static void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Images);
    }
}
