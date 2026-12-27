using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Elmanager.SLE.Shortcuts;

namespace Elmanager.SLE.Dialogs.Settings;

internal sealed record ShortcutGroupViewModel(string Name);

internal sealed partial class ShortcutsCategoryViewModel : SettingsCategoryViewModel
{
    private readonly ShortcutMap _map;
    private readonly Action _onChanged;
    private readonly IReadOnlyList<ShortcutSettingViewModel> _shortcuts;

    [ObservableProperty] private IReadOnlyList<object> _rows = [];
    [ObservableProperty] private string _searchText = "";

    public ShortcutsCategoryViewModel(ShortcutMap map, Action onChanged)
        : base("Shortcuts", [])
    {
        _map = map;
        _onChanged = onChanged;
        _shortcuts = ShortcutCatalog.All
            .Where(definition => definition.Command != EditorCommand.Exit || !OperatingSystem.IsBrowser())
            .Select(definition => new ShortcutSettingViewModel(definition, map, HandleChanged))
            .ToList();
        UpdateRows();
    }

    [RelayCommand]
    private void ResetAll()
    {
        _map.ResetAll();
        HandleChanged();
    }

    partial void OnSearchTextChanged(string value) => UpdateRows();

    private void HandleChanged()
    {
        foreach (var shortcut in _shortcuts)
        {
            shortcut.Refresh();
        }

        _onChanged();
    }

    private void UpdateRows() =>
        Rows = _shortcuts
            .Where(shortcut => shortcut.Matches(SearchText))
            .GroupBy(shortcut => shortcut.Category)
            .SelectMany(group => group.Prepend<object>(new ShortcutGroupViewModel(group.Key)))
            .ToList();
}

internal sealed partial class ShortcutSettingViewModel(
    ShortcutDefinition definition,
    ShortcutMap map,
    Action onChanged)
    : ValidationSettingViewModel(definition.Name, nameof(DisplayValue)), IKeyCaptureViewModel
{
    public string Category => definition.Category;
    public bool IsCapturing { get; private set; }

    public string DisplayValue => IsCapturing
        ? "Press keys or ESC to cancel"
        : map.GetText(definition) ?? "Not set";

    private bool IsAssigned => map.GetGesture(definition) is not null;
    private bool IsCustomized => map.IsCustomized(definition);

    public void BeginCapture() => SetCapturing(true);

    public void CancelCapture() => SetCapturing(false);

    public void Capture(Key key, KeyModifiers modifiers)
    {
        if (ShortcutGestures.IsModifier(key))
        {
            return;
        }

        if (ShortcutGestures.GetUnsupportedReason(key) is { } reason)
        {
            SetValidationError(reason);
            return;
        }

        var gesture = ShortcutGestures.Create(key, modifiers);
        if (FindError(gesture) is { } error)
        {
            SetValidationError(error);
            return;
        }

        map.Assign(definition, gesture);
        SetCapturing(false);
        onChanged();
    }

    public bool Matches(string searchText) =>
        searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            Name.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            Category.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            (map.GetText(definition)?.Contains(word, StringComparison.OrdinalIgnoreCase) ?? false));

    public void Refresh()
    {
        OnPropertyChanged(nameof(DisplayValue));
        ClearCommand.NotifyCanExecuteChanged();
        ResetCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(IsAssigned))]
    private void Clear()
    {
        map.Clear(definition);
        SetCapturing(false);
        onChanged();
    }

    [RelayCommand(CanExecute = nameof(IsCustomized))]
    private void Reset()
    {
        SetCapturing(false);
        if (definition.DefaultGesture is { } gesture && FindError(gesture) is { } error)
        {
            SetValidationError(error);
            return;
        }

        map.Reset(definition);
        onChanged();
    }

    private string? FindError(KeyGesture gesture) =>
        map.FindConflict(definition, gesture) is { } conflict
            ? $"{ShortcutGestures.Format(gesture)} is already used by \"{conflict.Name}\" ({conflict.Category})."
            : null;

    private void SetCapturing(bool capturing)
    {
        IsCapturing = capturing;
        SetValidationError(null);
        OnPropertyChanged(nameof(IsCapturing));
        OnPropertyChanged(nameof(DisplayValue));
    }
}
