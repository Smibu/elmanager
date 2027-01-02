namespace Elmanager.LevelEditor;

public sealed record OpenTab(Bookmark? SavedFile, LevSaveState SaveState, string AutosaveFile);
