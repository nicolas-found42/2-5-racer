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
        g.Click("buy"); g.Click("no");
        Assert.Equal(before, g.Save.D.Credits); // nothing is spent until the question is answered
        g.Click("buy"); g.Click("yes");
        Assert.Equal(1, g.Save.D.Owned[chosen]);
        Assert.Equal(before - price, g.Save.D.Credits, 6);
        Assert.False(g.App.Ui.ClickAction("buy")); // now it offers the way to the garage instead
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
        Pad(0); Pad(0); Pad(13); Pad(0); // department, category, next option, buy
        Assert.False(g.App.Ui.ClickAction("crow", "0")); // the dialog holds the list still
        Pad(14); Pad(0); // left to Cancel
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
        g.Key("Enter"); // the safe answer has the focus
        Assert.True(g.Save.D.Owned.ContainsKey(other.Id));
        g.Click("askSell"); g.Click("yes");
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
        g.Key("Escape"); // backing out changes nothing
        Assert.Equal(500, g.Save.D.Credits);
        g.Click("askerase"); g.Click("yes");
        g.Until(() => g.App.State == GameState.Attract);
        Assert.Equal(0, g.Save.D.Credits); Assert.Equal(1, g.Save.D.Set.Mph);
    }

    [Fact]
    public void EveryPromptOnScreenDoesWhatItsKeySays()
    {
        using var g = new Scripted(800, 520);
        g.StartRoam();
        g.Save.D.Credits = 50000;
        g.App.Ui.Enter(Street.Shops[0]); g.Frames(2);
        g.Click("custom");
        g.Key("KeyB"); Assert.True(g.App.Ui.ClickAction("bpage", "0")); g.Frames(2); // B: workbench
        g.Key("KeyE"); g.Frames(2); Assert.NotEqual("", g.App.Ui.BenchSlot); // E: next tab, the shop
        g.Key("KeyE"); Assert.Equal("", g.App.Ui.BenchSlot); // storage
        g.Key("KeyQ"); g.Key("KeyQ"); g.Key("KeyV"); g.Key("Enter"); // V: shop for this part, Enter: buy and fit
        Assert.True(g.App.Ui.ClickAction("yes"));
        g.Frames(2);
        Assert.Single(g.Save.D.Shop.Bin); // the part it replaced
        g.Key("Escape"); g.Key("Escape");
        Assert.Equal("garage", g.Screen);
    }

    [Fact]
    public void ArrowsMoveOneFocusAndPassOverLockedRaces()
    {
        using var g = new Scripted();
        g.StartRoam(); g.Key("KeyM");
        // only the first race is open, so the next stop down is the garage
        g.Key("ArrowDown"); g.Key("Enter");
        Assert.Equal(Street.Shops[0], g.App.Run!.Target);
        g.Key("Escape"); g.Key("ArrowUp"); g.Key("Enter"); // wraps from Resume to Main menu
        g.Until(() => g.App.State == GameState.Attract);
        Assert.Equal("title", g.Screen);
    }

    [Fact]
    public void AHeldArrowStopsAtTheLastOptionInsteadOfFlippingTheSwitch()
    {
        using var g = new Scripted();
        int flips = 0; bool full = false;
        g.App.Ui.IsFullscreen = () => full; g.App.Ui.ToggleFullscreen = () => { full = !full; flips++; };
        g.Click("settings");
        for (int i = 0; i < 5; i++) g.Key("ArrowDown"); // volume, music, camera, auto, steering assist, speed
        for (int i = 0; i < 6; i++) { g.App.Ui.KeyDown("ArrowRight", i > 0); g.Frames(1); Assert.Equal(1, g.Save.D.Set.Mph); }
        g.Key("ArrowLeft"); Assert.Equal(0, g.Save.D.Set.Mph);
        g.Key("Enter"); g.Key("Enter"); Assert.Equal(0, g.Save.D.Set.Mph); // Enter goes round
        for (int i = 0; i < 3; i++) g.Key("ArrowDown"); // vibration, shadows, full screen
        for (int i = 0; i < 20; i++) { g.App.Ui.KeyDown("ArrowLeft", i > 0); g.Frames(1); }
        Assert.True(full); Assert.Equal(1, flips);
    }

    [Fact]
    public void ComingBackFromSettingsKeepsYourPlace()
    {
        using var g = new Scripted();
        g.Click("settings"); g.Key("Escape"); g.Key("Enter");
        Assert.Equal("settings", g.Screen);
        g.Key("Escape"); g.StartRoam();
        g.Key("Escape"); g.Click("settings"); g.Key("Escape");
        Assert.Equal("pause", g.Screen);
        g.Key("Enter");
        Assert.Equal("settings", g.Screen);
    }

    [Fact]
    public void ControlsCanBeReadFromAPausedRace()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.Key("Escape"); g.Click("help");
        Assert.Equal("help", g.Screen);
        g.Key("Escape");
        Assert.Equal("pause", g.Screen);
        g.Key("Enter");
        Assert.Equal("help", g.Screen);
    }

    [Fact]
    public void AMarkerOnTheCityMapSetsTheDestination()
    {
        using var g = new Scripted(1280, 800); // one layout unit is one point
        g.StartRoam(); g.Key("KeyM");
        var dealer = Street.Shops[1];
        Assert.NotEqual(dealer, g.App.Run!.Target);
        var (k, ox, oy) = Racer.Game.Ui.GameUi.MapTransform(new SkiaSharp.SKRect(440, 0, 1280, 744));
        float x = ox + (float)dealer.X * k, y = oy + (float)dealer.Y * k;
        g.App.Ui.PointerMove(x, y); g.Frames(1);
        g.App.Ui.PointerDown(x, y); g.App.Ui.PointerUp(x, y); g.Frames(2);
        Assert.Equal(dealer, g.App.Run!.Target);
        Assert.Equal("", g.Screen);
    }

    [Fact]
    public void ClickingTheChosenShopRowKeepsTheChosenPart()
    {
        using var g = new Scripted();
        g.StartRoam(); g.Save.D.Credits = 50000;
        g.App.Ui.Enter(Street.Shops[0]); g.Frames(2);
        g.Click("custom"); g.Key("KeyB"); g.Key("KeyE");
        while (g.App.Ui.BenchSlot != "fw") g.Key("ArrowDown");
        g.Key("KeyF"); g.Key("ArrowRight");
        string part = g.App.Ui.BenchPart; Assert.NotEqual("", part);
        g.App.Ui.ClickAction("brow", Array.FindIndex(Workshop.Sockets, s => s.Id == "fw").ToString()); g.Frames(2);
        Assert.Equal(part, g.App.Ui.BenchPart);
    }

    [Fact]
    public void HeldPadDirectionRepeatsInMenusOnly()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.App.Ui.PadDirection(13); g.Frames(60);
        Assert.Equal("", g.Screen);
        g.App.Ui.Enter(Street.Shops[1]); g.Frames(2);
        var first = g.App.Ui.SelectedId;
        g.Frames(60);
        Assert.Equal(first, g.App.Ui.SelectedId); // held since before the menu opened
        g.App.Ui.PadDirection(-1); g.App.Ui.PadDirection(13); g.Frames(2);
        var second = g.App.Ui.SelectedId; Assert.NotEqual(first, second);
        g.Frames(60);
        Assert.NotEqual(second, g.App.Ui.SelectedId);
    }

    [Fact]
    public void LosingTheControllerInUsePausesTheRace()
    {
        using var g = new Scripted();
        var ui = g.App.Ui;
        g.StartRoam();
        var k = g.App.Keys;
        k.PadOn = true; k.PadThr = .05; g.Frames(5);
        ui.PadLost(); g.Frames(2);
        Assert.Equal("", g.Screen); // it was idle: the keyboard is driving
        foreach (var (steer, thr, brk) in new[] { (.2, 0.0, 0.0), (0.0, .3, 0.0), (0.0, 0.0, .3) })
        {
            (k.PadSteer, k.PadThr, k.PadBrk) = (steer, thr, brk); g.Frames(5);
            ui.PointerMove(300, 300); g.Frames(5); // a nudged mouse does not hand over the wheel
            (k.PadSteer, k.PadThr, k.PadBrk) = (0, 0, 0); g.Frames(5);
            ui.PadLost(); g.Frames(2);
            Assert.Equal("pause", g.Screen);
            g.Key("Escape");
        }
    }

    [Fact]
    public void ResultsCompareWithTheOldBestAndTimeTheRivals()
    {
        using var g = new Scripted();
        g.StartRoam();
        g.App.Drive(Street.Races[0], null);
        g.Until(() => g.App.State == GameState.Race);
        var run = g.App.Run!;
        while (run.Rivals.Any(r => !r.Finished) && run.T < 300) Street.StepStreet(run, new Input(), null);
        Assert.All(run.Rivals, r => Assert.InRange(r.Time, 1, run.T));
        Assert.True(run.Rivals[0].Time < run.Rivals[1].Time); // the first rival is the faster one
        run.State = RunState.Done;
        g.App.Ui.Finish(run); g.Frames(2);
        g.Key("Escape"); // Esc continues, as the prompt says
        g.Until(() => g.App.State == GameState.Race);
        Assert.Null(g.App.Run!.Event);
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

    [Fact]
    public void FreeRoamStartsAnyStockCarWithNoModsRacesOrSaveChanges()
    {
        using var g = new Scripted();
        // Mutate career car with upgrades/mods & 0 credits to prove Free Roam ignores career mods and ownership
        g.Save.D.Credits = 0;
        string careerCar = g.Save.D.Car;
        g.Save.D.Mods[careerCar] = new Dictionary<string, int> { ["paint"] = 2 };

        Assert.Equal("title", g.Screen);
        Assert.Null(g.App.Ui.LayoutFault());
        g.Click("freeroam");
        g.Frames(2);
        Assert.Equal("freeroam", g.Screen);
        Assert.Null(g.App.Ui.LayoutFault());

        // Search and pick an unowned exotic car
        g.App.Ui.TypeSearch("McLaren F1");
        g.Frames(2);
        string chosen = g.App.Ui.SelectedId!;
        Assert.Contains("McLaren", Catalog.ById[chosen].Name, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, g.Save.D.Owned.GetValueOrDefault(chosen));

        g.Click("fr-drive");
        g.Until(() => g.App.State == GameState.Race);
        g.Frames(2);
        Assert.Equal("", g.Screen);
        Assert.Null(g.App.Ui.LayoutFault());
        var run = g.App.Run!;
        Assert.True(run.FreeRoam);
        Assert.Null(run.Event);
        Assert.Equal(chosen, run.Car.Spec.Id);
        Assert.Equal(Dynamics.Standard, run.Car.Setup);
        Assert.Null(g.App.R.PlayerLook?.Invoke(chosen));
        // Career save stays completely untouched
        Assert.Equal(careerCar, g.Save.D.Car);
        Assert.Equal(0, g.Save.D.Owned.GetValueOrDefault(chosen));
        Assert.Equal(0, g.Save.D.Credits);
    }

    [Fact]
    public void FreeRoamBlocksRacesShopsAndMapAndSwitchesCarsInPlace()
    {
        using var g = new Scripted(800, 520);
        g.Click("freeroam");
        g.Frames(2);
        Assert.Null(g.App.Ui.LayoutFault());
        g.App.Ui.TypeSearch("350Z");
        g.Frames(2);
        string firstCar = g.App.Ui.SelectedId!;
        g.Click("fr-drive");
        g.Until(() => g.App.State == GameState.Race);

        // Move directly onto a race start: pressing M does not open map, pressing E opens car picker (NOT race!)
        var race = Street.Races[0];
        var car = g.App.Run!.Car;
        car.X = race.X; car.Y = race.Y;
        g.Key("KeyM");
        Assert.Equal("", g.Screen);
        Assert.Equal(GameState.Race, g.App.State);
        g.Key("KeyE");
        Assert.Equal("freeroam", g.Screen);
        g.Key("Escape");
        Assert.Equal("", g.Screen);
        Assert.Equal(GameState.Race, g.App.State);

        // Driving into the garage bay in Free Roam does not pull you into customization/garage
        var shop = Street.Shops[0];
        car.X = shop.X - Math.Sin(shop.A) * 82; car.Y = shop.Y + Math.Cos(shop.A) * 82;
        g.Frames(4);
        Assert.Equal("", g.Screen);
        Assert.Equal(GameState.Race, g.App.State);

        // Pause menu offers Switch car, never City map
        g.Key("Escape");
        Assert.Equal("pause", g.Screen);
        Assert.False(g.App.Ui.ClickAction("map"));
        g.Click("freeroam");
        Assert.Equal("freeroam", g.Screen);

        // Pick a second stock car and verify it spawns right where we were on the street
        double savedX = car.X, savedY = car.Y;
        g.App.Ui.TypeSearch("Ford GT");
        g.Frames(2);
        string secondCar = g.App.Ui.SelectedId!;
        Assert.NotEqual(firstCar, secondCar);
        g.Click("fr-drive");
        g.Until(() => g.App.State == GameState.Race);
        var next = g.App.Run!;
        Assert.True(next.FreeRoam);
        Assert.Equal(secondCar, next.Car.Spec.Id);
        Assert.Equal(Dynamics.Standard, next.Car.Setup);
        Assert.True(Street.Distance(next.Car.X, next.Car.Y, savedX, savedY) < 1.0);
    }

    [Fact]
    public void SteeringAssistSettingReachesTheCarForKeysAndPad()
    {
        using var g = new Scripted();
        g.Click("settings");
        foreach (var (choice, expected) in new[] { ("off", SteerAssist.Off), ("full", SteerAssist.Full), ("light", SteerAssist.Light) })
        {
            Assert.True(g.App.Ui.ClickAction("set", "assist=" + choice), $"Settings has no steering assist '{choice}'");
            g.Frames(1);
            Assert.Null(g.App.Ui.LayoutFault());
            var keys = new Input();
            g.App.Keys.Right = true; g.App.Ui.ReadInput(ref keys); g.App.Keys.Right = false;
            Assert.Equal((expected, 1.0), (keys.Assist, keys.Steer));
            var pad = new Input();
            g.App.Keys.PadOn = true; g.App.Keys.PadSteer = -.5; g.App.Ui.ReadInput(ref pad); g.App.Keys.PadOn = false; g.App.Keys.PadSteer = 0;
            Assert.Equal((expected, -.5), (pad.Assist, pad.Steer));
        }
        var saved = new Save(g.Save.Path); saved.Load();
        Assert.Equal("light", saved.D.Set.Assist);
    }
}
