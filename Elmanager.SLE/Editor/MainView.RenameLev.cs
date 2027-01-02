using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Elmanager.SLE.Dialogs;
using Elmanager.SLE.Platform;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private async void OnRenameLevClick(object? sender, RoutedEventArgs e)
    {
        var document = ActiveDocument;
        var storageFile = document.File?.StorageFile;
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

        var file = await CreateLevelFile(renamedFile);
        InvalidateLevelFileCache();
        document.State = document.State.WithFile(file);
        storageFile.Dispose();
        UpdateSaveButtons();
        UpdateAppTitle();
        await SaveSettings();
    }
}
