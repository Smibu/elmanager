using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.E2ETests;

[TestClass]
public class TabsAndViewsTest : SleTest
{
    private const float LeftStripX = 125;
    private const float RightStripX = 785;
    private const float StripY = 152;

    [TestMethod]
    public async Task ShowsTwoLevelsSideBySide()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+T");
        await ClickEllipseTool();
        await ClickLevelViewport(0.75, 0.5);
        await ClickLevelViewport(0.80, 0.6);
        await MovePointerAway();

        await ExpectPageScreenshot("views-two-levels");
    }

    [TestMethod]
    public async Task EditsAreShownInAllViewsOfSameLevel()
    {
        await Page.OpenAndWaitForFirstRender();
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+Shift+E");
        await ClickEllipseTool();
        await ClickLevelViewport(0.75, 0.75);
        await ClickLevelViewport(0.80, 0.80);
        await MovePointerAway();

        await ExpectPageScreenshot("views-same-level");
    }

    [TestMethod]
    public async Task ClosingViewRestoresSingleView()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await MovePointerAway();
        await ExpectLevelViewportScreenshotAsync("views-closed");

        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+T");
        await PressAndWait("ControlOrMeta+W");
        await PressAndWait("ControlOrMeta+W");
        await MovePointerAway();

        await ExpectLevelViewportScreenshotAsync("views-closed");
    }

    [TestMethod]
    public async Task RestoresTabsAfterReload()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await DrawTriangle(0.55);
        await Page.WaitForTimeoutAsync(500);
        await Page.OpenAndWaitForFirstRender();
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-restored-active");

        await PressAndWait("Control+Tab");
        await ExpectPageScreenshot("tabs-restored-other");
    }

    [TestMethod]
    public async Task ClickingInactiveViewUsesTool()
    {
        await Page.OpenAndWaitForFirstRender();
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+T");
        await ClickEllipseTool();
        await ClickLevelViewport(0.25, 0.5);
        await ClickLevelViewport(0.30, 0.6);
        await MovePointerAway();

        await ExpectPageScreenshot("views-activated-by-click");
    }

    [TestMethod]
    public async Task HoveringInactiveViewShowsToolWithoutActivatingIt()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+T");
        await ClickObjectTool();
        await MoveLevelViewportPointer(0.7, 0.3);
        await MoveLevelViewportPointer(0.25, 0.3);
        await Page.WaitForTimeoutAsync(300);
        await ExpectPageScreenshot("views-hovered");

        await MovePointerAway();
        await Page.WaitForTimeoutAsync(300);
        await ExpectPageScreenshot("views-hover-ended");

        await MoveLevelViewportPointer(0.25, 0.3);
        await PressAndWait("ControlOrMeta+A");
        await MovePointerAway();
        await ExpectPageScreenshot("views-hover-command");

        await MoveLevelViewportPointer(0.25, 0.3);
        await PressAndWait("Space");
        await ExpectPageScreenshot("views-hover-tool-key");
    }

    [TestMethod]
    public async Task DrawingContinuesInOtherViewOfSameLevel()
    {
        await Page.OpenAndWaitForFirstRender();
        await PressAndWait("ControlOrMeta+E");
        await ClickVertexTool();
        await ClickLevelViewport(0.75, 0.3);
        await ClickLevelViewport(0.85, 0.3);
        await MoveLevelViewportPointer(0.3, 0.6);
        await Page.WaitForTimeoutAsync(300);
        await ExpectPageScreenshot("views-drawing-hovered");

        await ClickLevelViewport(0.3, 0.6);
        await RightClickLevelViewport(0.3, 0.6);
        await MovePointerAway();
        await ExpectPageScreenshot("views-drawing-finished");
    }

    [TestMethod]
    public async Task KeepsUndoHistoryPerTab()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await DrawTriangle(0.55);
        await PressAndWait("Control+Tab");
        await PressAndWait("ControlOrMeta+Z");
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-undone");

        await PressAndWait("Control+Tab");
        await ExpectPageScreenshot("tabs-not-undone");
    }

    [TestMethod]
    public async Task ViewsHaveTheirOwnTabs()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+T");
        await PressAndWait("ControlOrMeta+T");
        await ClickStrip(LeftStripX + 20);
        await PressAndWait("ControlOrMeta+T");
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-per-view");

        await PressAndWait("Control+Tab");
        await ExpectPageScreenshot("tabs-per-view-next");
    }

    [TestMethod]
    public async Task NewLevelReplacesLevelOnlyInActiveView()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+N");
        await MovePointerAway();

        await ExpectPageScreenshot("views-new-level");
    }

    [TestMethod]
    public async Task DraggingTabMovesItToOtherView()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await PressAndWait("ControlOrMeta+E");
        await DragStripTab(LeftStripX + 20, 1000, 500);
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-moved");

        await StartStripDrag(RightStripX + 90, LeftStripX + 300, StripY);
        await ExpectPageScreenshot("tab-drop-marker-last");
        await Page.Mouse.MoveAsync(RightStripX + 5, StripY);
        await Page.WaitForTimeoutAsync(300);
        await ExpectPageScreenshot("tab-drop-marker-first");
        await Drop();
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-reordered");

        await DragStripTab(RightStripX + 20, LeftStripX + 300, StripY);
        await DragStripTab(RightStripX + 20, LeftStripX + 300, StripY);
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-moved-back");
    }

    [TestMethod]
    public async Task ClicksSelectAndCloseTabs()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await ClickStrip(LeftStripX + 20);
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-clicked");

        await ClickStrip(LeftStripX + 142);
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-closed");
    }

    [TestMethod]
    public async Task RestoresLayoutAfterReload()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+T");
        await PressAndWait("ControlOrMeta+Shift+E");
        await PressAndWait("ControlOrMeta+T");
        await PressAndWait("Control+Tab");
        await PressAndWait("F8");
        await PressAndWait("F8");
        await Page.Mouse.MoveAsync(782, 500);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(600, 500, new MouseMoveOptions { Steps = 5 });
        await Page.Mouse.UpAsync();
        await Page.WaitForTimeoutAsync(500);

        await Page.OpenAndWaitForFirstRender();
        await MovePointerAway();
        await ExpectPageScreenshot("layout-restored");
    }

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

    [TestMethod]
    public async Task DropMarkerIsHiddenWhenTabIsNotInserted()
    {
        await Page.OpenAndWaitForFirstRender();
        await PressAndWait("ControlOrMeta+E");
        await PressAndWait("ControlOrMeta+T");
        await StartStripDrag(RightStripX + 90, RightStripX + 300, StripY);
        await ExpectPageScreenshot("tab-drop-same-position");
        await Drop();

        await StartStripDrag(RightStripX + 20, LeftStripX + 300, StripY);
        await ExpectPageScreenshot("tab-drop-existing");
        await Drop();
        await MovePointerAway();
        await ExpectPageScreenshot("tab-dropped-existing");
    }

    [TestMethod]
    public async Task DraggingTabToEdgeCreatesView()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await StartStripDrag(LeftStripX + 20, 1400, 500);
        await ExpectPageScreenshot("tab-drop-highlight");

        await Drop();
        await MovePointerAway();
        await ExpectPageScreenshot("tab-dropped-right");

        await DragStripTab(RightStripX + 20, 450, 190);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-dropped-top");

        await DragStripTab(LeftStripX + 20, 780, 480);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-dropped-top");
    }

    [TestMethod]
    public async Task ArrowKeysSelectTabs()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await ClickStrip(LeftStripX + 100);
        await PressAndWait("Shift+Tab");
        await PressAndWait("ArrowLeft");
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-arrow-key");
    }

    [TestMethod]
    public async Task ContextMenuClosesOtherTabs()
    {
        await Page.OpenAndWaitForFirstRender();
        await PressAndWait("ControlOrMeta+T");
        await PressAndWait("ControlOrMeta+T");
        await OpenTabMenu(LeftStripX + 90);
        await ExpectPageScreenshot("tab-menu");

        await PressMenuItem(3);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-menu-closed-right");

        await OpenTabMenu(LeftStripX + 20);
        await PressMenuItem(2);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-menu-closed-others");
    }

    [TestMethod]
    public async Task ContextMenuSplitsInactiveTab()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await OpenTabMenu(LeftStripX + 20);
        await PressMenuItem(4);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-menu-split");
    }

    [TestMethod]
    public async Task ClosingOtherTabsAsksAboutUnsavedChanges()
    {
        await Page.OpenAndWaitForFirstRender();
        await DrawTriangle(0.35);
        await PressAndWait("ControlOrMeta+T");
        await OpenTabMenu(LeftStripX + 100);
        await PressMenuItem(2);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-menu-unsaved");

        await Page.Mouse.ClickAsync(610, 475);
        await Page.WaitForTimeoutAsync(500);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-menu-unsaved-canceled");

        await OpenTabMenu(LeftStripX + 100);
        await PressMenuItem(2);
        await Page.Mouse.ClickAsync(785, 475);
        await Page.WaitForTimeoutAsync(500);
        await MovePointerAway();
        await ExpectPageScreenshot("tab-menu-unsaved-discarded");
    }

    [TestMethod]
    public async Task PlusButtonAddsTab()
    {
        await Page.OpenAndWaitForFirstRender();
        await PressAndWait("ControlOrMeta+T");
        await ClickStrip(LeftStripX + 160);
        await MovePointerAway();
        await ExpectPageScreenshot("tabs-plus-clicked");
    }

    private async Task OpenTabMenu(float x)
    {
        await Page.Mouse.ClickAsync(x, StripY, new MouseClickOptions { Button = MouseButton.Right });
        await Page.WaitForTimeoutAsync(500);
    }

    private async Task PressMenuItem(int number)
    {
        for (var i = 0; i < number; i++)
        {
            await Page.Keyboard.PressAsync("ArrowDown");
        }

        await PressAndWait("Enter");
    }

    private async Task ClickStrip(float x)
    {
        await Page.Mouse.ClickAsync(x, StripY);
        await Page.WaitForTimeoutAsync(500);
    }

    private async Task DragStripTab(float fromX, float toX, float toY)
    {
        await StartStripDrag(fromX, toX, toY);
        await Drop();
    }

    private async Task StartStripDrag(float fromX, float toX, float toY)
    {
        await Page.Mouse.MoveAsync(fromX, StripY);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(toX, toY, new MouseMoveOptions { Steps = 5 });
        await Page.WaitForTimeoutAsync(300);
    }

    private async Task Drop()
    {
        await Page.Mouse.UpAsync();
        await Page.WaitForTimeoutAsync(500);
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
