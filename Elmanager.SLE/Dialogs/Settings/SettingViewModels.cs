using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Avalonia.Input;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Elmanager.LevelEditor.Input;
using Elmanager.SLE.Platform;
using DrawingColor = System.Drawing.Color;

namespace Elmanager.SLE.Dialogs.Settings;

internal abstract class SettingViewModel(string name) : ObservableObject
{
    public string Name { get; } = name;
    public string? HelpText { get; init; }

    protected static void ApplyIfChanged<T>(
        T currentValue,
        T newValue,
        Action<T> apply,
        Action onChanged)
    {
        if (EqualityComparer<T>.Default.Equals(currentValue, newValue))
        {
            return;
        }

        apply(newValue);
        onChanged();
    }

    protected static string? TryApply<T>(
        T currentValue,
        T newValue,
        Action<T> apply,
        Action onChanged)
    {
        try
        {
            ApplyIfChanged(currentValue, newValue, apply, onChanged);
            return null;
        }
        catch (ArgumentException ex)
        {
            return ex.Message;
        }
    }
}

internal abstract class ValueSettingViewModel<T>(
    string name,
    Func<T> getValue,
    Action<T> setValue,
    Action onChanged)
    : SettingViewModel(name)
{
    private T _value = getValue();

    public T Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value))
            {
                OnValueChanged(value);
            }
        }
    }

    protected virtual void OnValueChanged(T value) =>
        ApplyIfChanged(getValue(), value, setValue, onChanged);
}

internal abstract class ValidationSettingViewModel(
    string name,
    string validatedPropertyName)
    : SettingViewModel(name), INotifyDataErrorInfo
{
    public string? ValidationError { get; private set; }

    public bool HasErrors => ValidationError is not null;

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    public IEnumerable GetErrors(string? propertyName) =>
        ValidationError is not null &&
        (string.IsNullOrEmpty(propertyName) || propertyName == validatedPropertyName)
            ? new[] { ValidationError }
            : Array.Empty<string>();

    protected bool SetValidationError(string? error)
    {
        if (string.Equals(ValidationError, error, StringComparison.Ordinal))
        {
            return error is null;
        }

        ValidationError = error;
        OnPropertyChanged(nameof(HasErrors));
        OnPropertyChanged(nameof(ValidationError));
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(validatedPropertyName));
        return error is null;
    }
}

internal abstract class ValidatableSettingViewModel(
    string name,
    string validatedPropertyName)
    : ValidationSettingViewModel(name, validatedPropertyName)
{
    public abstract bool Validate();
}

internal abstract class ValidatableValueSettingViewModel<T>(
    string name,
    T value)
    : ValidatableSettingViewModel(name, nameof(Value))
{
    private T _value = value;

    public T Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value))
            {
                Validate();
            }
        }
    }
}

internal sealed class BooleanSettingViewModel(
    string name,
    Func<bool> getValue,
    Action<bool> setValue,
    Action onChanged)
    : ValueSettingViewModel<bool>(name, getValue, setValue, onChanged);

internal sealed class ChoiceSettingViewModel(
    string name,
    Func<int> getValue,
    Action<int> setValue,
    IReadOnlyList<string> options,
    Action onChanged)
    : ValueSettingViewModel<int>(name, getValue, setValue, onChanged)
{
    public IReadOnlyList<string> Options { get; } = options;
}

internal abstract class KeyCaptureSettingViewModel(string name, string capturePrompt)
    : ValidationSettingViewModel(name, nameof(DisplayValue))
{
    public bool IsCapturing { get; private set; }

    public string DisplayValue => IsCapturing ? capturePrompt : ValueText;

    protected abstract string ValueText { get; }

    public void BeginCapture() => SetCapturing(true);

    public void CancelCapture() => SetCapturing(false);

    public abstract void Capture(Key key, KeyModifiers modifiers);

    protected void SetCapturing(bool capturing)
    {
        IsCapturing = capturing;
        SetValidationError(null);
        OnPropertyChanged(nameof(IsCapturing));
        OnPropertyChanged(nameof(DisplayValue));
    }
}

internal sealed class KeySettingViewModel(
    string name,
    Func<EditorKey> getValue,
    Action<EditorKey> setValue,
    Action onChanged)
    : KeyCaptureSettingViewModel(name, "Press a key or ESC to cancel")
{
    private EditorKey _value = getValue();

    protected override string ValueText => _value.ToString();

    public override void Capture(Key key, KeyModifiers modifiers)
    {
        var value = AvaloniaKeyboardState.FromAvaloniaKey(key);
        if (value == EditorKey.None)
        {
            SetValidationError("This key cannot be used as a playing key.");
            return;
        }

        var changed = _value != value;
        setValue(value);
        _value = value;
        SetCapturing(false);

        if (changed)
        {
            onChanged();
        }
    }
}

internal sealed class TextSettingViewModel(
    string name,
    Func<string> getValue,
    Action<string> setValue,
    Action onChanged)
    : ValidatableValueSettingViewModel<string>(name, getValue())
{
    internal Func<string, string?>? ValidateValue { get; init; }

    public override bool Validate() =>
        SetValidationError(
            ValidateValue?.Invoke(Value) ??
            TryApply(getValue(), Value, setValue, onChanged));
}

internal sealed class NumericSettingViewModel(
    string name,
    Func<decimal> getValue,
    Action<decimal> setValue,
    Action onChanged)
    : ValidatableValueSettingViewModel<decimal?>(name, getValue())
{
    internal bool AllowDecimalInput { get; init; }

    public required decimal Minimum { get; init; }
    public required decimal Maximum { get; init; }
    public required decimal Increment { get; init; }
    public string FormatString => AllowDecimalInput ? "0.############################" : "0";

    public NumberStyles ParsingNumberStyle =>
        AllowDecimalInput ? NumberStyles.Number : NumberStyles.Integer;

    public override bool Validate()
    {
        if (Value is not { } value)
        {
            return SetValidationError("Enter a value.");
        }

        return SetValidationError(TryApply(
            getValue(),
            value,
            setValue,
            onChanged));
    }
}

internal sealed class ColorSettingViewModel(
    string name,
    Func<DrawingColor> getValue,
    Action<DrawingColor> setValue,
    Action onChanged)
    : ValueSettingViewModel<Color>(
        name,
        () => ToAvaloniaColor(getValue()),
        value => setValue(ToDrawingColor(value)),
        onChanged)
{
    private static Color ToAvaloniaColor(DrawingColor color) =>
        Color.FromArgb(color.A, color.R, color.G, color.B);

    private static DrawingColor ToDrawingColor(Color color) =>
        DrawingColor.FromArgb(color.A, color.R, color.G, color.B);
}
