using System.Windows.Media;

namespace ClipboardHistory.Helpers;

/// <summary>Spots clipboard text that is a color, so the UI can show a swatch next to it.</summary>
internal static class ColorParser
{
    // Anything this long is prose, not a color.
    private const int MaxLength = 50;

    /// <returns>The color as #RRGGBB, or null if the text is not a color.</returns>
    public static string? ToHex(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        text = text.Trim();
        if (text.Length > MaxLength) return null;

        try
        {
            var candidate = IsBareHex(text) ? "#" + text : text;
            var color = (Color)ColorConverter.ConvertFromString(candidate);
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
        catch
        {
            // Most clipboard text is not a color, so this throws constantly.
            return null;
        }
    }

    private static bool IsBareHex(string text) =>
        text.Length is 3 or 6 && text.All(Uri.IsHexDigit);
}
