using Racer.Core;
using Racer.Game.App;
using Racer.Game.Platform;
using Racer.Game.Render.World3D;
using Racer.Game.Ui;
using SDL;

namespace Racer.Game.Tests;

/// <summary>
/// End-to-end verification of storytold integrations (Craft themes/WCAG, InvariantGlobalization-safe CraftSearch,
/// CraftSpring, CraftId, LightCraft film looks + MaterialCraft blue noise via Sharma 2005 CIEDE2000, MaterialNoise)
/// and Free Roam isolation, telemetry, keyboard mapping, and Showroom sort invariants.
/// </summary>
public class CraftIntegrationTests
{
    [Fact]
    public void CraftThemesMeetWcagAaContrastRequirements()
    {
        try
        {
            Assert.True(CraftTheme.All.Length >= 5);
            foreach (var t in CraftTheme.All)
            {
                CraftTheme.Apply(t.Id);
                Assert.Equal(t.Id, CraftTheme.Current.Id);
                Assert.True(CraftTheme.ContrastRatio(t.Paint, t.Rail) >= 4.5, $"{t.Id}: Paint/Rail < 4.5");
                Assert.True(CraftTheme.ContrastRatio(t.Paint, t.Night) >= 4.5, $"{t.Id}: Paint/Night < 4.5");
                Assert.True(CraftTheme.ContrastRatio(t.OnLane, t.Lane) >= 4.5, $"{t.Id}: OnLane/Lane < 4.5");
                Assert.True(CraftTheme.ContrastRatio(t.Dim, t.Rail) >= 3.0, $"{t.Id}: Dim/Rail < 3.0");
            }
        }
        finally
        {
            CraftTheme.Apply("classic");
        }
    }

    [Fact]
    public void CraftSearchFoldsAccentsLigaturesPunctuationAndFullWidthCharacters()
    {
        // Verify tests execute under the same InvariantGlobalization=true runtime as the shipped game.
        Assert.True(AppContext.TryGetSwitch("System.Globalization.Invariant", out bool invariant) && invariant);
        Assert.Equal("gt r", CraftSearch.Fold("GT-R"));
        Assert.Equal("gtr", CraftSearch.Compact(CraftSearch.Fold("GT-R")));
        Assert.Equal("350z", CraftSearch.Fold("３５０Ｚ"));
        Assert.Equal("coupe", CraftSearch.Fold("Coupé"));
        Assert.Equal("megane", CraftSearch.Fold("Mégane"));
        Assert.Equal("strasse", CraftSearch.Fold("Straße"));

        var gtr = Catalog.Cars.First(c => c.Name.Contains("GT-R", StringComparison.OrdinalIgnoreCase));
        Assert.True(CraftSearch.Matches(gtr, "gtr"));
        Assert.True(CraftSearch.Matches(gtr, "GT-R"));
        Assert.True(CraftSearch.Matches(gtr, "gt r"));
        Assert.True(CraftSearch.Matches(gtr, "ＧＴ－Ｒ"));

        var z350 = Catalog.ById["mc3_vp_350z_04"];
        Assert.True(CraftSearch.Matches(z350, "３５０Ｚ"));
        var coupe = Catalog.Cars.First(c => c.Name.Contains("Coupe", StringComparison.OrdinalIgnoreCase));
        Assert.True(CraftSearch.Matches(coupe, "Coupé"));
    }

    [Fact]
    public void CraftSpringConvergesIdenticallyAcrossFrameRates()
    {
        var spring = CraftSpring.Critical(6.6);
        double Simulate(int hz)
        {
            double x = 0, v = 0;
            double dt = 1.0 / hz;
            for (int i = 0; i < hz; i++) spring.Step(ref x, ref v, 1.0, dt);
            return x;
        }
        double r30 = Simulate(30), r60 = Simulate(60), r144 = Simulate(144);
        Assert.InRange(r60, 0.98, 1.001);
        Assert.True(Math.Abs(r30 - r60) < 1e-6, $"30Hz ({r30}) vs 60Hz ({r60}) differed");
        Assert.True(Math.Abs(r60 - r144) < 1e-6, $"60Hz ({r60}) vs 144Hz ({r144}) differed");
    }

    [Fact]
    public void CraftIdMatchesCrockfordBase32UlidConvention()
    {
        // Deterministic encode check: timestamp=0, entropy=all-zero -> 26 '0' chars
        byte[] zeros = new byte[10];
        Assert.Equal("roam_00000000000000000000000000", CraftId.Encode("roam", 0, zeros));
        byte[] maxEnt = [0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF];
        Assert.Equal("roam_0000000000ZZZZZZZZZZZZZZZZ", CraftId.Encode("roam", 0, maxEnt));
        Assert.Throws<ArgumentException>(() => CraftId.Encode("roam", 0, new byte[9]));

        string id1 = CraftId.New("roam", DateTimeOffset.FromUnixTimeMilliseconds(1_700_000_000_000));
        string id2 = CraftId.New("roam", DateTimeOffset.FromUnixTimeMilliseconds(1_700_000_001_000));
        Assert.StartsWith("roam_", id1);
        Assert.Equal(5 + 26, id1.Length);
        foreach (char c in id1[5..])
            Assert.DoesNotContain(c, "ILOU");
        Assert.True(string.CompareOrdinal(id1, id2) < 0, "ULID timestamp prefix should sort chronologically");
    }

    [Fact]
    public void LightCraftFilmMatchesUpstreamCurveLoadsBlueNoiseAndShiftsEveryPreset()
    {
        // Sharma/Wu/Dalal (2005) Table 1 pair #1 reference check for our CIEDE2000 evaluator (expected 2.0425)
        Assert.InRange(DeltaE2000(50.0, 2.6772, -79.7751, 50.0, 0.0, -82.7485), 2.0415, 2.0435);

        // Upstream LightCraft Cinematic midpoint check: pow(0.5, 0.95) -> blended S-curve -> lift=0.03 => ~0.531
        var cinema = LightCraftFilm.Presets.First(p => p.Id == "cinematic");
        Assert.InRange(LightCraftFilm.ApplyTone(0.5f, cinema), 0.50f, 0.56f);

        foreach (var preset in LightCraftFilm.Presets)
        {
            float prev = -1f;
            for (int i = 0; i <= 255; i++)
            {
                float y = LightCraftFilm.ApplyTone(i / 255f, preset);
                Assert.True(float.IsFinite(y) && y is >= 0f and <= 1f);
                Assert.True(y >= prev - 1e-6f, $"{preset.Id} non-monotone at {i}: {y} < {prev}");
                prev = y;
            }
        }

        // Verify the embedded CC0 MaterialCraft blue-noise PNG actually loaded (not fallback)
        Assert.True(LightCraftFilm.BlueNoiseFromResource, "Embedded bluenoise_256.png resource must load");
        Assert.Equal(256 * 256, LightCraftFilm.BlueNoiseTile.Length);
        Assert.True(LightCraftFilm.BlueNoiseTile.Distinct().Count() >= 250);

        // Build a synthetic dusk road + sky swatch and verify ALL active LightCraft presets shift ΔE00
        const int w = 64, h = 64;
        var src = new uint[w * h];
        var dst = new uint[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte r = (byte)(30 + x * 3);
                byte g = (byte)(24 + y * 2);
                byte b = (byte)(56 + (x + y));
                src[y * w + x] = 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b;
            }

        var film = new LightCraftFilm();
        film.SetPreset("off");
        film.CopyAndGrade(src, dst, w, h);
        Assert.Equal(src, dst);
        Assert.Equal(0.0, MeanDeltaE2000(src, dst), 6);

        foreach (var preset in LightCraftFilm.Presets.Where(p => p.Id != "off"))
        {
            film.SetPreset(preset.Id);
            film.CopyAndGrade(src, dst, w, h);
            for (int i = 0; i < dst.Length; i++)
                Assert.Equal(0xFF000000u, dst[i] & 0xFF000000u);
            double de = MeanDeltaE2000(src, dst);
            Assert.InRange(de, 2.0, 60.0);
        }
    }

    [Fact]
    public void MaterialNoiseMatchesGoldenPcg3dHashAndBoundedLut()
    {
        Assert.Equal(0x15ADF001u, MaterialNoise.PcgHash(12, 34, 56));
        Assert.NotEqual(MaterialNoise.PcgHash(12, 34, 56), MaterialNoise.PcgHash(13, 34, 56));
        Assert.Equal(MaterialNoise.TileSize * MaterialNoise.TileSize, MaterialNoise.AsphaltGrain.Length);
        int sum = 0;
        foreach (sbyte v in MaterialNoise.AsphaltGrain) { Assert.InRange(v, -14, 14); sum += v; }
        Assert.InRange(sum / (double)MaterialNoise.AsphaltGrain.Length, -2.5, 2.5);
    }

    [Fact]
    public void NativeWindowMapsFreeRoamHotkeysAndSettingsExposesEveryFilmPreset()
    {
        Assert.True(Window.TryMapScancode(SDL_Scancode.SDL_SCANCODE_T, out var tCode));
        Assert.Equal("KeyT", tCode);
        Assert.True(Window.TryMapScancode(SDL_Scancode.SDL_SCANCODE_F, out var fCode));
        Assert.Equal("KeyF", fCode);

        using var g = new Scripted();
        g.Click("settings");
        g.Frames(2);
        Assert.Null(g.App.Ui.LayoutFault());
        foreach (var preset in LightCraftFilm.Presets)
            Assert.True(g.App.Ui.ClickAction("set", "film=" + preset.Id), $"Settings missing film preset '{preset.Id}'");
    }

    [Fact]
    public void FreeRoamIsolatesCareerSaveTelemetryNitrousAndShowroomSorts()
    {
        using var g = new Scripted();
        string starter = g.Save.D.Car;
        g.Save.D.Intro = false;
        g.Save.D.Credits = 0;
        g.Save.D.Paint[starter] = 3;
        g.Save.D.Mods[starter] = new Dictionary<string, int> { ["paint"] = 2 };
        g.Save.Store();
        byte[] saveBefore = File.ReadAllBytes(g.Save.Path);

        g.Click("freeroam");
        g.Frames(2);
        Assert.Equal("freeroam", g.Screen);

        // Verify Power and Grip sorts match ForzaPhysics.EffectivePeakKw / SimLat60G monotonically
        g.Click("dsort"); // Fastest
        g.Click("dsort"); // Power
        string topPowerId = g.App.Ui.SelectedId!;
        double maxKw = Catalog.Cars.Max(c => ForzaPhysics.For(c).SimPeakKw);
        Assert.Equal(maxKw, ForzaPhysics.For(Catalog.ById[topPowerId]).SimPeakKw, 3);
        g.Click("dsort"); // Grip
        string topGripId = g.App.Ui.SelectedId!;
        double maxG = Catalog.Cars.Max(c => ForzaPhysics.For(c).SimLat60G);
        Assert.Equal(maxG, ForzaPhysics.For(Catalog.ById[topGripId]).SimLat60G, 3);

        // Drive the career starter car in Free Roam: must be pure stock (paint=0, null look, Dynamics.Standard)
        g.App.Ui.TypeSearch(Catalog.ById[starter].Name);
        g.Frames(2);
        g.Click("fr-drive");
        g.Until(() => g.App.State == GameState.Race);
        g.Frames(2);
        var run = g.App.Run!;
        Assert.True(run.FreeRoam);
        Assert.Equal(0, run.Car.PaintIndex);
        Assert.Equal(Dynamics.Standard, run.Car.Setup);
        Assert.Null(g.App.R.PlayerLook?.Invoke(starter));

        // Telemetry arms from standstill, latches _sprintStart ONCE (never resetting while < 0.6 m/s),
        // tracks post-step peak >= current speed, and tags a CraftId session
        string firstSession = g.App.Ui.TelemetrySessionId;
        Assert.StartsWith("roam_", firstSession);
        double launchT = run.T;
        g.App.Keys.Up = true; g.App.Keys.Nitro = true;
        g.Frames(1);
        double latchedStart = g.App.Ui.TelemetrySprintStart;
        Assert.True(latchedStart >= launchT && latchedStart <= launchT + Sim.Dt * 3.5,
            $"Sprint should latch on launch tick (launchT={launchT:F4}, latched={latchedStart:F4})");
        g.Frames(120);
        Assert.Equal(latchedStart, g.App.Ui.TelemetrySprintStart, 6);
        Assert.True(run.Car.Speed > 30, $"Car should exceed nitrous activation speed during test (got {run.Car.Speed:F1})");
        Assert.False(run.Car.NitroOn);
        Assert.True(g.App.Ui.TelemetryPeakSpeed >= run.Car.Speed);
        g.App.Keys.Up = false; g.App.Keys.Nitro = false;

        // Verify completed 0-100 km/h sprint matches actual elapsed simulation time within one physics step
        // (using a fast car on flat straight acceleration via StepGame so we test the exact 120 Hz loop)
        g.App.DriveFreeRoam("gt4_mcln0001", null);
        g.Until(() => g.App.State == GameState.Race);
        g.Frames(2);
        var fastRun = g.App.Run!;
        double t0 = fastRun.T;
        double targetUnits = 27.7778 * ForzaPhysics.UnitsPerMeter;
        g.App.Keys.Up = true;
        double sprintStartLatched = -1, crossedT = -1;
        for (int step = 0; step < 900 && g.App.Ui.TelemetrySprintResult < 0; step++)
        {
            g.App.StepGame(Sim.Dt);
            if (sprintStartLatched < 0 && g.App.Ui.TelemetrySprintStart >= 0)
                sprintStartLatched = g.App.Ui.TelemetrySprintStart;
            if (sprintStartLatched >= 0)
                Assert.Equal(sprintStartLatched, g.App.Ui.TelemetrySprintStart, 6);
            if (crossedT < 0 && fastRun.Car.Speed >= targetUnits)
                crossedT = fastRun.T;
        }
        g.App.Keys.Up = false;
        Assert.True(g.App.Ui.TelemetrySprintResult > 0, "Car should complete 0-100 km/h sprint");
        Assert.True(crossedT > t0);
        Assert.True(Math.Abs(g.App.Ui.TelemetrySprintResult - (crossedT - t0)) <= Sim.Dt * 1.5,
            $"Reported sprint ({g.App.Ui.TelemetrySprintResult:F4}s) must match elapsed ({crossedT - t0:F4}s) within 1 physics step");
        run = fastRun;
        firstSession = g.App.Ui.TelemetrySessionId;

        // Pressing R resets telemetry session & peak speed (car only rolls < 2 u/s on San Diego grade)
        g.Key("KeyR");
        Assert.True(g.App.Ui.TelemetryPeakSpeed < 2.0, $"Expected reset peak speed < 2 u/s, got {g.App.Ui.TelemetryPeakSpeed:F2}");
        Assert.NotEqual(firstSession, g.App.Ui.TelemetrySessionId);

        // Rolling past standstill without launching must disarm the 0-100 sprint timer
        run.Car.Vx = Math.Cos(run.Car.A) * 30; run.Car.Vy = Math.Sin(run.Car.A) * 30;
        g.Frames(3);
        g.App.Keys.Up = true;
        g.Frames(10);
        Assert.True(g.App.Ui.TelemetrySprintStart < 0, "Rolling throttle must not arm a standstill sprint");
        g.App.Keys.Up = false;

        // Press F, C, T and change Pause -> Settings in Free Roam: career save file must stay byte-identical!
        g.Key("KeyF");
        g.Key("KeyC");
        g.Key("KeyT");
        Assert.False(g.App.Ui.TelemetryVisible);
        g.Key("KeyT");
        Assert.True(g.App.Ui.TelemetryVisible);
        g.Key("Escape");
        Assert.Equal("pause", g.Screen);
        g.Click("settings");
        Assert.Equal("settings", g.Screen);
        g.Click("set", "mph=1");
        g.Key("Escape");
        Assert.Equal("pause", g.Screen);

        // Fresh-save Free Roam Pause -> Controls must NOT run career onboarding or set D.Intro
        g.Click("help");
        Assert.Equal("help", g.Screen);
        Assert.False(g.App.Ui.ClickAction("go"));
        g.Key("Escape");
        Assert.False(g.Save.D.Intro);

        // Respawning the same car via Switch car resets telemetry session & peak speed
        g.Click("freeroam");
        g.Frames(2);
        string sessionBeforeRespawn = g.App.Ui.TelemetrySessionId;
        g.Click("fr-drive");
        g.Until(() => g.App.State == GameState.Race);
        g.Frames(2);
        Assert.NotEqual(sessionBeforeRespawn, g.App.Ui.TelemetrySessionId);
        Assert.True(g.App.Ui.TelemetryPeakSpeed < 2.0, $"Expected respawn reset peak speed < 2 u/s, got {g.App.Ui.TelemetryPeakSpeed:F2}");

        // On-disk career save must be completely untouched by all Free Roam driving & preference toggles
        Assert.Equal(saveBefore, File.ReadAllBytes(g.Save.Path));
        Assert.Equal(3, g.Save.D.Paint[starter]);
        Assert.Equal(2, g.Save.D.Mods[starter]["paint"]);
    }

    // Standard Sharma/Wu/Dalal (2005) CIEDE2000 (Rec. 709 -> XYZ D65 -> CIELAB -> ΔE00)
    private static double MeanDeltaE2000(uint[] a, uint[] b)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] == b[i]) continue;
            var (l1, a1, b1) = BgraToLab(a[i]);
            var (l2, a2, b2) = BgraToLab(b[i]);
            sum += DeltaE2000(l1, a1, b1, l2, a2, b2);
        }
        return sum / a.Length;
    }

    private static (double L, double A, double B) BgraToLab(uint px)
    {
        static double Lin(byte c) { double s = c / 255.0; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        double r = Lin((byte)((px >> 16) & 255)), g = Lin((byte)((px >> 8) & 255)), bl = Lin((byte)(px & 255));
        double x = (0.4124564 * r + 0.3575761 * g + 0.1804375 * bl) / 0.95047;
        double y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * bl;
        double z = (0.0193339 * r + 0.1191920 * g + 0.9503041 * bl) / 1.08883;
        static double F(double t) => t > 0.008856 ? Math.Cbrt(t) : 7.787 * t + 16.0 / 116.0;
        double fx = F(x), fy = F(y), fz = F(z);
        return (116.0 * fy - 16.0, 500.0 * (fx - fy), 200.0 * (fy - fz));
    }

    private static double DeltaE2000(double l1, double a1, double b1, double l2, double a2, double b2)
    {
        double c1 = Math.Sqrt(a1 * a1 + b1 * b1), c2 = Math.Sqrt(a2 * a2 + b2 * b2);
        double cBar = 0.5 * (c1 + c2), cBar7 = Math.Pow(cBar, 7);
        double g = 0.5 * (1.0 - Math.Sqrt(cBar7 / (cBar7 + 6103515625.0)));
        double a1p = (1.0 + g) * a1, a2p = (1.0 + g) * a2;
        double c1p = Math.Sqrt(a1p * a1p + b1 * b1), c2p = Math.Sqrt(a2p * a2p + b2 * b2);
        double h1p = Math.Atan2(b1, a1p) * (180.0 / Math.PI); if (h1p < 0) h1p += 360.0;
        double h2p = Math.Atan2(b2, a2p) * (180.0 / Math.PI); if (h2p < 0) h2p += 360.0;
        double dLp = l2 - l1, dCp = c2p - c1p;
        double dhp = c1p * c2p == 0 ? 0 : Math.Abs(h2p - h1p) <= 180 ? h2p - h1p : h2p <= h1p ? h2p - h1p + 360 : h2p - h1p - 360;
        double dHp = 2.0 * Math.Sqrt(c1p * c2p) * Math.Sin(dhp * Math.PI / 360.0);
        double lBar = 0.5 * (l1 + l2), cBarP = 0.5 * (c1p + c2p);
        double hBarP = c1p * c2p == 0 ? h1p + h2p : Math.Abs(h1p - h2p) <= 180 ? 0.5 * (h1p + h2p) : h1p + h2p < 360 ? 0.5 * (h1p + h2p + 360) : 0.5 * (h1p + h2p - 360);
        double t = 1 - 0.17 * Math.Cos((hBarP - 30) * Math.PI / 180) + 0.24 * Math.Cos(2 * hBarP * Math.PI / 180)
                     + 0.32 * Math.Cos((3 * hBarP + 6) * Math.PI / 180) - 0.20 * Math.Cos((4 * hBarP - 63) * Math.PI / 180);
        double sL = 1 + 0.015 * (lBar - 50) * (lBar - 50) / Math.Sqrt(20 + (lBar - 50) * (lBar - 50));
        double sC = 1 + 0.045 * cBarP, sH = 1 + 0.015 * cBarP * t;
        double rT = -2 * Math.Sqrt(Math.Pow(cBarP, 7) / (Math.Pow(cBarP, 7) + 6103515625.0)) * Math.Sin(60 * Math.Exp(-Math.Pow((hBarP - 275) / 25, 2)) * Math.PI / 180);
        double dL = dLp / sL, dC = dCp / sC, dH = dHp / sH;
        return Math.Sqrt(dL * dL + dC * dC + dH * dH + rT * dC * dH);
    }

    [Fact]
    public void AllGameUiKeyboardCodesAreMappedInWindowScancodes()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
        string uiDir = Path.Combine(repoRoot, "csharp", "src", "Racer.Game", "Ui");
        var mapped = Window.MappedCodes.ToHashSet(StringComparer.Ordinal);
        var rx = new System.Text.RegularExpressions.Regex("\"(Key[A-Z]|Arrow(?:Up|Down|Left|Right)|Escape|Enter|NumpadEnter|Space|Tab|Slash|ShiftLeft|ShiftRight)\"");
        var missing = new SortedSet<string>(StringComparer.Ordinal);
        int found = 0;

        foreach (string file in Directory.EnumerateFiles(uiDir, "*.cs"))
        {
            foreach (System.Text.RegularExpressions.Match m in rx.Matches(File.ReadAllText(file)))
            {
                string code = m.Groups[1].Value;
                found++;
                if (!mapped.Contains(code)) missing.Add($"{Path.GetFileName(file)}: {code}");
            }
        }

        Assert.True(found >= 20, $"Expected >=20 UI keyboard code references, found {found}");
        Assert.Empty(missing);
    }

    [Fact]
    public void DealerSortCacheTracksCareerTuningAndIsolatesFreeRoam()
    {
        using var g = new Scripted();
        const string carId = "mc3_vp_350z_04";
        g.Save.D.Owned[carId] = 1;
        g.App.Ui.Enter(Street.Shops[1]);
        g.Frames(2);
        // Dealer sorts: price -> high -> fast
        g.Click("dsort");
        g.Click("dsort");
        int stockRank = g.App.Ui.DealerCars().FindIndex(c => c.Id == carId);
        Assert.True(stockRank > 0);

        // Apply career boost + power upgrade in D.Shop.Cars without manual cache reset
        var sheet = g.Save.D.Shop.Read(carId);
        sheet.Tune[4] = 2200; // max boost
        sheet.Parts["intake"] = new Component("intake", "Race intake", Power: 25);
        g.Save.D.Shop.Cars[carId] = sheet;
        int tunedRank = g.App.Ui.DealerCars().FindIndex(c => c.Id == carId);
        Assert.True(tunedRank < stockRank, $"Tuned Dealer rank ({tunedRank}) should beat stock rank ({stockRank}) without manual cache clearing");

        // Switch to Free Roam and sort by Fastest: career tuning must NOT leak into Free Roam ordering
        g.App.Ui.OpenFreeRoam();
        g.Frames(2);
        g.Click("dsort"); // Free Roam sorts: name -> fast
        int freeRoamRank = g.App.Ui.DealerCars().FindIndex(c => c.Id == carId);
        Assert.Equal(stockRank, freeRoamRank);

        // Warmed-up Dealer cache hits must allocate zero managed bytes even with 10 owned Workshop builds
        int added = 0;
        foreach (var c in Catalog.Cars)
        {
            if (added >= 10) break;
            if (!Workshop.Supported(c.Id)) continue;
            g.Save.D.Owned[c.Id] = 1;
            g.Save.D.Shop.Cars[c.Id] = Workshop.Factory();
            added++;
        }
        g.App.Ui.Enter(Street.Shops[1]);
        g.Frames(1);
        _ = g.App.Ui.DealerCars(); // warm cache
        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
            _ = g.App.Ui.DealerCars();
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(0L, allocAfter - allocBefore);
    }
}
