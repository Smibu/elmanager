using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using Elmanager.SLE.Dialogs.Settings;
using Elmanager.SLE.Shortcuts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.Tests;

[TestClass]
public class ShortcutSettingViewModelTest
{
    private readonly Dictionary<string, string> _overrides = [];
    private readonly ShortcutsCategoryViewModel _category;
    private int _changeCount;

    public ShortcutSettingViewModelTest()
    {
        _category = new ShortcutsCategoryViewModel(new ShortcutMap(_overrides), () => _changeCount++);
    }

    [TestMethod]
    public void CapturesNewShortcut()
    {
        var setting = Find("Rename level file");

        setting.BeginCapture();
        setting.Capture(Key.LeftCtrl, KeyModifiers.Control);
        Assert.IsTrue(setting.IsCapturing);

        setting.Capture(Key.R, KeyModifiers.Control);

        Assert.IsFalse(setting.IsCapturing);
        Assert.AreEqual("Ctrl+R", setting.DisplayValue);
        Assert.AreEqual(1, _changeCount);
    }

    [TestMethod]
    public void ReportsConflictAndKeepsCapturing()
    {
        var setting = Find("Rename level file");

        setting.BeginCapture();
        setting.Capture(Key.N, KeyModifiers.Control);

        Assert.IsTrue(setting.IsCapturing);
        Assert.AreEqual("Ctrl+N is already used by \"New\" (File).", setting.ValidationErrors.Single());
        Assert.IsEmpty(_overrides);
    }

    [TestMethod]
    public void ResetReportsConflictWithCustomShortcut()
    {
        Find("New").ClearCommand.Execute(null);
        Find("Rename level file").Capture(Key.N, KeyModifiers.Control);

        Find("New").ResetCommand.Execute(null);

        Assert.IsTrue(Find("New").HasErrors);
        Assert.AreEqual("Not set", Find("New").DisplayValue);
    }

    [TestMethod]
    public void FiltersByNameAndShortcut()
    {
        _category.SearchText = "pipe radius";
        Assert.HasCount(4, _category.Rows.OfType<ShortcutSettingViewModel>());

        _category.SearchText = "F11";
        Assert.AreEqual("Toggle fullscreen", _category.Rows.OfType<ShortcutSettingViewModel>().Single().Name);
    }

    private ShortcutSettingViewModel Find(string name) =>
        _category.Rows.OfType<ShortcutSettingViewModel>().Single(setting => setting.Name == name);
}
