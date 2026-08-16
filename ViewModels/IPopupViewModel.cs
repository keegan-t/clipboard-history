namespace ClipboardHistory.ViewModels;

/// <summary>Lets a popup window close itself once its view model is done.</summary>
public interface IPopupViewModel
{
    event EventHandler? RequestClose;
}
