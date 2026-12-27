using System;
using Avalonia.Input;
using Elmanager.LevelEditor.Tools;

namespace Elmanager.SLE.Shortcuts;

internal sealed record ShortcutDefinition(string Id, string Category, string Name, KeyGesture? DefaultGesture)
{
    public EditorCommand? Command { get; init; }
    public ToolAction? ToolAction { get; init; }
    public Type? ToolType { get; init; }

    public bool OverlapsWith(ShortcutDefinition other) =>
        ToolType is null || other.ToolType is null || ToolType == other.ToolType;
}
