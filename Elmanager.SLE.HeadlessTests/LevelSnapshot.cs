using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Elmanager.SLE.HeadlessTests;

internal static class LevelSnapshot
{
    private const int ColorTolerance = 2;

    public static void Expect(string name, SKBitmap actual, string sourceFile)
    {
        var expectedPath = Path.Combine(Path.GetDirectoryName(sourceFile)!, "Snapshots", name + ".png");
        var outputDirectory = Path.Combine(AppContext.BaseDirectory, "SnapshotOutput");
        var actualPath = Path.Combine(outputDirectory, name + ".actual.png");
        var diffPath = Path.Combine(outputDirectory, name + ".diff.png");
        Save(actual, actualPath);
        File.Delete(diffPath);

        if (!File.Exists(expectedPath))
        {
            if (Environment.GetEnvironmentVariable("CI") == "true")
            {
                Assert.Fail($"Snapshot '{expectedPath}' does not exist. Actual image: {actualPath}");
            }

            Save(actual, expectedPath);
            Console.WriteLine($"Created snapshot: {expectedPath}");
            return;
        }

        using var decoded = SKBitmap.Decode(expectedPath);
        using var expected = decoded.Copy(SKColorType.Rgba8888);
        Assert.AreEqual(expected.Info.Size, actual.Info.Size, $"Snapshot '{name}' has a different size.");

        using var diff = new SKBitmap(expected.Info);
        var count = Compare(expected, actual, diff);
        if (count > 0)
        {
            Save(diff, diffPath);
            Assert.Fail($"Snapshot '{name}' differs in {count} pixel(s). Actual: {actualPath}, diff: {diffPath}");
        }
    }

    internal static int Compare(SKBitmap expected, SKBitmap actual, SKBitmap? diff = null)
    {
        var expectedPixels = expected.Pixels;
        var actualPixels = actual.Pixels;
        if (expectedPixels.AsSpan().SequenceEqual(actualPixels))
        {
            return 0;
        }

        var diffPixels = new SKColor[expectedPixels.Length];
        var count = 0;
        for (var i = 0; i < expectedPixels.Length; i++)
        {
            if (HasNearbyColor(actualPixels, expected.Width, i, expectedPixels[i]) &&
                HasNearbyColor(expectedPixels, expected.Width, i, actualPixels[i]))
            {
                diffPixels[i] = expectedPixels[i].WithAlpha(64);
                continue;
            }

            diffPixels[i] = SKColors.Red;
            count++;
        }

        if (diff is not null)
        {
            diff.Pixels = diffPixels;
        }

        return count;
    }

    private static bool HasNearbyColor(SKColor[] pixels, int width, int index, SKColor color)
    {
        if (IsSimilar(pixels[index], color))
        {
            return true;
        }

        var x = index % width;
        var y = index / width;
        var height = pixels.Length / width;
        for (var nearbyY = Math.Max(y - 1, 0); nearbyY <= Math.Min(y + 1, height - 1); nearbyY++)
        {
            for (var nearbyX = Math.Max(x - 1, 0); nearbyX <= Math.Min(x + 1, width - 1); nearbyX++)
            {
                if (IsSimilar(pixels[(nearbyY * width) + nearbyX], color))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsSimilar(SKColor a, SKColor b) =>
        Math.Abs(a.Red - b.Red) <= ColorTolerance &&
        Math.Abs(a.Green - b.Green) <= ColorTolerance &&
        Math.Abs(a.Blue - b.Blue) <= ColorTolerance;

    private static void Save(SKBitmap bitmap, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        bitmap.Encode(stream, SKEncodedImageFormat.Png, 100);
    }
}
