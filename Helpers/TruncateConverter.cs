using System.Globalization;
using System.Windows.Data;

namespace ClipboardHistory.Helpers;

[ValueConversion(typeof(string), typeof(string))]
public class TruncateConverter : IValueConverter
{
    public int MaxLength { get; set; } = 200;
    public int MaxLines { get; set; } = 0; // 0 = no limit; only used when SingleLine=false
    public bool SingleLine { get; set; } = true;

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string text) return null;

        if (SingleLine)
        {
            // Flatten every line break into one glyph, then truncate.
            var flat = text.Replace("\r\n", "↵").Replace('\r', '↵').Replace('\n', '↵');
            return flat.Length <= MaxLength ? flat : flat[..MaxLength] + "…";
        }

        // Normalize line endings, then cap at MaxLines and MaxLength.
        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        bool truncated = false;

        if (MaxLines > 0)
        {
            int newlinesSeen = 0;
            for (int i = 0; i < normalized.Length; i++)
            {
                if (normalized[i] == '\n' && ++newlinesSeen == MaxLines)
                {
                    normalized = normalized[..i];
                    truncated = true;
                    break;
                }
            }
        }

        if (normalized.Length > MaxLength)
        {
            normalized = normalized[..MaxLength];
            truncated = true;
        }

        return truncated ? normalized.TrimEnd() + "…" : normalized;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}