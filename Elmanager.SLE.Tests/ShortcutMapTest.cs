using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using Elmanager.LevelEditor.Tools;
using Elmanager.SLE.Shortcuts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.Tests;

[TestClass]
public class ShortcutMapTest
{
    private static readonly ShortcutDefinition New = ShortcutCatalog.Get(EditorCommand.NewLevel);
    private static readonly ShortcutDefinition Rename = ShortcutCatalog.Get(EditorCommand.RenameLevel);
    private static readonly KeyGesture CtrlN = new(Key.N, KeyModifiers.Control);
    private static readonly KeyGesture CtrlR = new(Key.R, KeyModifiers.Control);

    [TestMethod]
    public void CatalogCoversEveryActionWithUniqueIds()
    {
        CollectionAssert.AreEquivalent(
            Enum.GetNames<EditorCommand>().Concat(Enum.GetNames<ToolAction>()).ToList(),
            ShortcutCatalog.All.Select(d => d.Id).ToList());
        CollectionAssert.AllItemsAreUnique(ShortcutCatalog.All.Select(d => d.Id).ToList());
    }

    [TestMethod]
    public void DefaultShortcutsDoNotConflict()
    {
        var map = new ShortcutMap([]);

        foreach (var definition in ShortcutCatalog.All)
        {
            Assert.AreEqual(definition.DefaultGesture, map.GetGesture(definition), definition.Id);
        }
    }

    [TestMethod]
    public void PersistsOnlyChangedShortcuts()
    {
        var overrides = new Dictionary<string, string>();
        var map = new ShortcutMap(overrides);

        map.Assign(New, CtrlR);
        Assert.AreEqual("Ctrl+R", overrides["NewLevel"]);
        Assert.AreEqual(CtrlR, new ShortcutMap(overrides).GetGesture(New));

        map.Assign(New, CtrlN);
        Assert.IsEmpty(overrides);
    }

    [TestMethod]
    public void ClearedShortcutStaysCleared()
    {
        var overrides = new Dictionary<string, string>();

        new ShortcutMap(overrides).Clear(New);

        Assert.IsNull(new ShortcutMap(overrides).GetGesture(New));
    }

    [TestMethod]
    public void RejectsShortcutUsedByAnotherAction()
    {
        var map = new ShortcutMap([]);

        Assert.AreEqual(New, map.FindConflict(Rename, CtrlN));
        Assert.ThrowsExactly<ArgumentException>(() => map.Assign(Rename, CtrlN));
    }

    [TestMethod]
    public void ToolActionsConflictOnlyWithinToolAndWithGlobalCommands()
    {
        var map = new ShortcutMap([]);
        var space = new KeyGesture(Key.Space);

        Assert.IsNull(map.FindConflict(ShortcutCatalog.Get(ToolAction.DrawIncreaseThreshold), space));
        Assert.IsNotNull(map.FindConflict(ShortcutCatalog.Get(ToolAction.PipeIncreaseRadius), space));
        Assert.IsNotNull(map.FindConflict(Rename, space));
    }

    [TestMethod]
    public void CustomShortcutWinsOverConflictingDefault()
    {
        var map = new ShortcutMap(new Dictionary<string, string> { ["RenameLevel"] = "Ctrl+N" });

        Assert.AreEqual(CtrlN, map.GetGesture(Rename));
        Assert.IsNull(map.GetGesture(New));
    }

    [TestMethod]
    public void IgnoresUnknownAndInvalidSettings()
    {
        var map = new ShortcutMap(new Dictionary<string, string>
        {
            ["DoesNotExist"] = "Ctrl+Q",
            ["NewLevel"] = "garbage",
            ["OpenLevel"] = "Escape",
            ["SaveLevel"] = null!
        });

        Assert.IsNull(map.GetGesture(New));
        Assert.IsNull(map.GetGesture(ShortcutCatalog.Get(EditorCommand.OpenLevel)));
        Assert.IsNull(map.GetGesture(ShortcutCatalog.Get(EditorCommand.SaveLevel)));
    }

    [TestMethod]
    [DataRow(Key.OemPlus, KeyModifiers.None, ToolAction.PipeIncreaseRadius)]
    [DataRow(Key.Add, KeyModifiers.None, ToolAction.PipeIncreaseRadius)]
    [DataRow(Key.OemPlus, KeyModifiers.Shift, ToolAction.PipeIncreaseRadius)]
    [DataRow(Key.OemPlus, KeyModifiers.Control, ToolAction.PipeIncreaseApples)]
    [DataRow(Key.OemPlus, KeyModifiers.Control | KeyModifiers.Shift, ToolAction.PipeIncreaseApples)]
    [DataRow(Key.D1, KeyModifiers.None, null)]
    public void FindsMostSpecificToolAction(Key key, KeyModifiers modifiers, ToolAction? expected)
    {
        Assert.AreEqual(expected, new ShortcutMap([]).FindToolAction(typeof(PipeTool), key, modifiers));
    }

    [TestMethod]
    [DataRow(Key.S, KeyModifiers.None, true)]
    [DataRow(Key.Enter, KeyModifiers.None, true)]
    [DataRow(Key.C, KeyModifiers.Control, true)]
    [DataRow(Key.D2, KeyModifiers.Control | KeyModifiers.Alt, true)]
    [DataRow(Key.S, KeyModifiers.Control, false)]
    [DataRow(Key.F5, KeyModifiers.None, false)]
    public void RecognizesTextEditingGestures(Key key, KeyModifiers modifiers, bool expected)
    {
        Assert.AreEqual(expected, ShortcutGestures.IsTextEditingGesture(key, modifiers));
    }
}
