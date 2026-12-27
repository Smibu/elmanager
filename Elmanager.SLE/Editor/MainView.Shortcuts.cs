using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using CommunityToolkit.Mvvm.Input;
using Elmanager.LevelEditor;
using Elmanager.LevelEditor.Tools;
using Elmanager.SLE.Shortcuts;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private readonly Dictionary<Control, string> _toolTips = [];
    private ShortcutMap _shortcuts;

    string? ILevelEditor.GetShortcutText(ToolAction action) => _shortcuts.GetText(ShortcutCatalog.Get(action));

    private void ApplyShortcuts()
    {
        _shortcuts = new ShortcutMap(Settings.Shortcuts);

        KeyBindings.Clear();
        KeyBindings.Add(new KeyBinding
        {
            Gesture = new KeyGesture(Key.Escape),
            Command = new RelayCommand(
                ExitFullscreen,
                () => _fullscreenController.IsFullscreen && CanExecuteShortcuts)
        });

        foreach (var definition in ShortcutCatalog.All)
        {
            if (definition.Command is not { } command ||
                _shortcuts.GetGesture(definition) is not { } gesture ||
                ShortcutGestures.ActivatesFocusedControl(gesture))
            {
                continue;
            }

            KeyBindings.Add(new KeyBinding
            {
                Gesture = gesture,
                Command = new RelayCommand(
                    () => ExecuteCommand(command),
                    () => CanExecuteShortcut(command) && !IsEditingTextWith(gesture.Key, gesture.KeyModifiers))
            });
        }

        foreach (var control in this.GetLogicalDescendants()
                     .Concat(EditorContextMenu.GetLogicalDescendants())
                     .OfType<Control>())
        {
            if (Shortcut.GetCommand(control) is not { } command)
            {
                continue;
            }

            var definition = ShortcutCatalog.Get(command);
            if (control is MenuItem menuItem)
            {
                SetMenuItemShortcut(menuItem, definition);
            }
            else
            {
                Shortcut.SetText(control, _shortcuts.GetText(definition));
                SetToolTip(control, _toolTips.GetValueOrDefault(control) ??
                                    ToolTip.GetTip(control) as string ??
                                    definition.Name);
            }
        }

        UpdateToolHelp();
    }

    private void SetMenuItemShortcut(MenuItem menuItem, ShortcutDefinition? definition)
    {
        Shortcut.SetText(menuItem, definition is null ? null : _shortcuts.GetText(definition));
        menuItem.InputGesture = definition is null ? null : _shortcuts.GetGesture(definition);
        menuItem.Classes.Set("shortcut", menuItem.InputGesture is not null);
    }

    private void SetToolTip(Control control, string text)
    {
        _toolTips[control] = text;
        ToolTip.SetTip(control, Shortcut.GetText(control) is { } shortcut ? $"{text} ({shortcut})" : text);
    }

    private bool CanExecuteShortcuts =>
        !RootDialogHost.IsOpen && (!_playController.Playing || !_playController.Settings.DisableShortcuts);

    private bool CanExecuteShortcut(EditorCommand command) =>
        CanExecuteShortcuts ||
        (!RootDialogHost.IsOpen && command is EditorCommand.PlayPause or EditorCommand.StopPlaying);

    private bool IsEditingTextWith(Key key, KeyModifiers modifiers) =>
        TitleBox.IsFocused && ShortcutGestures.IsTextEditingGesture(key, modifiers);

    private EditorCommand? FindFocusSensitiveCommand(Key key, KeyModifiers modifiers)
    {
        var pressed = ShortcutGestures.Create(key, modifiers);
        return ShortcutGestures.ActivatesFocusedControl(pressed)
            ? ShortcutCatalog.All
                .FirstOrDefault(d => d.Command is not null && pressed.Equals(_shortcuts.GetGesture(d)))
                ?.Command
            : null;
    }

    private void ExecuteCommand(EditorCommand command)
    {
        var e = new RoutedEventArgs();
        switch (command)
        {
            case EditorCommand.NewLevel: OnNewClick(this, e); break;
            case EditorCommand.OpenLevel: OnOpenClick(this, e); break;
            case EditorCommand.SaveLevel: OnSaveClick(this, e); break;
            case EditorCommand.SaveLevelAs: OnSaveAsClick(this, e); break;
            case EditorCommand.SaveAsPicture: OnSaveAsPictureClick(this, e); break;
            case EditorCommand.RenameLevel: OnRenameLevClick(this, e); break;
            case EditorCommand.DeleteLevel: OnDeleteLevClick(this, e); break;
            case EditorCommand.PreviousLevel: _ = NavigateLevel(true); break;
            case EditorCommand.NextLevel: _ = NavigateLevel(false); break;
            case EditorCommand.ImportLevels: OnImportLevelsClick(this, e); break;
            case EditorCommand.SelectLgrFolder: OnSelectLgrFolderClick(this, e); break;
            case EditorCommand.Exit: OnExitClick(this, e); break;

            case EditorCommand.Undo: OnUndoClick(this, e); break;
            case EditorCommand.Redo: OnRedoClick(this, e); break;
            case EditorCommand.QuickGrass: OnQuickGrassClick(this, e); break;
            case EditorCommand.DeleteAllGrass: OnDeleteAllGrassClick(this, e); break;
            case EditorCommand.CheckTopology: OnCheckTopologyClick(this, e); break;
            case EditorCommand.LevelProperties: OnLevelPropertiesClick(this, e); break;
            case EditorCommand.OpenSettings: OnSettingsClick(this, e); break;
            case EditorCommand.About: OnAboutClick(this, e); break;

            case EditorCommand.SelectTool: ActivateTool(SelectButton); break;
            case EditorCommand.VertexTool: ActivateTool(VertexButton); break;
            case EditorCommand.DrawTool: ActivateTool(DrawButton); break;
            case EditorCommand.ObjectTool: ActivateTool(ObjectButton); break;
            case EditorCommand.PipeTool: ActivateTool(PipeButton); break;
            case EditorCommand.EllipseTool: ActivateTool(EllipseButton); break;
            case EditorCommand.PolyOpTool: ActivateTool(PolyOpButton); break;
            case EditorCommand.FrameTool: ActivateTool(FrameButton); break;
            case EditorCommand.SmoothenTool: ActivateTool(SmoothenButton); break;
            case EditorCommand.CutConnectTool: ActivateTool(CutConnectButton); break;
            case EditorCommand.AutoGrassTool: ActivateTool(AutoGrassButton); break;
            case EditorCommand.PictureTool: ActivateTool(PictureButton); break;
            case EditorCommand.TextTool: ActivateTool(TextButton); break;
            case EditorCommand.ShapeTool: ActivateTool(CustomShapeButton); break;

            case EditorCommand.SelectAll: OnSelectAllClick(this, e); break;
            case EditorCommand.CopySelection: _controller.CopySelected(_zoomCtrl, false); break;
            case EditorCommand.CopySelectionAndSnapToGrid: OnCopyAndSnapClick(this, e); break;
            case EditorCommand.TransformSelection: ExecuteContextMenuItem(CtxTransformMenuItem); break;
            case EditorCommand.DeleteSelection: OnDeleteSelectedClick(this, e); break;
            case EditorCommand.MirrorHorizontally: OnMirrorHClick(this, e); break;
            case EditorCommand.MirrorVertically: OnMirrorVClick(this, e); break;
            case EditorCommand.SaveAsShape: OnSaveShapeClick(this, e); break;
            case EditorCommand.Union: OnUnionClick(this, e); break;
            case EditorCommand.Difference: OnDifferenceClick(this, e); break;
            case EditorCommand.Intersection: OnIntersectionClick(this, e); break;
            case EditorCommand.SymmetricDifference: OnSymDiffClick(this, e); break;
            case EditorCommand.FixSelfIntersections: OnFixSelfIntClick(this, e); break;
            case EditorCommand.Texturize: OnTexturizeClick(this, e); break;
            case EditorCommand.ConvertToApples: ExecuteContextMenuItem(CtxApplesConvertItem); break;
            case EditorCommand.ConvertToKillers: ExecuteContextMenuItem(CtxKillersConvertItem); break;
            case EditorCommand.ConvertToFlowers: ExecuteContextMenuItem(CtxFlowersConvertItem); break;
            case EditorCommand.ConvertToPictures: ExecuteContextMenuItem(CtxPicturesConvertItem); break;
            case EditorCommand.DeselectGround: OnDeselectGroundClick(this, e); break;
            case EditorCommand.DeselectGrass: OnDeselectGrassClick(this, e); break;
            case EditorCommand.DeselectApples: OnDeselectApplesClick(this, e); break;
            case EditorCommand.DeselectKillers: OnDeselectKillersClick(this, e); break;
            case EditorCommand.DeselectFlowers: OnDeselectFlowersClick(this, e); break;
            case EditorCommand.DeselectPictures: OnDeselectPicturesClick(this, e); break;
            case EditorCommand.DeselectTextures: OnDeselectTexturesClick(this, e); break;

            case EditorCommand.EnableAllFilters: OnEnableAllFiltersClick(this, e); break;
            case EditorCommand.DisableAllFilters: OnDisableAllFiltersClick(this, e); break;
            case EditorCommand.ToggleGroundFilter: ToggleFilter(GroundFilterMenuItem); break;
            case EditorCommand.ToggleGrassFilter: ToggleFilter(GrassFilterMenuItem); break;
            case EditorCommand.ToggleApplesFilter: ToggleFilter(ApplesFilterMenuItem); break;
            case EditorCommand.ToggleKillersFilter: ToggleFilter(KillersFilterMenuItem); break;
            case EditorCommand.ToggleFlowersFilter: ToggleFilter(FlowersFilterMenuItem); break;
            case EditorCommand.ToggleStartFilter: ToggleFilter(StartFilterMenuItem); break;
            case EditorCommand.TogglePicturesFilter: ToggleFilter(PicturesFilterMenuItem); break;
            case EditorCommand.ToggleTexturesFilter: ToggleFilter(TexturesFilterMenuItem); break;

            case EditorCommand.ToggleGrass: ExecuteContextMenuItemUnderCursor(CtxGrassMenuItem); break;
            case EditorCommand.GravityNone: ExecuteContextMenuItemUnderCursor(CtxGravityNoneMenuItem); break;
            case EditorCommand.GravityUp: ExecuteContextMenuItemUnderCursor(CtxGravityUpMenuItem); break;
            case EditorCommand.GravityDown: ExecuteContextMenuItemUnderCursor(CtxGravityDownMenuItem); break;
            case EditorCommand.GravityLeft: ExecuteContextMenuItemUnderCursor(CtxGravityLeftMenuItem); break;
            case EditorCommand.GravityRight: ExecuteContextMenuItemUnderCursor(CtxGravityRightMenuItem); break;
            case EditorCommand.PictureProperties:
                ExecuteContextMenuItemUnderCursor(CtxPicturePropertiesMenuItem);
                break;
            case EditorCommand.BringToFront: ExecuteContextMenuItemUnderCursor(CtxBringToFrontMenuItem); break;
            case EditorCommand.SendToBack: ExecuteContextMenuItemUnderCursor(CtxSendToBackMenuItem); break;
            case EditorCommand.SaveStartPosition:
                ExecuteContextMenuItemUnderCursor(CtxSaveStartPositionMenuItem);
                break;
            case EditorCommand.RestoreStartPosition:
                ExecuteContextMenuItemUnderCursor(CtxRestoreStartPositionMenuItem);
                break;
            case EditorCommand.MoveStartHere: ExecuteContextMenuItemUnderCursor(CtxMoveStartHereMenuItem); break;

            case EditorCommand.ZoomFill: OnZoomFillClick(this, e); break;
            case EditorCommand.SetZoom: OnZoomLabelClick(this, e); break;
            case EditorCommand.ToggleFullscreen: ToggleFullscreen(); break;
            case EditorCommand.ToggleGrid: ToggleRendering(ShowGridButton); break;
            case EditorCommand.ToggleSnapToGrid: ToggleRendering(SnapToGridButton); break;
            case EditorCommand.ToggleLockGrid: ToggleRendering(LockGridButton); break;
            case EditorCommand.ToggleCrosshair: ToggleRendering(ShowCrossHairButton); break;
            case EditorCommand.ToggleGrassEdges: ToggleRendering(ShowGrassEdgesButton); break;
            case EditorCommand.ToggleInactiveGrassEdges: ToggleRendering(ShowInactiveGrassEdgesButton); break;
            case EditorCommand.ToggleGroundEdges: ToggleRendering(ShowGroundEdgesButton); break;
            case EditorCommand.ToggleGround: ToggleRendering(ShowGroundButton); break;
            case EditorCommand.ToggleVertices: ToggleRendering(ShowVerticesButton); break;
            case EditorCommand.ToggleTextureFrames: ToggleRendering(ShowTextureFramesButton); break;
            case EditorCommand.TogglePictureFrames: ToggleRendering(ShowPictureFramesButton); break;
            case EditorCommand.ToggleObjectFrames: ToggleRendering(ShowObjectFramesButton); break;
            case EditorCommand.ToggleGravityArrows: ToggleRendering(ShowGravAppleButton); break;
            case EditorCommand.ToggleTextures: ToggleRendering(ShowTexturesButton); break;
            case EditorCommand.TogglePictures: ToggleRendering(ShowPicturesButton); break;
            case EditorCommand.ToggleObjects: ToggleRendering(ShowObjectsButton); break;
            case EditorCommand.ToggleGrassVisibility: ToggleRendering(ShowGrassButton); break;
            case EditorCommand.ToggleGroundTexture: ToggleRendering(ShowGroundTextureButton); break;
            case EditorCommand.ToggleSkyTexture: ToggleRendering(ShowSkyTextureButton); break;
            case EditorCommand.ToggleZoomTextures: ToggleRendering(ZoomTexturesButton); break;

            case EditorCommand.PlayPause: OnPlayClick(this, e); break;
            case EditorCommand.StopPlaying: OnStopClick(this, e); break;
            case EditorCommand.OpenPlaySettings: OnPlaySettingsClick(this, e); break;
            default: throw new ArgumentOutOfRangeException(nameof(command), command, null);
        }
    }

    private void ToggleRendering(ToggleButton button)
    {
        button.IsChecked = button.IsChecked != true;
        OnRenderingToggleChanged(button, new RoutedEventArgs());
    }

    private void ToggleFilter(MenuItem item)
    {
        item.IsChecked = !item.IsChecked;
        OnFilterItemClick(item, new RoutedEventArgs());
    }

    private void ExecuteContextMenuItemUnderCursor(MenuItem item)
    {
        if (_hasFocus)
        {
            ExecuteContextMenuItem(item);
        }
    }

    private void ExecuteContextMenuItem(MenuItem item)
    {
        if (_currentTool.Busy)
        {
            return;
        }

        UpdateContextMenu();
        if (item.IsVisible && item.Parent is not MenuItem { IsVisible: false })
        {
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        }
    }
}
