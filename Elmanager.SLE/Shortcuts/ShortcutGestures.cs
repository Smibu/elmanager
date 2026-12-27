using System;
using System.Text;
using Avalonia.Input;
using Elmanager.SLE.Platform;

namespace Elmanager.SLE.Shortcuts;

internal static class ShortcutGestures
{
    public static KeyGesture Create(Key key, KeyModifiers modifiers) => new(Normalize(key), modifiers);

    public static KeyGesture? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            var gesture = KeyGesture.Parse(text);
            return GetUnsupportedReason(gesture.Key) is null ? Create(gesture.Key, gesture.KeyModifiers) : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public static string? GetUnsupportedReason(Key key) => key switch
    {
        Key.Escape => "Esc is reserved for canceling and stopping.",
        Key.Up or Key.Down or Key.Left or Key.Right => "Arrow keys are reserved for scrolling.",
        Key.None or Key.ImeProcessed or Key.DeadCharProcessed => "This key cannot be used in a shortcut.",
        _ when IsModifier(key) => "A shortcut must include a key that is not a modifier.",
        _ => null
    };

    public static bool IsModifier(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin;

    public static bool IsTextEditingGesture(Key key, KeyModifiers modifiers)
    {
        if (key is >= Key.F1 and <= Key.F24)
        {
            return false;
        }

        if (modifiers.HasFlag(KeyModifiers.Alt) ||
            (modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) == 0)
        {
            return true;
        }

        return key is Key.A or Key.C or Key.V or Key.X or Key.Home or Key.End or Key.Back or Key.Delete;
    }

    public static bool ActivatesFocusedControl(KeyGesture gesture) =>
        gesture is { Key: Key.Enter or Key.Space, KeyModifiers: KeyModifiers.None };

    public static string Format(KeyGesture gesture)
    {
        var modifiers = gesture.KeyModifiers;
        var result = new StringBuilder();
        var isMac = PlatformHotkeys.Command == KeyModifiers.Meta;

        void Append(KeyModifiers modifier, string macText, string text)
        {
            if (modifiers.HasFlag(modifier))
            {
                result.Append(isMac ? macText : text + "+");
            }
        }

        Append(KeyModifiers.Control, "Ctrl+", "Ctrl");
        Append(KeyModifiers.Alt, "⌥", "Alt");
        Append(KeyModifiers.Shift, "⇧", "Shift");
        Append(KeyModifiers.Meta, "⌘", "Win");
        result.Append(FormatKey(gesture.Key));
        return result.ToString();
    }

    private static string FormatKey(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => $"Num {key - Key.NumPad0}",
        Key.OemPlus => "+",
        Key.OemMinus => "-",
        Key.OemComma => ",",
        Key.OemPeriod => ".",
        Key.Oem1 => ";",
        Key.Oem2 => "'",
        Key.Oem3 => "`",
        Key.Oem4 => "[",
        Key.Oem5 => "§",
        Key.Oem6 => "]",
        Key.Oem7 => "\"",
        Key.OemBackslash => "\\",
        Key.Multiply => "Num *",
        Key.Divide => "Num /",
        Key.Enter => "Enter",
        Key.Back => "Backspace",
        Key.Delete => "Del",
        Key.PageUp => "Page Up",
        Key.PageDown => "Page Down",
        Key.CapsLock => "Caps Lock",
        _ => key.ToString()
    };

    private static Key Normalize(Key key) => key switch
    {
        Key.Add => Key.OemPlus,
        Key.Subtract => Key.OemMinus,
        Key.Decimal => Key.OemPeriod,
        _ => key
    };
}
