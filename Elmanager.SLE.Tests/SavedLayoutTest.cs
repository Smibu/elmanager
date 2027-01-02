using System.Text.Json;
using Elmanager.LevelEditor;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.Tests;

[TestClass]
public class SavedLayoutTest
{
    private static readonly SavedLayout Layout = Split(
        View(0, 1),
        Split(View(1), View(2, 2, 0)));

    [TestMethod]
    public void KeepsOnlyAvailableTabs()
    {
        var expected = Split(View(0), View(2, 0));

        AssertSame(expected, Layout.KeepTabs(tab => tab != 1));
    }

    [TestMethod]
    public void RemovesLayoutWithoutAvailableTabs()
    {
        Assert.IsNull(Layout.KeepTabs(_ => false));
        Assert.IsNull(new SavedLayout(null, null).KeepTabs(_ => true));
    }

    [TestMethod]
    public void SettingsRoundTripKeepsLayout()
    {
        var json = new LevelEditorSettings { Layout = Layout }.ToJson();

        using var document = JsonDocument.Parse(json);
        AssertSame(Layout, document.RootElement.GetProperty("Layout").Deserialize<SavedLayout>());
    }

    private static SavedLayout View(params int[] tabs) => new(new SavedView([.. tabs], tabs[0], false), null);

    private static SavedLayout Split(SavedLayout first, SavedLayout second) =>
        new(null, new SavedSplit(true, 0.3, first, second));

    private static void AssertSame(SavedLayout expected, SavedLayout? actual) =>
        Assert.AreEqual(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(actual));
}
