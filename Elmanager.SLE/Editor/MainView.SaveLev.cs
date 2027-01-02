using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using AvaloniaDialogs.Views;
using Elmanager.LevelEditor;
using Elmanager.SLE.Dialogs.Settings;
using Elmanager.SLE.Platform;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private static readonly FilePickerFileType PngPictureType =
        new("Portable Network Graphics") { Patterns = ["*.png"], MimeTypes = ["image/png"] };

    private static readonly FilePickerFileType SvgPictureType =
        new("Scalable Vector Graphics") { Patterns = ["*.svg"], MimeTypes = ["image/svg+xml"] };

    private static string AutosaveDir => OperatingSystem.IsBrowser() ? "/sle" : AppContext.BaseDirectory;

    private void UpdateSaveButtons()
    {
        var enable = ActiveDocument.SaveState is LevSaveState.Unsaved or LevSaveState.New;
        SaveButton.IsEnabled = enable;
        SaveMenuItem.IsEnabled = enable;

        var hasLevelFile = Controller.EditorLev.StorageFile != null;
        RenameButton.IsEnabled = hasLevelFile;
        DeleteButton.IsEnabled = hasLevelFile;
        DeleteLevMenuItem.IsEnabled = hasLevelFile;
    }

    private void OnTitleTextChanged(object? sender, TextChangedEventArgs e) => CommitTitle();

    private void CommitTitle()
    {
        var title = TitleBox.Text ?? "";
        if (title == ActiveDocument.Title)
        {
            return;
        }

        ActiveDocument.Title = title;
        if (title == Controller.Lev.Title)
        {
            return;
        }

        ActiveDocument.SaveState = LevSaveState.Unsaved;
        UpdateSaveButtons();
        UpdateAppTitle();
    }

    private async Task Autosave(LevelDocument document)
    {
        try
        {
            Directory.CreateDirectory(AutosaveDir);
            {
                await using var stream = new FileStream(GetAutosavePath(document.AutosaveFile), FileMode.Create);
                await document.Controller.Lev.SaveToStreamAsync(stream, false);
            }
            if (OperatingSystem.IsBrowser())
            {
                await BrowserInterop.SyncToIndexedDb();
            }
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not autosave the level.");
        }
    }

    private void OnSaveAsClick(object? sender, RoutedEventArgs e) => _ = SaveAs(ActiveDocument);

    private async Task SaveAs(LevelDocument document)
    {
        using var levelFolder = await OpenLevelFolder();
        var levelFiles = levelFolder == null
            ? []
            : await GetLevelFileNames(levelFolder);
        var file = await Top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Level As",
            DefaultExtension = "lev",
            SuggestedFileName = FilenameSuggestion.Create(Settings.DefaultFilename, levelFiles),
            SuggestedFileType = LevelFileTypes.LevType,
            SuggestedStartLocation = levelFolder,
            FileTypeChoices = [LevelFileTypes.LevType]
        });
        if (file != null)
        {
            await SaveToStorageFile(document, file, true);
        }
    }

    private async Task<IStorageFolder?> OpenLevelFolder()
    {
        var bookmark = Settings.LevelFolder;
        if (bookmark is null)
        {
            return null;
        }

        try
        {
            var folder = await Top.StorageProvider.OpenFolderBookmarkAsync(bookmark.Id);
            if (folder == null)
            {
                Console.WriteLine("The configured level folder could not be restored.");
            }

            return folder;
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not restore the configured level folder.");
            return null;
        }
    }

    private async Task<IReadOnlyList<string>> GetLevelFileNames(IStorageFolder folder)
    {
        List<string> levelFiles = [];
        try
        {
            var bookmark = Settings.LevelFolder;
            if (bookmark == null)
            {
                return levelFiles;
            }

            levelFiles.AddRange(await folder.GetFileNamesAsync(bookmark.Id, ".lev"));
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not inspect the configured level folder.");
        }

        return levelFiles;
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e) => _ = Save(ActiveDocument);

    private async Task Save(LevelDocument document)
    {
        if (document.Controller.EditorLev.StorageFile is { } storageFile)
        {
            await SaveToStorageFile(document, storageFile, true);
            return;
        }

        await SaveAs(document);
    }

    private async Task SaveToStorageFile(LevelDocument document, IStorageFile storageFile, bool saveAsFresh)
    {
        var controller = document.Controller;
        try
        {
            CommitTitle();
            controller.Lev.Title = document.Title;
            {
                await using var stream = await storageFile.OpenWriteAsync();
                await controller.Lev.SaveToStreamAsync(stream, saveAsFresh);
            }
            if (saveAsFresh)
            {
                UpdateBestTimesUi();
            }

            controller.MarkSaved();
            controller.SetNotModified();
            controller.SetEditorLev(controller.EditorLev with { StorageFile = storageFile });
            if (saveAsFresh)
            {
                InvalidateLevelFileCache();
            }

            var bookmarkId = await storageFile.SaveBookmarkAsync();
            if (bookmarkId != null)
            {
                document.SavedFile = new Bookmark(storageFile.Name, bookmarkId);
            }

            document.SaveState = LevSaveState.Saved;
            UpdateHeader(document);
            UpdateSaveButtons();
            UpdateAppTitle();
            await SaveSettings();
        }
        catch (Exception ex)
        {
            LogException(ex, $"Could not save \"{storageFile.Name}\".");
        }
    }

    private async void OnSaveAsPictureClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var levelFileName = Controller.EditorLev.StorageFile?.Name ?? "Untitled";
            var file = await Top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save Level as Picture",
                DefaultExtension = "png",
                SuggestedFileName = Path.GetFileNameWithoutExtension(levelFileName),
                SuggestedFileType = PngPictureType,
                FileTypeChoices = [PngPictureType, SvgPictureType]
            });
            if (file == null)
            {
                return;
            }

            var extension = Path.GetExtension(file.Name);
            if (!extension.Equals(".png", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".svg", StringComparison.OrdinalIgnoreCase))
            {
                ShowError("File type must be PNG or SVG.", "Save as picture");
                return;
            }

            await using var stream = await file.OpenWriteAsync();
            if (extension.Equals(".svg", StringComparison.OrdinalIgnoreCase))
            {
                var svgBytes =
                    Encoding.UTF8.GetBytes(SvgExporter.CreateSvg(Controller.Lev, Settings.RenderingSettings));
                await stream.WriteAsync(svgBytes);
            }
            else
            {
                await SavePng(stream);
            }

            await stream.FlushAsync();
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not save the level picture.");
        }
    }

    private async Task SavePng(Stream stream)
    {
        var renderer = ActiveView.Renderer ?? throw new InvalidOperationException("The renderer is not ready.");
        var snapshotSettings = Settings.RenderingSettings.Clone();
        snapshotSettings.SmoothZoomEnabled = false;
        var view = ActiveView;
        var zoom = view.Zoom;
        var zoomLevel = zoom.ZoomLevel;
        var centerX = zoom.CenterX;
        var centerY = zoom.CenterY;
        byte[]? pngBytes = null;

        await view.RunOnRenderThread(() =>
        {
            try
            {
                pngBytes = renderer.GetSnapShotPngBytes(
                    zoom, snapshotSettings, view.Document.Controller.Lev,
                    (width, height) => DrawEditorScene(view, width, height));
            }
            finally
            {
                zoom.ZoomLevel = zoomLevel;
                zoom.CenterX = centerX;
                zoom.CenterY = centerY;
            }
        });
        await stream.WriteAsync(pngBytes ??
                                throw new InvalidOperationException("The renderer did not produce a PNG image."));
    }

    private async Task<bool> ConfirmDiscardUnsavedChanges(LevelDocument document)
    {
        if (document.SaveState is LevSaveState.Saved or LevSaveState.New)
        {
            return true;
        }

        ThreefoldDialog dialog = new()
        {
            Message = "Level has unsaved changes. Do you want to save them?",
            PositiveText = "Yes",
            NegativeText = "No",
            NeutralText = "Cancel"
        };
        var result = await dialog.ShowAsync();
        if (!result.HasValue || result.Value == ThreefoldDialog.ButtonType.Neutral)
        {
            return false;
        }

        if (result.Value == ThreefoldDialog.ButtonType.Positive)
        {
            await Save(document);
            return document.SaveState == LevSaveState.Saved;
        }

        return true;
    }
}
