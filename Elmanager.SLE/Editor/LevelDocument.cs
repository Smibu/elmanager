using CommunityToolkit.Mvvm.ComponentModel;
using Elmanager.LevelEditor;
using Elmanager.Rendering;

namespace Elmanager.SLE.Editor;

internal sealed partial class LevelDocument(LevelEditorController<SleEditorLev> controller, string autosaveFile)
    : ObservableObject
{
    [ObservableProperty]
    private string _header = "";

    public LevelEditorController<SleEditorLev> Controller { get; } = controller;
    public string AutosaveFile { get; } = autosaveFile;
    public SceneSettings SceneSettings { get; } = new();
    public string Title { get; set; } = controller.Lev.Title;
    public LevSaveState SaveState { get; set; } = LevSaveState.New;
    public Bookmark? SavedFile { get; set; }
}
