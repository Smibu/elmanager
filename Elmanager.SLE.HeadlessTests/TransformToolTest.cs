using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class TransformToolTest
{
    [TestMethod]
    public void ScalesAndRotatesFromCorner() => EditorPage.Run(page =>
    {
        StartTransformingTriangle(page);

        page.DragLevel((0.53, 0.29), (0.56, 0.26), (0.58, 0.22));
        page.MovePointerAway();

        page.ExpectLevelScreenshot("transform-tool-corner");
    });

    [TestMethod]
    public void StretchesFromEdgeMidpoint() => EditorPage.Run(page =>
    {
        StartTransformingTriangle(page);

        page.DragLevel((0.53, 0.425), (0.57, 0.43), (0.60, 0.44));
        page.MovePointerAway();

        page.ExpectLevelScreenshot("transform-tool-edge-midpoint");
    });

    [TestMethod]
    public void MovesFromCenter() => EditorPage.Run(page =>
    {
        StartTransformingTriangle(page);

        page.DragLevel((0.455, 0.425), (0.48, 0.45), (0.50, 0.47));
        page.MovePointerAway();

        page.ExpectLevelScreenshot("transform-tool-center");
    });

    private static void StartTransformingTriangle(EditorPage page)
    {
        page.CreateTriangle();
        page.ClickSelectTool();
        page.DragLevel((0.34, 0.24), (0.57, 0.61));
        page.PressSpace();
    }
}
