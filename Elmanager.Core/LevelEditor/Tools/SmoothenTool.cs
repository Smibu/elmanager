using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Elmanager.Geometry;
using Elmanager.Lev;
using Elmanager.LevelEditor.Input;
using Elmanager.Rendering;

namespace Elmanager.LevelEditor.Tools;

public class SmoothenTool : ToolBase, IEditorTool
{
    private List<Polygon> _smoothPolys = new();
    private int _smoothSteps = 3;
    private int _smoothVertexOffset = 50;
    private bool _unsmooth;
    private double _unsmoothAngle = 10;
    private double _unsmoothLength = 1.0;

    public SmoothenTool(ILevelEditor editor) : base(editor)
    {
    }

    private SmoothState? Smoothing { get; set; }

    public void Activate()
    {
        _smoothSteps = Math.Max(LevEditor.Settings.SmoothSteps, 3);
        _smoothVertexOffset = Math.Max(LevEditor.Settings.SmoothVertexOffset, 50);
        _unsmoothAngle = Math.Max(LevEditor.Settings.UnsmoothAngle, 1);
        _unsmoothLength = Math.Max(LevEditor.Settings.UnsmoothLength, 0.1);
    }

    public void ExtraRendering()
    {
        if (Smoothing is { })
            foreach (Polygon x in _smoothPolys)
                Renderer.DrawPolygon(x, Color.Red);
    }

    public LevVisualChange InActivate()
    {
        LevEditor.Settings.SmoothSteps = _smoothSteps;
        LevEditor.Settings.SmoothVertexOffset = _smoothVertexOffset;
        LevEditor.Settings.UnsmoothAngle = _unsmoothAngle;
        LevEditor.Settings.UnsmoothLength = _unsmoothLength;
        CancelSmoothing();
        return LevVisualChange.Nothing;
    }

    public LevVisualChange PerformAction(ToolAction action)
    {
        if (Smoothing is null)
        {
            if (action is ToolAction.SmoothenSelected or ToolAction.UnsmoothenSelected)
            {
                Smoothing = SmoothState.All;
                _unsmooth = action == ToolAction.UnsmoothenSelected;
                UpdatePolygonSmooth();
            }

            return LevVisualChange.Nothing;
        }

        switch (action)
        {
            case ToolAction.SmoothenIncreasePrimary when _unsmooth:
                if (_unsmoothLength < 20)
                    _unsmoothLength += 0.1;
                break;
            case ToolAction.SmoothenIncreasePrimary:
                _smoothSteps++;
                break;
            case ToolAction.SmoothenDecreasePrimary when _unsmooth:
                if (_unsmoothLength > 0.1)
                    _unsmoothLength -= 0.1;
                break;
            case ToolAction.SmoothenDecreasePrimary:
                if (_smoothSteps > 2)
                    _smoothSteps--;
                break;
            case ToolAction.SmoothenIncreaseSecondary when _unsmooth:
                if (_unsmoothAngle < 180)
                    _unsmoothAngle += 2;
                break;
            case ToolAction.SmoothenIncreaseSecondary:
                if (_smoothVertexOffset < 100)
                    _smoothVertexOffset += 1;
                break;
            case ToolAction.SmoothenDecreaseSecondary when _unsmooth:
                if (_unsmoothAngle > 0)
                    _unsmoothAngle -= 2;
                break;
            case ToolAction.SmoothenDecreaseSecondary:
                if (_smoothVertexOffset > 50)
                    _smoothVertexOffset -= 1;
                break;
        }

        UpdatePolygonSmooth();
        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseDown(EditorMouseEventArgs mouseData)
    {
        var info = GetNearestVertexInfo(CurrentPos);
        switch (mouseData.Button)
        {
            case EditorMouseButton.Left:
                if (Smoothing is { } smoothing)
                {
                    Lev.Polygons.RemoveAll(smoothing switch
                    {
                        SmoothState.AllSmooth => IsSmoothable,
                        SmoothState.PolygonSmooth p => polygon => polygon == p.P
                    });

                    Lev.Polygons.AddRange(_smoothPolys);
                    Smoothing = null;
                    LevEditor.SetModified(LevModification.Ground);
                    LevEditor.UpdateSelectionInfo();
                    foreach (Polygon x in _smoothPolys)
                        x.UpdateGrassSlopeInfo(Lev.GroundBounds, LevEditor.RenderingSettings.GrassZoom);
                }
                else if (info is { } v)
                {
                    Smoothing = SmoothState.Polygon(v.Polygon);
                    ResetHighlight();
                    _unsmooth = Keyboard.IsKeyDown(ModifierKey.LeftCtrl);
                    UpdatePolygonSmooth();
                }

                break;
            case EditorMouseButton.Right:
                CancelSmoothing();
                break;
        }

        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseMove(Vector p)
    {
        CurrentPos = p;
        if (Smoothing is null)
        {
            HighlightTarget? highlight = null;
            if (GetNearestVertexInfo(p) is { } v)
            {
                highlight = new HighlightTarget.PolygonTarget(v.Polygon);
                ChangeCursorToHand();
            }
            else
                ChangeToDefaultCursorIfHand();

            LevEditor.CurrentHighlight = highlight;
        }
        else
            ChangeToDefaultCursorIfHand();

        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseOutOfEditor()
    {
        ResetHighlight();
        return LevVisualChange.Nothing;
    }

    public void MouseUp()
    {
    }

    public string GetHelp()
    {
        if (Smoothing is null)
        {
            return JoinHelp(
                "LMouse: smooth a polygon",
                "Ctrl + LMouse: unsmooth a polygon",
                ActionHelp("smooth selected", ToolAction.SmoothenSelected),
                ActionHelp("unsmooth selected", ToolAction.UnsmoothenSelected));
        }

        return JoinHelp(
            "LMouse: apply",
            ActionHelp(
                _unsmooth ? $"adjust length ({_unsmoothLength:F2})" : $"adjust steps ({_smoothSteps})",
                ToolAction.SmoothenIncreasePrimary, ToolAction.SmoothenDecreasePrimary),
            ActionHelp(
                _unsmooth
                    ? $"adjust angle ({_unsmoothAngle:F2})"
                    : $"adjust vertex offset ({_smoothVertexOffset / 100.0:F2})",
                ToolAction.SmoothenIncreaseSecondary, ToolAction.SmoothenDecreaseSecondary),
            "RMouse: cancel.");
    }

    private static bool IsSmoothable(Polygon p)
    {
        for (int i = 0; i < p.Vertices.Count; i++)
            if (p[i].Mark == VectorMark.Selected && p[i + 1].Mark == VectorMark.Selected &&
                p[i + 2].Mark == VectorMark.Selected)
                return true;
        return false;
    }

    private void CancelSmoothing()
    {
        if (Smoothing is null) return;
        Smoothing = null;
        ResetHighlight();
    }

    private void UpdatePolygonSmooth()
    {
        _smoothPolys = Smoothing switch
        {
            SmoothState.AllSmooth => Lev.Polygons.Where(IsSmoothable)
                .Select(x => ApplyPolygonSmooth(x, true))
                .ToList(),
            SmoothState.PolygonSmooth(var p) => new List<Polygon>
            {
                ApplyPolygonSmooth(p, false)
            },
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    private Polygon ApplyPolygonSmooth(Polygon p, bool onlySelected) =>
        _unsmooth
            ? p.Unsmoothen(_unsmoothAngle, _unsmoothLength, onlySelected)
            : p.Smoothen(_smoothSteps, _smoothVertexOffset / 100.0, onlySelected);

    public override bool Busy => Smoothing is { };
}
