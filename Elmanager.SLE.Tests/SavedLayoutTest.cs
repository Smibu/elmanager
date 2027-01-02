using System.Text.Json;
using Elmanager.LevelEditor;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.Tests;

[TestClass]
public class SavedLayoutTest
{
    private static readonly SavedLayout Layout = new(Split(View(0, 1), Split(View(1), View(2, 2, 0))), 2);

    [TestMethod]
    public void KeepsOnlyAvailableTabs()
    {
        var expected = new SavedLayout(Split(View(0), View(2, 0)), 1);

        AssertSame(expected, Layout.KeepTabs(tab => tab != 1));
    }

    [TestMethod]
    public void SelectsFirstTabWhenSelectedTabIsUnavailable()
    {
        var layout = new SavedLayout(View(0, 1, 2), 0);

        AssertSame(new SavedLayout(View(1, 2), 0), layout.KeepTabs(tab => tab != 0));
    }

    [TestMethod]
    public void ActivatesExistingViewWhenActiveViewIsRemoved() =>
        AssertSame(new SavedLayout(Split(View(1), View(1)), 1), Layout.KeepTabs(tab => tab == 1));

    [TestMethod]
    public void RemovesLayoutWithoutAvailableTabs() => Assert.IsNull(Layout.KeepTabs(_ => false));

    [TestMethod]
    public void SettingsRoundTripKeepsSession()
    {
        var session = new SavedSession([new OpenTab(null, LevSaveState.New, "a.lev")], Layout);
        var json = new LevelEditorSettings { Session = session }.ToJson();

        var loaded = LevelEditorSettings.FromJson(json).Session;

        Assert.IsNotNull(loaded);
        CollectionAssert.AreEqual(session.Tabs, loaded.Tabs);
        AssertSame(Layout, loaded.Layout);
    }

    private static SavedNode View(params int[] tabs) => new SavedNode.View([.. tabs], tabs[0]);

    private static SavedNode Split(SavedNode first, SavedNode second) =>
        new SavedNode.Split(true, 0.3, first, second);

    private static void AssertSame(SavedLayout expected, SavedLayout? actual) =>
        Assert.AreEqual(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(actual));
}
