using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Avalonia.Input;
using Elmanager.LevelEditor.Tools;

namespace Elmanager.SLE.Shortcuts;

internal sealed class ShortcutMap
{
    private const string Unassigned = "";

    private readonly Dictionary<string, string> _overrides;
    private Dictionary<ShortcutDefinition, KeyGesture> _gestures;

    public ShortcutMap(Dictionary<string, string> overrides)
    {
        _overrides = overrides;
        _gestures = Resolve();
    }

    public KeyGesture? GetGesture(ShortcutDefinition definition) => _gestures.GetValueOrDefault(definition);

    public string? GetText(ShortcutDefinition definition) =>
        GetGesture(definition) is { } gesture ? ShortcutGestures.Format(gesture) : null;

    public bool IsCustomized(ShortcutDefinition definition) => _overrides.ContainsKey(definition.Id);

    public ShortcutDefinition? FindConflict(ShortcutDefinition definition, KeyGesture gesture) =>
        FindConflict(_gestures, definition, gesture);

    public void Assign(ShortcutDefinition definition, KeyGesture gesture)
    {
        if (FindConflict(definition, gesture) is { } conflict)
        {
            throw new ArgumentException($"The shortcut is already used by {conflict.Name}.", nameof(gesture));
        }

        SetOverride(definition, gesture);
    }

    public void Clear(ShortcutDefinition definition) => SetOverride(definition, null);

    public void Reset(ShortcutDefinition definition)
    {
        _overrides.Remove(definition.Id);
        _gestures = Resolve();
    }

    public void ResetAll()
    {
        _overrides.Clear();
        _gestures = Resolve();
    }

    public ToolAction? FindToolAction(Type toolType, Key key, KeyModifiers modifiers)
    {
        var pressed = ShortcutGestures.Create(key, modifiers);
        return _gestures
            .Where(entry => entry.Key.ToolType == toolType &&
                            entry.Value.Key == pressed.Key &&
                            (entry.Value.KeyModifiers & ~modifiers) == 0)
            .OrderByDescending(entry => BitOperations.PopCount((uint)entry.Value.KeyModifiers))
            .Select(entry => entry.Key.ToolAction)
            .FirstOrDefault();
    }

    private void SetOverride(ShortcutDefinition definition, KeyGesture? gesture)
    {
        if (Equals(definition.DefaultGesture, gesture))
        {
            _overrides.Remove(definition.Id);
        }
        else
        {
            _overrides[definition.Id] = gesture?.ToString() ?? Unassigned;
        }

        _gestures = Resolve();
    }

    private Dictionary<ShortcutDefinition, KeyGesture> Resolve()
    {
        var result = new Dictionary<ShortcutDefinition, KeyGesture>();

        void AddUnlessTaken(ShortcutDefinition definition, KeyGesture? gesture)
        {
            if (gesture is not null && FindConflict(result, definition, gesture) is null)
            {
                result.Add(definition, gesture);
            }
        }

        foreach (var definition in ShortcutCatalog.All.Where(IsCustomized))
        {
            AddUnlessTaken(definition, ShortcutGestures.TryParse(_overrides[definition.Id]));
        }

        foreach (var definition in ShortcutCatalog.All.Where(definition => !IsCustomized(definition)))
        {
            AddUnlessTaken(definition, definition.DefaultGesture);
        }

        return result;
    }

    private static ShortcutDefinition? FindConflict(
        Dictionary<ShortcutDefinition, KeyGesture> gestures,
        ShortcutDefinition definition,
        KeyGesture gesture) =>
        gestures
            .Where(entry => entry.Key != definition &&
                            entry.Value.Equals(gesture) &&
                            entry.Key.OverlapsWith(definition))
            .Select(entry => entry.Key)
            .FirstOrDefault();
}
