using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public class VertexToolTest
{
    [TestMethod]
    public void CreatesTriangle() => RunInEditor(page =>
    {
        CreateTriangle(page);

        page.ExpectLevelScreenshot("vertex-tool-triangle");
    });

    [TestMethod]
    public void CreatesRectangle() => RunInEditor(page =>
    {
        page.ClickVertexTool();
        page.MoveLevelPointer(0.34, 0.22);
        page.HoldShift(() => page.ClickLevel(0.40, 0.30));
        page.MoveLevelPointer(0.50, 0.42);
        page.ClickLevel(0.55, 0.50);
        page.MovePointerAway();

        page.ExpectLevelScreenshot("vertex-tool-rectangle");
    });

    [TestMethod]
    public void AddsVerticesToExistingEdge() => RunInEditor(page =>
    {
        CreateTriangle(page);
        page.MoveLevelPointer(0.455, 0.29);
        page.ClickLevel(0.455, 0.29);
        page.ClickLevel(0.455, 0.20);
        page.RightClickLevel(0.47, 0.18);
        page.MovePointerAway();

        page.ExpectLevelScreenshot("vertex-tool-extended-edge");
    });

    private static void CreateTriangle(EditorPage page)
    {
        page.ClickVertexTool();
        page.MoveLevelPointer(0.34, 0.22);
        page.ClickLevel(0.38, 0.29);
        page.ClickLevel(0.53, 0.29);
        page.ClickLevel(0.45, 0.56);
        page.RightClickLevel(0.47, 0.59);
    }

    private static void RunInEditor(Action<EditorPage> action) => HeadlessApp.Run(() =>
    {
        using var page = EditorPage.Open();
        action(page);
    });
}
