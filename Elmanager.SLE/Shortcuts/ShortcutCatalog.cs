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
        Command(EditorCommand.NewLevel, "File", "New", new KeyGesture(Key.N, PlatformHotkeys.Command)),
        Command(EditorCommand.OpenLevel, "File", "Open", new KeyGesture(Key.O, PlatformHotkeys.Command)),
        Command(EditorCommand.SaveLevel, "File", "Save", new KeyGesture(Key.S, PlatformHotkeys.Command)),
        Command(EditorCommand.SaveLevelAs, "File", "Save as"),
        Command(EditorCommand.SaveAsPicture, "File", "Save as picture", new KeyGesture(Key.P, PlatformHotkeys.Command)),
        Command(EditorCommand.RenameLevel, "File", "Rename level file"),
        Command(EditorCommand.DeleteLevel, "File", "Delete level"),
        Command(EditorCommand.PreviousLevel, "File", "Previous level", new KeyGesture(Key.F2)),
        Command(EditorCommand.NextLevel, "File", "Next level", new KeyGesture(Key.F3)),
        Command(EditorCommand.ImportLevels, "File", "Import level(s)/image(s)", new KeyGesture(Key.V, PlatformHotkeys.Command)),
        Command(EditorCommand.SelectLgrFolder, "File", "Select LGR folder"),
        Command(EditorCommand.Exit, "File", "Exit"),

        Command(EditorCommand.Undo, "Editing", "Undo", new KeyGesture(Key.Z, PlatformHotkeys.Command)),
        Command(EditorCommand.Redo, "Editing", "Redo", PlatformHotkeys.Redo),
        Command(EditorCommand.QuickGrass, "Editing", "QuickGrass", new KeyGesture(Key.G, PlatformHotkeys.Command)),
        Command(EditorCommand.DeleteAllGrass, "Editing", "Delete all grass", new KeyGesture(Key.D, PlatformHotkeys.Command)),
        Command(EditorCommand.CheckTopology, "Editing", "Check topology", new KeyGesture(Key.F6)),
        Command(EditorCommand.LevelProperties, "Editing", "Level properties", new KeyGesture(Key.F4)),
        Command(EditorCommand.OpenSettings, "Editing", "Settings", new KeyGesture(Key.F7)),
        Command(EditorCommand.About, "Editing", "About SLE"),

        Command(EditorCommand.SelectTool, "Tools", "Select", new KeyGesture(Key.S)),
        Command(EditorCommand.VertexTool, "Tools", "Vertex", new KeyGesture(Key.V)),
        Command(EditorCommand.DrawTool, "Tools", "Draw", new KeyGesture(Key.D)),
        Command(EditorCommand.ObjectTool, "Tools", "Object", new KeyGesture(Key.O)),
        Command(EditorCommand.PipeTool, "Tools", "Pipe", new KeyGesture(Key.P)),
        Command(EditorCommand.EllipseTool, "Tools", "Ellipse", new KeyGesture(Key.E)),
        Command(EditorCommand.PolyOpTool, "Tools", "PolyOp", new KeyGesture(Key.L)),
        Command(EditorCommand.FrameTool, "Tools", "Frame", new KeyGesture(Key.F)),
        Command(EditorCommand.SmoothenTool, "Tools", "Smoothen", new KeyGesture(Key.M)),
        Command(EditorCommand.CutConnectTool, "Tools", "Cut/connect", new KeyGesture(Key.C)),
        Command(EditorCommand.AutoGrassTool, "Tools", "AutoGrass", new KeyGesture(Key.A)),
        Command(EditorCommand.PictureTool, "Tools", "Picture", new KeyGesture(Key.I)),
        Command(EditorCommand.TextTool, "Tools", "Text", new KeyGesture(Key.T)),
        Command(EditorCommand.ShapeTool, "Tools", "Shape", new KeyGesture(Key.H)),

        Command(EditorCommand.SelectAll, "Selection", "Select all", new KeyGesture(Key.A, PlatformHotkeys.Command)),
        Command(EditorCommand.CopySelection, "Selection", "Copy", new KeyGesture(Key.C, PlatformHotkeys.Command)),
        Command(EditorCommand.CopySelectionAndSnapToGrid, "Selection", "Copy and snap to grid", new KeyGesture(Key.C, PlatformHotkeys.Command | KeyModifiers.Shift)),
        Command(EditorCommand.TransformSelection, "Selection", "Transform"),
        Command(EditorCommand.DeleteSelection, "Selection", "Delete", new KeyGesture(Key.Delete)),
        Command(EditorCommand.MirrorHorizontally, "Selection", "Mirror horizontally", new KeyGesture(Key.M, PlatformHotkeys.Command)),
        Command(EditorCommand.MirrorVertically, "Selection", "Mirror vertically", new KeyGesture(Key.M, PlatformHotkeys.Command | KeyModifiers.Shift)),
        Command(EditorCommand.SaveAsShape, "Selection", "Save as shape"),
        Command(EditorCommand.Union, "Selection", "Union", new KeyGesture(Key.OemComma)),
        Command(EditorCommand.Difference, "Selection", "Difference", new KeyGesture(Key.OemPeriod)),
        Command(EditorCommand.Intersection, "Selection", "Intersection"),
        Command(EditorCommand.SymmetricDifference, "Selection", "Symmetric difference", new KeyGesture(Key.Oem2)),
        Command(EditorCommand.FixSelfIntersections, "Selection", "Fix self-intersections", new KeyGesture(Key.F9)),
        Command(EditorCommand.Texturize, "Selection", "Texturize", new KeyGesture(Key.Oem5)),
        Command(EditorCommand.ConvertToApples, "Selection", "Convert to apples"),
        Command(EditorCommand.ConvertToKillers, "Selection", "Convert to killers"),
        Command(EditorCommand.ConvertToFlowers, "Selection", "Convert to flowers"),
        Command(EditorCommand.ConvertToPictures, "Selection", "Convert to pictures"),
        Command(EditorCommand.DeselectGround, "Selection", "Deselect ground polygons"),
        Command(EditorCommand.DeselectGrass, "Selection", "Deselect grass polygons"),
        Command(EditorCommand.DeselectApples, "Selection", "Deselect apples"),
        Command(EditorCommand.DeselectKillers, "Selection", "Deselect killers"),
        Command(EditorCommand.DeselectFlowers, "Selection", "Deselect flowers"),
        Command(EditorCommand.DeselectPictures, "Selection", "Deselect pictures"),
        Command(EditorCommand.DeselectTextures, "Selection", "Deselect textures"),

        Command(EditorCommand.EnableAllFilters, "Selection filter", "Enable all"),
        Command(EditorCommand.DisableAllFilters, "Selection filter", "Disable all"),
        Command(EditorCommand.ToggleGroundFilter, "Selection filter", "Ground polygons"),
        Command(EditorCommand.ToggleGrassFilter, "Selection filter", "Grass polygons"),
        Command(EditorCommand.ToggleApplesFilter, "Selection filter", "Apples"),
        Command(EditorCommand.ToggleKillersFilter, "Selection filter", "Killers"),
        Command(EditorCommand.ToggleFlowersFilter, "Selection filter", "Flowers"),
        Command(EditorCommand.ToggleStartFilter, "Selection filter", "Start"),
        Command(EditorCommand.TogglePicturesFilter, "Selection filter", "Pictures"),
        Command(EditorCommand.ToggleTexturesFilter, "Selection filter", "Textures"),

        Command(EditorCommand.ToggleGrass, "Element under cursor", "Toggle grass"),
        Command(EditorCommand.GravityNone, "Element under cursor", "Gravity none"),
        Command(EditorCommand.GravityUp, "Element under cursor", "Gravity up"),
        Command(EditorCommand.GravityDown, "Element under cursor", "Gravity down"),
        Command(EditorCommand.GravityLeft, "Element under cursor", "Gravity left"),
        Command(EditorCommand.GravityRight, "Element under cursor", "Gravity right"),
        Command(EditorCommand.PictureProperties, "Element under cursor", "Picture properties"),
        Command(EditorCommand.BringToFront, "Element under cursor", "Bring to front"),
        Command(EditorCommand.SendToBack, "Element under cursor", "Send to back"),
        Command(EditorCommand.SaveStartPosition, "Element under cursor", "Save start position"),
        Command(EditorCommand.RestoreStartPosition, "Element under cursor", "Restore start position"),
        Command(EditorCommand.MoveStartHere, "Element under cursor", "Move start here"),

        Command(EditorCommand.ZoomFill, "View", "Zoom fill", new KeyGesture(Key.F5)),
        Command(EditorCommand.SetZoom, "View", "Set zoom level"),
        Command(EditorCommand.ToggleFullscreen, "View", "Toggle fullscreen", new KeyGesture(Key.F11)),
        Command(EditorCommand.ToggleGrid, "View", "Show grid"),
        Command(EditorCommand.ToggleSnapToGrid, "View", "Snap to grid"),
        Command(EditorCommand.ToggleLockGrid, "View", "Lock grid"),
        Command(EditorCommand.ToggleCrosshair, "View", "Show crosshair"),
        Command(EditorCommand.ToggleGrassEdges, "View", "Show grass edges"),
        Command(EditorCommand.ToggleInactiveGrassEdges, "View", "Show inactive grass edges"),
        Command(EditorCommand.ToggleGroundEdges, "View", "Show ground edges"),
        Command(EditorCommand.ToggleGround, "View", "Show ground"),
        Command(EditorCommand.ToggleVertices, "View", "Show vertices"),
        Command(EditorCommand.ToggleTextureFrames, "View", "Show texture frames"),
        Command(EditorCommand.TogglePictureFrames, "View", "Show picture frames"),
        Command(EditorCommand.ToggleObjectFrames, "View", "Show object frames"),
        Command(EditorCommand.ToggleGravityArrows, "View", "Show gravity arrows"),
        Command(EditorCommand.ToggleTextures, "View", "Show textures"),
        Command(EditorCommand.TogglePictures, "View", "Show pictures"),
        Command(EditorCommand.ToggleObjects, "View", "Show objects"),
        Command(EditorCommand.ToggleGrassVisibility, "View", "Show grass"),
        Command(EditorCommand.ToggleGroundTexture, "View", "Show ground texture"),
        Command(EditorCommand.ToggleSkyTexture, "View", "Show sky texture"),
        Command(EditorCommand.ToggleZoomTextures, "View", "Zoom textures"),

        Command(EditorCommand.PlayPause, "Playing", "Play/pause", new KeyGesture(Key.Enter)),
        Command(EditorCommand.StopPlaying, "Playing", "Stop"),
        Command(EditorCommand.OpenPlaySettings, "Playing", "Playing settings"),

        Tool<SelectionTool>(ToolAction.SelectionTransform, "Select tool", "Transform selection", new KeyGesture(Key.Space)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation1, "Select tool", "Set apple animation number to 1", new KeyGesture(Key.D1)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation2, "Select tool", "Set apple animation number to 2", new KeyGesture(Key.D2)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation3, "Select tool", "Set apple animation number to 3", new KeyGesture(Key.D3)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation4, "Select tool", "Set apple animation number to 4", new KeyGesture(Key.D4)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation5, "Select tool", "Set apple animation number to 5", new KeyGesture(Key.D5)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation6, "Select tool", "Set apple animation number to 6", new KeyGesture(Key.D6)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation7, "Select tool", "Set apple animation number to 7", new KeyGesture(Key.D7)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation8, "Select tool", "Set apple animation number to 8", new KeyGesture(Key.D8)),
        Tool<SelectionTool>(ToolAction.SelectionAppleAnimation9, "Select tool", "Set apple animation number to 9", new KeyGesture(Key.D9)),

        Tool<VertexTool>(ToolAction.VertexReverseDirection, "Vertex tool", "Reverse drawing direction", new KeyGesture(Key.Space)),

        Tool<DrawTool>(ToolAction.DrawIncreaseThreshold, "Draw tool", "Increase threshold", new KeyGesture(Key.OemPlus)),
        Tool<DrawTool>(ToolAction.DrawDecreaseThreshold, "Draw tool", "Decrease threshold", new KeyGesture(Key.OemMinus)),

        Tool<ObjectTool>(ToolAction.ObjectChangeType, "Object tool", "Change object type", new KeyGesture(Key.Space)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation1, "Object tool", "Set apple animation number to 1", new KeyGesture(Key.D1)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation2, "Object tool", "Set apple animation number to 2", new KeyGesture(Key.D2)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation3, "Object tool", "Set apple animation number to 3", new KeyGesture(Key.D3)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation4, "Object tool", "Set apple animation number to 4", new KeyGesture(Key.D4)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation5, "Object tool", "Set apple animation number to 5", new KeyGesture(Key.D5)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation6, "Object tool", "Set apple animation number to 6", new KeyGesture(Key.D6)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation7, "Object tool", "Set apple animation number to 7", new KeyGesture(Key.D7)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation8, "Object tool", "Set apple animation number to 8", new KeyGesture(Key.D8)),
        Tool<ObjectTool>(ToolAction.ObjectAppleAnimation9, "Object tool", "Set apple animation number to 9", new KeyGesture(Key.D9)),

        Tool<PipeTool>(ToolAction.PipeChangeAppleMode, "Pipe tool", "Change apple mode", new KeyGesture(Key.Space)),
        Tool<PipeTool>(ToolAction.PipeIncreaseRadius, "Pipe tool", "Increase radius", new KeyGesture(Key.OemPlus)),
        Tool<PipeTool>(ToolAction.PipeDecreaseRadius, "Pipe tool", "Decrease radius", new KeyGesture(Key.OemMinus)),
        Tool<PipeTool>(ToolAction.PipeIncreaseRadiusFast, "Pipe tool", "Increase radius quickly", new KeyGesture(Key.PageUp)),
        Tool<PipeTool>(ToolAction.PipeDecreaseRadiusFast, "Pipe tool", "Decrease radius quickly", new KeyGesture(Key.PageDown)),
        Tool<PipeTool>(ToolAction.PipeIncreaseApples, "Pipe tool", "Increase apple distance/amount", new KeyGesture(Key.OemPlus, KeyModifiers.Control)),
        Tool<PipeTool>(ToolAction.PipeDecreaseApples, "Pipe tool", "Decrease apple distance/amount", new KeyGesture(Key.OemMinus, KeyModifiers.Control)),

        Tool<EllipseTool>(ToolAction.EllipseIncreaseSides, "Ellipse tool", "Increase number of sides", new KeyGesture(Key.OemPlus)),
        Tool<EllipseTool>(ToolAction.EllipseDecreaseSides, "Ellipse tool", "Decrease number of sides", new KeyGesture(Key.OemMinus)),

        Tool<PolyOpTool>(ToolAction.PolyOpChangeOperation, "PolyOp tool", "Change operation", new KeyGesture(Key.Space)),

        Tool<FrameTool>(ToolAction.FrameChangeType, "Frame tool", "Change frame type", new KeyGesture(Key.Space)),
        Tool<FrameTool>(ToolAction.FrameIncreaseWidth, "Frame tool", "Increase width", new KeyGesture(Key.OemPlus)),
        Tool<FrameTool>(ToolAction.FrameDecreaseWidth, "Frame tool", "Decrease width", new KeyGesture(Key.OemMinus)),

        Tool<SmoothenTool>(ToolAction.SmoothenSelected, "Smoothen tool", "Smooth selected", new KeyGesture(Key.Space)),
        Tool<SmoothenTool>(ToolAction.UnsmoothenSelected, "Smoothen tool", "Unsmooth selected", new KeyGesture(Key.Space, KeyModifiers.Control)),
        Tool<SmoothenTool>(ToolAction.SmoothenIncreasePrimary, "Smoothen tool", "Increase steps/unsmooth length", new KeyGesture(Key.OemPlus)),
        Tool<SmoothenTool>(ToolAction.SmoothenDecreasePrimary, "Smoothen tool", "Decrease steps/unsmooth length", new KeyGesture(Key.OemMinus)),
        Tool<SmoothenTool>(ToolAction.SmoothenIncreaseSecondary, "Smoothen tool", "Increase vertex offset/unsmooth angle", new KeyGesture(Key.OemPlus, KeyModifiers.Control)),
        Tool<SmoothenTool>(ToolAction.SmoothenDecreaseSecondary, "Smoothen tool", "Decrease vertex offset/unsmooth angle", new KeyGesture(Key.OemMinus, KeyModifiers.Control)),

        Tool<AutoGrassTool>(ToolAction.AutoGrassIncreaseThickness, "AutoGrass tool", "Increase thickness", new KeyGesture(Key.OemPlus)),
        Tool<AutoGrassTool>(ToolAction.AutoGrassDecreaseThickness, "AutoGrass tool", "Decrease thickness", new KeyGesture(Key.OemMinus)),

        Tool<PictureTool>(ToolAction.PictureSelectElement, "Picture tool", "Select element type", new KeyGesture(Key.Space)),
        Tool<PictureTool>(ToolAction.PictureAnchorCenter, "Picture tool", "Placement anchor: center", new KeyGesture(Key.D1)),
        Tool<PictureTool>(ToolAction.PictureAnchorTopLeft, "Picture tool", "Placement anchor: top left", new KeyGesture(Key.D2)),
        Tool<PictureTool>(ToolAction.PictureAnchorTopRight, "Picture tool", "Placement anchor: top right", new KeyGesture(Key.D3)),
        Tool<PictureTool>(ToolAction.PictureAnchorBottomLeft, "Picture tool", "Placement anchor: bottom left", new KeyGesture(Key.D4)),
        Tool<PictureTool>(ToolAction.PictureAnchorBottomRight, "Picture tool", "Placement anchor: bottom right", new KeyGesture(Key.D5)),

        Tool<CustomShapeTool>(ToolAction.ShapeAnchorCenter, "Shape tool", "Placement anchor: center", new KeyGesture(Key.D1)),
        Tool<CustomShapeTool>(ToolAction.ShapeAnchorTopLeft, "Shape tool", "Placement anchor: top left", new KeyGesture(Key.D2)),
        Tool<CustomShapeTool>(ToolAction.ShapeAnchorTopRight, "Shape tool", "Placement anchor: top right", new KeyGesture(Key.D3)),
        Tool<CustomShapeTool>(ToolAction.ShapeAnchorBottomLeft, "Shape tool", "Placement anchor: bottom left", new KeyGesture(Key.D4)),
        Tool<CustomShapeTool>(ToolAction.ShapeAnchorBottomRight, "Shape tool", "Placement anchor: bottom right", new KeyGesture(Key.D5)),
        Tool<CustomShapeTool>(ToolAction.ShapeIncreaseScale, "Shape tool", "Increase scaling factor", new KeyGesture(Key.OemPlus)),
        Tool<CustomShapeTool>(ToolAction.ShapeDecreaseScale, "Shape tool", "Decrease scaling factor", new KeyGesture(Key.OemMinus)),
        Tool<CustomShapeTool>(ToolAction.ShapeChangeMirroring, "Shape tool", "Change mirroring", new KeyGesture(Key.D6)),
        Tool<CustomShapeTool>(ToolAction.ShapeRotateLeft, "Shape tool", "Rotate left", new KeyGesture(Key.D7)),
        Tool<CustomShapeTool>(ToolAction.ShapeResetRotation, "Shape tool", "Reset rotation", new KeyGesture(Key.D8)),
        Tool<CustomShapeTool>(ToolAction.ShapeRotateRight, "Shape tool", "Rotate right", new KeyGesture(Key.D9)),
        Tool<CustomShapeTool>(ToolAction.ShapeResetTransformations, "Shape tool", "Reset all transformations", new KeyGesture(Key.D0)),

        Tool<TransformTool>(ToolAction.TransformFinish, "Transform tool", "Finish transforming", new KeyGesture(Key.Space))
    ];

    private static readonly Dictionary<EditorCommand, ShortcutDefinition> ByCommand =
        All.Where(d => d.Command is not null).ToDictionary(d => d.Command!.Value);

    private static readonly Dictionary<ToolAction, ShortcutDefinition> ByToolAction =
        All.Where(d => d.ToolAction is not null).ToDictionary(d => d.ToolAction!.Value);

    public static ShortcutDefinition Get(EditorCommand command) => ByCommand[command];
    public static ShortcutDefinition Get(ToolAction action) => ByToolAction[action];

    private static ShortcutDefinition Command(
        EditorCommand command,
        string category,
        string name,
        KeyGesture? defaultGesture = null) =>
        new(command.ToString(), category, name, defaultGesture) { Command = command };

    private static ShortcutDefinition Tool<TTool>(
        ToolAction action,
        string category,
        string name,
        KeyGesture defaultGesture)
        where TTool : IEditorTool =>
        new(action.ToString(), category, name, defaultGesture) { ToolAction = action, ToolType = typeof(TTool) };
}
