using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Input;
using Avalonia.Threading;
using Elmanager.LevelEditor;
using Elmanager.LevelEditor.Input;
using Elmanager.Rendering;
using Elmanager.SLE.Platform;
using Elmanager.SLE.UI;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private readonly AvaloniaGraphicsContext _glContext = new();

    private bool _pendingViewportReveal;

    private void RevealViewportAfterNextRender()
    {
        _pendingViewportReveal = true;
        RedrawScene();
    }

    private LevelView CreateView(IReadOnlyList<LevelTab> tabs, LevelTab selected)
    {
        var view = new LevelView(new SelectableList<LevelTab>(tabs, selected), DoRenderScene);
        var surface = view.Surface;
        surface.PointerMoved += (_, e) => OnViewportPointerMoved(view, e);
        surface.PointerPressed += (_, e) => OnViewportPointerPressed(view, e);
        surface.PointerReleased += (_, _) => OnViewportPointerReleased(view);
        surface.PointerExited += (_, e) => OnViewportPointerExited(view, e);
        surface.PointerWheelChanged += (_, e) => OnViewportPointerWheelChanged(view, e);
        surface.AttachedToVisualTree += (_, _) => view.CreateVisual();
        surface.DetachedFromVisualTree += (_, _) => OnViewportDetached(view);
        ConnectTabStrip(view);
        return view;
    }

    private void OnViewportPointerPressed(LevelView view, PointerPressedEventArgs e)
    {
        view.Surface.Focus();
        e.Handled = true;
        if (view.Renderer == null)
        {
            return;
        }

        if (!ReferenceEquals(view, ActiveView))
        {
            _ = SwitchTo(view, view.Tab);
            if (!ReferenceEquals(view, ActiveView))
            {
                return;
            }
        }

        var point = e.GetCurrentPoint(view.Surface);
        var p = view.ScreenToWorld(point.Position);
        view.LastMouseCoords = p;
        lock (_levelModificationLock)
        {
            SetPendingModification(_currentTool.MouseMove(p));
        }

        var props = point.Properties;
        if (props.IsMiddleButtonPressed)
        {
            view.Drag = _keyboardState.IsKeyDown(ModifierKey.LeftCtrl)
                ? new ViewportDrag.DraggingGrid(p, view.Document.SceneSettings.GridOffset)
                : new ViewportDrag.PanningScreen(p);
            return;
        }

        var button = props.IsLeftButtonPressed ? EditorMouseButton.Left
            : props.IsRightButtonPressed ? EditorMouseButton.Right
            : EditorMouseButton.None;

        var mod = _currentTool.MouseDown(new EditorMouseEventArgs(button));
        SetPendingModification(mod);
        UpdateToolHelp();
        RedrawScene();
    }

    private void OnViewportPointerMoved(LevelView view, PointerEventArgs e)
    {
        if (view.Renderer == null || view.PendingSettingsUpdate)
        {
            return;
        }

        var p = view.ScreenToWorld(e.GetCurrentPoint(view.Surface).Position);
        view.LastMouseCoords = p;

        MouseXLabel.Text = $"X: {p.X:F3}";
        MouseYLabel.Text = $"Y: {p.Y:F3}";

        if (!ReferenceEquals(view, ActiveView) && !CanHover(view))
        {
            return;
        }

        SetHoveredView(ReferenceEquals(view, ActiveView) ? null : view);
        view.HasFocus = true;
        if (view.Drag is { } drag)
        {
            Controller.HandleDragMove(p, drag, view.Document.SceneSettings, Settings.LockGrid, view.Zoom);
        }

        lock (_levelModificationLock)
        {
            var mod = _currentTool.MouseMove(p);
            SetPendingModification(mod);
        }

        UpdateToolHelp();
        RedrawScene();
    }

    private void OnViewportPointerReleased(LevelView view)
    {
        if (!ReferenceEquals(view, ActiveView))
        {
            return;
        }

        _currentTool.MouseUp();
        UpdateToolHelp();
        view.Drag = null;
        RedrawScene();
    }

    private void OnViewportPointerExited(LevelView view, PointerEventArgs e)
    {
        if (!ReferenceEquals(view, PointedView) ||
            new Rect(view.Surface.Bounds.Size).Contains(e.GetPosition(view.Surface)))
        {
            return;
        }

        if (ReferenceEquals(view, _hoveredView))
        {
            SetHoveredView(null);
            return;
        }

        view.HasFocus = false;
        _cursorManager.ChangeToDefaultCursorIfHand();
        var mod = _currentTool.MouseOutOfEditor();
        SetPendingModification(mod);
        UpdateToolHelp();
        RedrawScene();
    }

    private bool CanHover(LevelView view) =>
        !IsPlaying && (!_currentTool.HasUnfinishedWork || ReferenceEquals(view.Document, ActiveDocument));

    private void SetHoveredView(LevelView? view)
    {
        if (ReferenceEquals(view, _hoveredView))
        {
            return;
        }

        lock (_levelModificationLock)
        {
            var documentChanges = !ReferenceEquals((view ?? ActiveView).Document, PointedView.Document);
            PointedView.HasFocus = false;
            SetPendingModification(_currentTool.MouseOutOfEditor());
            if (documentChanges)
            {
                SetPendingModification(_currentTool.InActivate());
                _currentHighlight = null;
                HighlightLabel.Text = "";
            }

            RedrawScene();
            _hoveredView = view;
            if (documentChanges)
            {
                _currentTool.Activate();
                if (view is null && ActiveView.Renderer is not null)
                {
                    _currentTool.MouseMove(ActiveView.LastMouseCoords);
                    SetPendingModification(_currentTool.MouseOutOfEditor());
                }
            }
        }

        _cursorManager.ChangeToDefaultCursorIfHand();
        UpdateToolHelp();
        RedrawScene();
    }

    private void ActivateHoveredView()
    {
        if (_hoveredView is not { } view)
        {
            return;
        }

        _ = SwitchTo(view, view.Tab);
        lock (_levelModificationLock)
        {
            view.HasFocus = true;
            SetPendingModification(_currentTool.MouseMove(view.LastMouseCoords));
        }
    }

    private void OnViewportPointerWheelChanged(LevelView view, PointerWheelEventArgs e)
    {
        var delta = e.Delta.Y;
        if (view.Renderer == null || delta == 0)
        {
            return;
        }

        view.Document.Controller.MouseWheelZoom((long)(delta * 120), view.LastMouseCoords, view.Zoom,
            view.Document.SceneSettings, Settings, view.Renderer);
        UpdateZoomLabel();
        view.Redraw();
        e.Handled = true;
    }

    private async void OnViewportDetached(LevelView view)
    {
        if (IsPlaying && ReferenceEquals(view, ActiveView))
        {
            try
            {
                await StopPlaying();
            }
            catch (Exception ex)
            {
                LogException(ex, "Could not stop playing while closing the viewport.");
            }
        }

        lock (_levelModificationLock)
        {
            view.DisposeVisual();
        }
    }

    private void UpdateZoomLabel() => ZoomLabel.Content = $"Zoom: {ActiveView.Zoom.ZoomLevel:F3}";

    private void RedrawScene()
    {
        foreach (var view in EditedViews)
        {
            view.Redraw();
        }
    }

    private void InvalidateRenderingSettings() => InvalidateViews(_views);

    private void InvalidateActiveLevel() => InvalidateViews(ActiveDocumentViews);

    private static void InvalidateViews(IEnumerable<LevelView> views)
    {
        foreach (var view in views)
        {
            view.PendingSettingsUpdate = true;
            view.Redraw();
        }
    }

    internal bool DoRenderScene(LevelView view, PixelSize size, float renderScaling)
    {
        try
        {
            lock (_levelModificationLock)
            {
                if (!view.HasVisual)
                {
                    return false;
                }

                RendererSettingsChangeResult? settingsChange = null;
                var firstRender = view.Renderer == null;
                var renderer = view.Renderer ??=
                    new ElmaRenderer(_glContext, Settings.RenderingSettings, _lgrCache);
                renderer.SetRenderScaling(renderScaling);
                if (firstRender || view.PendingSettingsUpdate)
                {
                    settingsChange = renderer.UpdateSettings(view.Document.Controller.Lev, Settings.RenderingSettings);
                    view.PendingSettingsUpdate = false;
                }

                if (view.Tab.PendingZoomFill)
                {
                    view.Tab.PendingZoomFill = false;
                    ZoomFill(view, size.Width / (double)size.Height);
                }

                var requestNextFrame = ReferenceEquals(view, ActiveView) && _gameLoopRunner.RunFrame();
                var applesUpdated = false;

                if (view.PendingModification is { } mod)
                {
                    UpdateRendererBuffers(view, mod);
                    applesUpdated = mod.HasFlag(LevVisualChange.Apples);
                    view.PendingModification = null;
                }

                ApplyFadedObjects(view, applesUpdated);

                DrawEditorScene(view, size.Width, size.Height);

                if (_pendingViewportReveal)
                {
                    _pendingViewportReveal = false;
                    Dispatcher.UIThread.Post(
                        () =>
                        {
                            ViewportLoadingIndicator.IsVisible = false;
                            Console.WriteLine("First render done");
                        },
                        DispatcherPriority.Background);
                }

                Action? reportLgrChange = settingsChange switch
                {
                    null or RendererSettingsChangeResult.LgrUnchanged => null,
                    RendererSettingsChangeResult.LgrUpdated => () => Console.WriteLine("LGR load ready"),
                    RendererSettingsChangeResult.LgrLoadFailed failed => () => LogException(
                        failed.Exception,
                        "Could not load the selected LGR.")
                };
                if (reportLgrChange is not null)
                {
                    Dispatcher.UIThread.Post(reportLgrChange, DispatcherPriority.Background);
                }

                return requestNextFrame;
            }
        }
        catch (Exception e)
        {
            LogException(e, "Could not render the level.");
            throw;
        }
    }

    private void DrawEditorScene(LevelView view, int width, int height)
    {
        var renderer = view.Renderer!;
        var showsPointedDocument = ReferenceEquals(view.Document, PointedView.Document);
        var isActive = ReferenceEquals(view, ActiveView);
        renderer.SetLineWidth(Settings.RenderingSettings.LineWidth);
        renderer.ResetViewport(width, height);
        view.Document.Controller.DrawEditorScene(renderer, view.Zoom.Cam, view.Document.SceneSettings, Settings,
            isActive ? _playController : null, ReferenceEquals(view, PointedView) ? _currentTool : null,
            showsPointedDocument ? _currentHighlight : null,
            width, height, () => showsPointedDocument ? PointedView.LastMouseCoords : view.LastMouseCoords);
    }
}
