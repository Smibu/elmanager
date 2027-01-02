using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering.Composition;
using Elmanager.LevelEditor;
using Elmanager.Rendering;
using Elmanager.Rendering.Camera;
using Elmanager.SLE.Platform.OpenGL;
using Vector = Elmanager.Geometry.Vector;

namespace Elmanager.SLE.Editor;

internal sealed class LevelView : Border
{
    private readonly Func<LevelView, PixelSize, float, bool> _render;
    private CompositionCustomVisual? _glVisual;

    public LevelView(LevelTab tab, Func<LevelView, PixelSize, float, bool> render)
    {
        Tab = tab;
        _render = render;
        TabStrip.InsertTab(0, tab);
        DockPanel.SetDock(TabStrip, Dock.Top);
        Child = new DockPanel { Children = { TabStrip, Surface } };
        Surface.SizeChanged += (_, _) => UpdateVisualSize();
    }

    public Border Surface { get; } = new() { Background = Brushes.Transparent, Focusable = true };
    public LevelTabStrip TabStrip { get; } = new() { IsVisible = false };
    public ReadOnlyObservableCollection<LevelTab> Tabs => TabStrip.Tabs;
    public LevelTab Tab { get; private set; }
    public LevelDocument Document => Tab.Document;
    public bool HasVisual => _glVisual != null;
    public ZoomController Zoom { get; private set; } = CreateZoom();
    public ElmaRenderer? Renderer { get; set; }
    public Vector LastMouseCoords { get; set; }
    public bool HasFocus { get; set; }
    public ViewportDrag? Drag { get; set; }
    public LevVisualChange? PendingModification { get; set; }
    public bool PendingSettingsUpdate { get; set; }
    public bool PendingZoomFill { get; set; } = true;
    public HashSet<int>? FadedObjects { get; set; }
    public HashSet<int>? PendingFadedObjects { get; set; }

    public void Show(LevelTab tab)
    {
        if (!PendingZoomFill)
        {
            Tab.ParkedZoom = Zoom;
        }

        Tab = tab;
        Zoom = tab.ParkedZoom ?? CreateZoom();
        PendingZoomFill = tab.ParkedZoom is null;
        tab.ParkedZoom = null;

        PendingSettingsUpdate = true;
        PendingModification = null;
        FadedObjects = null;
        PendingFadedObjects = null;
        Drag = null;
        HasFocus = false;
    }

    public ZoomController? GetZoomOf(LevelTab tab) =>
        !ReferenceEquals(tab, Tab) ? tab.ParkedZoom : PendingZoomFill ? null : Zoom;

    public void CopyCamera(ZoomController source)
    {
        Zoom.CenterX = source.CenterX;
        Zoom.CenterY = source.CenterY;
        Zoom.ZoomLevel = source.ZoomLevel;
        PendingZoomFill = false;
    }

    public void AddPendingModification(LevVisualChange mod)
    {
        if (mod != LevVisualChange.Nothing)
        {
            PendingModification = PendingModification is { } pending ? pending | mod : mod;
        }
    }

    public void Redraw() => _glVisual?.SendHandlerMessage(new GlVisualHandler.RenderRequestMessage());

    public Task RunOnRenderThread(Action action)
    {
        var visual = _glVisual ?? throw new InvalidOperationException("The renderer is not ready.");
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        visual.SendHandlerMessage(new GlVisualHandler.RunOnRenderThreadMessage(action, completion));
        return completion.Task;
    }

    public void CreateVisual()
    {
        var visual = ElementComposition.GetElementVisual(Surface);
        _glVisual = visual!.Compositor.CreateCustomVisual(
            new GlVisualHandler((size, renderScaling) => _render(this, size, renderScaling)));
        ElementComposition.SetElementChildVisual(Surface, _glVisual);
        UpdateVisualSize();
    }

    public void DisposeVisual()
    {
        if (Renderer is { } renderer)
        {
            _glVisual?.SendHandlerMessage(new GlVisualHandler.DisposeMessage(renderer));
        }

        Renderer = null;
        _glVisual = null;
        ElementComposition.SetElementChildVisual(Surface, null);
    }

    public Vector ScreenToWorld(Point screenPos)
    {
        var viewportSize = Surface.Bounds.Size;
        if (Renderer == null || viewportSize.Width < 1 || viewportSize.Height < 1)
        {
            return new Vector();
        }

        var bounds = Zoom.Cam.GetBounds(viewportSize.Width / viewportSize.Height);
        var worldX = bounds.XMin + (screenPos.X / viewportSize.Width * (bounds.XMax - bounds.XMin));
        var worldY = bounds.YMax - (screenPos.Y / viewportSize.Height * (bounds.YMax - bounds.YMin));
        return new Vector(worldX, worldY);
    }

    private void UpdateVisualSize()
    {
        if (_glVisual != null)
        {
            var size = Surface.Bounds.Size;
            _glVisual.Size = new Avalonia.Vector(size.Width, size.Height);
        }
    }

    private static ZoomController CreateZoom() => new(new ElmaCamera(), () => { });
}
