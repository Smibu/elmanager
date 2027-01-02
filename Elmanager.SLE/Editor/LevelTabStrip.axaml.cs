using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Elmanager.SLE.Editor;

internal partial class LevelTabStrip : UserControl
{
    private const double DragThreshold = 8;

    private readonly ObservableCollection<LevelTab> _tabs = [];
    private bool _updating;
    private TabDrag? _drag;

    public LevelTabStrip()
    {
        InitializeComponent();
        Tabs = new ReadOnlyObservableCollection<LevelTab>(_tabs);
        TabList.ItemsSource = Tabs;
        AddHandler(PointerPressedEvent, OnTabPointerPressed, RoutingStrategies.Bubble, true);
        AddHandler(PointerMovedEvent, OnTabPointerMoved, RoutingStrategies.Bubble, true);
        AddHandler(PointerReleasedEvent, OnTabPointerReleased, RoutingStrategies.Bubble, true);
        PointerCaptureLost += (_, _) => EndDrag();
        ContextRequested += OnContextRequested;
    }

    public event Action? NewTabRequested;
    public event Action<LevelTab>? TabSelected;
    public event Action<LevelTab>? TabPressed;
    public event Action<LevelTab>? TabCloseRequested;
    public event Action<LevelTab, IReadOnlyList<LevelTab>>? TabsCloseRequested;
    public event Action<LevelTab, Dock>? TabSplitRequested;
    public event Action<LevelTab, PointerEventArgs>? TabDragged;
    public event Action<LevelTab, PointerEventArgs>? TabDropped;
    public event Action? TabDragEnded;

    public ReadOnlyObservableCollection<LevelTab> Tabs { get; }

    public LevelTab? SelectedTab
    {
        get;
        set
        {
            field = value;
            Update(() => { });
        }
    }

    public void InsertTab(int index, LevelTab tab) => Update(() => _tabs.Insert(index, tab));

    public void RemoveTab(LevelTab tab) => Update(() => _tabs.Remove(tab));

    public void MoveTab(LevelTab tab, int index) => Update(() => _tabs.Move(_tabs.IndexOf(tab), index));

    public int GetDropIndex(LevelTab droppedTab, PointerEventArgs e) =>
        TabList.GetRealizedContainers().Count(container =>
            !ReferenceEquals(container.DataContext, droppedTab) &&
            e.GetPosition(container).X > container.Bounds.Width / 2);

    private void Update(Action change)
    {
        _updating = true;
        try
        {
            change();
            TabList.SelectedItem = SelectedTab;
        }
        finally
        {
            _updating = false;
        }
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_updating && TabList.SelectedItem is LevelTab tab)
        {
            TabSelected?.Invoke(tab);
        }
    }

    private void OnNewTabClick(object? sender, RoutedEventArgs e) => NewTabRequested?.Invoke();

    private void OnTabCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: LevelTab tab })
        {
            TabCloseRequested?.Invoke(tab);
        }
    }

    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        e.Handled = true;
        if (e.Source is not Visual source ||
            source.FindAncestorOfType<TabStripItem>(true) is not { DataContext: LevelTab tab } container)
        {
            return;
        }

        var others = Tabs.Where(other => !ReferenceEquals(other, tab)).ToList();
        var tabsToRight = Tabs.Skip(Tabs.IndexOf(tab) + 1).ToList();
        var menu = new ContextMenu
        {
            Placement = e.TryGetPosition(container, out _) ? PlacementMode.Pointer : PlacementMode.BottomEdgeAlignedLeft,
            ItemsSource = new Control[]
            {
                CreateMenuItem("Close", () => TabCloseRequested?.Invoke(tab)),
                CreateMenuItem("Close others", () => TabsCloseRequested?.Invoke(tab, others), others.Count > 0),
                CreateMenuItem(
                    "Close tabs to the right",
                    () => TabsCloseRequested?.Invoke(tab, tabsToRight),
                    tabsToRight.Count > 0),
                new Separator(),
                CreateMenuItem("Split right", () => TabSplitRequested?.Invoke(tab, Dock.Right)),
                CreateMenuItem("Split down", () => TabSplitRequested?.Invoke(tab, Dock.Bottom))
            }
        };
        menu.Open(container);
    }

    private static MenuItem CreateMenuItem(string header, Action action, bool isEnabled = true)
    {
        var item = new MenuItem { Header = header, IsEnabled = isEnabled };
        item.Click += (_, _) => action();
        return item;
    }

    private void OnTabPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not Visual source || source.FindAncestorOfType<Button>(true) is not null)
        {
            return;
        }

        e.Handled = true;
        var tab = source.FindAncestorOfType<TabStripItem>(true)?.DataContext as LevelTab;
        var properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsMiddleButtonPressed && tab is not null)
        {
            TabCloseRequested?.Invoke(tab);
        }
        else if (properties.IsLeftButtonPressed)
        {
            _drag = tab is null ? null : new TabDrag(tab, e.GetPosition(this));
            if ((tab ?? SelectedTab) is { } pressedTab)
            {
                TabPressed?.Invoke(pressedTab);
            }
        }
    }

    private void OnTabPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_drag is not { } drag)
        {
            return;
        }

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            EndDrag();
            return;
        }

        if (!drag.Started)
        {
            var offset = e.GetPosition(this) - drag.Start;
            if (Math.Max(Math.Abs(offset.X), Math.Abs(offset.Y)) < DragThreshold)
            {
                return;
            }

            drag.Started = true;
            e.Pointer.Capture(this);
            Cursor = new Cursor(StandardCursorType.DragMove);
        }

        TabDragged?.Invoke(drag.Tab, e);
    }

    private void OnTabPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var drag = _drag;
        EndDrag();
        if (drag is { Started: true })
        {
            TabDropped?.Invoke(drag.Tab, e);
        }
    }

    private void EndDrag()
    {
        if (_drag is null)
        {
            return;
        }

        _drag = null;
        ClearValue(CursorProperty);
        TabDragEnded?.Invoke();
    }

    private sealed class TabDrag(LevelTab tab, Point start)
    {
        public LevelTab Tab { get; } = tab;
        public Point Start { get; } = start;
        public bool Started { get; set; }
    }
}
