using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.E2ETests;

[TestClass]
public class ShortcutTest : SleTest
{
    [TestMethod]
    public async Task UsesConfiguredShortcutsAfterReload()
    {
        await Page.OpenAndWaitForFirstRender();

        await AssignShortcut("Tools ellipse", "K");
        await AssignShortcut("Increase number of sides", "J");
        await Page.OpenAndWaitForFirstRender();

        await Page.Keyboard.PressAsync("K");
        await ClickLevelViewport(0.45, 0.45);
        await MoveLevelViewportPointer(0.55, 0.60);
        await Page.Keyboard.PressAsync("J");
        await Page.Keyboard.PressAsync("J");
        await ClickLevelViewport(0.55, 0.60);

        await MovePointerAway();
        await ExpectLevelViewportScreenshotAsync("configured-shortcuts");
    }
}
