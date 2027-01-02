using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class PolyOpToolTest
{
    [TestMethod]
    public void UnitesOverlappingPolygons() => EditorPage.Run(page =>
    {
        page.ClickVertexTool();
        page.ClickLevelPolygon(
            (0.34, 0.32),
            (0.49, 0.32),
            (0.49, 0.56),
            (0.34, 0.56));
        page.ClickLevelPolygon(
            (0.44, 0.22),
            (0.59, 0.22),
            (0.59, 0.47),
            (0.44, 0.47));

        page.ClickPolyOpTool();
        page.ClickLevel(0.34, 0.32);
        page.ClickLevel(0.59, 0.22);

        page.MovePointerAway();
        page.ExpectLevelScreenshot("poly-op-tool-union");
    });
}
