using System.Windows.Input;
using ClipboardHistory.ViewModels;

namespace ClipboardHistory.Views;

public partial class QuickCalcWindow
{
    public QuickCalcWindow()
    {
        InitializeComponent();
    }

    protected override void OnPopupReady() => ExpressionBox.Focus();

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (DataContext is not QuickCalcViewModel vm) return;

        switch (e.Key)
        {
            case Key.Down:
                // Pull the result back into the expression box to keep calculating from it.
                vm.UseResultCommand.Execute(null);
                ExpressionBox.CaretIndex = ExpressionBox.Text.Length;
                break;
            case Key.Enter:
                PasteAfterClose = !IsShiftDown;
                vm.ConfirmCommand.Execute(null);
                break;
            case Key.Escape:
                vm.CancelCommand.Execute(null);
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
