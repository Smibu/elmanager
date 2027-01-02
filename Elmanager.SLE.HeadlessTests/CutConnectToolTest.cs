using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class CutConnectToolTest
{
    [TestMethod]
    public void ConnectsPolygons() => EditorPage.Run(page =>
    {
        page.ClickVertexTool();
        page.ClickLevelPolygon(
            (0.33, 0.32),
            (0.43, 0.32),
            (0.43, 0.56),
            (0.33, 0.56));
        page.ClickLevelPolygon(
            (0.53, 0.32),
            (0.64, 0.32),
            (0.64, 0.56),
            (0.53, 0.56));

        page.ClickCutConnectTool();
        page.ClickLevel(0.38, 0.44);
        page.ClickLevel(0.58, 0.44);

        page.MovePointerAway();
        page.ExpectLevelScreenshot("cut-connect-tool-connected-polygons");
    });

    [TestMethod]
    public void CutsPolygon() => EditorPage.Run(page =>
    {
        page.ClickVertexTool();
        page.ClickLevelPolygon(
            (0.34, 0.29),
            (0.61, 0.29),
            (0.61, 0.59),
            (0.34, 0.59));

        page.ClickCutConnectTool();
        page.ClickLevel(0.47, 0.22);
        page.ClickLevel(0.47, 0.66);

        page.MovePointerAway();
        page.ExpectLevelScreenshot("cut-connect-tool-cut-polygon");
    });
}
