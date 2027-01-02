using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class SmoothenToolTest
{
    [TestMethod]
    public void SmoothsPolygon() => EditorPage.Run(page =>
    {
        page.ClickVertexTool();
        page.ClickLevelPolygon(
            (0.34, 0.36),
            (0.42, 0.24),
            (0.55, 0.27),
            (0.61, 0.47),
            (0.52, 0.62),
            (0.38, 0.56));

        page.ClickSmoothenTool();
        page.ClickLevel(0.34, 0.36);
        page.PressPlus();
        page.ClickLevel(0.68, 0.70);

        page.MovePointerAway();
        page.ExpectLevelScreenshot("smoothen-tool-polygon");
    });
}
