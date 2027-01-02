using CommunityToolkit.Mvvm.ComponentModel;
using Elmanager.Rendering.Camera;

namespace Elmanager.SLE.Editor;

internal sealed partial class LevelTab(LevelDocument document) : ObservableObject
{
    [ObservableProperty]
    private bool _isActive;

    public LevelDocument Document { get; } = document;
    public ZoomController? ParkedZoom { get; set; }
}
