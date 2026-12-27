using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.E2ETests;

[TestClass]
public class TextToolTest : SleTest
{
    [TestMethod]
    public async Task CreatesTextPolygons()
    {
        await Page.OpenAndWaitForFirstRender();

        await ClickTextTool();
        await Page.RunAndWaitForTextDialog(() => ClickLevelViewport(0.45, 0.40));
        await Page.Keyboard.PressAsync("ControlOrMeta+A");
        await Page.Keyboard.TypeAsync("First line");
        await Page.Keyboard.PressAsync("Enter");
        await Page.Keyboard.TypeAsync("Second line");

        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("ControlOrMeta+A");
        await Page.RunAndWaitForTextFont("Roboto Regular", async () =>
        {
            await Page.Keyboard.TypeAsync("Roboto");
            await Page.Keyboard.PressAsync("Enter");
        });

        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("ControlOrMeta+A");
        await Page.Keyboard.TypeAsync("24");
        await Page.Keyboard.PressAsync("Enter");

        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("Tab");
        await Page.RunAndWaitForTextFont("Roboto Bold", () => Page.Keyboard.PressAsync("ArrowDown"));

        await Page.Keyboard.PressAsync("Tab");
        for (var i = 0; i < 5; i++)
        {
            await Page.Keyboard.PressAsync("ArrowRight");
        }

        await Page.Keyboard.PressAsync("Tab");
        for (var i = 0; i < 10; i++)
        {
            await Page.Keyboard.PressAsync("PageUp");
        }

        await Page.Keyboard.PressAsync("ControlOrMeta+Enter");

        await ClickSelectTool();
        await ClickLevelViewport(0.68, 0.76);
        await MovePointerAway();
        await ExpectLevelViewportScreenshotAsync("text-tool-polygons");
    }
}
