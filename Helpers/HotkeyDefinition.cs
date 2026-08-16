using System.Windows.Input;

namespace ClipboardHistory.Helpers;

/// <summary>A modifier combination plus a key, as stored in settings and shown in the UI.</summary>
public sealed record HotkeyDefinition(ModifierKeys Modifiers, Key Key)
{
    /// <summary>A hotkey needs at least one modifier, or it would swallow an ordinary keystroke.</summary>
    public bool IsValid => Key != Key.None && Modifiers != ModifierKeys.None;

    public uint Win32Modifiers =>
        (Modifiers.HasFlag(ModifierKeys.Control) ? NativeMethods.MOD_CONTROL : 0) |
        (Modifiers.HasFlag(ModifierKeys.Alt) ? NativeMethods.MOD_ALT : 0) |
        (Modifiers.HasFlag(ModifierKeys.Shift) ? NativeMethods.MOD_SHIFT : 0) |
        (Modifiers.HasFlag(ModifierKeys.Windows) ? NativeMethods.MOD_WIN : 0);

    public uint Win32Key => (uint)KeyInterop.VirtualKeyFromKey(Key);

    public override string ToString()
    {
        if (!IsValid) return string.Empty;

        var parts = new List<string>(4);
        if (Modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(NameOf(Key));

        return string.Join("+", parts);
    }

    /// <summary>Reads back what ToString wrote. Modifiers may appear in any order.</summary>
    public static bool TryParse(string? text, out HotkeyDefinition hotkey)
    {
        hotkey = new HotkeyDefinition(ModifierKeys.None, Key.None);
        if (string.IsNullOrWhiteSpace(text)) return false;

        var modifiers = ModifierKeys.None;
        var key = Key.None;

        foreach (var part in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl" or "control": modifiers |= ModifierKeys.Control; break;
                case "alt": modifiers |= ModifierKeys.Alt; break;
                case "shift": modifiers |= ModifierKeys.Shift; break;
                case "win" or "windows": modifiers |= ModifierKeys.Windows; break;
                default:
                    if (key != Key.None || !TryParseKey(part, out key)) return false;
                    break;
            }
        }

        hotkey = new HotkeyDefinition(modifiers, key);
        return hotkey.IsValid;
    }

    private static string NameOf(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => $"Num{key - Key.NumPad0}",
        _ => key.ToString()
    };

    private static bool TryParseKey(string text, out Key key)
    {
        if (text.Length == 1 && char.IsAsciiDigit(text[0]))
        {
            key = Key.D0 + (text[0] - '0');
            return true;
        }

        if (text.StartsWith("Num", StringComparison.OrdinalIgnoreCase) &&
            text.Length == 4 && char.IsAsciiDigit(text[3]))
        {
            key = Key.NumPad0 + (text[3] - '0');
            return true;
        }

        return Enum.TryParse(text, ignoreCase: true, out key) && key != Key.None;
    }
}
