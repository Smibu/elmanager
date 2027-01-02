using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class LevelSnapshotTest
{
    [TestMethod]
    public void AllowsLineToMoveByOnePixel() =>
        Assert.AreEqual(0, CompareLines(20, 21));

    [TestMethod]
    public void RejectsLineMovedByTwoPixels() =>
        Assert.IsGreaterThan(0, CompareLines(20, 22));

    [TestMethod]
    public void RejectsMissingAndExtraLines()
    {
        Assert.IsGreaterThan(0, CompareLines(20, null));
        Assert.IsGreaterThan(0, CompareLines(null, 20));
    }

    private static int CompareLines(int? expectedX, int? actualX)
    {
        using var expected = CreateImage(expectedX);
        using var actual = CreateImage(actualX);
        return LevelSnapshot.Compare(expected, actual);
    }

    private static SKBitmap CreateImage(int? lineX)
    {
        var bitmap = new SKBitmap(40, 40);
        bitmap.Erase(SKColors.LightGray);
        if (lineX is { } x)
        {
            for (var y = 5; y < 35; y++)
            {
                bitmap.SetPixel(x, y, SKColors.Black);
            }
        }

        return bitmap;
    }
}
