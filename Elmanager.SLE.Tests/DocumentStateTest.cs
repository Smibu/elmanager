using Elmanager.LevelEditor;
using Elmanager.SLE.Editor;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Elmanager.SLE.Tests;

[TestClass]
public class DocumentStateTest
{
    [TestMethod]
    public void LevelWithoutFileIsNotRestoredAsSaved()
    {
        Assert.AreEqual(LevSaveState.New, DocumentState.Restore(LevSaveState.New, null).SaveState);
        Assert.AreEqual(LevSaveState.Unsaved, DocumentState.Restore(LevSaveState.Unsaved, null).SaveState);
        Assert.AreEqual(LevSaveState.Unsaved, DocumentState.Restore(LevSaveState.Saved, null).SaveState);
    }
}
