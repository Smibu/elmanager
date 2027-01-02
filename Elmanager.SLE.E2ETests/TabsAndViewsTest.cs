using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.E2ETests;

[TestClass]
public class TabsAndViewsTest : SleTest
{
    [TestMethod]
    public async Task KeepsSavedFileAfterReload()
    {
        await Page.AddInitScriptAsync("""
            globalThis.showSaveFilePicker = async () => {
                const root = await navigator.storage.getDirectory();
                return await root.getFileHandle("saved.lev", { create: true });
            };
            """);
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await PressAndWait("Control+Tab");
        await PressAndWait("ControlOrMeta+S");
        await Page.WaitForTimeoutAsync(1000);
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-saved-file");

        await Page.OpenAndWaitForFirstRender();
        await ClickVertexTool();
        await MovePointerAway();
        await Page.WaitForTimeoutAsync(500);
        await ExpectPageScreenshot("tabs-saved-file-restored");
    }

    private async Task DrawTriangle(double x)
    {
        await ClickVertexTool();
        await ClickLevelPolygon((x, 0.3), (x + 0.1, 0.3), (x + 0.05, 0.6));
    }

    private Task ExpectPageScreenshot(string name) =>
        Page.ExpectScreenshotAsync(name, new ToMatchScreenshotOptions { MaxDiffPixels = 2 });

    private async Task PressAndWait(string key)
    {
        await Page.Keyboard.PressAsync(key);
        await Page.WaitForTimeoutAsync(500);
    }
}
