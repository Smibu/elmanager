using System;
using System.Collections.Generic;
using System.Linq;
using Elmanager.Geometry;
using Elmanager.Lev;
using Elmanager.LevelEditor.Input;
using Elmanager.Rendering;
using Elmanager.Rendering.Camera;

namespace Elmanager.LevelEditor.Tools;

public abstract class ToolBase : IEditorToolBase
{
    protected Vector CurrentPos;
    protected readonly IEditorCursorManager CursorManager;
    protected readonly IKeyboardState Keyboard;
    protected readonly ILevelEditor LevEditor;
    protected ElmaRenderer Renderer => LevEditor.Renderer;

    protected ToolBase(ILevelEditor editor)
    {
        LevEditor = editor;
        CursorManager = editor.CursorManager;
        Keyboard = editor.KeyboardState;
    }

    protected Level Lev => LevEditor.Lev;

    protected ZoomController ZoomCtrl => LevEditor.ZoomCtrl;
    private SceneSettings SceneSettings => LevEditor.SceneSettings;

    public abstract bool Busy { get; }

    public int GetNearestObjectIndex(Vector p)
    {
        int index = -1;
        double smallest = double.MaxValue;
        var appleFilter = LevEditor.SelectionFilter.EffectiveAppleFilter;
        var killerFilter = LevEditor.SelectionFilter.EffectiveKillerFilter;
        var flowerFilter = LevEditor.SelectionFilter.EffectiveFlowerFilter;
        var startFilter = LevEditor.SelectionFilter.EffectiveStartFilter;
        for (int i = 0; i < Lev.Objects.Count; i++)
        {
            Vector z = Lev.Objects[i].Position;
            ObjectType type = Lev.Objects[i].Type;
            if (((type == ObjectType.Apple && appleFilter) ||
                 (type == ObjectType.Killer && killerFilter) ||
                 (type == ObjectType.Flower && flowerFilter) ||
                 (type == ObjectType.Start && startFilter)) &&
                (p - z).LengthSquared < smallest)
            {
                smallest = (p - z).LengthSquared;
                index = i;
            }

            if (Lev.Objects[i].Type != ObjectType.Start || !startFilter) continue;
            Vector v1 = p - new Vector(z.X + Level.RightWheelDifferenceFromLeftWheelX, z.Y);
            Vector v2 = p -
                        new Vector(z.X + Level.HeadDifferenceFromLeftWheelX,
                            z.Y + Level.HeadDifferenceFromLeftWheelY);
            if (v1.LengthSquared < smallest)
            {
                smallest = v1.LengthSquared;
                index = i;
            }

            if (v2.LengthSquared >= smallest) continue;
            smallest = v2.LengthSquared;
            index = i;
        }

        if (Math.Sqrt(smallest) <
            Math.Max(CaptureRadiusScaled, OpenGlLgr.ObjectRadius))
            return index;
        return -1;
    }

    public int GetNearestPictureIndex(Vector p)
    {
        var pictureFilter = LevEditor.SelectionFilter.EffectivePictureFilter;
        var textureFilter = LevEditor.SelectionFilter.EffectiveTextureFilter;
        int found = -1;
        if (LevEditor.Settings.CapturePicturesAndTexturesFromBordersOnly)
        {
            var limit = CaptureRadiusScaled;
            for (int j = 0; j < Lev.GraphicElements.Count; j++)
            {
                GraphicElement z = Lev.GraphicElements[j];
                if ((z.IsPicture && pictureFilter) ||
                    (z.IsTexture && textureFilter))
                {
                    if (GeometryUtils.DistanceFromSegment(z.Position.X, z.Position.Y, z.Position.X + z.Width,
                            z.Position.Y, p.X, p.Y) < limit
                        || GeometryUtils.DistanceFromSegment(z.Position.X, z.Position.Y, z.Position.X,
                            z.Position.Y - z.Height, p.X, p.Y) < limit
                        || GeometryUtils.DistanceFromSegment(z.Position.X + z.Width, z.Position.Y,
                            z.Position.X + z.Width, z.Position.Y - z.Height, p.X, p.Y) < limit
                        || GeometryUtils.DistanceFromSegment(z.Position.X, z.Position.Y - z.Height,
                            z.Position.X + z.Width, z.Position.Y - z.Height, p.X, p.Y) < limit)
                    {
                        found = j;
                        if (z.Position.Mark == VectorMark.Selected)
                        {
                            return found;
                        }
                    }
                }
            }
        }
        else
        {
            for (int j = 0; j < Lev.GraphicElements.Count; j++)
            {
                GraphicElement z = Lev.GraphicElements[j];
                if ((z.IsPicture && pictureFilter) ||
                    (z.IsTexture && textureFilter))
                {
                    if (p.X > z.Position.X && p.X < z.Position.X + z.Width && p.Y < z.Position.Y &&
                        p.Y > z.Position.Y - z.Height)
                    {
                        found = j;
                        if (z.Position.Mark == VectorMark.Selected)
                        {
                            return found;
                        }
                    }
                }
            }
        }

        return found;
    }

    public union NearestVertexInfo(NearestVertexInfo.VertexInfo, NearestVertexInfo.EdgeInfo)
    {
        public record VertexInfo(int Index, Polygon Polygon);
        public record EdgeInfo(int StartIndex, int EndIndex, Polygon Polygon);

        internal static VertexInfo Vertex(int index, Polygon p) => new(index, p);
        internal static EdgeInfo Edge(int start, int end, Polygon p) => new(start, end, p);

        public Polygon Polygon => this switch
        {
            EdgeInfo edgeInfo => edgeInfo.Polygon,
            VertexInfo vertexInfo => vertexInfo.Polygon
        };
    }

    public NearestVertexInfo? GetNearestVertexInfo(Vector p)
    {
        int nearestIndex = -1;
        int nearestSelectedIndex = -1;
        double smallestDistance = double.MaxValue;
        double smallestSelectedDistance = double.MaxValue;
        Polygon? nearestSelectedPolygon = null;
        Polygon? nearestPolygon = null;
        var grassFilter = LevEditor.SelectionFilter.EffectiveGrassFilter;
        var groundFilter = LevEditor.SelectionFilter.EffectiveGroundFilter;
        foreach (Polygon poly in Lev.Polygons)
        {
            double currentDistance;
            if (((poly.IsGrass && grassFilter) || (!poly.IsGrass && groundFilter)) &&
                (currentDistance = poly.GetNearestVertexDistance(p)) <
                CaptureRadiusScaled)
            {
                int currentIndex = poly.GetNearestVertexIndex(p);
                if (currentDistance < smallestDistance)
                {
                    nearestPolygon = poly;
                    nearestIndex = currentIndex;
                    smallestDistance = currentDistance;
                }

                //prefer selected vectors
                if (poly[currentIndex].Mark == VectorMark.Selected &&
                    currentDistance < smallestSelectedDistance)
                {
                    nearestSelectedPolygon = poly;
                    nearestSelectedIndex = currentIndex;
                    smallestSelectedDistance = currentDistance;
                }
            }
        }

        if (nearestSelectedPolygon is { })
        {
            return NearestVertexInfo.Vertex(nearestSelectedIndex, nearestSelectedPolygon);
        }

        if (nearestPolygon is { })
        {
            return NearestVertexInfo.Vertex(nearestIndex, nearestPolygon);
        }

        if (GetNearestSegmentInfo(p) is { } edge)
        {
            return edge;
        }

        return null;
    }

    internal NearestVertexInfo.EdgeInfo? GetNearestSegmentInfo(Vector p)
    {
        var smallestDistance = double.MaxValue;
        Polygon? nearestPolygon = null;
        var grassFilter = LevEditor.SelectionFilter.EffectiveGrassFilter;
        var groundFilter = LevEditor.SelectionFilter.EffectiveGroundFilter;
        foreach (Polygon x in Lev.Polygons)
        {
            double currentDistance;
            if (((x.IsGrass && grassFilter) || (!x.IsGrass && groundFilter)) &&
                (currentDistance = x.DistanceFromPoint(p, LevEditor.RenderingSettings.ShowInactiveGrassEdges)) <
                CaptureRadiusScaled)
            {
                if (currentDistance < smallestDistance)
                {
                    smallestDistance = currentDistance;
                    nearestPolygon = x;
                }
            }
        }

        if (nearestPolygon is { })
        {
            var nearestSegmentIndex = nearestPolygon.GetNearestSegmentIndex(p);
            return NearestVertexInfo.Edge(nearestSegmentIndex, nearestSegmentIndex + 1 % nearestPolygon.Vertices.Count, nearestPolygon);
        }

        return null;
    }

    public double CaptureRadiusScaled =>
        2 * ZoomCtrl.ZoomLevel * LevEditor.Settings.CaptureRadius / Renderer.LogicalViewportHeight;

    protected string? ActionHelp(string description, params ToolAction[] actions)
    {
        var shortcuts = actions.Select(LevEditor.GetShortcutText).OfType<string>().ToList();
        return shortcuts.Count > 0 ? $"{JoinShortcuts(shortcuts)}: {description}" : null;
    }

    private static string JoinShortcuts(List<string> shortcuts)
    {
        var isDigitRange = shortcuts.Count > 2 &&
                           shortcuts.All(s => s.Length == 1 && char.IsAsciiDigit(s[0])) &&
                           shortcuts.Zip(shortcuts.Skip(1)).All(pair => pair.Second[0] - pair.First[0] == 1);
        return isDigitRange ? $"{shortcuts[0]}-{shortcuts[^1]}" : string.Join("/", shortcuts);
    }

    protected static string JoinHelp(params string?[] parts) => string.Join("; ", parts.OfType<string>());

    protected void ResetHighlight()
    {
        LevEditor.CurrentHighlight = null;
    }

    protected void ResetPolygonMarks()
    {
        foreach (Polygon x in Lev.Polygons)
            x.Mark = PolygonMark.None;
    }

    protected void AdjustForGrid(ref Vector p)
    {
        if (!LevEditor.Settings.RenderingSettings.ShowGrid ||
            !LevEditor.Settings.SnapToGrid)
            return;
        var gridSize = LevEditor.Settings.RenderingSettings.GridSize;
        double x = (p.X + SceneSettings.GridOffset.X) % gridSize;
        if (Math.Abs(x) > gridSize / 2)
        {
            x -= gridSize * Math.Sign(x);
        }

        p.X -= x;
        double y = (p.Y + SceneSettings.GridOffset.Y) % gridSize;
        if (Math.Abs(y) > gridSize / 2)
        {
            y -= gridSize * Math.Sign(y);
        }

        p.Y -= y;
    }

    protected void ChangeCursorToHand()
    {
        CursorManager.ChangeCursorToHand();
    }

    protected void ChangeToDefaultCursorIfHand()
    {
        CursorManager.ChangeToDefaultCursorIfHand();
    }

    protected void MarkAllAs(VectorMark mark)
    {
        LevEditor.PlayController.PlayerSelection = mark;
        foreach (var p in Lev.Polygons)
        {
            for (int j = 0; j < p.Vertices.Count; j++)
            {
                Vector v = p.Vertices[j];
                v.Mark = mark;
                p.Vertices[j] = v;
            }
        }

        foreach (LevObject x in Lev.Objects)
            x.Mark = mark;
        foreach (GraphicElement x in Lev.GraphicElements)
            x.Mark = mark;
    }
}
