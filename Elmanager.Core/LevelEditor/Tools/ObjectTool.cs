using System;
using System.Collections.Generic;
using Elmanager.Geometry;
using Elmanager.Lev;
using Elmanager.LevelEditor.Input;
using Elmanager.Rendering;

namespace Elmanager.LevelEditor.Tools;

public class ObjectTool : ToolBase, IEditorTool
{
    private ObjectType _currentObjectType = ObjectType.Apple;
    private int _animNum = 1;

    public ObjectTool(ILevelEditor editor)
        : base(editor)
    {
    }

    public void Activate()
    {
    }

    public void ExtraRendering()
    {
    }

    public LevVisualChange InActivate() => LevVisualChange.Objects;

    public TransientElements GetTransientElements(bool hasFocus) => hasFocus
        ? TransientElements.FromObjects(new List<LevObject>
            { new(CurrentPos, _currentObjectType, AppleType.Normal, _animNum) })
        : TransientElements.Empty;

    public LevVisualChange PerformAction(ToolAction action)
    {
        switch (action)
        {
            case ToolAction.ObjectChangeType:
                _currentObjectType = _currentObjectType switch
                {
                    ObjectType.Apple => ObjectType.Killer,
                    ObjectType.Killer => ObjectType.Flower,
                    ObjectType.Flower => ObjectType.Apple,
                    _ => _currentObjectType
                };

                break;
            case ToolAction.ObjectIncreaseAppleAnimation:
                _animNum = LevObject.ClampAnimationNumber(_animNum + 1);
                break;
            case ToolAction.ObjectDecreaseAppleAnimation:
                _animNum = LevObject.ClampAnimationNumber(_animNum - 1);
                break;
        }

        return LevVisualChange.Objects;
    }

    public LevVisualChange MouseDown(EditorMouseEventArgs mouseData)
    {
        if (mouseData.Button == EditorMouseButton.Left)
        {
            Lev.Objects.Add(new LevObject(CurrentPos, _currentObjectType, AppleType.Normal, _animNum));
            var mod = _currentObjectType switch
            {
                ObjectType.Apple => LevModification.Apples,
                ObjectType.Killer => LevModification.Killers,
                ObjectType.Flower => LevModification.Flowers,
                _ => LevModification.Nothing
            };
            LevEditor.SetModified(mod);
        }

        return LevVisualChange.Nothing;
    }

    public LevVisualChange MouseMove(Vector p)
    {
        CurrentPos = p;
        AdjustForGrid(ref CurrentPos);
        return LevVisualChange.Objects;
    }

    public LevVisualChange MouseOutOfEditor()
    {
        return LevVisualChange.Objects;
    }

    public void MouseUp()
    {
    }

    public string GetHelp()
    {
        var objName = _currentObjectType switch
        {
            ObjectType.Apple => "apple",
            ObjectType.Killer => "killer",
            ObjectType.Flower => "flower",
            _ => throw new Exception()
        };
        return JoinHelp(
            "LMouse: insert new object",
            ActionHelp($"change object type ({objName})", ToolAction.ObjectChangeType),
            _currentObjectType == ObjectType.Apple
                ? ActionHelp(
                    $"adjust animation number ({_animNum})",
                    ToolAction.ObjectIncreaseAppleAnimation,
                    ToolAction.ObjectDecreaseAppleAnimation)
                : null);
    }

    public override bool Busy => false;
}
