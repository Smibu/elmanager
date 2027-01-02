using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Elmanager.SLE.Editor;

namespace Elmanager.SLE.HeadlessTests;

internal sealed partial class EditorPage : IDisposable
{
    private const double ToolButtonX = 60;
    private const double FirstToolButtonY = 148;
    private const double ToolButtonHeight = 30;
    private static readonly Rect LevelArea = new(120, 133, 1320, 743);
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(30);

    private readonly Dictionary<LevelView, OffscreenTarget> _targets = [];
    private readonly MainView _view;
    private readonly Window _window;
    private RawInputModifiers _modifiers;
    private Point _pointer;

    private EditorPage()
    {
        _view = new MainView();
        _window = new Window { Width = 1440, Height = 900, Content = _view };
        _window.Styles.Add(new Style(selector => selector.Is<TextBlock>())
        {
            Setters = { new Setter(Visual.OpacityProperty, 0.0) }
        });
        _window.Styles.Add(new Style(selector => selector.Is<Button>())
        {
            Setters = { new Setter(Animatable.TransitionsProperty, null) }
        });
        _window.Show();
    }

    public void Dispose()
    {
        _window.Close();
        RunJobs();
        foreach (var target in _targets.Values)
        {
            target.Dispose();
        }
    }

    public static void Run(Action<EditorPage> action) => HeadlessApp.Run(() =>
    {
        DeleteSavedState();
        using var page = Open();
        action(page);
    });

    public static void RunWithReload(Action<EditorPage> beforeReload, Action<EditorPage> afterReload) =>
        HeadlessApp.Run(() =>
        {
            DeleteSavedState();
            using (var page = Open())
            {
                beforeReload(page);
                page.Settle();
            }

            using var reloadedPage = Open();
            afterReload(reloadedPage);
        });

    private static EditorPage Open()
    {
        var page = new EditorPage();
        var stopwatch = Stopwatch.StartNew();
        while (page._view.ViewportLoadingIndicator.IsVisible)
        {
            if (stopwatch.Elapsed > LoadTimeout)
            {
                page.Dispose();
                throw new TimeoutException("The editor did not finish loading.");
            }

            page.UpdateRenderState();
            Thread.Sleep(1);
        }

        return page;
    }

    public void ClickSelectTool() => ClickToolButton(0);
    public void ClickVertexTool() => ClickToolButton(1);
    public void ClickDrawTool() => ClickToolButton(2);
    public void ClickObjectTool() => ClickToolButton(3);
    public void ClickPipeTool() => ClickToolButton(4);
    public void ClickEllipseTool() => ClickToolButton(5);
    public void ClickPolyOpTool() => ClickToolButton(6);
    public void ClickFrameTool() => ClickToolButton(7);
    public void ClickSmoothenTool() => ClickToolButton(8);
    public void ClickCutConnectTool() => ClickToolButton(9);
    public void ClickAutoGrassTool() => ClickToolButton(10);

    public void MovePointerAway() => MoveTo(new Point(ToolButtonX, _window.Height - 100));

    public void MoveLevelPointer(double x, double y) => MoveTo(LevelPoint(x, y));

    public void ClickLevel(double x, double y) => Click(LevelPoint(x, y), MouseButton.Left);

    public void RightClickLevel(double x, double y) => Click(LevelPoint(x, y), MouseButton.Right);

    public void ClickLevelPolygon(params (double X, double Y)[] coords)
    {
        MoveTo(LevelPoint(coords[0].X, coords[0].Y) + new Vector(-40, -40));
        foreach (var (x, y) in coords)
        {
            ClickLevel(x, y);
        }

        Click(LevelPoint(coords[^1].X, coords[^1].Y) + new Vector(20, 20), MouseButton.Right);
    }

    public void CreateTriangle()
    {
        ClickVertexTool();
        MoveLevelPointer(0.34, 0.22);
        ClickLevel(0.38, 0.29);
        ClickLevel(0.53, 0.29);
        ClickLevel(0.45, 0.56);
        RightClickLevel(0.47, 0.59);
    }

    public void DragLevel(params (double X, double Y)[] path) => DragLevel(MouseButton.Left, path);

    public void DragLevel(MouseButton button, params (double X, double Y)[] path)
    {
        var point = LevelPoint(path[0].X, path[0].Y);
        MoveTo(point);
        _window.MouseDown(point, button, _modifiers);
        _modifiers |= ButtonModifier(button);
        foreach (var (x, y) in path[1..])
        {
            point = LevelPoint(x, y);
            MoveTo(point);
        }

        _modifiers &= ~ButtonModifier(button);
        _window.MouseUp(point, button, _modifiers);
        RunJobs();
    }

    public void PressPlus() => Press(Key.OemPlus, PhysicalKey.Equal, "+");

    public void PressMinus() => Press(Key.OemMinus, PhysicalKey.Minus, "-");

    public void PressSpace() => Press(Key.Space, PhysicalKey.Space, " ");

    public void HoldShift(Action action)
    {
        _modifiers = RawInputModifiers.Shift;
        _window.KeyPress(Key.LeftShift, _modifiers, PhysicalKey.ShiftLeft, null);
        action();
        _modifiers = RawInputModifiers.None;
        _window.KeyRelease(Key.LeftShift, _modifiers, PhysicalKey.ShiftLeft, null);
        RunJobs();
    }

    public void ExpectLevelScreenshot(string name, [CallerFilePath] string sourceFile = "")
    {
        Render();
        using var actual = _targets[_view.Views.Single()].Read();
        LevelSnapshot.Expect(name, actual, sourceFile);
    }

    private static void DeleteSavedState()
    {
        foreach (var file in GetSavedFiles())
        {
            File.Delete(file);
        }
    }

    private static string[] GetSavedFiles() => Directory.GetFiles(AppContext.BaseDirectory, "sle_*");

    private static void RunJobs()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private void Render()
    {
        RunJobs();
        foreach (var view in _view.Views)
        {
            Render(view);
        }

        RunJobs();
    }

    private void UpdateRenderState()
    {
        RunJobs();
        foreach (var view in _view.Views)
        {
            Render(view, false);
        }

        RunJobs();
    }

    private void Render(LevelView view, bool drawPixels = true)
    {
        if (!_targets.TryGetValue(view, out var target))
        {
            target = new OffscreenTarget(HeadlessApp.Gl);
            _targets.Add(view, target);
        }

        var size = PixelSize.FromSize(view.Surface.Bounds.Size, 1);
        target.Bind(size);
        if (!drawPixels)
        {
            target.LimitToOnePixel();
        }

        _view.DoRenderScene(view, size, 1);
    }

    private static RawInputModifiers ButtonModifier(MouseButton button) => button switch
    {
        MouseButton.Left => RawInputModifiers.LeftMouseButton,
        MouseButton.Middle => RawInputModifiers.MiddleMouseButton,
        MouseButton.Right => RawInputModifiers.RightMouseButton,
        _ => throw new ArgumentOutOfRangeException(nameof(button))
    };

    private void Press(Key key, PhysicalKey physicalKey, string symbol)
    {
        _window.KeyPress(key, _modifiers, physicalKey, symbol);
        _window.KeyRelease(key, _modifiers, physicalKey, symbol);
        RunJobs();
    }

    private static Point LevelPoint(double x, double y) =>
        new(LevelArea.X + (LevelArea.Width * x), LevelArea.Y + (LevelArea.Height * y));

    private void ClickToolButton(int row) =>
        Click(new Point(ToolButtonX, FirstToolButtonY + (row * ToolButtonHeight)), MouseButton.Left);

    private void MoveTo(Point point)
    {
        _window.MouseMove(point, _modifiers);
        RunJobs();
    }

    private void Click(Point point, MouseButton button)
    {
        MoveTo(point);
        _window.MouseDown(point, button, _modifiers);
        _window.MouseUp(point, button, _modifiers);
        RunJobs();
    }
}
