using System;
using System.Linq;
using Avalonia;
using Avalonia.Layout;
using Elmanager.SLE.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.Tests;

[TestClass]
public class SplitLayoutTest
{
    private static readonly Rect Bounds = new(0, 0, 204, 104);

    [TestMethod]
    public void SingleItemFillsBounds()
    {
        var layout = new SplitLayout<string>("a");

        Assert.AreEqual(Bounds, layout.Arrange(Bounds, 4)["a"]);
    }

    [TestMethod]
    public void NestedSplitsDivideOnlyTheSplitItem()
    {
        var layout = new SplitLayout<string>("a");
        layout.Split("a", Orientation.Horizontal, "b");
        layout.Split("b", Orientation.Vertical, "c");

        var rects = layout.Arrange(Bounds, 4);

        Assert.AreEqual(new Rect(0, 0, 100, 104), rects["a"]);
        Assert.AreEqual(new Rect(104, 0, 100, 50), rects["b"]);
        Assert.AreEqual(new Rect(104, 54, 100, 50), rects["c"]);
        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, layout.Items.ToArray());
    }

    [TestMethod]
    public void NewItemCanBePlacedFirst()
    {
        var layout = new SplitLayout<string>("a");
        layout.Split("a", Orientation.Vertical, "b", newItemFirst: true);

        CollectionAssert.AreEqual(new[] { "b", "a" }, layout.Items.ToArray());
    }

    [TestMethod]
    public void RemovingItemGivesItsSpaceToSibling()
    {
        var layout = new SplitLayout<string>("a");
        layout.Split("a", Orientation.Horizontal, "b");
        layout.Split("b", Orientation.Vertical, "c");

        layout.Remove("b");
        Assert.AreEqual(new Rect(104, 0, 100, 104), layout.Arrange(Bounds, 4)["c"]);

        layout.Remove("a");
        Assert.AreEqual(Bounds, layout.Arrange(Bounds, 4)["c"]);
        Assert.IsEmpty(layout.Branches);
        Assert.ThrowsExactly<InvalidOperationException>(() => layout.Remove("c"));
    }

    [TestMethod]
    public void MovingGapResizesAndKeepsBothSidesVisible()
    {
        var layout = new SplitLayout<string>("a");
        layout.Split("a", Orientation.Horizontal, "b");
        layout.Arrange(Bounds, 4);

        layout.Branches[0].MoveGapTo(new Point(52, 0));
        Assert.AreEqual(50, layout.Arrange(Bounds, 4)["a"].Width);

        layout.Branches[0].MoveGapTo(new Point(-100, 0));
        Assert.AreEqual(20, layout.Arrange(Bounds, 4)["a"].Width);
    }

    [TestMethod]
    public void AggregateVisitsSplitsWithTheirRatios()
    {
        var layout = new SplitLayout<string>("a");
        layout.Split("a", Orientation.Horizontal, "b", 0.25);
        layout.Split("b", Orientation.Vertical, "c", 5);

        var result = layout.Aggregate(
            item => item,
            (branch, first, second) => FormattableString.Invariant(
                $"{branch.Orientation} {branch.Ratio} ({first}, {second})"));

        Assert.AreEqual("Horizontal 0.25 (a, Vertical 0.9 (b, c))", result);
    }
}
