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
using Elmanager.SLE.UI;
using Vector = Elmanager.Geometry.Vector;

namespace Elmanager.SLE.Editor;

internal sealed class LevelView : Border
{
    private readonly Func<LevelView, PixelSize, float, bool> _render;
    private readonly SelectableList<LevelTab> _tabs;
    private CompositionCustomVisual? _glVisual;

    public LevelView(SelectableList<LevelTab> tabs, Func<LevelView, PixelSize, float, bool> render)
    {
        _tabs = tabs;
        _render = render;
        TabStrip = new LevelTabStrip(tabs) { IsVisible = false };
        DockPanel.SetDock(TabStrip, Dock.Top);
        Child = new DockPanel { Children = { TabStrip, Surface } };
        Surface.SizeChanged += (_, _) => UpdateVisualSize();
    }

    public Border Surface { get; } = new() { Background = Brushes.Transparent, Focusable = true };
    public LevelTabStrip TabStrip { get; }
    public ReadOnlyObservableCollection<LevelTab> Tabs => _tabs.Items;
    public LevelTab Tab => _tabs.Selected;
    public LevelDocument Document => Tab.Document;
    public bool HasVisual => _glVisual != null;
    public ZoomController Zoom => Tab.Zoom;
    public ElmaRenderer? Renderer { get; set; }
    public Vector LastMouseCoords { get; set; }
    public bool HasFocus { get; set; }
    public ViewportDrag? Drag { get; set; }
    public LevVisualChange? PendingModification { get; set; }
    public bool PendingSettingsUpdate { get; set; }
    public HashSet<int>? FadedObjects { get; set; }
    public HashSet<int>? PendingFadedObjects { get; set; }

    public void Show(LevelTab tab)
    {
        _tabs.Select(tab);
        ResetRenderState();
    }

    public void InsertTab(int index, LevelTab tab) => _tabs.Insert(index, tab);

    public void MoveTab(LevelTab tab, int index) => _tabs.Move(tab, index);

    public void RemoveTab(LevelTab tab)
    {
        var wasSelected = ReferenceEquals(tab, Tab);
        _tabs.Remove(tab);
        if (wasSelected)
        {
            ResetRenderState();
        }
    }

    public LevelTab GetReplacement(LevelTab tab) => _tabs.GetReplacement(tab);

    private void ResetRenderState()
    {
        PendingSettingsUpdate = true;
        PendingModification = null;
        FadedObjects = null;
        PendingFadedObjects = null;
        Drag = null;
        HasFocus = false;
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
}
