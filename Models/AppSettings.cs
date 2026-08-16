namespace ClipboardHistory.Models;

public class AppSettings
{
    public const string DefaultQuickPickHotkey = "Ctrl+Alt+V";
    public const string DefaultQuickCalcHotkey = "Ctrl+Alt+C";

    public string QuickPickHotkey { get; set; } = DefaultQuickPickHotkey;
    public string QuickCalcHotkey { get; set; } = DefaultQuickCalcHotkey;

    public int MaxTextEntries { get; set; } = 1_000;
    public int MaxImageEntries { get; set; } = 200;
    public int QuickPickCount { get; set; } = 20;
    public bool ShowTextToast { get; set; } = true;
    public bool ShowColorToast { get; set; } = true;
    public bool ShowImageToast { get; set; } = true;
}