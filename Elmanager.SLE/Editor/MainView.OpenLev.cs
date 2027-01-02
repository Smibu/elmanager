using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using AvaloniaDialogs.Views;
using Elmanager.Lev;
using Elmanager.LevelEditor;
using Elmanager.SLE.Platform;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private static readonly int[] InternalLevelIds =
    [
        2, 4, 5, 6, 7, 8, 9, 10, 15, 59, 78, 109, 139, 219, 71, 51, 165, 57, 128, 197,
        43, 107, 98, 100, 175, 192, 38, 198, 31, 16, 18, 164, 66, 131, 156, 357, 45, 13,
        408, 412, 24, 416, 415, 95, 29, 33, 46, 21, 52, 257, 135, 133, 413, 17, 39
    ];

    private LevelFileCache? _levelFileCache;

    private sealed record LevelFileCache(string FolderBookmark, List<LevelFileEntry> Files);

    private bool _levelNavigationInProgress;

    private async void OnPrevNextClick(object? sender, RoutedEventArgs e)
    {
        var previous = ReferenceEquals(sender, PrevButton) ||
                       ReferenceEquals(sender, PreviousLevelMenuItem);
        await NavigateLevel(previous);
    }

    private async Task NavigateLevel(bool previous)
    {
        if (_levelNavigationInProgress)
        {
            return;
        }

        if (Settings.LevelFolder is null)
        {
            await ShowFolderSettingsPrompt(
                "Select a level folder before browsing levels.");
            return;
        }

        _levelNavigationInProgress = true;
        try
        {
            var levels = await GetLevelFiles();
            if (levels == null)
            {
                ShowError(
                    "The configured level folder could not be opened. Select it again in Settings.",
                    "Level folder unavailable");
                return;
            }

            if (levels.Count == 0)
            {
                ShowError(
                    "The configured level folder does not contain any .lev files.",
                    "Browse levels");
                return;
            }

            var tab = ActiveTab;
            var currentFile = tab.Document.Controller.EditorLev.StorageFile;
            var currentFileName = currentFile?.Name;
            var currentIndex = currentFile == null
                ? -1
                : levels.FindIndex(level =>
                    string.Equals(level.Name, currentFileName, StringComparison.OrdinalIgnoreCase));
            if (currentIndex >= 0)
            {
                levels[currentIndex].StorageFile ??= currentFile;
            }

            var targetIndex = currentIndex < 0
                ? 0
                : previous
                    ? (currentIndex - 1 + levels.Count) % levels.Count
                    : (currentIndex + 1) % levels.Count;

            if (!await ConfirmReplace(tab))
            {
                return;
            }

            var target = levels[targetIndex];
            var targetFile = target.StorageFile;
            if (targetFile == null)
            {
                using var folder = await OpenLevelFolder();
                targetFile = folder == null ? null : await folder.GetFileAsync(target.Name);
                if (targetFile == null)
                {
                    ShowError($"Could not open \"{target.Name}\".", "Browse levels");
                    return;
                }

                target.StorageFile = targetFile;
            }

            await OpenLevelInTab(tab, targetFile);
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not browse the configured level folder.");
        }
        finally
        {
            _levelNavigationInProgress = false;
        }
    }

    private async Task<List<LevelFileEntry>?> GetLevelFiles()
    {
        var bookmarkId = Settings.LevelFolder?.Id;
        if (bookmarkId == null)
        {
            return null;
        }

        if (_levelFileCache is { } cache &&
            string.Equals(cache.FolderBookmark, bookmarkId, StringComparison.Ordinal))
        {
            return cache.Files;
        }

        InvalidateLevelFileCache();
        var loadTask = LoadLevelFiles(bookmarkId);
        var loadingDialog = new LoadingDialog(loadTask) { Message = "Loading level folder..." };
        await loadingDialog.ShowAsync();
        return await loadTask;
    }

    private async Task<List<LevelFileEntry>?> LoadLevelFiles(string bookmarkId)
    {
        using var folder = await OpenLevelFolder();
        if (folder == null)
        {
            return null;
        }

        var levelFiles = await ReadLevelFiles(folder, bookmarkId);
        _levelFileCache = new LevelFileCache(bookmarkId, levelFiles);
        return levelFiles;
    }

    private void InvalidateLevelFileCache()
    {
        var openFiles = Documents.Select(document => document.Controller.EditorLev.StorageFile).ToList();
        if (_levelFileCache is { } cache)
        {
            foreach (var level in cache.Files)
            {
                if (level.StorageFile != null &&
                    !openFiles.Contains(level.StorageFile))
                {
                    level.StorageFile.Dispose();
                }
            }
        }

        _levelFileCache = null;
    }

    private static async Task<List<LevelFileEntry>> ReadLevelFiles(
        IStorageFolder folder,
        string bookmarkId)
    {
        var fileNames = await folder.GetFileNamesAsync(bookmarkId, ".lev");
        List<LevelFileEntry> levels = [];
        foreach (var name in fileNames)
        {
            levels.Add(new LevelFileEntry(name, null));
        }

        levels.Sort((left, right) =>
            StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));
        return levels;
    }

    private async Task<(SleEditorLev Lev, LevSaveState SaveState)?> LoadSavedTab(OpenTab savedTab)
    {
        IStorageFile? storageFile = null;
        var bookmark = savedTab.SavedFile;
        if (bookmark != null)
        {
            try
            {
                storageFile = await Top.StorageProvider.OpenFileBookmarkAsync(bookmark.Id);
            }
            catch (Exception ex)
            {
                LogException(ex, "Could not restore the last-opened level bookmark.");
            }
        }

        var canReadSavedFile = storageFile != null &&
                               bookmark != null &&
                               await bookmark.HasFileReadPermissionAsync();

        if (savedTab.SaveState == LevSaveState.Saved &&
            canReadSavedFile &&
            storageFile != null &&
            await TryReadLevel(storageFile) is { } savedLevel)
        {
            return (new SleEditorLev(savedLevel, storageFile), LevSaveState.Saved);
        }

        try
        {
            var autosavedLevel = await ReadLevelFromPath(GetAutosavePath(savedTab.AutosaveFile));
            return (new SleEditorLev(autosavedLevel, storageFile), savedTab.SaveState);
        }
        catch (FileNotFoundException)
        {
        }
        catch (Exception ex)
        {
            LogException(ex, "Could not load the autosaved level.");
        }

        if (canReadSavedFile && storageFile != null && await TryReadLevel(storageFile) is { } level)
        {
            return (new SleEditorLev(level, storageFile), LevSaveState.Saved);
        }

        return null;
    }

    private void InitializeInternalMenu()
    {
        for (var i = 0; i < Level.InternalTitles.Length; i++)
        {
            var index = i;
            var item = new MenuItem { Header = $"{i + 1}. {Level.InternalTitles[i]}" };
            item.Click += (_, _) => _ = OpenInternalLevel(index);
            if (i < 28)
            {
                OpenInternal1MenuItem.Items.Add(item);
            }
            else
            {
                OpenInternal2MenuItem.Items.Add(item);
            }
        }
    }

    private async Task OpenInternalLevel(int index)
    {
        var tab = ActiveTab;
        if (!await ConfirmReplace(tab))
        {
            return;
        }

        var levelId = InternalLevelIds[index];
        var cacheFile = Path.Combine(AutosaveDir, $"int{index + 1:D2}.lev");
        try
        {
            await OpenInternalLevelFile(tab, cacheFile);
        }
        catch (FileNotFoundException)
        {
            var bytes = await Http.GetByteArrayAsync($"https://api.elma.online/dl/level/{levelId}");
            Directory.CreateDirectory(AutosaveDir);
            await File.WriteAllBytesAsync(cacheFile, bytes);
            await OpenInternalLevelFile(tab, cacheFile);
        }
        catch (Exception ex)
        {
            LogException(ex, $"Could not load internal level {index + 1}.");
        }
    }

    private Task<bool> OpenLevelInTab(LevelTab tab, IStorageFile storageFile) =>
        OpenLevelFromStorageFile(storageFile, lev => ReplaceLevel(tab, lev, LevSaveState.Saved));

    private async Task<bool> OpenLevelFromStorageFile(
        IStorageFile storageFile, Func<SleEditorLev, Task<LevelDocument>> showLevel)
    {
        if (await TryReadLevel(storageFile) is not { } level)
        {
            return false;
        }

        try
        {
            var document = await showLevel(new SleEditorLev(level, storageFile));
            var bookmarkId = await storageFile.SaveBookmarkAsync();
            document.SavedFile = bookmarkId is null
                ? null
                : new Bookmark(storageFile.Name, bookmarkId);
            await SaveSettings();
            return true;
        }
        catch (Exception ex)
        {
            LogException(ex, $"Could not open \"{storageFile.Name}\".");
            return false;
        }
    }

    private async Task<Level?> TryReadLevel(IStorageFile storageFile)
    {
        try
        {
            await using var stream = await storageFile.OpenReadAsync();
            using var mem = new MemoryStream();
            await stream.CopyToAsync(mem);
            mem.Position = 0;
            return Level.FromStream(mem);
        }
        catch (Exception ex)
        {
            LogException(ex, $"Could not open \"{storageFile.Name}\".");
            return null;
        }
    }

    private static async Task<Level> ReadLevelFromPath(string path)
    {
        await using var stream = File.OpenRead(path);
        return Level.FromStream(stream);
    }

    private async Task OpenInternalLevelFile(LevelTab tab, string path)
    {
        await ReplaceLevel(tab, new SleEditorLev(await ReadLevelFromPath(path), null), LevSaveState.New);
        await SaveSettings();
    }

    private async Task<SleEditorLev> CreateBlankLevel()
    {
        var level = Level.FromDimensions(50, 50);
        var bookmark = Settings.LevelTemplate;
        if (bookmark is not null)
        {
            try
            {
                using var templateFile = await Top.StorageProvider.OpenFileBookmarkAsync(bookmark.Id);
                if (templateFile == null)
                {
                    return CreateNewEditorLevel(level);
                }

                await using var stream = await templateFile.OpenReadAsync();
                using var buffer = new MemoryStream();
                await stream.CopyToAsync(buffer);
                buffer.Position = 0;
                level = Level.FromStream(buffer);
            }
            catch (Exception ex)
            {
                LogException(ex, "Could not load the configured level template. A blank level will be used.");
            }
        }

        return CreateNewEditorLevel(level);
    }

    private SleEditorLev CreateNewEditorLevel(Level level)
    {
        if (!Settings.UseFilenameForTitle)
        {
            level.Title = Settings.DefaultTitle;
        }

        return new SleEditorLev(level, null);
    }

    private async Task<LevelDocument> ReplaceLevel(LevelTab tab, SleEditorLev lev, LevSaveState saveState)
    {
        if (!IsOpenElsewhere(tab))
        {
            return await InitializeLevel(tab.Document, lev, saveState);
        }

        var view = FindViewOf(tab);
        var document = await AddTab(view ?? ActiveView, lev, saveState);
        if (view is not null)
        {
            await RemoveTab(view, tab);
            await SaveSettings();
        }

        return document;
    }

    private async Task<LevelDocument> InitializeLevel(
        LevelDocument document, SleEditorLev lev, LevSaveState saveState)
    {
        await ShowDocument(document);
        if (!ReferenceEquals(document, ActiveDocument))
        {
            return document;
        }

        await StopPlaying();
        await _playController.NotifyLevelChanged();
        LeaveCurrentTool();
        lock (_levelModificationLock)
        {
            SetDocumentLevel(document, lev, saveState);
            foreach (var tab in _views.SelectMany(view => view.Tabs)
                         .Where(tab => ReferenceEquals(tab.Document, document)))
            {
                tab.ParkedZoom = null;
            }

            foreach (var view in ActiveDocumentViews)
            {
                view.PendingZoomFill = true;
            }
        }

        TitleBox.Text = document.Title;
        InvalidateActiveLevel();
        _currentTool.Activate();
        await Autosave(document);
        await RefreshLevelUi();
        return document;
    }

    private void SetDocumentLevel(LevelDocument document, SleEditorLev lev, LevSaveState saveState)
    {
        lev.Lev.UpdateGrass(Settings.RenderingSettings.GrassZoom);
        document.Controller.SetEditorLev(lev);
        document.Controller.ClearHistory();
        document.Title = lev.Lev.Title;
        document.SaveState = saveState;
        if (lev.StorageFile == null)
        {
            document.SavedFile = null;
        }

        UpdateHeader(document);
    }

    private async Task RefreshLevelUi()
    {
        PlayTimeLabel.Text = "";
        UpdateBestTimesUi();
        SetStoppedUi();
        UpdateSaveButtons();
        UpdateAppTitle();
        UpdateUndoRedo();
        UpdateToolHelp();
        UpdateSelectionInfo();
        UpdateZoomLabel();
        TitleBox.Text = ActiveDocument.Title;
        await RefreshLgrUi();
    }

    private async void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        var tab = ActiveTab;
        if (!await ConfirmReplace(tab))
        {
            return;
        }

        var files = await PickLevelFiles("Open level", false);
        if (files.Count > 0)
        {
            await OpenLevelInTab(tab, files[0]);
        }
    }

    private async void OnOpenInNewTabClick(object? sender, RoutedEventArgs e)
    {
        foreach (var file in await PickLevelFiles("Open in new tab", true))
        {
            if (FindDocumentWithFile(file) is { } document)
            {
                await ShowTab(ActiveView, GetOrAddTab(ActiveView, document));
            }
            else
            {
                await OpenLevelFromStorageFile(
                    file, lev => AddTab(ActiveView, lev, LevSaveState.Saved));
            }
        }
    }

    private Task<IReadOnlyList<IStorageFile>> PickLevelFiles(string title, bool allowMultiple) =>
        Top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = allowMultiple,
            FileTypeFilter = [LevelFileTypes.LevType]
        });

    private LevelDocument? FindDocumentWithFile(IStorageFile file) =>
        file.TryGetLocalPath() is { } path
            ? Documents.FirstOrDefault(
                document => document.Controller.EditorLev.StorageFile?.TryGetLocalPath() == path)
            : null;

    private sealed class LevelFileEntry(string name, IStorageFile? storageFile)
    {
        public string Name { get; } = name;
        public IStorageFile? StorageFile { get; set; } = storageFile;
    }
}
