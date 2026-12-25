using System.Globalization;
using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

/// <summary>Menus, HUD and the actions behind them. Drawn in points onto a transparent layer above the world.</summary>
public sealed partial class GameUi
{
    private readonly GameApp _app;
    private readonly Pane _p = new();
    private string _screen = "", _openedFrom = "title";
    private CarSpec? _selected;
    private double _ang = .5;
    private string _dealerCat = "", _dealerQuery = "";
    private bool _searchFocus;
    private double _toastT, _toastA, _clock;
    private string _toast = "";
    private bool _loading;
    private float _scroll, _scrollMax;

    /// <summary>Set by the platform: switch full screen on or off, and whether it is on now.</summary>
    public Action? ToggleFullscreen;
    public Func<bool>? IsFullscreen;
    /// <summary>Set by the platform: close the game.</summary>
    public Action? Exit;
    /// <summary>Set by the platform: shake the game controller.</summary>
    public Action<int>? Rumble;
    public Action<float, float>? RoadRumble;
    private double _pulse;
    public void Feel(Car car, Racer.Audio.CarAudio sound, double dt)
    {
        _pulse -= dt;
        if (_pulse > 0 || Set.Vib == 0 || !_app.Keys.PadOn || car.HitT > 0 || RoadRumble == null) return;
        double abs = 0;
        foreach (double timer in car.WheelAbsT) if (timer > 0) abs = .45;
        float fine = (float)Math.Max(abs, Math.Max(sound.Limiter * .35, sound.Scrub * .32));
        float heavy = (float)Math.Max(car.KerbHit * .55, Math.Max(sound.Lock * .48, sound.Roughness * Math.Min(.28, sound.Speed / 600)));
        if (fine + heavy < .04) return;
        RoadRumble(fine, heavy);
        _pulse = abs > 0 ? .09 : .055;
    }
    /// <summary>Set by the platform: whether a text field currently wants typed characters.</summary>
    public Action<bool>? TextInputWanted;

    private bool _dirty = true;
    private void Touch() => _dirty = true;
    /// <summary>Something outside the menus changed, such as full screen.</summary>
    public void Refresh() => Touch();
    /// <summary>True once per change: the menus only need drawing again after input, a state change or an animation tick.</summary>
    public bool ConsumeDirty() { bool d = _dirty; _dirty = false; return d; }
    public string Screen => _screen;
    /// <summary>The garage, the dealer, the shops and free-roam car picker fill the window, so the city behind them need not be drawn.</summary>
    public bool CoversWorld => _screen is "garage" or "dealer" or "custom" or "freeroam";
    /// <summary>The mount chosen in the workbench, for scripted runs.</summary>
    public string BenchSlot => _bench && _page <= BenchPage.Catalog ? Racer.Core.Workshop.Sockets[_row].Id : "";
    /// <summary>The part offered for that mount in the workbench shop, for scripted runs.</summary>
    public string BenchPart => _bench && _page == BenchPage.Catalog ? Racer.Core.Workshop.Catalog[Options[_row][_variant]].ToString() : "";
    /// <summary>Show gamepad buttons in the prompts, as after a button press.</summary>
    public void UsePad() { Touch(); _p.PadPrompts = true; }
    public string? SelectedId => _selected?.Id;
    /// <summary>What is wrong with the layout on screen, or null, for scripted runs.</summary>
    public string? LayoutFault() => _p.Fault();

    private static readonly (string Cat, string Label)[] Categories =
        [("", "All"), ("tuner", "Tuner"), ("muscle", "Muscle"), ("sport", "Sport"), ("exotic", "Exotic"), ("truck", "Truck"), ("bike", "Bike")];

    public GameUi(GameApp app) { _app = app; }

    private SaveData D => _app.Save.D;
    private Settings Set => _app.Save.D.Set;
    private Run? Run => _app.Run;
    private static IReadOnlyList<CarSpec> Cars => Catalog.Cars;

    private static string Cash(double n) => "$" + n.ToString("#,##0.###", CultureInfo.InvariantCulture);
    private int Speed(double n) => (int)RoundHalfUp(n * 3.6 / 7.5 * (Set.Mph != 0 ? .621371 : 1));
    private List<CarSpec> Owned() => Cars.Where(c => D.Owned.GetValueOrDefault(c.Id) != 0).ToList();
    private int Wins() => Street.Races.Count(r => Street.Won(D, r));
    private bool AutoAccel => Set.Auto != 0;

    // ----- lifecycle -----
    public void Boot() { ApplySettings(); Touch(); }

    public void Loading(bool on) { Touch(); _loading = on; if (on) _app.Audio.Silence(); }

    private void StoreIfCareer() { if (Run?.FreeRoam != true) _app.Save.Store(); }

    public void Show(string name, string? arg = null)
    {
        Touch();
        if (_screen == "" && name != "") { _toast = ""; _toastT = 0; _toastA = 0; }
        if (_screen is "garage" or "dealer" or "custom" or "freeroam" && name is not ("garage" or "dealer" or "custom" or "freeroam"))
        {
            _shopSprite?.Dispose(); _shopSprite = null;
            _bay?.Dispose(); _bay = null;
            _pick = null;
        }
        // coming back from a screen puts you on the row that opened it
        string? row = name is "title" or "pause" && _screen is "settings" or "help" ? _screen + "|" : null;
        _screen = name;
        _scroll = 0; _listAt = default; _ask = null; _stuck = 0;
        EndSearch();
        if (name is "settings" or "help" && arg != null) _openedFrom = arg;
        if (!_app.Save.Ok) Toast("Progress cannot be saved");
        _app.Audio.Music(name is "title" or "settings");
        if (name != "") { _app.Audio.Silence(); _app.Keys.ReleaseAll(); }
        _p.FocusKey = row;
    }

    public void Toast(string t) { Touch(); _toast = t; _toastT = 1.8; }

    public void Haptic(int ms) { if (Set.Vib != 0) Rumble?.Invoke(ms); }

    private void ApplySettings()
    {
        var s = Set;
        _app.Audio.SetVolume(s.Vol); _app.Audio.SetMusicEnabled(s.Music != 0);
        _app.R.Cam.Fixed = s.Cam == "fixed"; _app.R.Cam.Tight = s.Cam == "tight"; _app.R.V.Quality = s.Gfx != 0 ? 1 : 0;
        CraftTheme.Apply(s.Theme);
        _app.R.World3D.Film.SetPreset(s.Film);
    }

    public void Update(double dt)
    {
        _clock += dt;
        // the HUD, the turntable, the fading toast and the blinking caret change every frame; other screens only on input
        if (_screen is "" or "garage" or "dealer" or "custom" or "freeroam" || _toastA > 0 || _toastT > 0 || _searchFocus || _loading) Touch();
        if (_toastT > 0) _toastT -= dt;
        _toastA = Math.Clamp(_toastA + (_toastT > 0 ? 1 : -1) * dt * 4, 0, 1);
        if (_screen is "garage" or "dealer" or "freeroam" && _selected != null) _ang += dt * .28;
        if (_screen == "custom") UpdateCustom(dt);
        UpdateHud(dt);
        RepeatPad();
    }

    // ----- game flow -----
    /// <summary>The window lost focus: let go of the keys and stop the clock.</summary>
    public void FocusLost() { _app.Keys.ReleaseAll(); Pause(); }

    /// <summary>The controller was unplugged or its battery died. Stop the clock if it was the one in use.</summary>
    public void PadLost()
    {
        if (!_p.PadPrompts) return;
        _p.PadPrompts = false; Touch(); Pause();
    }

    private void Pause()
    {
        if (_app.State != GameState.Race) return;
        _app.State = GameState.Paused;
        Show("pause");
    }

    private void Resume()
    {
        Show("");
        _app.State = GameState.Race;
        _app.Last = GameApp.Now();
    }

    public void Enter(Place place)
    {
        _app.State = GameState.Paused;
        _ang = .48;
        _dealerCat = ""; _dealerQuery = ""; _dealerKey = null;
        _selected = place == Street.Shops[0] ? Catalog.ById[D.Car] : FirstForSale();
        Show(place.Id);
    }

    public void OpenFreeRoam(string from = "title")
    {
        _openedFrom = from;
        if (from != "title") _app.State = GameState.Paused;
        _ang = .48;
        _dealerCat = ""; _dealerQuery = ""; _dealerKey = null;
        _selected = from != "title" && Run?.FreeRoam == true ? Run.Car.Spec : Catalog.ById[D.Car];
        Show("freeroam");
    }

    public void Finish(Run run)
    {
        _oldBest = D.Street.TryGetValue(run.Event!.Id, out var best) ? best.Time : double.PositiveInfinity;
        Street.BankStreet(D, run);
        _app.Save.Store();
        _app.State = GameState.Results;
        Show("results");
    }

    private void Recover()
    {
        var run = Run; if (run == null || run.State == RunState.Count) return;
        Street.ResetStreet(run);
        if (run.FreeRoam) ResetTelemetry(run);
        _stuck = 0;
        Toast(run.Event != null ? "Back on the road, 1 second added" : run.FreeRoam ? "Back on the boulevard" : "Back at the garage");
    }

    private void Interact()
    {
        var run = Run;
        if (_app.State != GameState.Race || run == null || run.Event != null) return;
        if (run.FreeRoam) { OpenFreeRoam("road"); return; }
        var place = Street.Nearby(run.Car);
        if (place == null || !Street.Unlocked(D, place)) return;
        if (place.IsRace) _app.Drive(place, null);
        else Enter(place);
    }

    private void OpenMap()
    {
        var run = Run;
        if (run == null || run.Event != null || run.FreeRoam || (_app.State != GameState.Race && _screen != "pause")) return;
        _app.State = GameState.Paused;
        Show("map");
    }

    private static Place At(Car c) => c.Lerp && c.HasPrev ? new() { X = c.RX, Y = c.RY, A = c.RA } : new() { X = c.X, Y = c.Y, A = c.A };

    private void Act(string a, string? v)
    {
        if (_app.State == GameState.Loading) return;
        _app.Audio.Click();
        var d = D;
        switch (a)
        {
            case "title": _app.Drive(null, null, true); break;
            case "title-menu": Show("title"); break;
            case "exit": Exit?.Invoke(); break;
            case "drive": if (!d.Intro) Show("help", _screen); else _app.Drive(null, null); break;
            case "freeroam": OpenFreeRoam(_screen == "pause" ? "pause" : "title"); break;
            case "fr-drive": if (_selected != null) _app.DriveFreeRoam(_selected.Id, _openedFrom is "road" or "pause" && Run?.FreeRoam == true ? At(Run.Car) : null); break;
            case "fr-back":
                if (_openedFrom == "road" && Run?.FreeRoam == true) Resume();
                else if (_openedFrom == "pause") Show("pause");
                else Show("title");
                break;
            case "help": Show("help", _screen); break;
            case "go": if (_openedFrom == "title" && Run?.FreeRoam != true) { d.Intro = true; _app.Save.Store(); _app.Drive(null, null); } break;
            case "resume": Resume(); break;
            case "pause": Show("pause"); break;
            case "map": OpenMap(); break;
            case "series": Show("series"); break;
            case "series-back": Show("map"); break;
            case "challenge":
                var stage = Street.Challenges[int.Parse(v!)];
                if (Street.Unlocked(d, stage)) _app.Drive(stage, null);
                break;
            case "nav": Run!.Target = Street.Places[int.Parse(v!)]; Resume(); break;
            case "restart": _app.Drive(Run!.Event, null); break;
            case "quit": _app.Drive(null, At(Run!.Car)); break;
            case "yes" or "no": Answer(a == "yes"); break;
            case "prev" or "next": NextCar(a == "prev" ? -1 : 1); break;
            case "paint": StepPaint(int.Parse(v!)); break;
            case "askSell": AskSell(); break;
            case "switch": d.Car = _selected!.Id; _app.Save.Store(); _app.Drive(null, null); break;
            case "dcat" or "dtab" or "dsort" or "dclear" or "drow" or "dskip": DealerAction(a, v); break;
            case "buy": AskBuy(); break;
            case "leave": _app.Drive(null, Street.Shops.FirstOrDefault(p => p.Id == _screen)); break;
            case "home": _app.Drive(null, Street.Shops[1], false, run => run.Target = Street.Shops[0]); break;
            case "bench": OpenBench(); break;
            case "bgo" or "balt" or "bextra" or "bback" or "bpage" or "bup" or "bdown" or "bminus" or "bplus" or "brow" or "badj" or "bstep": BenchAction(a, v); break;
            case "custom" or "cback" or "crow" or "cprev" or "cnext" or "cbuy" or "cturn": CustomAction(a, v); break;
            case "settings": Show("settings", _screen); break;
            case "opt": if (v != "vol") StepSetting(v!, 1, true); break;
            case "set":
            {
                var kv = v!.Split('=');
                SetSetting(kv[0], kv[1]);
                StoreIfCareer(); ApplySettings();
                break;
            }
            case "askerase":
                Confirm(new Ask("Erase progress?", "Your cars, cash, parts and race results will be gone. This cannot be undone.", () => [("Cars", Owned().Count.ToString()), ("Cash", Cash(d.Credits)), ("Races won", $"{Wins()} of {Street.Races.Length}")],
                    "Erase", () => { _app.Save.Reset(); ApplySettings(); _app.Drive(null, null, true); Toast("Progress erased"); }, true));
                break;
        }
    }

    private void SetSetting(string key, string val)
    {
        var s = Set;
        switch (key)
        {
            case "music": s.Music = int.Parse(val); break;
            case "cam": s.Cam = val; break;
            case "assist": s.Assist = val; break;
            case "auto": s.Auto = int.Parse(val); break;
            case "mph": s.Mph = int.Parse(val); break;
            case "vib": s.Vib = int.Parse(val); break;
            case "gfx": s.Gfx = int.Parse(val); break;
            case "theme": s.Theme = val; break;
            case "film": s.Film = val; break;
            case "full": if (val != SettingValue("full")) ToggleFullscreen?.Invoke(); break;
        }
    }
}
