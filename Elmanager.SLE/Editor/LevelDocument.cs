using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Elmanager.LevelEditor;
using Elmanager.Rendering;

namespace Elmanager.SLE.Editor;

internal sealed partial class LevelDocument(
    LevelEditorController<SleEditorLev> controller, DocumentState state, string autosaveFile) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Header))]
    private DocumentState _state = state;

    public LevelEditorController<SleEditorLev> Controller { get; } = controller;
    public string AutosaveFile { get; } = autosaveFile;
    public SceneSettings SceneSettings { get; } = new();
    public string Title { get; set; } = controller.Lev.Title;
    public LevelFile? File => State.File;

    public string Header
    {
        get
        {
            var levelName = File is { } file ? Path.GetFileNameWithoutExtension(file.StorageFile.Name) : "New";
            return State is DocumentState.Unsaved ? $"{levelName}*" : levelName;
        }
    }

    public void MarkModified() => State = new DocumentState.Unsaved(File);
}
