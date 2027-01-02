using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Elmanager.SLE.Editor;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Elmanager.SLE.HeadlessTests;

internal sealed partial class EditorPage
{
    public const double LeftStripX = 125;
    public const double RightStripX = 785;
    public const double StripY = 152;

    private static readonly SKRectI ViewsArea = new(120, 139, 1440, 876);
    private static readonly TimeSpan QuietTime = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan SettleTimeout = TimeSpan.FromSeconds(10);

    public void PressCommand(Key key, RawInputModifiers modifiers = RawInputModifiers.None) =>
        PressKey(key, RawInputModifiers.Control | modifiers);

    public void PressKey(Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.KeyPress(key, modifiers, PhysicalKey.None, null);
        _window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Settle();
    }

    public void DrawTriangle(double x)
    {
        ClickVertexTool();
        ClickLevelPolygon((x, 0.3), (x + 0.1, 0.3), (x + 0.05, 0.6));
        Settle();
    }

    public void ClickStrip(double x)
    {
        Click(new Point(x, StripY), MouseButton.Left);
        Settle();
    }

    public void StartDrag(double fromX, double fromY, double toX, double toY)
    {
        const int steps = 5;
        var from = new Point(fromX, fromY);
        var to = new Point(toX, toY);
        MoveTo(from);
        _window.MouseDown(from, MouseButton.Left, _modifiers);
        _modifiers |= RawInputModifiers.LeftMouseButton;
        for (var i = 1; i <= steps; i++)
        {
            MoveTo(from + ((to - from) * i / steps));
        }

        _pointer = to;
    }

    public void ContinueDrag(double x, double y)
    {
        _pointer = new Point(x, y);
        MoveTo(_pointer);
    }

    public void Drop()
    {
        _modifiers &= ~RawInputModifiers.LeftMouseButton;
        _window.MouseUp(_pointer, MouseButton.Left, _modifiers);
        Settle();
    }

    public void DragTab(double fromX, double toX, double toY)
    {
        StartDrag(fromX, StripY, toX, toY);
        Drop();
    }

    public void OpenTabMenu(double x)
    {
        Click(new Point(x, StripY), MouseButton.Right);
        Settle();
    }

    public void ExpectMenuItems(params string[] items) =>
        Assert.AreSequenceEqual(items, GetVisible<MenuItem>().Where(IsInPopup).Select(item => item.Header).ToArray());

    public void ClickMenuItem(string header) =>
        ClickControl(GetVisible<MenuItem>().Where(IsInPopup).Single(item => Equals(item.Header, header)));

    public void ExpectText(string text) =>
        Assert.Contains(text, GetVisible<TextBlock>().Select(block => block.Text));

    public void ClickButton(string text) =>
        ClickControl(GetVisible<Button>().Single(button => Equals(button.Content, text)));

    public void ExpectViews(string name, string[] tabs, [CallerFilePath] string sourceFile = "")
    {
        Settle();
        Assert.AreSequenceEqual(tabs, _view.ViewPanel.Items.Cast<LevelView>().Select(DescribeTabs).ToArray());
        using var actual = CaptureViews();
        LevelSnapshot.Expect(name, actual, sourceFile);
    }

    private static string DescribeTabs(LevelView view) =>
        string.Join(" ", view.Tabs.Select(tab =>
            ReferenceEquals(tab, view.Tab) ? $"[{tab.Document.Header}]" : tab.Document.Header));

    private static bool IsInPopup(MenuItem item) => item.FindAncestorOfType<ContextMenu>() is not null;

    private static bool AreSavedFilesClosed()
    {
        try
        {
            foreach (var file in GetSavedFiles())
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }

            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static WriteableBitmap ToAvaloniaBitmap(SKBitmap source)
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(source.Width, source.Height), new Avalonia.Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Opaque);
        using var buffer = bitmap.Lock();
        for (var y = 0; y < source.Height; y++)
        {
            Marshal.Copy(
                source.GetPixelSpan().Slice(y * source.RowBytes, source.RowBytes).ToArray(),
                0, buffer.Address + (y * buffer.RowBytes), source.RowBytes);
        }

        return bitmap;
    }

    private static SKBitmap CopyArea(WriteableBitmap frame, SKRectI area)
    {
        using var buffer = frame.Lock();
        var colorType = buffer.Format == PixelFormat.Bgra8888 ? SKColorType.Bgra8888 : SKColorType.Rgba8888;
        var info = new SKImageInfo(buffer.Size.Width, buffer.Size.Height, colorType, SKAlphaType.Opaque);
        using var image = SKImage.FromPixels(info, buffer.Address, buffer.RowBytes);
        var result = new SKBitmap(new SKImageInfo(area.Width, area.Height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        if (!image.ReadPixels(result.Info, result.GetPixels(), result.RowBytes, area.Left, area.Top))
        {
            throw new InvalidOperationException("Could not read the captured window.");
        }

        return result;
    }

    private void Settle()
    {
        var total = Stopwatch.StartNew();
        var quiet = Stopwatch.StartNew();
        while (quiet.Elapsed < QuietTime)
        {
            if (total.Elapsed > SettleTimeout)
            {
                throw new TimeoutException("The editor did not finish saving.");
            }

            RunJobs();
            if (!AreSavedFilesClosed())
            {
                quiet.Restart();
            }

            Thread.Sleep(1);
        }

        foreach (var view in _view.Views.Where(view => view.Renderer is null || view.PendingSettingsUpdate))
        {
            Render(view);
        }

        RunJobs();
    }

    private SKBitmap CaptureViews()
    {
        Render();
        var bitmaps = new List<WriteableBitmap>();
        try
        {
            foreach (var view in _view.Views)
            {
                using var level = _targets[view].Read();
                var bitmap = ToAvaloniaBitmap(level);
                bitmaps.Add(bitmap);
                view.Surface.Background = new ImageBrush(bitmap) { Stretch = Stretch.Fill };
            }

            RunJobs();
            using var frame = _window.CaptureRenderedFrame() ??
                throw new InvalidOperationException("The window was not rendered.");
            return CopyArea(frame, ViewsArea);
        }
        finally
        {
            foreach (var view in _view.Views)
            {
                view.Surface.Background = Brushes.Transparent;
            }

            RunJobs();
            bitmaps.ForEach(bitmap => bitmap.Dispose());
        }
    }

    private IEnumerable<T> GetVisible<T>() where T : Control =>
        _window.GetVisualDescendants().OfType<T>().Where(control => control.IsEffectivelyVisible);

    private void ClickControl(Control control)
    {
        var center = new Rect(control.Bounds.Size).Center;
        var point = control.TranslatePoint(center, _window) ??
            throw new InvalidOperationException("The control is not in the window.");
        Click(point, MouseButton.Left);
        Settle();
    }
}
