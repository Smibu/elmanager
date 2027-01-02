using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Elmanager.SLE.Editor;

namespace Elmanager.SLE.HeadlessTests;

internal sealed class EditorPage : IDisposable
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

    private EditorPage()
    {
        _view = new MainView();
        _window = new Window { Width = 1440, Height = 900, Content = _view };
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

    public static EditorPage Open()
    {
        DeleteSavedState();
        var page = new EditorPage();
        var stopwatch = Stopwatch.StartNew();
        while (page._view.ViewportLoadingIndicator.IsVisible)
        {
            if (stopwatch.Elapsed > LoadTimeout)
            {
                page.Dispose();
                throw new TimeoutException("The editor did not finish loading.");
            }

            page.Render();
            Thread.Sleep(1);
        }

        return page;
    }

    public void ClickVertexTool() => ClickToolButton(1);

    public void MovePointerAway() => MoveTo(new Point(ToolButtonX, _window.Height - 100));

    public void MoveLevelPointer(double x, double y) => MoveTo(LevelPoint(x, y));

    public void ClickLevel(double x, double y) => Click(LevelPoint(x, y), MouseButton.Left);

    public void RightClickLevel(double x, double y) => Click(LevelPoint(x, y), MouseButton.Right);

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
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "sle_*"))
        {
            File.Delete(file);
        }
    }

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
            if (!_targets.TryGetValue(view, out var target))
            {
                target = new OffscreenTarget(HeadlessApp.Gl);
                _targets.Add(view, target);
            }

            var size = PixelSize.FromSize(view.Surface.Bounds.Size, 1);
            target.Bind(size);
            _view.DoRenderScene(view, size, 1);
        }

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
