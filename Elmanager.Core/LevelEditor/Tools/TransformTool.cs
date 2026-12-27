using System;
using System.Collections.Generic;
using System.Drawing;
using Elmanager.Geometry;
using Elmanager.Lev;
using Elmanager.LevelEditor.Input;
using Elmanager.Rendering;

namespace Elmanager.LevelEditor.Tools;

public class TransformTool : ToolBase, IEditorTool
{
    private TransformState? _transformState;

    public TransformTool(ILevelEditor editor)
        : base(editor)
    {
    }

    private bool DisableRotation => Keyboard.IsKeyDown(ModifierKey.LeftShift);

    private bool DisableScaling => Keyboard.IsKeyDown(ModifierKey.LeftCtrl);

    private bool Transforming => _transformState?.ActiveHandle is { };

    public void Activate()
    {
        List<LevObject> transformObjectReferences = new List<LevObject>();
        List<Polygon> transformPolygonReferences = new List<Polygon>();
        List<GraphicElement> transformTextureReferences = new List<GraphicElement>();
        int numberOfMarked = 0;
        var originalTransformPolygons = new List<Polygon>();
        var originalTransformObjects = new List<LevObject>();
        var originalTransformTextures = new List<GraphicElement>();
        double xMin = 0;
        double xMax = 0;
        double yMin = 0;
        double yMax = 0;

        void IncrementMarked(Vector z)
        {
            numberOfMarked++;
            if (numberOfMarked == 1)
            {
                xMin = z.X;
                xMax = z.X;
                yMin = z.Y;
                yMax = z.Y;
            }
            else
            {
                xMin = Math.Min(xMin, z.X);
                xMax = Math.Max(xMax, z.X);
                yMin = Math.Min(yMin, z.Y);
                yMax = Math.Max(yMax, z.Y);
            }
        }

        foreach (Polygon x in Lev.Polygons)
        {
            bool foundMarked = false;
            foreach (Vector z in x.Vertices)
            {
                if (z.Mark != VectorMark.Selected) continue;
                if (!foundMarked)
                {
                    transformPolygonReferences.Add(x);
                    originalTransformPolygons.Add(new Polygon(x));
                    foundMarked = true;
                }

                IncrementMarked(z);
            }
        }

        foreach (LevObject x in Lev.Objects)
        {
            if (x.Position.Mark != VectorMark.Selected) continue;
            originalTransformObjects.Add(new LevObject(x.Position, x.Type, x.AppleType,
                x.AnimationNumber));
            transformObjectReferences.Add(x);
            IncrementMarked(x.Position);
        }

        foreach (GraphicElement x in Lev.GraphicElements)
        {
            if (x.Position.Mark != VectorMark.Selected)
                continue;
            originalTransformTextures.Add(x with { });
            transformTextureReferences.Add(x);
            IncrementMarked(x.Position);
        }

        if (numberOfMarked > 1)
        {
            var transformRectangle = new Polygon();
            transformRectangle.Add(new Vector(xMin, yMin));
            transformRectangle.Add(new Vector(xMax, yMin));
            transformRectangle.Add(new Vector(xMax, yMax));
            transformRectangle.Add(new Vector(xMin, yMax));
            _transformState = new TransformState(originalTransformObjects, originalTransformPolygons,
                originalTransformTextures, transformRectangle);
            foreach (Polygon x in transformPolygonReferences)
            {
                Lev.Polygons.Remove(x);
                Lev.Polygons.Add(x);
            }

            foreach (LevObject x in transformObjectReferences)
            {
                Lev.Objects.Remove(x);
                Lev.Objects.Add(x);
            }

            foreach (GraphicElement x in transformTextureReferences)
            {
                Lev.GraphicElements.Remove(x);
                Lev.GraphicElements.Add(x);
            }
        }
        else
            LevEditor.ChangeToSelectionTool();
    }

    public void ExtraRendering()
    {
        if (_transformState is null)
        {
            return;
        }

        var transformRectangle = _transformState.TransformRectangle;
        Renderer.DrawPolygon(transformRectangle, Color.Blue);
        Renderer.DrawLine((transformRectangle.Vertices[0] + transformRectangle.Vertices[1]) / 2,
            (transformRectangle.Vertices[2] + transformRectangle.Vertices[3]) / 2, Color.Blue);
        Renderer.DrawLine((transformRectangle.Vertices[1] + transformRectangle.Vertices[2]) / 2,
            (transformRectangle.Vertices[3] + transformRectangle.Vertices[0]) / 2, Color.Blue);
    }

    public LevVisualChange InActivate()
    {
        EndTransforming();
        return LevVisualChange.Nothing;
    }

    public LevVisualChange PerformAction(ToolAction action)
    {
        if (action == ToolAction.TransformFinish)
        {
            LevEditor.ChangeToSelectionTool();
        }
        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseDown(EditorMouseEventArgs mouseData)
    {
        if (mouseData.Button != EditorMouseButton.Left
            || Transforming
            || _transformState is null)
        {
            return LevVisualChange.Nothing;
        }

        var transformRectangle = _transformState.TransformRectangle;
        for (int i = 0; i < 4; i++)
        {
            if ((transformRectangle[i] - CurrentPos).Length <
                CaptureRadiusScaled)
            {
                _transformState.ActiveHandle = new TransformHandle.Corner(i);
                break;
            }

            if (((transformRectangle[i] + transformRectangle[i + 1]) / 2 - CurrentPos).Length <
                CaptureRadiusScaled)
            {
                _transformState.ActiveHandle = new TransformHandle.EdgeMidpoint(i);
                break;
            }
        }

        if (((transformRectangle[0] + transformRectangle[2]) / 2 - CurrentPos).Length <
            CaptureRadiusScaled)
        {
            _transformState.ActiveHandle = new TransformHandle.Center();
        }
        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseMove(Vector p)
    {
        CurrentPos = p;
        if (_transformState?.ActiveHandle is not { } handle) return LevVisualChange.Nothing;
        var originalRectangle = _transformState.OriginalRectangle;
        Vector center = (originalRectangle.Vertices[0] + originalRectangle.Vertices[2]) / 2;
        Matrix transformMatrix = Matrix.Identity;
        transformMatrix.Translate(-center.X, -center.Y);
        transformMatrix = handle switch
        {
            TransformHandle.Corner corner =>
                DragCorner(transformMatrix, center, originalRectangle.Vertices[corner.Index], p),
            TransformHandle.EdgeMidpoint edge =>
                DragEdgeMidpoint(transformMatrix, center, originalRectangle, edge.StartIndex, p),
            TransformHandle.Center => DragCenter(transformMatrix, center, p)
        };
        transformMatrix.Translate(center.X, center.Y);
        _transformState.TransformRectangle = originalRectangle.ApplyTransformation(transformMatrix);

        var modification = LevVisualChange.Nothing;

        for (int i = 0; i < _transformState.OriginalTransformPolygons.Count; i++)
        {
            Lev.Polygons[^(i + 1)] =
                _transformState.OriginalTransformPolygons[^(i + 1)].ApplyTransformation(transformMatrix, true);
            Lev.Polygons[^(i + 1)].UpdateGrassSlopeInfo(Lev.GroundBounds,
                LevEditor.RenderingSettings.GrassZoom);
            modification |= Lev.Polygons[^(i + 1)].IsGrass ? LevVisualChange.Grass : LevVisualChange.Ground;
        }

        for (int i = 0; i < _transformState.OriginalTransformObjects.Count; i++)
        {
            Lev.Objects[^(i + 1)].Position =
                _transformState.OriginalTransformObjects[^(i + 1)].Position * transformMatrix;
            modification |= LevVisualChange.Objects;
        }
        for (int i = 0; i < _transformState.OriginalTransformTextures.Count; i++)
        {
            GraphicElement x = _transformState.OriginalTransformTextures[^(i + 1)];
            Lev.GraphicElements[^(i + 1)].Position = x.Position * transformMatrix;
            modification |= LevVisualChange.GraphicElements;
        }

        return modification;
    }

    private Matrix DragCorner(Matrix transformMatrix, Vector center, Vector z, Vector p)
    {
        if (!DisableScaling)
        {
            var scaleFactor = (p - center).Length / (z - center).Length;
            transformMatrix.Scale(scaleFactor, scaleFactor);
        }

        if (!DisableRotation)
            transformMatrix.Rotate(-(p - center).AngleBetween(z - center));
        return transformMatrix;
    }

    private Matrix DragEdgeMidpoint(Matrix transformMatrix, Vector center, Polygon originalRectangle, int startIndex,
        Vector p)
    {
        var z = (originalRectangle[startIndex] + originalRectangle[startIndex + 1]) / 2;
        double rotated = (originalRectangle.Vertices[1] - originalRectangle.Vertices[0]).Angle;
        if (!DisableScaling)
        {
            var scaleFactor = (p - center).Length / (z - center).Length;
            transformMatrix.Rotate(rotated);
            if (startIndex % 2 == 0)
                transformMatrix.Scale(1, scaleFactor);
            else
                transformMatrix.Scale(scaleFactor, 1);
            transformMatrix.Rotate(-rotated);
        }

        if (!DisableRotation)
            transformMatrix.Rotate(-(p - center).AngleBetween(z - center));
        return transformMatrix;
    }

    private static Matrix DragCenter(Matrix transformMatrix, Vector center, Vector p)
    {
        var v = p - center;
        transformMatrix.Translate(v.X, v.Y);
        return transformMatrix;
    }

    public LevVisualChange MouseOutOfEditor()
    {
        return LevVisualChange.Nothing;
    }

    public void MouseUp()
    {
        EndTransforming();
    }

    public string GetHelp() =>
        JoinHelp(
            ActionHelp("done", ToolAction.TransformFinish),
            "Left Ctrl: rotate only",
            "Left Shift: resize only");

    private void EndTransforming()
    {
        if (_transformState?.ActiveHandle is null) return;
        _transformState.ActiveHandle = null;
        for (int i = 0; i < _transformState.OriginalTransformPolygons.Count; i++)
            _transformState.OriginalTransformPolygons[^(i + 1)] = new Polygon(Lev.Polygons[^(i + 1)]);
        for (int i = 0; i < _transformState.OriginalTransformObjects.Count; i++)
        {
            LevObject x = Lev.Objects[^(i + 1)];
            _transformState.OriginalTransformObjects[^(i + 1)] = new LevObject(
                x.Position, x.Type, x.AppleType, x.AnimationNumber);
        }

        for (int i = 0; i < _transformState.OriginalTransformTextures.Count; i++)
            _transformState.OriginalTransformTextures[^(i + 1)] = Lev.GraphicElements[^(i + 1)] with { };
        _transformState.OriginalRectangle = new Polygon(_transformState.TransformRectangle);
        LevEditor.SetModified(LevModification.Ground);
    }

    public override bool Busy => true;
}
