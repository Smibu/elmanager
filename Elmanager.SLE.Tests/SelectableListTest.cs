using System;
using System.Linq;
using Elmanager.SLE.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.Tests;

[TestClass]
public class SelectableListTest
{
    [TestMethod]
    public void RemovingSelectedItemSelectsNextItem()
    {
        var list = new SelectableList<string>(["a", "b", "c"], "b");

        list.Remove("b");
        Assert.AreEqual("c", list.Selected);

        list.Remove("c");
        Assert.AreEqual("a", list.Selected);
        Assert.ThrowsExactly<InvalidOperationException>(() => list.Remove("a"));
    }

    [TestMethod]
    public void ChangingOtherItemsKeepsSelection()
    {
        var list = new SelectableList<string>(["a", "b", "c"], "b");

        list.Remove("a");
        list.Insert(0, "d");
        list.Move("b", 2);

        Assert.AreEqual("b", list.Selected);
        CollectionAssert.AreEqual(new[] { "d", "c", "b" }, list.Items.ToArray());
    }

    [TestMethod]
    public void OnlyExistingItemsCanBeSelected()
    {
        var list = new SelectableList<string>(["a"], "a");

        Assert.ThrowsExactly<ArgumentException>(() => list.Select("b"));
        Assert.ThrowsExactly<ArgumentException>(() => new SelectableList<string>([], "a"));
        Assert.AreEqual("a", list.Selected);
    }
}
