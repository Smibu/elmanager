using System.Drawing;
using Elmanager.Geometry;
using Elmanager.Lev;
using Elmanager.LevelEditor.Input;
using Elmanager.Rendering;

namespace Elmanager.LevelEditor.Tools;

public class PipeTool : ToolBase, IEditorTool
{
    private const double AppleDistanceStep = 0.25;
    private ApplePlacement _apples = new ApplePlacement.None();
    private double _pipeRadius = 1.0;
    private const double PipeStep = 0.02;
    private const double PipeStepFast = PipeStep * 10;
    private PipeSpec? _pipeSpec;
    private ApplePlacement.ByAmount _applesByAmount = new(20);
    private ApplePlacement.ByDistance _applesByDistance = new(3.0);

    public PipeTool(ILevelEditor editor)
        : base(editor)
    {
    }

    private bool CreatingPipe => _pipeSpec is { };

    public void Activate()
    {
        _pipeRadius = LevEditor.Settings.PipeRadius;
    }

    public void ExtraRendering()
    {
        if (_pipeSpec is { })
        {
            Renderer.DrawLineStrip(_pipeSpec.Pipeline, Color.Blue);
        }
    }

    public TransientElements GetTransientElements(bool hasFocus)
    {
        if (_pipeSpec is { })
        {
            return new TransientElements([_pipeSpec.Pipe], _pipeSpec.Apples, []);
        }

        return TransientElements.Empty;
    }

    public LevVisualChange InActivate()
    {
        _pipeSpec = null;
        LevEditor.Settings.PipeRadius = _pipeRadius;
        return LevVisualChange.Ground | LevVisualChange.Apples;
    }

    public LevVisualChange PerformAction(ToolAction action)
    {
        switch (action)
        {
            case ToolAction.PipeIncreaseRadius:
                _pipeRadius += PipeStep;
                break;
            case ToolAction.PipeIncreaseRadiusFast:
                _pipeRadius += PipeStepFast;
                break;
            case ToolAction.PipeDecreaseRadius:
                DecreaseRadius(PipeStep);
                break;
            case ToolAction.PipeDecreaseRadiusFast:
                DecreaseRadius(PipeStepFast);
                break;
            case ToolAction.PipeIncreaseApples:
                AdjustApples(1);
                break;
            case ToolAction.PipeDecreaseApples:
                AdjustApples(-1);
                break;
            case ToolAction.PipeChangeAppleMode:
                _apples = _apples switch
                {
                    ApplePlacement.None => _applesByDistance,
                    ApplePlacement.ByDistance => _applesByAmount,
                    ApplePlacement.ByAmount => new ApplePlacement.None()
                };

                break;
        }

        UpdatePipeSpec();

        return LevVisualChange.Ground | LevVisualChange.Apples;
    }

    private void DecreaseRadius(double step)
    {
        if (_pipeRadius > step)
        {
            _pipeRadius -= step;
        }
    }

    private void AdjustApples(int steps)
    {
        switch (_apples)
        {
            case ApplePlacement.ByDistance(var distance) when distance + steps * AppleDistanceStep > 0:
                _apples = _applesByDistance = new ApplePlacement.ByDistance(distance + steps * AppleDistanceStep);
                break;
            case ApplePlacement.ByAmount(var amount) when amount + steps > 0:
                _apples = _applesByAmount = new ApplePlacement.ByAmount(amount + steps);
                break;
        }
    }

    private void UpdatePipeSpec()
    {
        if (_pipeSpec is { })
            _pipeSpec = new PipeSpec(_pipeSpec.Pipeline, _pipeRadius, _apples);
    }

    public LevVisualChange MouseDown(EditorMouseEventArgs mouseData)
    {
        switch (mouseData.Button)
        {
            case EditorMouseButton.Left:
                if (_pipeSpec is { })
                    _pipeSpec.Pipeline.Add(CurrentPos);
                else
                {
                    var pipeline = new Polygon();
                    pipeline.Add(CurrentPos);
                    pipeline.Add(CurrentPos);
                    _pipeSpec = new PipeSpec(pipeline, _pipeRadius, _apples);
                }

                break;
            case EditorMouseButton.Right:
                if (_pipeSpec is { })
                {
                    _pipeSpec.Pipeline.RemoveLastVertex();
                    UpdatePipeSpec();
                    if (_pipeSpec.Pipeline.Vertices.Count > 1)
                    {
                        Lev.Polygons.Add(_pipeSpec.Pipe);
                        Lev.Objects.AddRange(_pipeSpec.Apples);
                        _pipeSpec = null;
                        LevEditor.SetModified(LevModification.Ground | LevModification.Apples);
                    }
                    else
                    {
                        _pipeSpec = null;
                        return LevVisualChange.Ground | LevVisualChange.Apples;
                    }
                }

                break;
        }

        UpdatePipeSpec();

        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseMove(Vector p)
    {
        CurrentPos = p;
        AdjustForGrid(ref CurrentPos);
        if (_pipeSpec is { })
        {
            _pipeSpec.Pipeline.Vertices[^1] = CurrentPos;
            UpdatePipeSpec();
            return LevVisualChange.Ground | LevVisualChange.Apples;
        }

        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseOutOfEditor() => LevVisualChange.Nothing;

    public void MouseUp()
    {
    }

    public string GetHelp() =>
        JoinHelp(
            "LMouse: create pipe",
            ActionHelp($"change mode ({_apples switch
            {
                ApplePlacement.None => "no apples",
                ApplePlacement.ByDistance => "variable distance",
                ApplePlacement.ByAmount => "variable apples"
            }})", ToolAction.PipeChangeAppleMode),
            _apples switch
            {
                ApplePlacement.None => null,
                ApplePlacement.ByDistance(var distance) => ActionHelp($"adjust distance ({distance:F2})",
                    ToolAction.PipeIncreaseApples, ToolAction.PipeDecreaseApples),
                ApplePlacement.ByAmount(var amount) => ActionHelp($"adjust amount ({amount})",
                    ToolAction.PipeIncreaseApples, ToolAction.PipeDecreaseApples)
            },
            ActionHelp($"adjust pipe radius ({_pipeRadius:F2})",
                ToolAction.PipeIncreaseRadius, ToolAction.PipeDecreaseRadius),
            ActionHelp("adjust pipe radius quickly",
                ToolAction.PipeIncreaseRadiusFast, ToolAction.PipeDecreaseRadiusFast));

    public override bool Busy => CreatingPipe;
}
