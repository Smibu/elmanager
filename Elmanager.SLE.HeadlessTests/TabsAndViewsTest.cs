using Avalonia.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class TabsAndViewsTest
{
    [TestMethod]
    public void ShowsTwoLevelsSideBySide() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.E);
        page.PressCommand(Key.T);
        page.ClickEllipseTool();
        page.ClickLevel(0.75, 0.5);
        page.ClickLevel(0.80, 0.6);
        page.MovePointerAway();

        page.ExpectViews("views-two-levels", ["[New*]", "New* [New*]"]);
    });

    [TestMethod]
    public void EditsAreShownInAllViewsOfSameLevel() => EditorPage.Run(page =>
    {
        page.PressCommand(Key.E);
        page.PressCommand(Key.E, RawInputModifiers.Shift);
        page.ClickEllipseTool();
        page.ClickLevel(0.75, 0.75);
        page.ClickLevel(0.80, 0.80);
        page.MovePointerAway();

        page.ExpectViews("views-same-level", ["[New*]", "[New*]", "[New*]"]);
    });

    [TestMethod]
    public void ClosingViewRestoresSingleView() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.MovePointerAway();
        page.ExpectViews("views-closed", ["[New*]"]);

        page.PressCommand(Key.E);
        page.PressCommand(Key.T);
        page.PressCommand(Key.W);
        page.PressCommand(Key.W);
        page.MovePointerAway();

        page.ExpectViews("views-closed", ["[New*]"]);
    });

    [TestMethod]
    public void RestoresTabsAfterReload() => EditorPage.RunWithReload(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.DrawTriangle(0.55);
    }, page =>
    {
        page.MovePointerAway();
        page.ExpectViews("tabs-restored-active", ["New* [New*]"]);

        page.PressCommand(Key.Tab);
        page.ExpectViews("tabs-restored-other", ["[New*] New*"]);
    });

    [TestMethod]
    public void ClickingInactiveViewUsesTool() => EditorPage.Run(page =>
    {
        page.PressCommand(Key.E);
        page.PressCommand(Key.T);
        page.ClickEllipseTool();
        page.ClickLevel(0.25, 0.5);
        page.ClickLevel(0.30, 0.6);
        page.MovePointerAway();

        page.ExpectViews("views-activated-by-click", ["[New*]", "New* [New]"]);
    });

    [TestMethod]
    public void HoveringInactiveViewShowsToolWithoutActivatingIt() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.E);
        page.PressCommand(Key.T);
        page.ClickObjectTool();
        page.MoveLevelPointer(0.7, 0.3);
        page.MoveLevelPointer(0.25, 0.3);
        page.ExpectViews("views-hovered", ["[New*]", "New* [New]"]);

        page.MovePointerAway();
        page.ExpectViews("views-hover-ended", ["[New*]", "New* [New]"]);

        page.MoveLevelPointer(0.25, 0.3);
        page.PressCommand(Key.A);
        page.MovePointerAway();
        page.ExpectViews("views-hover-command", ["[New*]", "New* [New]"]);

        page.MoveLevelPointer(0.25, 0.3);
        page.PressSpace();
        page.ExpectViews("views-hover-tool-key", ["[New*]", "New* [New]"]);
    });

    [TestMethod]
    public void DrawingContinuesInOtherViewOfSameLevel() => EditorPage.Run(page =>
    {
        page.PressCommand(Key.E);
        page.ClickVertexTool();
        page.ClickLevel(0.75, 0.3);
        page.ClickLevel(0.85, 0.3);
        page.MoveLevelPointer(0.3, 0.6);
        page.ExpectViews("views-drawing-hovered", ["[New]", "[New]"]);

        page.ClickLevel(0.3, 0.6);
        page.RightClickLevel(0.3, 0.6);
        page.MovePointerAway();
        page.ExpectViews("views-drawing-finished", ["[New*]", "[New*]"]);
    });

    [TestMethod]
    public void KeepsUndoHistoryPerTab() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.DrawTriangle(0.55);
        page.PressCommand(Key.Tab);
        page.PressCommand(Key.Z);
        page.MovePointerAway();
        page.ExpectViews("tabs-undone", ["[New*] New*"]);

        page.PressCommand(Key.Tab);
        page.ExpectViews("tabs-not-undone", ["New* [New*]"]);
    });

    [TestMethod]
    public void ViewsHaveTheirOwnTabs() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.E);
        page.PressCommand(Key.T);
        page.PressCommand(Key.T);
        page.ClickStrip(EditorPage.LeftStripX + 20);
        page.PressCommand(Key.T);
        page.MovePointerAway();
        page.ExpectViews("tabs-per-view", ["New* [New]", "New* New [New]"]);

        page.PressCommand(Key.Tab);
        page.ExpectViews("tabs-per-view-next", ["[New*] New", "New* New [New]"]);
    });

    [TestMethod]
    public void NewLevelReplacesLevelOnlyInActiveView() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.E);
        page.PressCommand(Key.N);
        page.MovePointerAway();

        page.ExpectViews("views-new-level", ["[New*]", "[New]"]);
    });

    [TestMethod]
    public void DraggingTabMovesItToOtherView() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.PressCommand(Key.E);
        page.DragTab(EditorPage.LeftStripX + 20, 1000, 500);
        page.MovePointerAway();
        page.ExpectViews("tabs-moved", ["[New]", "New [New*]"]);

        page.StartDrag(EditorPage.RightStripX + 90, EditorPage.StripY, EditorPage.LeftStripX + 300, EditorPage.StripY);
        page.ExpectViews("tab-drop-marker-last", ["[New]", "New [New*]"]);
        page.ContinueDrag(EditorPage.RightStripX + 5, EditorPage.StripY);
        page.ExpectViews("tab-drop-marker-first", ["[New]", "New [New*]"]);
        page.Drop();
        page.MovePointerAway();
        page.ExpectViews("tabs-reordered", ["[New]", "[New*] New"]);

        page.DragTab(EditorPage.RightStripX + 20, EditorPage.LeftStripX + 300, EditorPage.StripY);
        page.DragTab(EditorPage.RightStripX + 20, EditorPage.LeftStripX + 300, EditorPage.StripY);
        page.MovePointerAway();
        page.ExpectViews("tabs-moved-back", ["[New] New*"]);
    });

    [TestMethod]
    public void ClicksSelectAndCloseTabs() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.ClickStrip(EditorPage.LeftStripX + 20);
        page.MovePointerAway();
        page.ExpectViews("tabs-clicked", ["[New*] New"]);

        page.ClickStrip(EditorPage.LeftStripX + 142);
        page.MovePointerAway();
        page.ExpectViews("tabs-closed", ["[New*]"]);
    });

    [TestMethod]
    public void RestoresLayoutAfterReload() => EditorPage.RunWithReload(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.E);
        page.PressCommand(Key.T);
        page.PressCommand(Key.E, RawInputModifiers.Shift);
        page.PressCommand(Key.T);
        page.PressCommand(Key.Tab);
        page.PressKey(Key.F8);
        page.PressKey(Key.F8);
        page.StartDrag(782, 500, 600, 500);
        page.Drop();
    }, page =>
    {
        page.MovePointerAway();
        page.ExpectViews("layout-restored", ["[New*]", "New* [New]", "[New] New"]);
    });

    [TestMethod]
    public void DropMarkerIsHiddenWhenTabIsNotInserted() => EditorPage.Run(page =>
    {
        page.PressCommand(Key.E);
        page.PressCommand(Key.T);
        page.StartDrag(EditorPage.RightStripX + 90, EditorPage.StripY, EditorPage.RightStripX + 300, EditorPage.StripY);
        page.ExpectViews("tab-drop-same-position", ["[New]", "New [New]"]);
        page.Drop();

        page.StartDrag(EditorPage.RightStripX + 20, EditorPage.StripY, EditorPage.LeftStripX + 300, EditorPage.StripY);
        page.ExpectViews("tab-drop-existing", ["[New]", "[New] New"]);
        page.Drop();
        page.MovePointerAway();
        page.ExpectViews("tab-dropped-existing", ["[New]", "[New]"]);
    });

    [TestMethod]
    public void DraggingTabToEdgeCreatesView() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.StartDrag(EditorPage.LeftStripX + 20, EditorPage.StripY, 1400, 500);
        page.ExpectViews("tab-drop-highlight", ["[New*] New"]);

        page.Drop();
        page.MovePointerAway();
        page.ExpectViews("tab-dropped-right", ["[New]", "[New*]"]);

        page.DragTab(EditorPage.RightStripX + 20, 450, 190);
        page.MovePointerAway();
        page.ExpectViews("tab-dropped-top", ["[New*]", "[New]"]);

        page.DragTab(EditorPage.LeftStripX + 20, 780, 480);
        page.MovePointerAway();
        page.ExpectViews("tab-dropped-top", ["[New*]", "[New]"]);
    });

    [TestMethod]
    public void ArrowKeysSelectTabs() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.ClickStrip(EditorPage.LeftStripX + 100);
        page.PressKey(Key.Tab, RawInputModifiers.Shift);
        page.PressKey(Key.Left);
        page.MovePointerAway();

        page.ExpectViews("tabs-arrow-key", ["[New*] New"]);
    });

    [TestMethod]
    public void ContextMenuClosesOtherTabs() => EditorPage.Run(page =>
    {
        page.PressCommand(Key.T);
        page.PressCommand(Key.T);
        page.OpenTabMenu(EditorPage.LeftStripX + 90);
        page.ExpectMenuItems("Close", "Close others", "Close tabs to the right", "Split right", "Split down");

        page.ClickMenuItem("Close tabs to the right");
        page.MovePointerAway();
        page.ExpectViews("tab-menu-closed-right", ["New [New]"]);

        page.OpenTabMenu(EditorPage.LeftStripX + 20);
        page.ClickMenuItem("Close others");
        page.MovePointerAway();
        page.ExpectViews("tab-menu-closed-others", ["[New]"]);
    });

    [TestMethod]
    public void ContextMenuSplitsInactiveTab() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.OpenTabMenu(EditorPage.LeftStripX + 20);
        page.ClickMenuItem("Split right");
        page.MovePointerAway();

        page.ExpectViews("tab-menu-split", ["New* [New]", "[New*]"]);
    });

    [TestMethod]
    public void ClosingOtherTabsAsksAboutUnsavedChanges() => EditorPage.Run(page =>
    {
        page.DrawTriangle(0.35);
        page.PressCommand(Key.T);
        page.OpenTabMenu(EditorPage.LeftStripX + 100);
        page.ClickMenuItem("Close others");
        page.ExpectText("Level has unsaved changes. Do you want to save them?");
        page.ClickButton("Cancel");
        page.MovePointerAway();
        page.ExpectViews("tab-menu-unsaved-canceled", ["[New*] New"]);

        page.OpenTabMenu(EditorPage.LeftStripX + 100);
        page.ClickMenuItem("Close others");
        page.ExpectText("Level has unsaved changes. Do you want to save them?");
        page.ClickButton("No");
        page.MovePointerAway();
        page.ExpectViews("tab-menu-unsaved-discarded", ["[New]"]);
    });

    [TestMethod]
    public void PlusButtonAddsTab() => EditorPage.Run(page =>
    {
        page.PressCommand(Key.T);
        page.ClickStrip(EditorPage.LeftStripX + 160);
        page.MovePointerAway();

        page.ExpectViews("tabs-plus-clicked", ["New New [New]"]);
    });
}
