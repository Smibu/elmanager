using Avalonia.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class ViewportTest
{
    [TestMethod]
    public void PansWithMiddleButtonDrag() => EditorPage.Run(page =>
    {
        page.CreateTriangle();

        page.DragLevel(MouseButton.Middle,
            (0.60, 0.60),
            (0.55, 0.55),
            (0.48, 0.50));
        page.MovePointerAway();

        page.ExpectLevelScreenshot("viewport-middle-drag-pan");
    });
}
