using Avalonia;
using Avalonia.Input;

namespace Elmanager.SLE.Platform;

internal static class PlatformHotkeys
{
    public static KeyModifiers Command =>
        Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;

    public static KeyGesture Redo => Command == KeyModifiers.Control
        ? new KeyGesture(Key.Y, Command)
        : new KeyGesture(Key.Z, Command | KeyModifiers.Shift);
}
