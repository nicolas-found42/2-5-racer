using Racer.Core;
using Xunit;

namespace Racer.Tests;

public class SplitTests
{
    [Fact]
    public void TimingReferenceBelongsToTheFastestCompleteRun()
    {
        var data = new SaveData();
        var ev = Street.Races[0];
        void Finish(double t)
        {
            var run = Street.StartRace(WorldData.Pavement(), data, ev);
            run.T = t; run.State = RunState.Done;
            for (int i = 1; i <= ev.Gates!.Length; i++) run.Splits.Add(i * t / ev.Gates.Length);
            Street.BankStreet(data, run);
        }
        Finish(180);
        Finish(160);
        Finish(200);
        var best = data.Street[ev.Id];
        Assert.Equal(160, best.Time);
        Assert.Equal(8, best.Splits.Length);
        Assert.Equal(20, best.Splits[0]);
        Assert.Equal(best.Time, best.Splits[^1]);
    }
}
