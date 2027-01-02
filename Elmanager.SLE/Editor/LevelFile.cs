using Avalonia.Platform.Storage;
using Elmanager.LevelEditor;

namespace Elmanager.SLE.Editor;

internal sealed record LevelFile(IStorageFile StorageFile, Bookmark? Bookmark);
