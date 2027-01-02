using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class SelectionToolTest
{
    [TestMethod]
    public void MovesRectangleSelectedVertex() => EditorPage.Run(page =>
    {
        CreateTriangleAndSelectTool(page);

        page.DragLevel((0.50, 0.24), (0.56, 0.34));
        page.DragLevel((0.53, 0.29), (0.57, 0.27), (0.60, 0.22));
        page.MovePointerAway();

        page.ExpectLevelScreenshot("selection-tool-rectangle-move");
    });

    [TestMethod]
    public void MovesLassoSelectedVertex() => EditorPage.Run(page =>
    {
        CreateTriangleAndSelectTool(page);

        page.HoldShift(() => page.DragLevel((0.42, 0.52), (0.48, 0.52), (0.48, 0.60), (0.42, 0.60), (0.42, 0.52)));
        page.DragLevel((0.45, 0.56), (0.45, 0.61), (0.45, 0.66));
        page.MovePointerAway();

        page.ExpectLevelScreenshot("selection-tool-lasso-move");
    });

    [TestMethod]
    public void MovesVertexAlongLockedEdges() => EditorPage.Run(page =>
    {
        CreateTriangleAndSelectTool(page);

        page.HoldShift(() => page.DragLevel((0.53, 0.29), (0.57, 0.31), (0.62, 0.33)));
        page.MovePointerAway();

        page.ExpectLevelScreenshot("selection-tool-locked-edges-move");
    });

    private static void CreateTriangleAndSelectTool(EditorPage page)
    {
        page.CreateTriangle();
        page.ClickSelectTool();
    }
}
