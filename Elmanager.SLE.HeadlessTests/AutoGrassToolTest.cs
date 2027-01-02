using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class AutoGrassToolTest
{
    [TestMethod]
    public void AddsVisibleGrassEdges() => EditorPage.Run(page =>
    {
        page.ClickVertexTool();
        page.ClickLevelPolygon(
            (0.33, 0.56),
            (0.36, 0.36),
            (0.44, 0.28),
            (0.55, 0.31),
            (0.61, 0.41),
            (0.60, 0.59));

        page.ClickAutoGrassTool();
        page.ClickLevel(0.33, 0.56);
        page.PressPlus();
        page.ClickLevel(0.68, 0.70);

        page.MovePointerAway();
        page.ExpectLevelScreenshot("auto-grass-tool-visible-edges");
    });
}
