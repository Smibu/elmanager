using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Elmanager.Geometry;
using Elmanager.Lev;
using Elmanager.LevelEditor;
using Elmanager.LevelEditor.Tools;
using Elmanager.Physics;
using Elmanager.SLE.Shortcuts;
using Vector = Elmanager.Geometry.Vector;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private Vector _contextMenuClickPosition;

    private bool IsLgrLoaded => ActiveView.Renderer?.OpenGlLgr != null;
    private int SelectedElementCount => Controller.SelectedElementCount;

    private void OnEditorContextMenuOpening(object? sender, CancelEventArgs e)
    {
        if (_currentTool.Busy)
        {
            e.Cancel = true;
            return;
        }

        _playController.FollowDriver = false;
        UpdateContextMenu();

        e.Cancel = !EditorContextMenu.Items
            .OfType<MenuItem>()
            .Any(item => item.IsVisible);
    }

    private void UpdateContextMenu()
    {
        var p = ActiveView.LastMouseCoords;
        _contextMenuClickPosition = p;

        Controller.UpdateSelectionInfo();

        var hitTester = _tools.SelectionTool;
        var info = hitTester.GetNearestVertexInfo(p);
        var nearestObjectIndex = hitTester.GetNearestObjectIndex(p);
        var nearestPictureIndex = hitTester.GetNearestPictureIndex(p);
        var player = _playController.GetNearestDriverBodyPart(p, hitTester.CaptureRadiusScaled);

        CtxCopyMenuItem.IsVisible = false;
        CtxDeleteMenuItem.IsVisible = false;
        CtxGravityNoneMenuItem.IsVisible = false;
        CtxGravityUpMenuItem.IsVisible = false;
        CtxGravityDownMenuItem.IsVisible = false;
        CtxGravityLeftMenuItem.IsVisible = false;
        CtxGravityRightMenuItem.IsVisible = false;
        CtxIncreaseAnimationMenuItem.IsVisible = false;
        CtxDecreaseAnimationMenuItem.IsVisible = false;
        CtxGrassMenuItem.IsVisible = false;
        CtxPicturePropertiesMenuItem.IsVisible = false;
        CtxTransformMenuItem.IsVisible = false;
        CtxBringToFrontMenuItem.IsVisible = false;
        CtxSendToBackMenuItem.IsVisible = false;
        CtxConvertMenuItem.IsVisible = false;
        CtxSaveStartPositionMenuItem.IsVisible = false;
        CtxRestoreStartPositionMenuItem.IsVisible = false;
        CtxMoveStartHereMenuItem.IsVisible = ReferenceEquals(_currentTool, _tools.SelectionTool);
        CtxSaveShapeMenuItem.IsVisible = false;

        CtxGravityNoneMenuItem.IsChecked = false;
        CtxGravityUpMenuItem.IsChecked = false;
        CtxGravityDownMenuItem.IsChecked = false;
        CtxGravityLeftMenuItem.IsChecked = false;
        CtxGravityRightMenuItem.IsChecked = false;

        if (SelectedElementCount > 0)
        {
            CtxCopyMenuItem.IsVisible = true;
            CtxDeleteMenuItem.IsVisible = true;
            CtxConvertMenuItem.IsVisible = true;
            CtxPicturesConvertItem.IsVisible = IsLgrLoaded;
        }

        if (SelectedElementCount > 1)
        {
            ShowSelectionToolItem(CtxTransformMenuItem, ToolAction.SelectionTransform);
        }

        Controller.SelectedObjectIndex = nearestObjectIndex;
        if (nearestObjectIndex >= 0)
        {
            CtxBringToFrontMenuItem.IsVisible = true;
            CtxSendToBackMenuItem.IsVisible = true;
            switch (Controller.Lev.Objects[nearestObjectIndex].Type)
            {
                case ObjectType.Apple:
                    ShowSelectionToolItem(CtxIncreaseAnimationMenuItem, ToolAction.SelectionIncreaseAppleAnimation);
                    ShowSelectionToolItem(CtxDecreaseAnimationMenuItem, ToolAction.SelectionDecreaseAppleAnimation);
                    CtxGravityNoneMenuItem.IsVisible = true;
                    CtxGravityUpMenuItem.IsVisible = true;
                    CtxGravityDownMenuItem.IsVisible = true;
                    CtxGravityLeftMenuItem.IsVisible = true;
                    CtxGravityRightMenuItem.IsVisible = true;
                    switch (Controller.Lev.Objects[nearestObjectIndex].AppleType)
                    {
                        case AppleType.Normal:
                            UpdateGravityMenu(CtxGravityNoneMenuItem);
                            break;
                        case AppleType.GravityUp:
                            UpdateGravityMenu(CtxGravityUpMenuItem);
                            break;
                        case AppleType.GravityDown:
                            UpdateGravityMenu(CtxGravityDownMenuItem);
                            break;
                        case AppleType.GravityLeft:
                            UpdateGravityMenu(CtxGravityLeftMenuItem);
                            break;
                        case AppleType.GravityRight:
                            UpdateGravityMenu(CtxGravityRightMenuItem);
                            break;
                    }

                    break;
                case ObjectType.Start when Settings.EnableStartPositionFeature:
                    CtxSaveStartPositionMenuItem.IsVisible = true;
                    if (Controller.SavedStartPosition != null)
                    {
                        CtxRestoreStartPositionMenuItem.IsVisible = true;
                    }

                    break;
            }
        }

        if (info is { } nearest)
        {
            CtxGrassMenuItem.IsVisible = true;
            Controller.GrassInfo = nearest;
            if (nearest.Polygon.IsGrass)
            {
                CtxBringToFrontMenuItem.IsVisible = true;
                CtxSendToBackMenuItem.IsVisible = true;
            }
        }

        Controller.SelectedPictureIndex = nearestPictureIndex;
        if (nearestPictureIndex >= 0)
        {
            CtxPicturePropertiesMenuItem.IsVisible = true;
            CtxBringToFrontMenuItem.IsVisible = true;
            CtxSendToBackMenuItem.IsVisible = true;
        }

        if (Controller.SelectedPolygonCount > 0)
        {
            var allGrassSelected = Controller.Lev.Polygons
                .Where(pol => pol.Vertices.Any(v => v.Mark == VectorMark.Selected))
                .All(pol => pol.IsGrass);
            CtxSaveShapeMenuItem.IsVisible = !allGrassSelected;
        }

        if (player != null && nearestObjectIndex < 0 && _playController.ActiveDriver is { } driver)
        {
            CtxGravityUpMenuItem.IsVisible = true;
            CtxGravityDownMenuItem.IsVisible = true;
            CtxGravityLeftMenuItem.IsVisible = true;
            CtxGravityRightMenuItem.IsVisible = true;
            switch (driver.GravityDirection)
            {
                case GravityDirection.Up:
                    UpdateGravityMenu(CtxGravityUpMenuItem);
                    break;
                case GravityDirection.Down:
                    UpdateGravityMenu(CtxGravityDownMenuItem);
                    break;
                case GravityDirection.Left:
                    UpdateGravityMenu(CtxGravityLeftMenuItem);
                    break;
                case GravityDirection.Right:
                    UpdateGravityMenu(CtxGravityRightMenuItem);
                    break;
            }
        }
    }

    private void ShowSelectionToolItem(MenuItem item, ToolAction action)
    {
        item.IsVisible = true;
        SetMenuItemShortcut(
            item,
            ReferenceEquals(_currentTool, _tools.SelectionTool) ? ShortcutCatalog.Get(action) : null);
    }

    private void UpdateGravityMenu(MenuItem chosen)
    {
        CtxGravityNoneMenuItem.IsChecked = ReferenceEquals(chosen, CtxGravityNoneMenuItem);
        CtxGravityUpMenuItem.IsChecked = ReferenceEquals(chosen, CtxGravityUpMenuItem);
        CtxGravityDownMenuItem.IsChecked = ReferenceEquals(chosen, CtxGravityDownMenuItem);
        CtxGravityLeftMenuItem.IsChecked = ReferenceEquals(chosen, CtxGravityLeftMenuItem);
        CtxGravityRightMenuItem.IsChecked = ReferenceEquals(chosen, CtxGravityRightMenuItem);
    }

    private void OnCtxTransformClick(object? sender, RoutedEventArgs e) => TransformSelection();

    private void OnCtxToggleGrassClick(object? sender, RoutedEventArgs e)
    {
        if (Controller.WouldToggleGrassLeaveNoGroundPolygons())
        {
            ShowError("At least one ground polygon must remain in the level.", "Unable to toggle grass");
            return;
        }

        Controller.ToggleGrass();
        RedrawScene();
    }

    private void OnCtxGravityClick(object? sender, RoutedEventArgs e)
    {
        AppleType chosenAppleType;
        if (ReferenceEquals(sender, CtxGravityNoneMenuItem))
        {
            chosenAppleType = AppleType.Normal;
        }
        else if (ReferenceEquals(sender, CtxGravityUpMenuItem))
        {
            chosenAppleType = AppleType.GravityUp;
        }
        else if (ReferenceEquals(sender, CtxGravityDownMenuItem))
        {
            chosenAppleType = AppleType.GravityDown;
        }
        else if (ReferenceEquals(sender, CtxGravityLeftMenuItem))
        {
            chosenAppleType = AppleType.GravityLeft;
        }
        else
        {
            chosenAppleType = AppleType.GravityRight;
        }

        Controller.HandleGravity(chosenAppleType, _playController);
        RedrawScene();
    }

    private void OnCtxAnimationNumberClick(object? sender, RoutedEventArgs e)
    {
        _tools.SelectionTool.AdjustAppleAnimation(
            _contextMenuClickPosition,
            ReferenceEquals(sender, CtxIncreaseAnimationMenuItem) ? 1 : -1);
        RedrawScene();
    }

    private async void OnCtxPicturePropertiesClick(object? sender, RoutedEventArgs e) =>
        await Controller.ShowPictureProperties(Settings.AlwaysSetDefaultsInPictureTool);

    private void OnCtxBringToFrontClick(object? sender, RoutedEventArgs e)
    {
        Controller.BringToFront();
        RedrawScene();
    }

    private void OnCtxSendToBackClick(object? sender, RoutedEventArgs e)
    {
        Controller.SendToBack();
        RedrawScene();
    }

    private async void OnCtxConvertClick(object? sender, RoutedEventArgs e)
    {
        ObjectType? objType = null;
        if (ReferenceEquals(sender, CtxApplesConvertItem))
        {
            objType = ObjectType.Apple;
        }
        else if (ReferenceEquals(sender, CtxKillersConvertItem))
        {
            objType = ObjectType.Killer;
        }
        else if (ReferenceEquals(sender, CtxFlowersConvertItem))
        {
            objType = ObjectType.Flower;
        }

        await Controller.ConvertSelected(objType);
        RedrawScene();
    }

    private void OnCtxSaveStartPositionClick(object? sender, RoutedEventArgs e)
    {
        Controller.SaveStartPosition(Controller.Lev);
        RedrawScene();
    }

    private void OnCtxRestoreStartPositionClick(object? sender, RoutedEventArgs e)
    {
        var mod = Controller.RestoreStartPosition();
        if (mod != LevModification.Nothing)
        {
            SetModified(mod);
            RedrawScene();
        }
    }

    private void OnCtxMoveStartHereClick(object? sender, RoutedEventArgs e)
    {
        var mod = Controller.MoveStartHere(_contextMenuClickPosition);
        if (mod != LevModification.Nothing)
        {
            SetModified(mod);
            RedrawScene();
        }
    }

    private async void OnCtxSaveShapeClick(object? sender, RoutedEventArgs e) =>
        await _tools.CustomShapeTool.SaveShape();
}
