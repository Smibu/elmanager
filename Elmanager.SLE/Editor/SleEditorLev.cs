using Elmanager.Lev;
using Elmanager.LevelEditor;

namespace Elmanager.SLE.Editor;

public record SleEditorLev(Level Lev) : IEditorLev
{
    public IEditorLev WithLev(Level lev) => this with { Lev = lev };
}
