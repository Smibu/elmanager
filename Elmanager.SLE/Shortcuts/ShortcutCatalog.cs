using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using Elmanager.LevelEditor.Tools;
using Elmanager.SLE.Platform;

namespace Elmanager.SLE.Shortcuts;

internal static class ShortcutCatalog
{
    public static IReadOnlyList<ShortcutDefinition> All { get; } =
    [
        ..Commands("File",
            (EditorCommand.NewLevel, "New", new(Key.N, PlatformHotkeys.Command)),
            (EditorCommand.NewTab, "New tab", new(Key.T, PlatformHotkeys.Command)),
            (EditorCommand.OpenLevel, "Open", new(Key.O, PlatformHotkeys.Command)),
            (EditorCommand.OpenInNewTab, "Open in new tab", new(Key.O, PlatformHotkeys.Command | KeyModifiers.Shift)),
            (EditorCommand.SaveLevel, "Save", new(Key.S, PlatformHotkeys.Command)),
            (EditorCommand.SaveLevelAs, "Save as", null),
            (EditorCommand.SaveAsPicture, "Save as picture", new(Key.P, PlatformHotkeys.Command)),
            (EditorCommand.RenameLevel, "Rename level file", null),
            (EditorCommand.DeleteLevel, "Delete level", null),
            (EditorCommand.PreviousLevel, "Previous level", new(Key.F2)),
            (EditorCommand.NextLevel, "Next level", new(Key.F3)),
            (EditorCommand.ImportLevels, "Import level(s)/image(s)", new(Key.V, PlatformHotkeys.Command)),
            (EditorCommand.SelectLgrFolder, "Select LGR folder", null),
            (EditorCommand.CloseTab, "Close tab", new(Key.W, PlatformHotkeys.Command)),
            (EditorCommand.Exit, "Exit", null)),

        ..Commands("Editing",
            (EditorCommand.Undo, "Undo", new(Key.Z, PlatformHotkeys.Command)),
            (EditorCommand.Redo, "Redo", PlatformHotkeys.Redo),
            (EditorCommand.QuickGrass, "QuickGrass", new(Key.G, PlatformHotkeys.Command)),
            (EditorCommand.DeleteAllGrass, "Delete all grass", new(Key.D, PlatformHotkeys.Command)),
            (EditorCommand.CheckTopology, "Check topology", new(Key.F6)),
            (EditorCommand.LevelProperties, "Level properties", new(Key.F4)),
            (EditorCommand.OpenSettings, "Settings", new(Key.F7)),
            (EditorCommand.About, "About SLE", null)),

        ..Commands("Tools",
            (EditorCommand.SelectTool, "Select", new(Key.S)),
            (EditorCommand.VertexTool, "Vertex", new(Key.V)),
            (EditorCommand.DrawTool, "Draw", new(Key.D)),
            (EditorCommand.ObjectTool, "Object", new(Key.O)),
            (EditorCommand.PipeTool, "Pipe", new(Key.P)),
            (EditorCommand.EllipseTool, "Ellipse", new(Key.E)),
            (EditorCommand.PolyOpTool, "PolyOp", new(Key.L)),
            (EditorCommand.FrameTool, "Frame", new(Key.F)),
            (EditorCommand.SmoothenTool, "Smoothen", new(Key.M)),
            (EditorCommand.CutConnectTool, "Cut/connect", new(Key.C)),
            (EditorCommand.AutoGrassTool, "AutoGrass", new(Key.A)),
            (EditorCommand.PictureTool, "Picture", new(Key.I)),
            (EditorCommand.TextTool, "Text", new(Key.T)),
            (EditorCommand.ShapeTool, "Shape", new(Key.H))),

        ..Commands("Selection",
            (EditorCommand.SelectAll, "Select all", new(Key.A, PlatformHotkeys.Command)),
            (EditorCommand.CopySelection, "Copy", new(Key.C, PlatformHotkeys.Command)),
            (EditorCommand.CopySelectionAndSnapToGrid, "Copy and snap to grid", new(Key.C, PlatformHotkeys.Command | KeyModifiers.Shift)),
            (EditorCommand.DeleteSelection, "Delete", new(Key.Delete)),
            (EditorCommand.MirrorHorizontally, "Mirror horizontally", new(Key.M, PlatformHotkeys.Command)),
            (EditorCommand.MirrorVertically, "Mirror vertically", new(Key.M, PlatformHotkeys.Command | KeyModifiers.Shift)),
            (EditorCommand.SaveAsShape, "Save as shape", null),
            (EditorCommand.Union, "Union", new(Key.OemComma)),
            (EditorCommand.Difference, "Difference", new(Key.OemPeriod)),
            (EditorCommand.Intersection, "Intersection", null),
            (EditorCommand.SymmetricDifference, "Symmetric difference", new(Key.Oem2)),
            (EditorCommand.FixSelfIntersections, "Fix self-intersections", new(Key.F9)),
            (EditorCommand.Texturize, "Texturize", new(Key.Oem5)),
            (EditorCommand.ConvertToApples, "Convert to apples", null),
            (EditorCommand.ConvertToKillers, "Convert to killers", null),
            (EditorCommand.ConvertToFlowers, "Convert to flowers", null),
            (EditorCommand.ConvertToPictures, "Convert to pictures", null),
            (EditorCommand.DeselectGround, "Deselect ground polygons", null),
            (EditorCommand.DeselectGrass, "Deselect grass polygons", null),
            (EditorCommand.DeselectApples, "Deselect apples", null),
            (EditorCommand.DeselectKillers, "Deselect killers", null),
            (EditorCommand.DeselectFlowers, "Deselect flowers", null),
            (EditorCommand.DeselectPictures, "Deselect pictures", null),
            (EditorCommand.DeselectTextures, "Deselect textures", null)),

        ..Commands("Selection filter",
            (EditorCommand.EnableAllFilters, "Enable all", null),
            (EditorCommand.DisableAllFilters, "Disable all", null),
            (EditorCommand.ToggleGroundFilter, "Ground polygons", null),
            (EditorCommand.ToggleGrassFilter, "Grass polygons", null),
            (EditorCommand.ToggleApplesFilter, "Apples", null),
            (EditorCommand.ToggleKillersFilter, "Killers", null),
            (EditorCommand.ToggleFlowersFilter, "Flowers", null),
            (EditorCommand.ToggleStartFilter, "Start", null),
            (EditorCommand.TogglePicturesFilter, "Pictures", null),
            (EditorCommand.ToggleTexturesFilter, "Textures", null)),

        ..Commands("Element under cursor",
            (EditorCommand.ToggleGrass, "Toggle grass", null),
            (EditorCommand.GravityNone, "Gravity none", null),
            (EditorCommand.GravityUp, "Gravity up", null),
            (EditorCommand.GravityDown, "Gravity down", null),
            (EditorCommand.GravityLeft, "Gravity left", null),
            (EditorCommand.GravityRight, "Gravity right", null),
            (EditorCommand.PictureProperties, "Picture properties", null),
            (EditorCommand.BringToFront, "Bring to front", null),
            (EditorCommand.SendToBack, "Send to back", null),
            (EditorCommand.SaveStartPosition, "Save start position", null),
            (EditorCommand.RestoreStartPosition, "Restore start position", null),
            (EditorCommand.MoveStartHere, "Move start here", null)),

        ..Commands("View",
            (EditorCommand.ZoomFill, "Zoom fill", new(Key.F5)),
            (EditorCommand.SetZoom, "Set zoom level", null),
            (EditorCommand.ToggleFullscreen, "Toggle fullscreen", new(Key.F11)),
            (EditorCommand.SplitRight, "Split view right", new(Key.E, PlatformHotkeys.Command)),
            (EditorCommand.SplitDown, "Split view down", new(Key.E, PlatformHotkeys.Command | KeyModifiers.Shift)),
            (EditorCommand.NextView, "Next view", new(Key.F8)),
            (EditorCommand.CloseView, "Close view", null),
            (EditorCommand.PreviousTab, "Previous tab", new(Key.Tab, KeyModifiers.Control | KeyModifiers.Shift)),
            (EditorCommand.NextTab, "Next tab", new(Key.Tab, KeyModifiers.Control)),
            (EditorCommand.ToggleGrid, "Show grid", null),
            (EditorCommand.ToggleSnapToGrid, "Snap to grid", null),
            (EditorCommand.ToggleLockGrid, "Lock grid", null),
            (EditorCommand.ToggleCrosshair, "Show crosshair", null),
            (EditorCommand.ToggleGrassEdges, "Show grass edges", null),
            (EditorCommand.ToggleInactiveGrassEdges, "Show inactive grass edges", null),
            (EditorCommand.ToggleGroundEdges, "Show ground edges", null),
            (EditorCommand.ToggleGround, "Show ground", null),
            (EditorCommand.ToggleVertices, "Show vertices", null),
            (EditorCommand.ToggleTextureFrames, "Show texture frames", null),
            (EditorCommand.TogglePictureFrames, "Show picture frames", null),
            (EditorCommand.ToggleObjectFrames, "Show object frames", null),
            (EditorCommand.ToggleGravityArrows, "Show gravity arrows", null),
            (EditorCommand.ToggleTextures, "Show textures", null),
            (EditorCommand.TogglePictures, "Show pictures", null),
            (EditorCommand.ToggleObjects, "Show objects", null),
            (EditorCommand.ToggleGrassVisibility, "Show grass", null),
            (EditorCommand.ToggleGroundTexture, "Show ground texture", null),
            (EditorCommand.ToggleSkyTexture, "Show sky texture", null),
            (EditorCommand.ToggleZoomTextures, "Zoom textures", null)),

        ..Commands("Playing",
            (EditorCommand.PlayPause, "Play/pause", new(Key.Enter)),
            (EditorCommand.StopPlaying, "Stop", null),
            (EditorCommand.OpenPlaySettings, "Playing settings", null)),

        ..Tool<SelectionTool>("Select tool",
            (ToolAction.SelectionTransform, "Transform selection", new(Key.Space)),
            (ToolAction.SelectionIncreaseAppleAnimation, "Increase apple animation number", new(Key.OemPlus)),
            (ToolAction.SelectionDecreaseAppleAnimation, "Decrease apple animation number", new(Key.OemMinus))),

        ..Tool<VertexTool>("Vertex tool",
            (ToolAction.VertexReverseDirection, "Reverse drawing direction", new(Key.Space))),

        ..Tool<DrawTool>("Draw tool",
            (ToolAction.DrawIncreaseThreshold, "Increase threshold", new(Key.OemPlus)),
            (ToolAction.DrawDecreaseThreshold, "Decrease threshold", new(Key.OemMinus))),

        ..Tool<ObjectTool>("Object tool",
            (ToolAction.ObjectChangeType, "Change object type", new(Key.Space)),
            (ToolAction.ObjectIncreaseAppleAnimation, "Increase apple animation number", new(Key.OemPlus)),
            (ToolAction.ObjectDecreaseAppleAnimation, "Decrease apple animation number", new(Key.OemMinus))),

        ..Tool<PipeTool>("Pipe tool",
            (ToolAction.PipeChangeAppleMode, "Change apple mode", new(Key.Space)),
            (ToolAction.PipeIncreaseRadius, "Increase radius", new(Key.OemPlus)),
            (ToolAction.PipeDecreaseRadius, "Decrease radius", new(Key.OemMinus)),
            (ToolAction.PipeIncreaseRadiusFast, "Increase radius quickly", new(Key.PageUp)),
            (ToolAction.PipeDecreaseRadiusFast, "Decrease radius quickly", new(Key.PageDown)),
            (ToolAction.PipeIncreaseApples, "Increase apple distance/amount", new(Key.OemPlus, KeyModifiers.Control)),
            (ToolAction.PipeDecreaseApples, "Decrease apple distance/amount", new(Key.OemMinus, KeyModifiers.Control))),

        ..Tool<EllipseTool>("Ellipse tool",
            (ToolAction.EllipseIncreaseSides, "Increase number of sides", new(Key.OemPlus)),
            (ToolAction.EllipseDecreaseSides, "Decrease number of sides", new(Key.OemMinus))),

        ..Tool<PolyOpTool>("PolyOp tool",
            (ToolAction.PolyOpChangeOperation, "Change operation", new(Key.Space))),

        ..Tool<FrameTool>("Frame tool",
            (ToolAction.FrameChangeType, "Change frame type", new(Key.Space)),
            (ToolAction.FrameIncreaseWidth, "Increase width", new(Key.OemPlus)),
            (ToolAction.FrameDecreaseWidth, "Decrease width", new(Key.OemMinus))),

        ..Tool<SmoothenTool>("Smoothen tool",
            (ToolAction.SmoothenSelected, "Smooth selected", new(Key.Space)),
            (ToolAction.UnsmoothenSelected, "Unsmooth selected", new(Key.Space, KeyModifiers.Control)),
            (ToolAction.SmoothenIncreasePrimary, "Increase steps/unsmooth length", new(Key.OemPlus)),
            (ToolAction.SmoothenDecreasePrimary, "Decrease steps/unsmooth length", new(Key.OemMinus)),
            (ToolAction.SmoothenIncreaseSecondary, "Increase vertex offset/unsmooth angle", new(Key.OemPlus, KeyModifiers.Control)),
            (ToolAction.SmoothenDecreaseSecondary, "Decrease vertex offset/unsmooth angle", new(Key.OemMinus, KeyModifiers.Control))),

        ..Tool<AutoGrassTool>("AutoGrass tool",
            (ToolAction.AutoGrassIncreaseThickness, "Increase thickness", new(Key.OemPlus)),
            (ToolAction.AutoGrassDecreaseThickness, "Decrease thickness", new(Key.OemMinus))),

        ..Tool<PictureTool>("Picture tool",
            (ToolAction.PictureSelectElement, "Select element type", new(Key.Space)),
            (ToolAction.PictureAnchorCenter, "Placement anchor: center", new(Key.D1)),
            (ToolAction.PictureAnchorTopLeft, "Placement anchor: top left", new(Key.D2)),
            (ToolAction.PictureAnchorTopRight, "Placement anchor: top right", new(Key.D3)),
            (ToolAction.PictureAnchorBottomLeft, "Placement anchor: bottom left", new(Key.D4)),
            (ToolAction.PictureAnchorBottomRight, "Placement anchor: bottom right", new(Key.D5))),

        ..Tool<CustomShapeTool>("Shape tool",
            (ToolAction.ShapeAnchorCenter, "Placement anchor: center", new(Key.D1)),
            (ToolAction.ShapeAnchorTopLeft, "Placement anchor: top left", new(Key.D2)),
            (ToolAction.ShapeAnchorTopRight, "Placement anchor: top right", new(Key.D3)),
            (ToolAction.ShapeAnchorBottomLeft, "Placement anchor: bottom left", new(Key.D4)),
            (ToolAction.ShapeAnchorBottomRight, "Placement anchor: bottom right", new(Key.D5)),
            (ToolAction.ShapeIncreaseScale, "Increase scaling factor", new(Key.OemPlus)),
            (ToolAction.ShapeDecreaseScale, "Decrease scaling factor", new(Key.OemMinus)),
            (ToolAction.ShapeChangeMirroring, "Change mirroring", new(Key.D6)),
            (ToolAction.ShapeRotateLeft, "Rotate left", new(Key.D7)),
            (ToolAction.ShapeResetRotation, "Reset rotation", new(Key.D8)),
            (ToolAction.ShapeRotateRight, "Rotate right", new(Key.D9)),
            (ToolAction.ShapeResetTransformations, "Reset all transformations", new(Key.D0))),

        ..Tool<TransformTool>("Transform tool",
            (ToolAction.TransformFinish, "Finish transforming", new(Key.Space)))
    ];

    private static readonly Dictionary<EditorCommand, ShortcutDefinition> ByCommand =
        All.Where(d => d.Command is not null).ToDictionary(d => d.Command!.Value);

    private static readonly Dictionary<ToolAction, ShortcutDefinition> ByToolAction =
        All.Where(d => d.ToolAction is not null).ToDictionary(d => d.ToolAction!.Value);

    public static ShortcutDefinition Get(EditorCommand command) => ByCommand[command];
    public static ShortcutDefinition Get(ToolAction action) => ByToolAction[action];

    private static IEnumerable<ShortcutDefinition> Commands(
        string category,
        params (EditorCommand Command, string Name, KeyGesture? DefaultGesture)[] commands) =>
        commands.Select(c =>
            new ShortcutDefinition(c.Command.ToString(), category, c.Name, c.DefaultGesture) { Command = c.Command });

    private static IEnumerable<ShortcutDefinition> Tool<TTool>(
        string category,
        params (ToolAction Action, string Name, KeyGesture DefaultGesture)[] actions)
        where TTool : IEditorTool =>
        actions.Select(a => new ShortcutDefinition(a.Action.ToString(), category, a.Name, a.DefaultGesture)
        {
            ToolAction = a.Action,
            ToolType = typeof(TTool)
        });
}
