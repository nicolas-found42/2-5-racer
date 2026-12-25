using Racer.Core;
using Xunit;

namespace Racer.Tests;

public class OpponentTests
{
    private static Run Straight(double gap)
    {
        var r = Street.StartRace(WorldData.Pavement(), new SaveData(), Street.Races[0]);
        r.Sensors = new();
        r.State = RunState.Run;
        r.Car.X = r.Car.Y = 300;
        r.Car.A = 0;
        r.Rivals.RemoveAt(1);
        var rival = r.Rivals[0];
        rival.Path = [new(0, 300, 0), new(2000, 300, 2000)];
        rival.Segment = 1;
        rival.Y = 300; rival.A = 0;
        rival.X = rival.Travel = 300 + gap;
        rival.Pace = 120;
        return r;
    }

    [Fact]
    public void RearImpactTransfersSpeedAndLogsOneRivalContact()
    {
        var r = Straight(25);
        r.Car.Speed = r.Car.Vf = r.Car.Vx = 95;
        Street.StepStreet(r, default, null);
        Assert.Equal(1, r.Hits);
        Assert.Equal(-2, r.Sensors!.Contact!.Value.ModelIndex);
        Assert.True(r.Car.Vf < 80 && r.Rivals[0].Speed > 20);
        for (int i = 0; i < 20; i++) Street.StepStreet(r, default, null);
        Assert.Equal(1, r.Hits);
    }

    [Fact]
    public void OvertakeCommitsToASideAndPassesASlowerDriverWithoutContact()
    {
        var r = Straight(-90);
        r.Rivals[0].Speed = 90;
        for (int i = 0; i < 180; i++) Street.StepStreet(r, default, null);
        Assert.True(r.Rivals[0].X > r.Car.X);
        Assert.True(Math.Abs(r.Rivals[0].Offset) > 12);
        Assert.Equal(0, r.Hits);
    }
}
