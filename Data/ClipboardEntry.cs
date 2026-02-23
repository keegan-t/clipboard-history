using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;

namespace ClipboardHistory.Data;

public enum ClipboardEntryType
{
    Text = 0,
    Image = 1
}

public class ClipboardEntry : INotifyPropertyChanged
{
    public int Id { get; set; }
    public ClipboardEntryType EntryType { get; set; }
    public string? TextContent { get; set; }
    public string? ImagePath { get; set; }
    public string? SourceApp { get; set; }
    public DateTime CreatedAt { get; set; }
    public long SizeBytes { get; set; }
    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }
    public string? ImageHash { get; set; }

    private bool _isPinned;

    public bool IsPinned
    {
        get => _isPinned;
        set
        {
            _isPinned = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPinned)));
        }
    }

    [NotMapped] public DateTime CreatedAtLocal => CreatedAt.ToLocalTime();

    public bool IsText => EntryType == ClipboardEntryType.Text;
    public bool IsImage => EntryType == ClipboardEntryType.Image;
    public bool HasSourceApp => !string.IsNullOrEmpty(SourceApp);

    [NotMapped]
    public string? ImageDimensions => (ImageWidth > 0 && ImageHeight > 0) ? $"{ImageWidth}×{ImageHeight}" : null;

    [NotMapped] public bool IsPlainText => IsText && ColorHex == null;

    [NotMapped] public string? ColorHex => ParseColorHex(TextContent);

    [NotMapped]
    public SolidColorBrush? ColorBrush => ColorHex is string hex
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex))
        : null;

    private static string? ParseColorHex(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        if (text.Length > 50) return null;
        try
        {
            // Prepend # for bare 3- or 6-digit hex strings (e.g. "fff", "1a1a1a")
            var toParse = IsHexOnly(text) ? "#" + text : text;
            var color = (Color)ColorConverter.ConvertFromString(toParse);
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
        catch
        {
            return null;
        }
    }

    private static bool IsHexOnly(string s) =>
        (s.Length == 3 || s.Length == 6) &&
        s.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'));

    // Transient UI state - not persisted
    private bool _isCopied;

    [NotMapped]
    public bool IsCopied
    {
        get => _isCopied;
        set
        {
            _isCopied = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCopied)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}