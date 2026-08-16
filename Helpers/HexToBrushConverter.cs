using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ClipboardHistory.Helpers;

/// <summary>Turns a #RRGGBB string into a brush for the color swatch.</summary>
[ValueConversion(typeof(string), typeof(Brush))]
public class HexToBrushConverter : IValueConverter
{
    // Frozen and cached because list scrolling re-runs this constantly.
    // Only ever touched from the dispatcher thread, so no lock is needed.
    private static readonly Dictionary<string, SolidColorBrush> Cache = [];

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string hex) return null;
        if (Cache.TryGetValue(hex, out var cached)) return cached;

        try
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            Cache[hex] = brush;
            return brush;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
