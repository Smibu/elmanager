using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class ObjectToolTest
{
    [TestMethod]
    public void SwitchesObjectType() => EditorPage.Run(page =>
    {
        page.ClickObjectTool();
        page.ClickLevel(0.38, 0.36);

        page.PressSpace();
        page.ClickLevel(0.49, 0.36);

        page.PressSpace();
        page.ClickLevel(0.61, 0.36);

        page.PressSpace();
        page.ClickLevel(0.72, 0.36);

        page.MovePointerAway();
        page.ExpectLevelScreenshot("object-tool-types");
    });
}
