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
    private string _screen = "", _settingsFrom = "title";
    private bool _confirmReset;
    private CarSpec? _selected;
    private bool _selling;
    private double _ang = .5;
    private string _dealerCat = "", _dealerQuery = "";
    private bool _searchFocus;
    private double _toastT, _toastA, _clock;
    private string _toast = "";
    private bool _loading;
    private float _scroll, _scrollMax;

    /// <summary>Set by the platform: toggle full screen.</summary>
    public Action? ToggleFullscreen;
    /// <summary>Set by the platform: shake the game controller.</summary>
    public Action<int>? Rumble;
    /// <summary>Set by the platform: whether a text field currently wants typed characters.</summary>
    public Action<bool>? TextInputWanted;

    /// <summary>0 none, 1 plain dim, 2 the title's gradient; set while drawing.</summary>
    public int VeilMode { get; private set; }
    private bool _dirty = true;
    private void Touch() => _dirty = true;
    /// <summary>True once per change: the menus only need drawing again after input, a state change or an animation tick.</summary>
    public bool ConsumeDirty() { bool d = _dirty; _dirty = false; return d; }
    public string Screen => _screen;
    public string? SelectedId => _selected?.Id;
    public bool Loading_ => _loading;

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

    private List<CarSpec> DealerCars()
    {
        string q = _dealerQuery.Trim().ToLowerInvariant();
        return Cars.Where(c => (_dealerCat == "" || c.Category == _dealerCat)
            && (q == "" || c.Name.ToLowerInvariant().Contains(q) || c.Category.Contains(q))).ToList();
    }

    // ----- lifecycle -----
    public void Boot() { ApplySettings(); Touch(); }

    public void Loading(bool on) { Touch(); _loading = on; if (on) _app.Audio.Silence(); }

    public void Show(string name, string? arg = null)
    {
        Touch();
        if (_screen is "garage" or "dealer" or "custom" && name is not ("garage" or "dealer" or "custom"))
        {
            _shopSprite?.Dispose(); _shopSprite = null;
            _bay?.Dispose(); _bay = null;
            _pick = null;
        }
        _screen = name;
        _scroll = 0; _searchFocus = false; TextInputWanted?.Invoke(false);
        if (name == "settings" && arg != null) _settingsFrom = arg;
        if (!_app.Save.Ok) Toast("Saving unavailable");
        _app.Audio.Music(name is "title" or "settings");
        if (name != "") { _app.Audio.Silence(); _app.Keys.ReleaseAll(); }
        _p.FocusKey = null;
        if (name == "map" && Run != null) BuildAtlas();
    }

    public void Toast(string t) { Touch(); _toast = t; _toastT = 1.8; }

    public void Haptic(int ms) { if (Set.Vib != 0) Rumble?.Invoke(ms); }

    private void ApplySettings()
    {
        var s = Set;
        _app.Audio.SetVolume(s.Vol); _app.Audio.SetMusicEnabled(s.Music != 0);
        _app.R.Cam.Fixed = s.Cam == "fixed"; _app.R.Cam.Tight = s.Cam == "tight"; _app.R.V.Quality = s.Gfx != 0 ? 1 : 0;
    }

    public void Update(double dt)
    {
        _clock += dt;
        // the HUD, the turntable, the fading toast and the blinking caret change every frame; other screens only on input
        if (_screen == "" || _screen is "garage" or "dealer" or "custom" || _toastA > 0 || _toastT > 0 || _searchFocus || _loading) Touch();
        if (_toastT > 0) _toastT -= dt;
        _toastA = Math.Clamp(_toastA + (_toastT > 0 ? 1 : -1) * dt * 4, 0, 1);
        if (_screen is "garage" or "dealer" && _selected != null) _ang += dt * .28;
        if (_screen == "custom") UpdateCustom(dt);
    }

    // ----- game flow -----
    /// <summary>The window lost focus: let go of the keys and stop the clock.</summary>
    public void FocusLost() { _app.Keys.ReleaseAll(); Pause(); }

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
        _dealerCat = ""; _dealerQuery = "";
        _selected = place == Street.Shops[0] ? Catalog.ById[D.Car] : Cars.FirstOrDefault(c => D.Owned.GetValueOrDefault(c.Id) == 0) ?? Cars[0];
        _selling = false;
        Show(place.Id);
    }

    public void Finish(Run run)
    {
        Street.BankStreet(D, run);
        _app.Save.Store();
        _app.State = GameState.Results;
        Show("results");
    }

    private void Recover()
    {
        var run = Run; if (run == null || run.State == RunState.Count) return;
        Street.ResetStreet(run);
        Toast(run.Event != null ? "Recovered · +1 s" : "Back at garage");
    }

    private void Interact()
    {
        var run = Run;
        if (_app.State != GameState.Race || run == null || run.Event != null) return;
        var place = Street.Nearby(run.Car);
        if (place == null || !Street.Unlocked(D, place)) return;
        if (place.IsRace) _app.Drive(place, null);
        else Enter(place);
    }

    private void OpenMap()
    {
        var run = Run;
        if (run == null || run.Event != null || (_app.State != GameState.Race && _screen != "pause")) return;
        _app.State = GameState.Paused;
        Show("map");
    }

    private static Place At(Car c) => new() { X = c.X, Y = c.Y, A = c.A };

    private void Act(string a, string? v)
    {
        if (_app.State == GameState.Loading) return;
        _app.Audio.Click();
        var d = D;
        switch (a)
        {
            case "title": _app.Drive(null, null, true); break;
            case "drive": if (!d.Intro) Show("help"); else _app.Drive(null, null); break;
            case "help": Show("help"); break;
            case "go": d.Intro = true; _app.Save.Store(); _app.Drive(null, null); break;
            case "resume": Resume(); break;
            case "pause": Show("pause"); break;
            case "map": OpenMap(); break;
            case "nav": Run!.Target = Street.Places[int.Parse(v!)]; Resume(); break;
            case "restart": _app.Drive(Run!.Event, null); break;
            case "quit": _app.Drive(null, At(Run!.Car)); break;
            case "prev":
            case "next":
                {
                    var list = _screen == "garage" ? Owned() : DealerCars();
                    if (list.Count == 0) break;
                    int i = _selected == null ? 0 : list.IndexOf(_selected);
                    _selected = list[(i + list.Count + (a == "prev" ? -1 : 1)) % list.Count];
                    _selling = false;
                    Show(_screen);
                    break;
                }
            case "dcat":
                {
                    _dealerCat = v ?? "";
                    var list = DealerCars();
                    if (list.Count > 0 && (_selected == null || !list.Contains(_selected))) _selected = list[0];
                    Show("dealer");
                    break;
                }
            case "dclear":
                _dealerCat = ""; _dealerQuery = "";
                _selected = Cars.FirstOrDefault(c => d.Owned.GetValueOrDefault(c.Id) == 0) ?? Cars[0];
                Show("dealer");
                break;
            case "paint": Street.InstallMod(d, _selected!, Mods.Get("paint"), 0); d.Paint[_selected!.Id] = int.Parse(v!); _app.Save.Store(); KeepScrollShow(_screen); break;
            case "buy":
                if (Street.Buy(d, _selected!))
                {
                    _app.Save.Store(); _app.Audio.Buy(); KeepScrollShow(_screen); Toast("Delivered to garage");
                }
                break;
            case "bench": OpenBench(); break;
            case "bgo" or "balt" or "bextra" or "bback" or "bpage" or "bup" or "bdown" or "bminus" or "bplus" or "brow": BenchAction(a, v); break;
            case "custom" or "cview" or "cback" or "crow" or "copt" or "cprev" or "cnext" or "cbuy" or "cyes" or "cno": CustomAction(a, v); break;
            case "askSell": _selling = true; KeepScrollShow(_screen); break;
            case "cancel": _selling = false; KeepScrollShow(_screen); break;
            case "sell":
                if (_selling && Street.Sell(d, _selected!)) { _app.Save.Store(); Enter(Street.Shops[0]); Toast("Car sold"); }
                break;
            case "switch": d.Car = _selected!.Id; _app.Save.Store(); _app.Drive(null, null); break;
            case "leave": _app.Drive(null, Street.Shops.FirstOrDefault(p => p.Id == _screen)); break;
            case "home": _app.Drive(null, Street.Shops[1], false, run => run.Target = Street.Shops[0]); break;
            case "settings": _confirmReset = false; Show("settings", _screen); break;
            case "set":
                {
                    var kv = v!.Split('=');
                    SetSetting(kv[0], kv[1]);
                    _app.Save.Store(); ApplySettings();
                    break;
                }
            case "askerase": _confirmReset = true; break;
            case "noerase": _confirmReset = false; break;
            case "erase": _app.Save.Reset(); _confirmReset = false; ApplySettings(); _app.Drive(null, null, true); Toast("Progress erased"); break;
            case "full": ToggleFullscreen?.Invoke(); break;
        }
    }

    private void KeepScrollShow(string name) { float s = _scroll; Show(name); _scroll = s; }

    private void SetSetting(string key, string val)
    {
        var s = Set;
        switch (key)
        {
            case "music": s.Music = int.Parse(val); break;
            case "cam": s.Cam = val; break;
            case "auto": s.Auto = int.Parse(val); break;
            case "mph": s.Mph = int.Parse(val); break;
            case "vib": s.Vib = int.Parse(val); break;
            case "gfx": s.Gfx = int.Parse(val); break;
        }
    }
}
