using Avalonia;
using Avalonia.Controls;

namespace Elmanager.SLE.Shortcuts;

internal sealed class Shortcut : AvaloniaObject
{
    public static readonly AttachedProperty<EditorCommand?> CommandProperty =
        AvaloniaProperty.RegisterAttached<Shortcut, Control, EditorCommand?>("Command");

    public static readonly AttachedProperty<string?> TextProperty =
        AvaloniaProperty.RegisterAttached<Shortcut, Control, string?>("Text");

    public static EditorCommand? GetCommand(Control control) => control.GetValue(CommandProperty);
    public static void SetCommand(Control control, EditorCommand? value) => control.SetValue(CommandProperty, value);
    public static string? GetText(Control control) => control.GetValue(TextProperty);
    public static void SetText(Control control, string? value) => control.SetValue(TextProperty, value);
}
