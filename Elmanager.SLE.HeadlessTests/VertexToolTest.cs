using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class VertexToolTest
{
    [TestMethod]
    public void CreatesTriangle() => EditorPage.Run(page =>
    {
        page.CreateTriangle();

        page.ExpectLevelScreenshot("vertex-tool-triangle");
    });

    [TestMethod]
    public void CreatesRectangle() => EditorPage.Run(page =>
    {
        page.ClickVertexTool();
        page.MoveLevelPointer(0.34, 0.22);
        page.HoldShift(() => page.ClickLevel(0.40, 0.30));
        page.MoveLevelPointer(0.50, 0.42);
        page.ClickLevel(0.55, 0.50);
        page.MovePointerAway();

        page.ExpectLevelScreenshot("vertex-tool-rectangle");
    });

    [TestMethod]
    public void AddsVerticesToExistingEdge() => EditorPage.Run(page =>
    {
        page.CreateTriangle();
        page.MoveLevelPointer(0.455, 0.29);
        page.ClickLevel(0.455, 0.29);
        page.ClickLevel(0.455, 0.20);
        page.RightClickLevel(0.47, 0.18);
        page.MovePointerAway();

        page.ExpectLevelScreenshot("vertex-tool-extended-edge");
    });
}
