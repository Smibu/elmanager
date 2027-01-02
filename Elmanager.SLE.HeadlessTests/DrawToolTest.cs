using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class DrawToolTest
{
    [TestMethod]
    public void CreatesFreehandPolygon() => EditorPage.Run(page =>
    {
        page.ClickDrawTool();
        page.DragLevel(
            (0.38, 0.36),
            (0.42, 0.27),
            (0.48, 0.32),
            (0.53, 0.25),
            (0.58, 0.37),
            (0.52, 0.47),
            (0.55, 0.59),
            (0.47, 0.52),
            (0.41, 0.60),
            (0.42, 0.47),
            (0.36, 0.43),
            (0.38, 0.36));

        page.ExpectLevelScreenshot("draw-tool-freehand-polygon");
    });
}
