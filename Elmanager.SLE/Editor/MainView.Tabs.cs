using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Elmanager.LevelEditor;
using Elmanager.LevelEditor.Tools;
using Elmanager.Rendering.Camera;
using Elmanager.SLE.UI;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private const double EdgeDropZone = 0.25;
    private const string DefaultAutosaveFile = "sle_autosave.lev";

    private readonly SemaphoreSlim _switchLock = new(1);
    private readonly SemaphoreSlim _saveLock = new(1);
    private readonly List<LevelView> _views = [];
    private bool _tabsRestored;

    private LevelView? _hoveredView;

    private LevelView ActiveView { get; set; }
    private LevelView PointedView => _hoveredView ?? ActiveView;
    private LevelTab ActiveTab => ActiveView.Tab;
    private LevelDocument ActiveDocument => ActiveView.Document;
    private LevelEditorController<SleEditorLev> Controller => ActiveDocument.Controller;
    private ZoomController Zoom => ActiveView.Zoom;

    private IEnumerable<LevelView> ActiveDocumentViews =>
        _views.Where(view => ReferenceEquals(view.Document, ActiveDocument));

    private IEnumerable<LevelView> EditedViews =>
        _views.Where(view => ReferenceEquals(view.Document, ActiveDocument) ||
                             ReferenceEquals(view.Document, PointedView.Document));

    private IEnumerable<LevelDocument> Documents =>
        ViewPanel.Items.Cast<LevelView>().SelectMany(view => view.Tabs).Select(tab => tab.Document).Distinct();

    private static string GetAutosavePath(string autosaveFile) => Path.Combine(AutosaveDir, autosaveFile);

    private LevelDocument CreateDocument(SleEditorLev lev, LevSaveState saveState, string autosaveFile)
    {
        var document = new LevelDocument(new LevelEditorController<SleEditorLev>(this, lev), autosaveFile);
        SetDocumentLevel(document, lev, saveState);
        return document;
    }

    private async Task<LevelDocument> AddTab(LevelView view, SleEditorLev lev, LevSaveState saveState)
    {
        var document = CreateDocument(lev, saveState, GetUnusedAutosaveFile());
        var tab = GetOrAddTab(view, document);
        await Autosave(document);
        await SwitchTo(view, tab);
        await SaveSettings();
        return document;
    }

    private LevelTab GetOrAddTab(LevelView view, LevelDocument document)
    {
        if (FindTab(view, document) is { } existing)
        {
            return existing;
        }

        var tab = new LevelTab(document);
        view.TabStrip.InsertTab(view.Tabs.IndexOf(view.Tab) + 1, tab);
        UpdateTabStrips();
        return tab;
    }

    private static LevelTab? FindTab(LevelView view, LevelDocument document) =>
        view.Tabs.FirstOrDefault(tab => ReferenceEquals(tab.Document, document));

    private LevelView? FindViewOf(LevelTab tab) => _views.Find(view => view.Tabs.Contains(tab));

    private bool IsOpenElsewhere(LevelTab tab) =>
        _views.Exists(view => view.Tabs.Any(other =>
            !ReferenceEquals(other, tab) && ReferenceEquals(other.Document, tab.Document)));

    private async Task<bool> ConfirmReplace(LevelTab tab) =>
        IsOpenElsewhere(tab) || await ConfirmDiscardUnsavedChanges(tab.Document);

    private string GetUnusedAutosaveFile()
    {
        var usedFiles = Documents.Select(document => document.AutosaveFile).ToHashSet();
        var number = 1;
        string file;
        do
        {
            number++;
            file = $"sle_autosave_{number}.lev";
        } while (usedFiles.Contains(file));

        return file;
    }

    private async Task ShowDocument(LevelDocument document)
    {
        if (ReferenceEquals(document, ActiveDocument))
        {
            return;
        }

        foreach (var view in _views.OrderByDescending(view => ReferenceEquals(view.Document, document)).ToList())
        {
            if (FindTab(view, document) is { } tab)
            {
                await SwitchTo(view, tab);
                return;
            }
        }
    }

    private async Task ShowTab(LevelView view, LevelTab tab)
    {
        await SwitchTo(view, tab);
        ActiveView.Surface.Focus();
    }

    private async Task SwitchTo(LevelView view, LevelTab tab)
    {
        bool documentChanged;
        await _switchLock.WaitAsync();
        try
        {
            if (!_views.Contains(view) || !view.Tabs.Contains(tab) ||
                (ReferenceEquals(view, ActiveView) && ReferenceEquals(view.Tab, tab)))
            {
                return;
            }

            await StopPlaying();
            SetHoveredView(null);
            documentChanged = !ReferenceEquals(tab.Document, ActiveDocument);
            if (documentChanged)
            {
                await _playController.NotifyLevelChanged();
                CommitTitle();
                LeaveCurrentTool();
                _currentHighlight = null;
                HighlightLabel.Text = "";
            }

            RedrawScene();
            lock (_levelModificationLock)
            {
                ActiveView.Drag = null;
                ActiveView.HasFocus = false;
                if (!ReferenceEquals(view.Tab, tab))
                {
                    view.Show(tab);
                }

                ActiveView = view;
            }

            if (documentChanged)
            {
                _currentTool.Activate();
            }

            UpdateViews();
            UpdateZoomLabel();
            RedrawScene();
        }
        finally
        {
            _switchLock.Release();
        }

        if (documentChanged)
        {
            await RefreshLevelUi();
        }

        await SaveSettings();
    }

    private void LeaveCurrentTool()
    {
        SetHoveredView(null);
        if (_currentTool.Busy)
        {
            _currentTool.MouseUp();
        }

        if (_currentTool is TransformTool)
        {
            ChangeToolTo(_tools.SelectionTool);
        }

        SetPendingModification(_currentTool.InActivate());
    }

    private async Task CloseTab(LevelView view, LevelTab tab)
    {
        if (!await ConfirmCloseTab(view, tab))
        {
            return;
        }

        if (_views.Count == 1 && view.Tabs.Count == 1)
        {
            await InitializeLevel(tab.Document, await CreateBlankLevel(), LevSaveState.New);
            await SaveSettings();
            return;
        }

        await RemoveTab(view, tab);
        DeleteUnusedAutosaves([tab.Document]);
        await SaveSettings();
    }

    private async Task CloseTabs(LevelView view, LevelTab keptTab, IReadOnlyList<LevelTab> tabs)
    {
        foreach (var tab in tabs)
        {
            if (!await ConfirmCloseTab(view, tab))
            {
                return;
            }
        }

        if (tabs.Contains(view.Tab))
        {
            await SwitchTo(view, keptTab);
        }

        foreach (var tab in tabs)
        {
            await RemoveTab(view, tab);
        }

        DeleteUnusedAutosaves(tabs.Select(tab => tab.Document));
        await SaveSettings();
    }

    private async Task<bool> ConfirmCloseTab(LevelView view, LevelTab tab)
    {
        if (!IsOpenElsewhere(tab) && tab.Document.SaveState == LevSaveState.Unsaved)
        {
            await SwitchTo(view, tab);
            if (!await ConfirmDiscardUnsavedChanges(tab.Document))
            {
                return false;
            }
        }

        return view.Tabs.Contains(tab);
    }

    private async Task RemoveTab(LevelView view, LevelTab tab)
    {
        if (ReferenceEquals(view.Tab, tab))
        {
            if (view.Tabs.Count == 1)
            {
                await RemoveView(view);
                return;
            }

            var index = view.Tabs.IndexOf(tab);
            await ShowReplacementTab(view, view.Tabs[index + 1 < view.Tabs.Count ? index + 1 : index - 1]);
        }

        view.TabStrip.RemoveTab(tab);
        UpdateTabStrips();
    }

    private async Task ShowReplacementTab(LevelView view, LevelTab replacement)
    {
        if (ReferenceEquals(view, ActiveView))
        {
            await SwitchTo(view, replacement);
            return;
        }

        SetHoveredView(null);
        lock (_levelModificationLock)
        {
            view.Show(replacement);
        }

        await PreloadCurrentLgr();
    }

    private async Task MoveTab(LevelView source, LevelTab tab, LevelView target, int index)
    {
        if (!source.Tabs.Contains(tab) || !_views.Contains(target))
        {
            return;
        }

        if (ReferenceEquals(source, target))
        {
            source.TabStrip.MoveTab(tab, index);
            await SaveSettings();
            return;
        }

        var targetTab = FindTab(target, tab.Document);
        if (targetTab is null)
        {
            targetTab = new LevelTab(tab.Document) { ParkedZoom = source.GetZoomOf(tab) };
            target.TabStrip.InsertTab(index, targetTab);
        }

        await SwitchTo(target, targetTab);
        await RemoveTab(source, tab);
        await SaveSettings();
    }

    private void DeleteUnusedAutosaves(IEnumerable<LevelDocument> documents)
    {
        foreach (var document in documents.Except(Documents).ToList())
        {
            DeleteAutosave(document);
        }
    }

    private void DeleteAutosave(LevelDocument document)
    {
        try
        {
            File.Delete(GetAutosavePath(document.AutosaveFile));
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not delete the autosaved level of the closed level.");
        }
    }

    private Task SplitView(Orientation orientation) =>
        OpenInNewView(ActiveView, ActiveTab, ActiveView, orientation == Orientation.Horizontal ? Dock.Right : Dock.Bottom);

    private async Task OpenInNewView(LevelView source, LevelTab tab, LevelView target, Dock side)
    {
        var view = CreateView(new LevelTab(tab.Document));
        lock (_levelModificationLock)
        {
            if (source.GetZoomOf(tab) is { } zoom)
            {
                view.CopyCamera(zoom);
            }

            _views.Add(view);
        }

        ViewPanel.Split(
            target,
            side is Dock.Left or Dock.Right ? Orientation.Horizontal : Orientation.Vertical,
            view,
            newItemFirst: side is Dock.Left or Dock.Top);
        await SwitchTo(view, view.Tab);
        view.Surface.Focus();
    }

    private async Task MoveTabToNewView(LevelView source, LevelTab tab, LevelView target, Dock side)
    {
        if (!source.Tabs.Contains(tab) || !_views.Contains(target))
        {
            return;
        }

        await OpenInNewView(source, tab, target, side);
        await RemoveTab(source, tab);
        await SaveSettings();
    }

    private async Task CloseView(LevelView view)
    {
        if (_views.Count == 1)
        {
            return;
        }

        var tabs = view.Tabs.ToList();
        foreach (var tab in tabs)
        {
            if (!await ConfirmCloseTab(view, tab))
            {
                return;
            }
        }

        await RemoveView(view);
        DeleteUnusedAutosaves(tabs.Select(tab => tab.Document));
        await SaveSettings();
    }

    private async Task RemoveView(LevelView view)
    {
        if (_views.Count > 1 && ReferenceEquals(view, ActiveView))
        {
            var next = GetNeighborView(view);
            await SwitchTo(next, next.Tab);
        }

        if (!_views.Contains(view) || ReferenceEquals(view, ActiveView))
        {
            return;
        }

        SetHoveredView(null);
        lock (_levelModificationLock)
        {
            _views.Remove(view);
        }

        ViewPanel.Remove(view);
        UpdateViews();
        ActiveView.Surface.Focus();
    }

    private LevelView GetNeighborView(LevelView view)
    {
        var items = ViewPanel.Items;
        var index = items.ToList().IndexOf(view);
        return (LevelView)items[index > 0 ? index - 1 : index + 1];
    }

    private async Task ShowNextView()
    {
        var items = ViewPanel.Items;
        var next = (LevelView)items[(items.ToList().IndexOf(ActiveView) + 1) % items.Count];
        await SwitchTo(next, next.Tab);
        next.Surface.Focus();
    }

    private Task ShowAdjacentTab(int offset)
    {
        var tabs = ActiveView.Tabs;
        return SwitchTo(ActiveView, tabs[(tabs.IndexOf(ActiveTab) + offset + tabs.Count) % tabs.Count]);
    }

    private void UpdateViews()
    {
        ViewPanel.Maximized = _isFullscreen ? ActiveView : null;
        CloseViewMenuItem.IsEnabled = _views.Count > 1;
        NextViewMenuItem.IsEnabled = _views.Count > 1;
        UpdateTabStrips();
    }

    private void UpdateTabStrips()
    {
        PreviousTabMenuItem.IsEnabled = ActiveView.Tabs.Count > 1;
        NextTabMenuItem.IsEnabled = ActiveView.Tabs.Count > 1;
        var showTabs = (_views.Count > 1 || ActiveView.Tabs.Count > 1) && !_isFullscreen;
        ViewportDropTarget.Margin = new Thickness(showTabs ? SplitPanel.GapSize : 0, 0, 0, 0);
        foreach (var view in _views)
        {
            view.TabStrip.IsVisible = showTabs;
            view.TabStrip.SelectedTab = view.Tab;
            foreach (var tab in view.Tabs)
            {
                tab.IsActive = ReferenceEquals(tab, view.Tab) && ReferenceEquals(tab.Document, ActiveDocument);
            }
        }
    }

    private void ConnectTabStrip(LevelView view)
    {
        var strip = view.TabStrip;
        strip.NewTabRequested += async () => await AddTab(view, await CreateBlankLevel(), LevSaveState.New);
        strip.TabSelected += async tab => await SwitchTo(view, tab);
        strip.TabPressed += async tab => await ShowTab(view, tab);
        strip.TabCloseRequested += async tab => await CloseTab(view, tab);
        strip.TabsCloseRequested += async (keptTab, tabs) => await CloseTabs(view, keptTab, tabs);
        strip.TabSplitRequested += async (tab, side) => await OpenInNewView(view, tab, view, side);
        strip.TabDragged += (tab, e) => ShowTabDropHighlight(FindTabDrop(view, tab, e));
        strip.TabDragEnded += () => ShowTabDropHighlight(null);
        strip.TabDropped += async (tab, e) => await DropTab(view, tab, e);
    }

    private Task DropTab(LevelView source, LevelTab tab, PointerEventArgs e) => FindTabDrop(source, tab, e) switch
    {
        null => Task.CompletedTask,
        TabDrop.InView drop => MoveTab(source, tab, drop.Target, drop.Index),
        TabDrop.InNewView drop => MoveTabToNewView(source, tab, drop.Target, drop.Side)
    };

    private TabDrop? FindTabDrop(LevelView source, LevelTab tab, PointerEventArgs e)
    {
        if (_views.Find(view => new Rect(view.Bounds.Size).Contains(e.GetPosition(view))) is not { } target)
        {
            return null;
        }

        var strip = target.TabStrip;
        if (new Rect(strip.Bounds.Size).Contains(e.GetPosition(strip)))
        {
            return new TabDrop.InView(target, strip.GetDropIndex(tab, e), GetBoundsInPanel(strip));
        }

        var isSource = ReferenceEquals(target, source);
        if (FindEdge(e.GetPosition(target.Surface), target.Surface.Bounds.Size) is { } side)
        {
            if (isSource && source.Tabs.Count == 1)
            {
                return null;
            }

            return new TabDrop.InNewView(target, side, GetHalf(target.Bounds, side));
        }

        if (isSource)
        {
            return null;
        }

        return new TabDrop.InView(target, target.Tabs.Count, target.Bounds);
    }

    private static Dock? FindEdge(Point position, Size size)
    {
        var x = position.X / size.Width;
        var y = position.Y / size.Height;
        var (distance, side) = new[]
        {
            (x, Dock.Left), (1 - x, Dock.Right), (y, Dock.Top), (1 - y, Dock.Bottom)
        }.MinBy(edge => edge.Item1);
        return distance < EdgeDropZone ? side : null;
    }

    private static Rect GetHalf(Rect bounds, Dock side) => side switch
    {
        Dock.Left => bounds.WithWidth(bounds.Width / 2),
        Dock.Right => bounds.WithWidth(bounds.Width / 2).Translate(new Vector(bounds.Width / 2, 0)),
        Dock.Top => bounds.WithHeight(bounds.Height / 2),
        _ => bounds.WithHeight(bounds.Height / 2).Translate(new Vector(0, bounds.Height / 2))
    };

    private Rect GetBoundsInPanel(Control control) =>
        new(control.TranslatePoint(default, ViewPanel) ?? default, control.Bounds.Size);

    private void ShowTabDropHighlight(TabDrop? drop)
    {
        Rect? highlight = drop switch
        {
            null => null,
            TabDrop.InView inView => inView.Highlight,
            TabDrop.InNewView inNewView => inNewView.Highlight
        };
        TabDropHighlight.IsVisible = highlight is not null;
        if (highlight is { } bounds)
        {
            TabDropHighlight.Margin = new Thickness(bounds.X, bounds.Y, 0, 0);
            TabDropHighlight.Width = bounds.Width;
            TabDropHighlight.Height = bounds.Height;
        }
    }

    private static void UpdateHeader(LevelDocument document)
    {
        var filename = document.Controller.EditorLev.StorageFile?.Name;
        var levelName = filename != null ? Path.GetFileNameWithoutExtension(filename) : "New";
        document.Header = document.SaveState == LevSaveState.Unsaved ? $"{levelName}*" : levelName;
    }

    private async Task RestoreTabs()
    {
        var savedTabs = Settings.OpenTabs.Count > 0
            ? Settings.OpenTabs.ToList()
            : [new OpenTab(Settings.SavedFile, Settings.SaveState, DefaultAutosaveFile)];
        var savedLayout = Settings.Layout;
        var documents = new Dictionary<int, LevelDocument>();
        for (var i = 0; i < savedTabs.Count; i++)
        {
            if (await LoadSavedTab(savedTabs[i]) is var (lev, saveState))
            {
                var document = CreateDocument(lev, saveState, savedTabs[i].AutosaveFile);
                document.SavedFile = lev.StorageFile is null ? null : savedTabs[i].SavedFile;
                documents.Add(i, document);
            }
        }

        if (documents.Count == 0)
        {
            await InitializeLevel(ActiveDocument, await CreateBlankLevel(), LevSaveState.New);
        }
        else
        {
            await RestoreLayout(savedLayout?.KeepTabs(documents.ContainsKey), documents);
        }

        _tabsRestored = true;
        await SaveSettings();
    }

    private async Task RestoreLayout(SavedLayout? layout, Dictionary<int, LevelDocument> documents)
    {
        var initialDocument = ActiveDocument;
        var selectedTabs = new Dictionary<LevelView, LevelTab>();
        var viewToActivate = ActiveView;
        if (layout is not null)
        {
            RestoreNode(ActiveView, layout);
        }

        foreach (var document in documents.Values.Except(Documents).ToList())
        {
            var tab = new LevelTab(document);
            viewToActivate.TabStrip.InsertTab(viewToActivate.Tabs.Count, tab);
            selectedTabs.TryAdd(viewToActivate, tab);
        }

        await SwitchTo(viewToActivate, selectedTabs[viewToActivate]);
        lock (_levelModificationLock)
        {
            foreach (var (view, tab) in selectedTabs)
            {
                if (!ReferenceEquals(view.Tab, tab))
                {
                    view.Show(tab);
                }

                view.TabStrip.RemoveTab(FindTab(view, initialDocument)!);
                view.PendingZoomFill = true;
            }
        }

        UpdateViews();
        await PreloadCurrentLgr();
        return;

        void RestoreNode(LevelView view, SavedLayout node)
        {
            if (node.Split is { First: { } first, Second: { } second } split)
            {
                var secondView = CreateView(new LevelTab(initialDocument));
                lock (_levelModificationLock)
                {
                    _views.Add(secondView);
                }

                ViewPanel.Split(
                    view, split.IsVertical ? Orientation.Vertical : Orientation.Horizontal, secondView, split.Ratio);
                RestoreNode(view, first);
                RestoreNode(secondView, second);
            }
            else if (node.View is { Tabs: { } tabs } savedView)
            {
                foreach (var index in tabs)
                {
                    var tab = new LevelTab(documents[index]);
                    view.TabStrip.InsertTab(view.Tabs.Count, tab);
                    if (index == savedView.SelectedTab || !selectedTabs.ContainsKey(view))
                    {
                        selectedTabs[view] = tab;
                    }
                }

                if (savedView.IsActive)
                {
                    viewToActivate = view;
                }
            }
        }
    }

    private SavedView CreateSavedView(LevelView view, List<LevelDocument> documents) => new(
        view.Tabs.Select(tab => documents.IndexOf(tab.Document)).ToList(),
        documents.IndexOf(view.Document),
        ReferenceEquals(view, ActiveView));

    private void SyncOpenTabs()
    {
        if (!_tabsRestored)
        {
            return;
        }

        var documents = Documents.ToList();
        Settings.OpenTabs = documents
            .Select(document => new OpenTab(document.SavedFile, document.SaveState, document.AutosaveFile))
            .ToList();
        Settings.Layout = ViewPanel.Aggregate(
            item => new SavedLayout(CreateSavedView((LevelView)item, documents), null),
            (branch, first, second) => new SavedLayout(
                null,
                new SavedSplit(branch.Orientation == Orientation.Vertical, branch.Ratio, first, second)));
        Settings.SavedFile = ActiveDocument.SavedFile;
        Settings.SaveState = ActiveDocument.SaveState;
    }

    private async Task SaveSettings()
    {
        await _saveLock.WaitAsync();
        try
        {
            SyncOpenTabs();
            await Settings.Save();
        }
        finally
        {
            _saveLock.Release();
        }
    }

    private async void OnNewTabClick(object? sender, RoutedEventArgs e) =>
        await AddTab(ActiveView, await CreateBlankLevel(), LevSaveState.New);

    private async void OnCloseTabClick(object? sender, RoutedEventArgs e) => await CloseTab(ActiveView, ActiveTab);

    private async void OnPreviousTabClick(object? sender, RoutedEventArgs e) => await ShowAdjacentTab(-1);

    private async void OnNextTabClick(object? sender, RoutedEventArgs e) => await ShowAdjacentTab(1);

    private async void OnSplitRightClick(object? sender, RoutedEventArgs e) =>
        await SplitView(Orientation.Horizontal);

    private async void OnSplitDownClick(object? sender, RoutedEventArgs e) =>
        await SplitView(Orientation.Vertical);

    private async void OnCloseViewClick(object? sender, RoutedEventArgs e) => await CloseView(ActiveView);

    private async void OnNextViewClick(object? sender, RoutedEventArgs e) => await ShowNextView();

    private union TabDrop(TabDrop.InView, TabDrop.InNewView)
    {
        public record InView(LevelView Target, int Index, Rect Highlight);

        public record InNewView(LevelView Target, Dock Side, Rect Highlight);
    }
}
