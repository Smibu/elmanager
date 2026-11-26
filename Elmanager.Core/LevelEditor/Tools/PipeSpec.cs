using System.Collections.Generic;
using Elmanager.Geometry;
using Elmanager.Lev;

namespace Elmanager.LevelEditor.Tools;

public class PipeSpec
{
    public PipeSpec(Polygon pipeline, double radius, ApplePlacement applePlacement)
    {
        Pipeline = pipeline;
        (Pipe, Apples) = UpdatePipe(radius, applePlacement);
    }

    public List<LevObject> Apples { get; }

    public Polygon Pipe { get; }

    public Polygon Pipeline { get; }

    private List<LevObject> CalculateApples(double distance)
    {
        List<LevObject> apples = new List<LevObject>();
        double currentDistanceToApple = distance;
        for (int i = 0; i <= Pipeline.Vertices.Count - 2; i++)
        {
            Vector z = Pipeline[i + 1] - Pipeline[i];
            Vector zUnit = z.Unit();
            double currVectorLength = z.Length;
            if (currentDistanceToApple < currVectorLength)
            {
                double currVectorTrip = currentDistanceToApple;
                while (!(currVectorTrip > currVectorLength))
                {
                    apples.Add(new LevObject(Pipeline[i] + zUnit * currVectorTrip, ObjectType.Apple,
                        AppleType.Normal));
                    currVectorTrip += distance;
                }

                currentDistanceToApple = currVectorTrip - currVectorLength;
            }
            else
                currentDistanceToApple -= currVectorLength;
        }

        return apples;
    }

    private List<LevObject> CalculateApplesByAmount(int amount)
    {
        double pipelineLength = 0.0;
        for (int i = 0; i <= Pipeline.Vertices.Count - 2; i++)
            pipelineLength += (Pipeline[i + 1] - Pipeline[i]).Length;
        pipelineLength += 0.1;
        return CalculateApples(pipelineLength / (amount + 1));
    }

    private (Polygon p, List<LevObject> apples) UpdatePipe(double pipeRadius, ApplePlacement applePlacement)
    {
        var pipeLine = Pipeline;
        Polygon p = new Polygon();
        double angle = (pipeLine[1] - pipeLine[0]).Angle;
        p.Add(pipeLine[0] + new Vector(angle + 90) * pipeRadius);
        p.Add(pipeLine[0] - new Vector(angle + 90) * pipeRadius);
        for (int i = 1; i <= pipeLine.Vertices.Count - 2; i++)
        {
            angle = (pipeLine[i + 1] - pipeLine[i]).Angle;
            Vector point = GeometryUtils.FindPoint(pipeLine[i - 1], pipeLine[i], pipeLine[i + 1], -pipeRadius);
            p.Add(point);
        }

        p.Add(pipeLine.GetLastVertex() - new Vector(angle + 90) * pipeRadius);
        p.Add(pipeLine.GetLastVertex() + new Vector(angle + 90) * pipeRadius);
        for (int i = pipeLine.Vertices.Count - 2; i >= 1; i--)
        {
            Vector point = GeometryUtils.FindPoint(pipeLine[i - 1], pipeLine[i], pipeLine[i + 1], pipeRadius);
            p.Add(point);
        }

        var apples = applePlacement switch
        {
            ApplePlacement.None => new List<LevObject>(),
            ApplePlacement.ByDistance(var distance) => CalculateApples(distance),
            ApplePlacement.ByAmount(var amount) => CalculateApplesByAmount(amount)
        };

        return (p, apples);
    }
}
