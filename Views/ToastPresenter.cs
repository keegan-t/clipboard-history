using ClipboardHistory.Data;
using ClipboardHistory.Models;

namespace ClipboardHistory.Views;

/// <summary>Shows the "copied" toast. Only one is on screen at a time.</summary>
internal sealed class ToastPresenter
{
    private readonly AppSettings _settings;
    private ToastWindow? _current;

    public ToastPresenter(AppSettings settings)
    {
        _settings = settings;
    }

    public void Show(ClipboardEntry entry)
    {
        if (!IsEnabledFor(entry)) return;

        _current?.Close();
        _current = new ToastWindow(entry);
        _current.Closed += (_, _) => _current = null;
        _current.Show();
    }

    private bool IsEnabledFor(ClipboardEntry entry) => entry switch
    {
        { IsImage: true } => _settings.ShowImageToast,
        { IsText: true, ColorHex: not null } => _settings.ShowColorToast,
        { IsText: true } => _settings.ShowTextToast,
        _ => false
    };
}
