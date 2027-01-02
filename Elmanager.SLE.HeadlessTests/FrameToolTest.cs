using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class FrameToolTest
{
    [TestMethod]
    public void CreatesAdjustedInwardFrame() => EditorPage.Run(page =>
    {
        page.ClickVertexTool();
        page.ClickLevelPolygon(
            (0.36, 0.29),
            (0.53, 0.25),
            (0.60, 0.45),
            (0.49, 0.62),
            (0.34, 0.52));

        page.ClickFrameTool();
        page.ClickLevel(0.36, 0.29);
        page.PressPlus();
        page.PressSpace();
        page.ClickLevel(0.68, 0.70);

        page.MovePointerAway();
        page.ExpectLevelScreenshot("frame-tool-inward");
    });
}
