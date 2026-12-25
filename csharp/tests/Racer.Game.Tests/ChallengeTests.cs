using Racer.Core;
using Racer.Game.App;

namespace Racer.Game.Tests;

public class ChallengeTests
{
    [Fact]
    public void SeriesUnlocksTheNextStartAndGaragePaintWithoutCompletingTheMainRace()
    {
        using var g = new Scripted(800, 520);
        g.StartRoam();
        g.Click("hud-map");
        g.Click("series");
        Assert.False(g.App.Ui.ClickAction("challenge", "1"));
        for (int i = 0; i < 3; i++)
        {
            Assert.Null(g.App.Ui.LayoutFault());
            g.Click("challenge", i.ToString());
            g.Until(() => g.App.State == GameState.Race);
            var run = g.App.Run!;
            Assert.Equal(Street.Challenges[i], run.Event);
            Assert.Equal(i == 0 ? 2 : 0, run.Rivals.Count);
            run.T = 60;
            run.Points = i == 2 ? 520 : 0;
            run.State = RunState.Done;
            g.App.Ui.Finish(run);
            g.Frames(2);
            Assert.Null(g.App.Ui.LayoutFault());
            Assert.True(run.Reward!.FirstWin);
            Assert.Equal(i + 1, Street.SeriesWins(g.Save.D));
            if (i != 2) g.Click("series");
        }
        g.Click("quit");
        g.Until(() => g.App.State == GameState.Race);
        g.App.Ui.Enter(Street.Shops[0]);
        g.Frames(2);
        for (int i = 0; i < 7; i++) g.Click("paint", "1");
        var restored = new Save(g.Save.Path);
        restored.Load();
        Assert.Equal(7, restored.D.Paint[restored.D.Car]);
        Assert.Equal(520, restored.D.Street["drift"].Score);
        Assert.Equal(7400, restored.D.Credits);
        Assert.False(Street.Won(restored.D, Street.Races[0]));
    }

    [Theory]
    [InlineData(1, 78, 0)]
    [InlineData(2, 55, 299)]
    public void MissingSoloGoalBanksARecordWithoutPayingOrUnlocking(int i, double t, int points)
    {
        var data = new SaveData();
        var ev = Street.Challenges[i];
        var run = Street.StartRace(WorldData.Pavement(), data, ev);
        run.State = RunState.Done;
        run.T = t; run.Points = points;
        Street.BankStreet(data, run);
        Assert.False(Street.Won(data, ev));
        Assert.Equal(0, data.Credits);
        Assert.Equal(points, data.Street[ev.Id].Score);
    }
}
