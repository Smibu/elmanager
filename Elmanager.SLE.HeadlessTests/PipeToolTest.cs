using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class PipeToolTest
{
    [TestMethod]
    public void CreatesPipeWithApples() => EditorPage.Run(page =>
    {
        page.ClickPipeTool();
        page.ClickLevel(0.34, 0.36);
        page.PressSpace();
        page.ClickLevel(0.44, 0.27);
        page.ClickLevel(0.55, 0.35);
        page.ClickLevel(0.52, 0.52);
        page.ClickLevel(0.40, 0.56);
        page.RightClickLevel(0.36, 0.48);

        page.ExpectLevelScreenshot("pipe-tool-with-apples");
    });
}
