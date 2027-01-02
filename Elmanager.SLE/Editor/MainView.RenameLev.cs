using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Elmanager.LevelEditor;
using Elmanager.SLE.Dialogs;
using Elmanager.SLE.Platform;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private async void OnRenameLevClick(object? sender, RoutedEventArgs e)
    {
        var document = ActiveDocument;
        var storageFile = document.Controller.EditorLev.StorageFile;
        if (storageFile == null)
        {
            return;
        }

        var currentName = Path.GetFileNameWithoutExtension(storageFile.Name);
        var result = await new RenameLevelDialog(currentName).ShowAsync();
        if (!result.HasValue)
        {
            return;
        }

        await RenameLevelFile(document, storageFile, $"{result.Value}.lev");
    }

    private async Task RenameLevelFile(LevelDocument document, IStorageFile storageFile, string newFileName)
    {
        IStorageFile renamedFile;
        try
        {
            renamedFile = await storageFile.RenameAsync(newFileName, Top.StorageProvider);
        }
        catch (Exception ex)
        {
            LogException(ex, $"Could not rename \"{storageFile.Name}\".");
            return;
        }

        InvalidateLevelFileCache();
        document.Controller.SetEditorLev(document.Controller.EditorLev with { StorageFile = renamedFile });
        storageFile.Dispose();
        UpdateSaveButtons();
        UpdateAppTitle();

        try
        {
            var bookmarkId = await renamedFile.SaveBookmarkAsync();
            document.SavedFile = bookmarkId is null
                ? null
                : new Bookmark(renamedFile.Name, bookmarkId);
            await SaveSettings();
        }
        catch (Exception ex)
        {
            LogException(
                ex,
                $"The level was renamed to \"{newFileName}\", but it could not be saved as the last opened level.");
        }
    }
}
