namespace Elmanager.LevelEditor.Tools;

public interface IEditorToolBase
{
    bool Busy { get; }
    bool HasUnfinishedWork => Busy;
}
