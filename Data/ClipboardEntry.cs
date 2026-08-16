using System.ComponentModel.DataAnnotations.Schema;
using ClipboardHistory.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClipboardHistory.Data;

public enum ClipboardEntryType
{
    Text = 0,
    Image = 1
}

/// <summary>One captured clipboard item, bound to directly by the history lists.</summary>
public partial class ClipboardEntry : ObservableObject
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

    [ObservableProperty] private bool _isPinned;

    /// <summary>Drives the brief "copied" highlight in the list. Never persisted.</summary>
    [ObservableProperty] [property: NotMapped] private bool _isCopied;

    public bool IsText => EntryType == ClipboardEntryType.Text;
    public bool IsImage => EntryType == ClipboardEntryType.Image;
    public bool HasSourceApp => !string.IsNullOrEmpty(SourceApp);

    [NotMapped] public DateTime CreatedAtLocal => CreatedAt.ToLocalTime();

    [NotMapped]
    public string? ImageDimensions => ImageWidth > 0 && ImageHeight > 0 ? $"{ImageWidth}×{ImageHeight}" : null;

    /// <summary>The color as #RRGGBB when the text is a color, otherwise null.</summary>
    [NotMapped] public string? ColorHex => ColorParser.ToHex(TextContent);

    [NotMapped] public bool IsPlainText => IsText && ColorHex == null;
}
