using CommunityToolkit.Mvvm.ComponentModel;
using Elmanager.Rendering.Camera;

namespace Elmanager.SLE.Editor;

internal sealed partial class LevelTab(LevelDocument document) : ObservableObject
{
    [ObservableProperty]
    private bool _isActive;

    public LevelDocument Document { get; } = document;
    public ZoomController Zoom { get; } = new(new ElmaCamera(), () => { });
    public bool PendingZoomFill { get; set; } = true;

    public LevelTab Clone()
    {
        var clone = new LevelTab(Document) { PendingZoomFill = PendingZoomFill };
        clone.Zoom.CenterX = Zoom.CenterX;
        clone.Zoom.CenterY = Zoom.CenterY;
        clone.Zoom.ZoomLevel = Zoom.ZoomLevel;
        return clone;
    }
}
