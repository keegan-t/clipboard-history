using System.Windows.Interop;
using ClipboardHistory.Helpers;

namespace ClipboardHistory.Services;

/// <summary>Registers system-wide hotkeys and routes them through one hidden message window.</summary>
public class HotkeyService : IDisposable
{
    private readonly Dictionary<int, Action> _handlers = [];
    private HwndSource? _messageWindow;
    private int _nextId = 1;

    /// <returns>False if another application already owns the combination.</returns>
    public bool Register(HotkeyDefinition hotkey, Action onPressed)
    {
        if (!hotkey.IsValid) return false;

        _messageWindow ??= CreateMessageWindow();

        // MOD_NOREPEAT stops a held key firing WM_HOTKEY over and over.
        int id = _nextId++;
        uint modifiers = hotkey.Win32Modifiers | NativeMethods.MOD_NOREPEAT;
        if (!NativeMethods.RegisterHotKey(_messageWindow.Handle, id, modifiers, hotkey.Win32Key))
            return false;

        _handlers[id] = onPressed;
        return true;
    }

    public void UnregisterAll()
    {
        if (_messageWindow == null) return;

        foreach (var id in _handlers.Keys)
            NativeMethods.UnregisterHotKey(_messageWindow.Handle, id);

        _handlers.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        _messageWindow?.Dispose();
        _messageWindow = null;
    }

    private HwndSource CreateMessageWindow()
    {
        var source = new HwndSource(new HwndSourceParameters("HotkeyHelper")
        {
            Width = 0,
            Height = 0,
            WindowStyle = unchecked((int)0x80000000) // WS_POPUP
        });
        source.AddHook(WndProc);
        return source;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // wParam is the id we passed to RegisterHotKey.
        if (msg == NativeMethods.WM_HOTKEY && _handlers.TryGetValue(wParam.ToInt32(), out var onPressed))
        {
            onPressed();
            handled = true;
        }

        return IntPtr.Zero;
    }
}
