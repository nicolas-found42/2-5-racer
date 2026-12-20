using Racer.Core;
using Racer.Game.App;

namespace Racer.Game.Tests;

public class MenuFlowTests
{
    [Fact]
    public void TitleOpensSettingsAndEscapeGoesBack()
    {
        using var g = new Scripted();
        Assert.Equal("title", g.Screen);
        g.Click("settings");
        Assert.Equal("settings", g.Screen);
        g.Click("set", "cam=tight");
        Assert.Equal("tight", g.Save.D.Set.Cam);
        Assert.True(g.App.R.Cam.Tight);
        Assert.True(File.Exists(g.Save.Path)); // changes are written straight away
        g.Key("Escape");
        Assert.Equal("title", g.Screen);
    }

    [Fact]
    public void FirstDriveShowsTheControlsThenStartsFreeRoam()
    {
        using var g = new Scripted();
        g.Click("drive");
        Assert.Equal("help", g.Screen);
        g.Click("go");
        g.Until(() => g.App.State == GameState.Race);
        Assert.Equal("", g.Screen);
        Assert.True(g.Save.D.Intro);
        // a second time it goes straight in
        g.Click("hud-pause"); g.Click("title"); g.Until(() => g.App.State == GameState.Attract);
        g.Click("drive");
        g.Until(() => g.App.State == GameState.Race);
    }

    [Fact]
    public void EscapePausesAndResumes()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.Key("Escape");
        Assert.Equal(GameState.Paused, g.App.State); Assert.Equal("pause", g.Screen);
        g.Key("Escape");
        Assert.Equal(GameState.Race, g.App.State); Assert.Equal("", g.Screen);
    }

    [Fact]
    public void MapSetsTheDestination()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.Key("KeyM");
        Assert.Equal("map", g.Screen);
        g.Click("nav", "3"); // the garage
        Assert.Equal(Street.Places[3], g.App.Run!.Target);
        Assert.Equal(GameState.Race, g.App.State);
    }

    [Fact]
    public void LockedRacesCannotBeChosen()
    {
        using var g = new Scripted();
        g.StartRoam(); g.Key("KeyM");
        Assert.False(g.App.Ui.ClickAction("nav", "1"));
        Assert.True(g.App.Ui.ClickAction("nav", "0"));
    }

    [Fact]
    public void DealerSellsACarForCredits()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.Save.D.Credits = 1_000_000;
        g.App.Ui.Enter(Street.Shops[1]);
        g.Frames(2);
        var chosen = g.App.Ui.SelectedId!;
        g.Until(() => g.App.Meshes.Get(chosen) != null);
        g.Frames(2);
        double before = g.Save.D.Credits, price = Catalog.ById[chosen].Price;
        g.Click("buy");
        Assert.Equal(1, g.Save.D.Owned[chosen]);
        Assert.Equal(before - price, g.Save.D.Credits, 6);
        Assert.False(g.App.Ui.ClickAction("buy")); // now "In garage": disabled
    }

    [Fact]
    public void ControllerNavigatesTheGarageAndCheckoutAtMinimumSize()
    {
        using var g = new Scripted(800, 520);
        g.StartRoam();
        g.Save.D.Credits = 50000;
        g.Save.D.Owned["ford_gt"] = 1;
        g.App.Ui.Enter(Street.Shops[0]); g.Frames(3);
        void Pad(int button) { g.App.Ui.PadEdge(button); g.Frames(3); }
        Pad(5); Assert.Equal("ford_gt", g.App.Ui.SelectedId);
        Pad(4); Assert.Equal(Catalog.StarterCar, g.App.Ui.SelectedId);
        Pad(0); Assert.Equal("custom", g.Screen);
        Pad(0); Pad(0); Pad(15); Pad(0);
        Assert.False(g.App.Ui.ClickAction("cnext"));
        Pad(13); Pad(0);
        Assert.Equal(50000, g.Save.D.Credits);
        Pad(0); Pad(0);
        Assert.True(g.Save.D.Credits < 50000);
        Pad(3); Pad(5);
        Assert.True(g.App.Ui.ClickAction("bextra"));
        Pad(1); Pad(1); Pad(1); Pad(1);
        Assert.Equal("garage", g.Screen);
    }

    [Fact]
    public void GarageSellNeedsConfirmation()
    {
        using var g = new Scripted();
        g.StartRoam();
        var other = Catalog.Cars.First(c => c.Id != Catalog.StarterCar);
        g.Save.D.Owned[other.Id] = 1;
        g.App.Ui.Enter(Street.Shops[0]); g.Frames(2);
        g.Click("next"); // to the other car
        g.Click("askSell");
        Assert.True(g.Save.D.Owned.ContainsKey(other.Id));
        g.Click("cancel");
        g.Click("askSell"); g.Click("sell");
        Assert.False(g.Save.D.Owned.ContainsKey(other.Id));
        Assert.Equal("garage", g.Screen);
    }

    [Fact]
    public void DealerSearchFiltersTheShowroom()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.App.Ui.Enter(Street.Shops[1]); g.Frames(2);
        g.Click("dcat", "bike");
        g.Frames(2);
        g.App.Ui.TypeSearch("zzzzzz-no-such-car");
        g.Frames(2);
        Assert.True(g.App.Ui.ClickAction("dclear"));
    }

    [Fact]
    public void DealerSearchBackspaceRemovesWholeEmoji()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.App.Ui.Enter(Street.Shops[1]); g.Frames(2);
        g.App.Ui.TypeSearch("a\U0001F600");
        Assert.True(g.App.Ui.ClickAction("search"));
        g.App.Ui.Backspace();
        g.Frames(2); // drawing a lone surrogate used to throw
        g.App.Ui.Backspace();
        g.Frames(2);
        Assert.True(g.App.Ui.ClickAction("search"));
    }

    [Fact]
    public void FinishingARacePaysAndUnlocksTheNext()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.App.Drive(Street.Races[0], null);
        g.Until(() => g.App.State == GameState.Race);
        var run = g.App.Run!; run.State = RunState.Done; run.T = 70;
        g.App.Ui.Finish(run); g.Frames(2);
        Assert.Equal("results", g.Screen);
        Assert.Equal(Street.Races[0].Prize, g.Save.D.Credits);
        Assert.True(Street.Unlocked(g.Save.D, Street.Races[1]));
        g.Click("quit");
        g.Until(() => g.App.State == GameState.Race);
        Assert.Null(g.App.Run!.Event);
    }

    [Fact]
    public void EraseNeedsTwoClicksAndKeepsSettings()
    {
        using var g = new Scripted();
        g.Save.D.Credits = 500; g.Save.D.Set.Mph = 1;
        g.Click("settings");
        g.Click("askerase");
        g.Click("noerase"); // backing out changes nothing
        Assert.Equal(500, g.Save.D.Credits);
        g.Click("askerase"); g.Click("erase");
        g.Until(() => g.App.State == GameState.Attract);
        Assert.Equal(0, g.Save.D.Credits); Assert.Equal(1, g.Save.D.Set.Mph);
    }

    [Fact]
    public void AutoAccelerateThrottlesWithoutAKey()
    {
        using var g = new Scripted();
        g.Save.D.Set.Auto = 1;
        var inp = new Input();
        g.App.Ui.ReadInput(ref inp);
        Assert.Equal(1, inp.Thr);
        g.App.Keys.Down = true;
        g.App.Ui.ReadInput(ref inp);
        Assert.Equal(0, inp.Thr); Assert.Equal(1, inp.Brk);
    }

    [Fact]
    public void ControllerSteersAndDeadzoneHolds()
    {
        using var g = new Scripted();
        g.App.Keys.PadOn = true; g.App.Keys.PadSteer = -.7; g.App.Keys.PadThr = .5;
        var inp = new Input();
        g.App.Ui.ReadInput(ref inp);
        Assert.Equal(-.7, inp.Steer, 6); Assert.Equal(.5, inp.Thr, 6);
    }
}
