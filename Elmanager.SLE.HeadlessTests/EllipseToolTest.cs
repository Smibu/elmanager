using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class EllipseToolTest
{
    [TestMethod]
    public void CreatesEllipseWithAdjustedSides() => EditorPage.Run(page =>
    {
        page.ClickEllipseTool();
        page.ClickLevel(0.45, 0.40);
        page.MoveLevelPointer(0.61, 0.59);
        page.PressPlus();
        page.PressPlus();
        page.PressPlus();
        page.PressMinus();
        page.ClickLevel(0.61, 0.59);

        page.ExpectLevelScreenshot("ellipse-tool-adjusted-sides");
    });
}
