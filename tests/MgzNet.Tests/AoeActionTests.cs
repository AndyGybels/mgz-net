using MgzNet;
using MgzNet.Fast;
using MgzNet.Processing;

namespace MgzNet.Tests;

public class AoeActionTests
{
    private static List<AoeAction> Actions(string rec)
    {
        using var f = File.OpenRead(Oracle.RecPath(rec));
        HeaderParser.Parse(f);
        return BodyParser.ParseActions(f).ToList();
    }

    [Fact]
    public void YieldsEveryActionWithGameTime()
    {
        var actions = Actions("small.mgz");
        Assert.Equal(4203, actions.Count); // oracle ACTION count
        Assert.True(actions[^1].Time > TimeSpan.Zero);
        var last = TimeSpan.Zero;
        foreach (var a in actions)
        {
            Assert.True(a.Time >= last);
            last = a.Time;
        }
    }

    [Fact]
    public void BuildActionsCarryLocationAndBuildingType()
    {
        var build = Actions("de-13.34.aoe2record").First(a => a.Type == ActionType.Build);
        Assert.NotNull(build.Location);
        Assert.NotNull(build.BuildingTypeId);
        Assert.NotNull(build.PlayerId);
        Assert.True(build.Location!.Value.X > 0);
    }

    [Fact]
    public void MoveActionsCarryUnitsAndLocation()
    {
        var move = Actions("de-67.2.aoe2record").First(a => a.Type == ActionType.Move && a.UnitIds.Count > 0);
        Assert.NotNull(move.Location);
        Assert.NotEmpty(move.UnitIds);
    }

    [Fact]
    public void QueueActionsCarryUnitTypeAndAmount()
    {
        var queue = Actions("AgeIIDE_Replay_502026777.aoe2record")
            .First(a => a.Type == ActionType.DeQueue);
        Assert.NotNull(queue.UnitTypeId);
        Assert.NotNull(queue.Amount);
        Assert.True(queue.Amount > 0);
    }

    [Fact]
    public void ResearchActionsCarryTechnologyId()
    {
        var research = Actions("de-13.34.aoe2record").First(a => a.Type == ActionType.Research);
        Assert.NotNull(research.TechnologyId);
        Assert.NotNull(research.Raw); // raw payload always available
    }

    [Fact]
    public void WallActionsCarryBothEndpoints()
    {
        var wall = Actions("de-13.34.aoe2record").First(a => a.Type == ActionType.Wall);
        Assert.NotNull(wall.Location);
        Assert.NotNull(wall.LocationEnd);
    }

    [Fact]
    public async Task RecResultExposesActions()
    {
        await using var processor = new RecProcessor(new RecProcessorOptions
        {
            BodyFilter = OperationTypes.Actions,
        });
        await processor.EnqueueAsync(RecJob.FromBytes("a",
            File.ReadAllBytes(Oracle.RecPath("small.mgz"))));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await foreach (var r in processor.Completed.WithCancellation(cts.Token))
        {
            Assert.True(r.Success, r.Error?.ToString());
            Assert.Equal(4203, r.Actions.Count());
            break;
        }
    }
}
