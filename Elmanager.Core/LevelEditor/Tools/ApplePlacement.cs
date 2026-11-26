namespace Elmanager.LevelEditor.Tools;

public union ApplePlacement(ApplePlacement.None, ApplePlacement.ByDistance, ApplePlacement.ByAmount)
{
    public record None;
    public record ByDistance(double Distance);
    public record ByAmount(int Amount);
}
