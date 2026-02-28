namespace ClipboardHistory.Models;

public class AppSettings
{
    public int MaxTextEntries { get; set; } = 1_000;
    public int MaxImageEntries { get; set; } = 200;
    public int QuickPickCount { get; set; } = 20;
    public bool ShowTextToast { get; set; } = true;
    public bool ShowColorToast { get; set; } = true;
    public bool ShowImageToast { get; set; } = true;
}