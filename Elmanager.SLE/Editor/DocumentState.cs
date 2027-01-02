using Elmanager.LevelEditor;

namespace Elmanager.SLE.Editor;

internal union DocumentState(DocumentState.New, DocumentState.Saved, DocumentState.Unsaved)
{
    public LevelFile? File => this switch
    {
        New => null,
        Saved saved => saved.File,
        Unsaved unsaved => unsaved.File
    };

    public LevSaveState SaveState => this switch
    {
        New => LevSaveState.New,
        Saved => LevSaveState.Saved,
        Unsaved => LevSaveState.Unsaved
    };

    public static DocumentState Restore(LevSaveState saveState, LevelFile? file) => (saveState, file) switch
    {
        (LevSaveState.New, null) => new New(),
        (LevSaveState.Saved, { } savedFile) => new Saved(savedFile),
        _ => new Unsaved(file)
    };

    public DocumentState WithFile(LevelFile file) => this is Saved ? new Saved(file) : new Unsaved(file);

    public sealed record New;

    public sealed record Saved(LevelFile File);

    public sealed record Unsaved(LevelFile? File);
}
