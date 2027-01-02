using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaDialogs.Views;
using DialogHostAvalonia;
using Elmanager.Lev;
using Elmanager.LevelEditor;
using Elmanager.LevelEditor.Input;
using Elmanager.LevelEditor.Playing;
using Elmanager.LevelEditor.Tools;
using Elmanager.Rendering;
using Elmanager.Rendering.Camera;
using Elmanager.SLE.Dialogs;
using Elmanager.SLE.Editor.Tools;
using Elmanager.SLE.LgrUtil;
using Elmanager.SLE.Platform;
using Elmanager.SLE.Shortcuts;
using SleEditorTools = Elmanager.SLE.Editor.Tools.EditorTools;
using Vector = Elmanager.Geometry.Vector;

namespace Elmanager.SLE.Editor;

public partial class MainView : UserControl, ILevelEditor
{
    private static readonly IBrush TopologyOkBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0xAF, 0x4A));

    private static readonly HttpClient Http = new();
    private readonly AvaloniaCursorManager _cursorManager;
    private readonly FullscreenController _fullscreenController;
    private readonly AvaloniaGameLoopRunner _gameLoopRunner;
    private readonly Lock _levelModificationLock = new();
    private readonly BookmarkLgrCache _lgrCache;
    private readonly PlayController _playController;
    private HighlightTarget? _currentHighlight;
    private IEditorTool _currentTool;
    private bool _programmaticLgrChange;
    private bool _programmaticTextureChange;
    private int _topologyCheckVersion;

    public MainView()
    {
        InitializeComponent();
        ExitSeparator.IsVisible = ExitMenuItem.IsVisible = !OperatingSystem.IsBrowser();
        ExceptionNotificationList.ItemsSource = _exceptionNotifications;
        _fullscreenController = new FullscreenController(
            this,
            SetFullscreenUi,
            OnFullscreenDismissed,
            ex => LogException(ex, "Could not change fullscreen mode."));
        LgrBox.AddHandler(PointerReleasedEvent, OnLgrPointerReleased, RoutingStrategies.Tunnel);
        LgrBox.AddHandler(KeyDownEvent, OnLgrKeyDownBeforeOpen, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, OnPlayingKeyDown, RoutingStrategies.Tunnel, true);
        AddHandler(KeyUpEvent, OnPlayingKeyUp, RoutingStrategies.Tunnel, true);
        Settings = LevelEditorSettings.Load();
        _shortcuts = new ShortcutMap(Settings.Shortcuts);
        ApplyToolbarIconSize();
        _lgrCache = new BookmarkLgrCache(() => Top.StorageProvider);
        _cursorManager = new AvaloniaCursorManager(this, () => RootDialogHost.IsOpen);
        _gameLoopRunner = new AvaloniaGameLoopRunner(RedrawScene);
        _playController = new PlayController(_gameLoopRunner);
        _playController.PlayingPaused += OnPlayingPaused;
        var document = CreateDocument(
            CreateNewEditorLevel(Level.FromDimensions(50, 50)), LevSaveState.New, DefaultAutosaveFile);
        var tab = new LevelTab(document);
        ActiveView = CreateView([tab], tab);
        _views.Add(ActiveView);
        ViewPanel.SetRoot(ActiveView);
        ViewPanel.SplitterMoved += async () => await SaveSettings();
        TitleBox.Text = document.Title;
        SyncRenderingSettingsToUi();
        _selectionFilter = new SelectionFilter(this);
        _tools = new SleEditorTools(
            new SelectionTool(this),
            new VertexTool(this),
            new DrawTool(this),
            new ObjectTool(this),
            new PipeTool(this),
            new EllipseTool(this),
            new PolyOpTool(this),
            new FrameTool(this),
            new SmoothenTool(this),
            new CutConnectTool(this),
            new AutoGrassTool(this),
            new TransformTool(this),
            new PictureTool(this),
            new CustomShapeTool(this)
        );
        var textTool = new TextTool(this);
        _currentTool = _tools.SelectionTool;
        _buttonToolMap = new Dictionary<ToggleButton, IEditorTool>
        {
            { SelectButton, _tools.SelectionTool },
            { VertexButton, _tools.VertexTool },
            { DrawButton, _tools.DrawTool },
            { ObjectButton, _tools.ObjectTool },
            { PipeButton, _tools.PipeTool },
            { EllipseButton, _tools.EllipseTool },
            { PolyOpButton, _tools.PolyOpTool },
            { FrameButton, _tools.FrameTool },
            { SmoothenButton, _tools.SmoothenTool },
            { CutConnectButton, _tools.CutConnectTool },
            { AutoGrassButton, _tools.AutoGrassTool },
            { PictureButton, _tools.PictureTool },
            { TextButton, textTool },
            { CustomShapeButton, _tools.CustomShapeTool }
        };

        InitializeInternalMenu();
    }

    private TopLevel Top => TopLevel.GetTopLevel(this)!;

    Level ILevelEditor.Lev => PointedView.Document.Controller.Lev;
    public ElmaRenderer Renderer => PointedView.Renderer!;
    ZoomController ILevelEditor.ZoomCtrl => PointedView.Zoom;
    SceneSettings ILevelEditor.SceneSettings => PointedView.Document.SceneSettings;
    IEditorCursorManager ILevelEditor.CursorManager => _cursorManager;
    PlayController ILevelEditor.PlayController => _playController;
    IPictureDialogService ILevelEditor.PictureDialogService => new AvaloniaPictureDialogService(Renderer);

    ICustomShapeService ILevelEditor.CustomShapeService => new AvaloniaCustomShapeService(
        () => Settings,
        () => TopLevel.GetTopLevel(this)?.StorageProvider,
        ShowError);

    IProgressService ILevelEditor.ProgressService => new AvaloniaProgressService();

    HighlightTarget? ILevelEditor.CurrentHighlight
    {
        get => _currentHighlight;
        set => _currentHighlight = value;
    }

    string ILevelEditor.HighlightText
    {
        get => HighlightLabel.Text ?? "";
        set => HighlightLabel.Text = value;
    }

    public void ShowError(string message, string caption)
    {
        SingleActionDialog dialog = new() { Message = message, ButtonText = "OK" };
        _ = dialog.ShowAsync();
    }

    void ILevelEditor.SetModified(LevModification value) => SetModified(value);
    void ILevelEditor.SignalVisualChange(LevVisualChange value) => SetPendingModification(value);
    void ILevelEditor.SignalRenderingSettingsChange() => InvalidateRenderingSettings();
    void ILevelEditor.RedrawScene() => RedrawScene();
    void ILevelEditor.TransformMenuItemClick() => TransformSelection();
    void ILevelEditor.UpdateUndoRedo() => UpdateUndoRedo();

    private async void Control_OnLoaded(object? sender, RoutedEventArgs e)
    {
        Focus();
        ApplyShortcuts();
        await RestoreTabs();
        RevealViewportAfterNextRender();
        await ShowBrowserWarningIfNeeded();
    }

    private async Task ShowBrowserWarningIfNeeded()
    {
        if (!OperatingSystem.IsBrowser() ||
            Settings.NonChromiumWarningShown ||
            BrowserInterop.IsChromiumBrowser())
        {
            return;
        }

        await new BrowserWarningDialog().ShowAsync();
        Settings.NonChromiumWarningShown = true;
        await SaveSettings();
    }

    private void OnDialogOpened(object? sender, DialogOpenedEventArgs e) => Cursor = Cursor.Default;

    private void OnDialogClosing(object? sender, DialogClosingEventArgs e) => Focus();

    private void UpdateAppTitle()
    {
        UpdateHeader(ActiveDocument);
        var title = App.TitleWithVersion($"{ActiveDocument.Header} - SLE");

        if (OperatingSystem.IsBrowser())
        {
            BrowserInterop.SetDocumentTitle(title);
        }
        else if (Top is Window window)
        {
            window.Title = title;
        }
    }

    private void TransformSelection()
    {
        if (_currentTool.Busy)
        {
            return;
        }

        ChangeToolTo(_tools.TransformTool);

        if (!_currentTool.Busy)
        {
            ChangeToolTo(_tools.SelectionTool);
        }
    }

    private void SetModified(LevModification value)
    {
        SetPendingModification((LevVisualChange)value);
        Controller.SetModified(value, ActiveView.Renderer!, _currentTool, _playController, Settings);
        if (value != LevModification.Nothing)
        {
            ActiveDocument.SaveState = LevSaveState.Unsaved;
            UpdateSaveButtons();
            UpdateAppTitle();
            _ = Autosave(ActiveDocument);
            _ = SaveSettings();
        }
    }

    private void SetModifiedAndRender(LevModification value)
    {
        SetModified(value);
        RedrawScene();
    }

    private void UpdateUndoRedo()
    {
        UndoButton.IsEnabled = Controller.CanUndo;
        RedoButton.IsEnabled = Controller.CanRedo;
        UndoMenuItem.IsEnabled = Controller.CanUndo;
        RedoMenuItem.IsEnabled = Controller.CanRedo;
    }

    private void UpdateRendererBuffers(LevelView view, LevVisualChange mod)
    {
        var transientElements = ReferenceEquals(view.Document, PointedView.Document)
            ? _currentTool.GetTransientElements(PointedView.HasFocus)
            : TransientElements.Empty;
        view.Renderer?.UpdateBuffers(new LevEditState(view.Document.Controller.Lev, transientElements), mod);
    }

    private void SetPendingModification(LevVisualChange mod)
    {
        foreach (var view in EditedViews)
        {
            view.AddPendingModification(mod);
        }
    }

    private async void OnZoomLabelClick(object? sender, RoutedEventArgs e)
    {
        var dialog = new ZoomDialog(Zoom.ZoomLevel);
        var result = await dialog.ShowAsync();
        if (result.HasValue)
        {
            Zoom.ZoomLevel = result.Value;
            UpdateZoomLabel();
            RedrawScene();
        }
    }

    private void OnExitClick(object? sender, RoutedEventArgs e)
    {
        if (Top is Window window)
        {
            window.Close();
        }
    }

    private async void OnNewClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var tab = ActiveTab;
            if (!await ConfirmReplace(tab))
            {
                return;
            }

            await ReplaceLevel(tab, await CreateBlankLevel(), LevSaveState.New);
            await SaveSettings();
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not create a new level.");
        }
    }

    private void OnQuickGrassClick(object? sender, RoutedEventArgs e) => Controller.QuickGrass(_tools.AutoGrassTool);

    private void OnDeleteAllGrassClick(object? sender, RoutedEventArgs e) => Controller.DeleteAllGrass();

    private void OnUndoClick(object? sender, RoutedEventArgs e)
    {
        if (Controller.CanUndo && !_currentTool.Busy)
        {
            Controller.Undo();
            LoadFromHistory();
        }
    }

    private void OnRedoClick(object? sender, RoutedEventArgs e)
    {
        if (Controller.CanRedo && !_currentTool.Busy)
        {
            Controller.Redo();
            LoadFromHistory();
        }
    }

    private void OnZoomFillClick(object? sender, RoutedEventArgs e)
    {
        ZoomFill(ActiveView);
        RedrawScene();
    }

    private async void OnCheckTopologyClick(object? sender, RoutedEventArgs e)
    {
        var checkVersion = ++_topologyCheckVersion;
        var topologyIssues = Controller.CheckTopologyErrors(_currentTool);
        TopologyErrorList.ItemsSource = topologyIssues.Count == 0
            ? new[] { "No problems." }
            : topologyIssues.ConvertAll(issue => issue.Message);
        var hasErrors = topologyIssues.Exists(issue => issue is TopologyIssue.Error);
        TopologyCheckmark.Stroke = hasErrors
            ? Brushes.Red
            : topologyIssues.Count > 0
                ? Brushes.DarkOrange
                : TopologyOkBrush;
        FlyoutBase.ShowAttachedFlyout(CheckTopologyButton);
        RedrawScene();

        if (topologyIssues.Count == 0)
        {
            await Task.Delay(500);
            if (checkVersion == _topologyCheckVersion)
            {
                FlyoutBase.GetAttachedFlyout(CheckTopologyButton)?.Hide();
            }
        }
    }

    private void OnSelectAllClick(object? sender, RoutedEventArgs e)
    {
        Controller.SelectAll();
        RedrawScene();
    }

    private void OnCopyClick(object? sender, RoutedEventArgs e) =>
        Controller.CopySelected(Zoom, _keyboardState.IsKeyDown(ModifierKey.LeftShift));

    private void OnCopyAndSnapClick(object? sender, RoutedEventArgs e) => Controller.CopySelected(Zoom, true);

    private async void OnSaveShapeClick(object? sender, RoutedEventArgs e) => await _tools.CustomShapeTool.SaveShape();

    private void OnMirrorHClick(object? sender, RoutedEventArgs e) =>
        Controller.MirrorSelected(MirrorOption.Horizontal);

    private void OnMirrorVClick(object? sender, RoutedEventArgs e) => Controller.MirrorSelected(MirrorOption.Vertical);

    private void OnDeleteSelectedClick(object? sender, RoutedEventArgs e)
    {
        Controller.DeleteSelected(_currentTool);
        RedrawScene();
    }

    private void OnUnionClick(object? sender, RoutedEventArgs e)
    {
        if (_tools.PolyOpTool.PolyOpSelected(PolygonOperationType.Union, Controller.Lev.Polygons))
        {
            SetModifiedAndRender(LevModification.Ground);
        }
    }

    private void OnDifferenceClick(object? sender, RoutedEventArgs e)
    {
        if (_tools.PolyOpTool.PolyOpSelected(PolygonOperationType.Difference, Controller.Lev.Polygons))
        {
            SetModifiedAndRender(LevModification.Ground);
        }
    }

    private void OnIntersectionClick(object? sender, RoutedEventArgs e)
    {
        if (_tools.PolyOpTool.PolyOpSelected(PolygonOperationType.Intersection, Controller.Lev.Polygons))
        {
            SetModifiedAndRender(LevModification.Ground);
        }
    }

    private void OnSymDiffClick(object? sender, RoutedEventArgs e)
    {
        if (_tools.PolyOpTool.PolyOpSelected(PolygonOperationType.SymmetricDifference, Controller.Lev.Polygons))
        {
            SetModifiedAndRender(LevModification.Ground);
        }
    }

    private void OnFixSelfIntClick(object? sender, RoutedEventArgs e)
    {
        if (_tools.PolyOpTool.FixSelfIntersections(Controller.Lev.Polygons))
        {
            SetModifiedAndRender(LevModification.Ground);
        }
    }

    private async void OnTexturizeClick(object? sender, RoutedEventArgs e)
    {
        await Controller.TexturizeSelection();
        RedrawScene();
    }

    private void ZoomFill(LevelView view)
    {
        if (view.Renderer is { } renderer)
        {
            ZoomFill(view, renderer.AspectRatio);
        }
        else
        {
            view.Tab.PendingZoomFill = true;
        }
    }

    private void ZoomFill(LevelView view, double aspectRatio)
    {
        var level = view.Document.Controller.Lev;
        level.UpdateBounds();
        view.Zoom.ZoomFill(Settings.RenderingSettings, aspectRatio, level);
        Dispatcher.UIThread.Post(UpdateZoomLabel, DispatcherPriority.Background);
    }

    private void LoadFromHistory()
    {
        Controller.LoadFromHistory(Settings.RenderingSettings);
        PopulateTextureBoxes(
            _lgrCache.TryGetLoaded(Controller.Lev.LgrFile.ToLower()) ??
            _lgrCache.TryGetLoaded("default"));
        InvalidateActiveLevel();
        UpdateUndoRedo();
        ChangeToolTo(_currentTool);
    }
}
