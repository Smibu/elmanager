using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Elmanager.SLE.UI;

internal sealed class SplitPanel : Panel
{
    public const double GapSize = 5;

    private readonly Dictionary<SplitLayout<Control>.Branch, Border> _splitters = [];
    private SplitLayout<Control>? _layout;

    public event Action? SplitterMoved;

    public Control? Maximized
    {
        get;
        set
        {
            field = value;
            UpdateVisibility();
        }
    }

    public IReadOnlyList<Control> Items => _layout?.Items ?? [];

    public void SetRoot(Control item)
    {
        Children.Clear();
        _splitters.Clear();
        _layout = new SplitLayout<Control>(item);
        Children.Add(item);
    }

    public TResult Aggregate<TResult>(
        Func<Control, TResult> onItem,
        Func<SplitLayout<Control>.Branch, TResult, TResult, TResult> onBranch) =>
        GetLayout().Aggregate(onItem, onBranch);

    public void Split(
        Control item, Orientation orientation, Control newItem, double ratio = 0.5, bool newItemFirst = false)
    {
        GetLayout().Split(item, orientation, newItem, ratio, newItemFirst);
        Children.Add(newItem);
        UpdateSplitters();
    }

    public void Remove(Control item)
    {
        GetLayout().Remove(item);
        Children.Remove(item);
        UpdateSplitters();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        ForEachChild(new Rect(availableSize), (child, bounds) => child.Measure(bounds.Size));
        return default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        ForEachChild(new Rect(finalSize), (child, bounds) => child.Arrange(bounds));
        return finalSize;
    }

    private SplitLayout<Control> GetLayout() =>
        _layout ?? throw new InvalidOperationException("The panel has no root item.");

    private void ForEachChild(Rect bounds, Action<Control, Rect> action)
    {
        if (_layout is null)
        {
            return;
        }

        if (Maximized is { } maximized)
        {
            action(maximized, bounds);
            return;
        }

        foreach (var (item, itemBounds) in _layout.Arrange(bounds, GapSize))
        {
            action(item, itemBounds);
        }

        foreach (var (branch, splitter) in _splitters)
        {
            action(splitter, branch.GapBounds);
        }
    }

    private void UpdateSplitters()
    {
        var branches = GetLayout().Branches;
        foreach (var removed in _splitters.Keys.Except(branches).ToList())
        {
            Children.Remove(_splitters[removed]);
            _splitters.Remove(removed);
        }

        foreach (var added in branches.Except(_splitters.Keys).ToList())
        {
            var splitter = CreateSplitter(added);
            _splitters.Add(added, splitter);
            Children.Add(splitter);
        }

        UpdateVisibility();
    }

    private void UpdateVisibility()
    {
        foreach (var child in Children)
        {
            child.IsVisible = Maximized is null || ReferenceEquals(child, Maximized);
        }

        InvalidateMeasure();
        InvalidateArrange();
    }

    private Border CreateSplitter(SplitLayout<Control>.Branch branch)
    {
        var splitter = new Border
        {
            Background = Brushes.Transparent,
            Cursor = new Cursor(branch.Orientation == Orientation.Horizontal
                ? StandardCursorType.SizeWestEast
                : StandardCursorType.SizeNorthSouth)
        };
        splitter.PointerPressed += (_, e) => e.Handled = true;
        splitter.PointerReleased += (_, _) => SplitterMoved?.Invoke();
        splitter.ContextRequested += (_, e) => e.Handled = true;
        splitter.PointerMoved += (_, e) =>
        {
            if (!ReferenceEquals(e.Pointer.Captured, splitter) ||
                !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            branch.MoveGapTo(e.GetPosition(this));
            InvalidateMeasure();
            InvalidateArrange();
            e.Handled = true;
        };
        return splitter;
    }
}
