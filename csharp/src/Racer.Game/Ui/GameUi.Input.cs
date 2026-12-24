using Racer.Core;
using Racer.Game.App;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private static readonly Dictionary<string, string> KeyMap = new()
    {
        ["ArrowLeft"] = "left",
        ["KeyA"] = "left",
        ["ArrowRight"] = "right",
        ["KeyD"] = "right",
        ["ArrowUp"] = "up",
        ["KeyW"] = "up",
        ["ArrowDown"] = "down",
        ["KeyS"] = "down",
        ["Space"] = "hb",
        ["ShiftLeft"] = "nitro",
        ["ShiftRight"] = "nitro",
        ["KeyN"] = "nitro",
    };

    /// <summary>The pad and keyboard fold into one steering reading per physics step.</summary>
    public void ReadInput(ref Input inp)
    {
        var k = _app.Keys;
        double steer = (k.Right ? 1 : 0) - (k.Left ? 1 : 0);
        double brk = k.Down ? 1 : 0, thr = k.Up ? 1 : 0;
        bool hb = k.Hb, nitro = k.Nitro;
        if (k.PadOn)
        {
            // driving with it counts as using it, like pressing a button; a worn trigger resting just off zero does not
            if (k.PadSteer != 0 || k.PadThr > .1 || k.PadBrk > .1 || k.PadHb || k.PadNitro) _p.PadPrompts = true;
            if (Math.Abs(k.PadSteer) > Math.Abs(steer)) steer = Clamp(k.PadSteer, -1, 1);
            thr = Math.Max(thr, k.PadThr); brk = Math.Max(brk, k.PadBrk); hb = hb || k.PadHb; nitro = nitro || k.PadNitro;
        }
        if (AutoAccel && brk == 0 && !hb) thr = 1;
        if (AutoAccel && hb) thr = Math.Max(thr, .6);
        inp.Assist = Set.SteerAssist; inp.Steer = steer; inp.Thr = thr; inp.Brk = brk; inp.Hb = hb; inp.Nitro = Run?.FreeRoam != true && nitro;
    }

    // ----- keyboard -----
    public void KeyDown(string code, bool repeat)
    {
        Touch();
        _p.PadPrompts = false; _p.HoverKey = null;
        var k = _app.Keys;
        bool racing = _app.State == GameState.Race;
        if (_searchFocus)
        {
            if (code is not ("Escape" or "Enter" or "NumpadEnter" or "ArrowUp" or "ArrowDown")) return;
            EndSearch();
            if (!code.StartsWith("Arrow")) return;
        }
        if (KeyMap.TryGetValue(code, out var dir) && racing)
        {
            switch (dir) { case "left": k.Left = true; break; case "right": k.Right = true; break; case "up": k.Up = true; break; case "down": k.Down = true; break; case "hb": k.Hb = true; break; case "nitro": k.Nitro = true; break; }
        }
        if (repeat && (racing || !(code.StartsWith("Arrow") || code == "Tab"))) return;
        if (_app.State == GameState.Loading) return;
        if (racing) RaceKey(code); else if (_screen != "") MenuKey(code);
    }

    public void KeyUp(string code)
    {
        Touch();
        if (!KeyMap.TryGetValue(code, out var dir)) return;
        var k = _app.Keys;
        switch (dir) { case "left": k.Left = false; break; case "right": k.Right = false; break; case "up": k.Up = false; break; case "down": k.Down = false; break; case "hb": k.Hb = false; break; case "nitro": k.Nitro = false; break; }
    }

    private void RaceKey(string code)
    {
        switch (code)
        {
            case "Escape": case "KeyP": Pause(); break;
            case "KeyM": OpenMap(); break;
            case "KeyE": Interact(); break;
            case "Enter": if (Run?.FreeRoam != true) Interact(); break;
            case "KeyR": Recover(); break;
            case "KeyF":
            {
                var presets = Racer.Game.Render.World3D.LightCraftFilm.Presets;
                int cur = Array.FindIndex(presets, pr => pr.Id == Set.Film);
                var next = presets[(cur + 1) % presets.Length];
                Set.Film = next.Id;
                StoreIfCareer(); ApplySettings();
                Toast("Film · " + next.Label);
                break;
            }
            case "KeyT":
                if (Run?.FreeRoam == true) { _showTelemetry = !_showTelemetry; Toast(_showTelemetry ? "Telemetry on" : "Telemetry hidden"); }
                break;
            case "KeyC":
                Set.Cam = Set.Cam switch { "fixed" => "chase", "chase" => "tight", "tight" => "fixed", _ => "chase" };
                StoreIfCareer(); ApplySettings();
                Toast(Set.Cam switch { "chase" => "Chase camera", "tight" => "Close chase camera", _ => "Wide chase camera" });
                break;
        }
    }

    /// <summary>Arrows move or change; every other key does what the prompt that names it says.</summary>
    private void MenuKey(string code)
    {
        code = code switch { "NumpadEnter" or "Space" => "Enter", _ => code };
        if (_ask == null)
        {
            if (code == "KeyP" && _screen == "pause") { Resume(); return; }
            if (code == "KeyM" && _screen is "map" or "pause") { if (_screen == "map") Resume(); else OpenMap(); return; }
        }
        switch (code)
        {
            case "ArrowUp": MenuArrow(0, -1); return;
            case "ArrowDown": case "Tab": MenuArrow(0, 1); return;
            case "ArrowLeft": MenuArrow(-1, 0); return;
            case "ArrowRight": MenuArrow(1, 0); return;
        }
        var cue = _p.ActiveCues.FirstOrDefault(q => q.Cue.Code == code);
        if (cue.Action != null) Do(cue.Action, cue.Val);
        else if (code == "Enter") Do("focus", null);
    }

    private void Do(string action, string? val)
    {
        if (action == "focus") { if (_p.Active.FirstOrDefault(h => h.Nav && h.Key == _p.FocusKey) is { } at) Press(at); }
        else if (action.Length > 0) Press(new Hit { Action = action, Val = val });
    }

    private void MenuArrow(int dx, int dy)
    {
        if (_ask == null && _screen == "custom") { if (_bench) Act(dy < 0 ? "bup" : dy > 0 ? "bdown" : dx < 0 ? "bminus" : "bplus", null); else Act(dy < 0 ? "cprev" : dy > 0 ? "cnext" : "cturn", dx.ToString()); return; }
        if (_ask == null && _screen is "dealer" or "freeroam") { Act("dskip", (dy + dx * 10).ToString()); return; }
        var at = _p.Active.FirstOrDefault(h => h.Nav && h.Key == _p.FocusKey);
        if (dx != 0 && at?.Step is { } step) { _app.Audio.Click(); step(dx); return; }
        if (_p.Toward(dx, dy) is not { } next || next.Key == _p.FocusKey) return;
        _p.FocusKey = next.Key; _app.Audio.Click();
    }

    private void NudgeVolume(double d)
    {
        Set.Vol = Math.Round(Math.Clamp(Set.Vol + d, 0, 1) * 20) / 20;
        _app.Audio.SetVolume(Set.Vol); StoreIfCareer();
    }

    private void Press(Hit h)
    {
        switch (h.Action)
        {
            case "vol" or "": break;
            case "focus": Do("focus", null); break;
            case "hud-pause": _app.Audio.Click(); Pause(); break;
            case "hud-map": OpenMap(); break;
            case "hud-freeroam": OpenFreeRoam("road"); break;
            case "hud-action": Interact(); break;
            case "hud-reset": Recover(); break;
            case "search": _searchFocus = true; TextInputWanted?.Invoke(true); break;
            default: Act(h.Action, h.Val); break;
        }
    }

    // ----- text field -----
    private void EndSearch() { if (!_searchFocus) return; _searchFocus = false; TextInputWanted?.Invoke(false); }

    public void TextInput(string s)
    {
        Touch();
        if (!_searchFocus || _dealerQuery.Length == 0 && s == "/") return; // the key that opened the field
        _dealerQuery += s;
        ReselectAfterSearch();
    }

    public void Backspace()
    {
        Touch();
        if (!_searchFocus || _dealerQuery.Length == 0) return;
        int cut = _dealerQuery.Length >= 2 && char.IsLowSurrogate(_dealerQuery[^1]) && char.IsHighSurrogate(_dealerQuery[^2]) ? 2 : 1;
        _dealerQuery = _dealerQuery[..^cut]; // never leave half of a surrogate pair
        ReselectAfterSearch();
    }

    private void ReselectAfterSearch()
    {
        var list = DealerCars();
        if (list.Count > 0 && (_selected == null || !list.Contains(_selected))) _selected = list[0];
    }

    // ----- pointer: arrives in window points, controls are in layout units -----
    private bool _dragVol;

    public void PointerMove(float x, float y) => MoveTo(x / _k, y / _k);
    public void PointerDown(float x, float y) => PressAt(x / _k, y / _k);
    public void PointerUp(float x, float y) => ReleaseAt(x / _k, y / _k);

    private void MoveTo(float x, float y)
    {
        Touch();
        _p.PadPrompts = false;
        _p.HoverKey = _p.HitAt(x, y)?.Key;
        // a place's marker on the map stands for its row in the list
        if ((_p.NavAt(x, y) ?? _p.Active.FirstOrDefault(h => h.Nav && h.Key == _p.HoverKey)) is { } nav) _p.FocusKey = nav.Key;
        if (_dragVol && _p.Active.FirstOrDefault(h => h.Action == "vol") is { } v) SetVolumeFrom(v, x);
    }

    private void PressAt(float x, float y)
    {
        Touch();
        var h = _p.HitAt(x, y);
        if (h?.Action != "search") EndSearch();
        _p.PressKey = h?.Key;
        if (h?.Action == "vol") { _dragVol = true; SetVolumeFrom(h, x); }
    }

    private void ReleaseAt(float x, float y)
    {
        Touch();
        var h = _p.HitAt(x, y);
        string? pressed = _p.PressKey;
        _p.PressKey = null;
        bool wasDrag = _dragVol; _dragVol = false;
        if (wasDrag) { StoreIfCareer(); return; }
        if (h == null || h.Key != pressed) return;
        if (h.Action == "bpick") { PickPaint(x, y); return; }
        if (h.Nav) _p.FocusKey = h.Key;
        Press(h);
    }

    private void SetVolumeFrom(Hit h, float x)
    {
        double v = Math.Round(Math.Clamp((x - (h.R.Left + 8)) / (h.R.Width - 16), 0, 1) * 20) / 20;
        Set.Vol = v; _app.Audio.SetVolume(v);
    }

    public void Wheel(float dy)
    {
        Touch();
        if (_screen == "" || _ask != null) return;
        _scroll = Math.Clamp(_scroll - dy * _rowH, 0, _scrollMax);
    }

    /// <summary>Press the control with this action as a click would (used by scripted runs). False if it is not on screen.</summary>
    public bool ClickAction(string action, string? val = null)
    {
        var h = _p.Active.LastOrDefault(x => x.Action == action && (val == null || x.Val == val));
        if (h == null) return false;
        float x = h.R.MidX, y = h.R.MidY;
        MoveTo(x, y); PressAt(x, y); ReleaseAt(x, y);
        return true;
    }

    /// <summary>Scripted text entry into the dealer's search box.</summary>
    public void TypeSearch(string s) { _searchFocus = true; TextInput(s); _searchFocus = false; }

    // ----- gamepad -----
    /// <summary>A pad button went down. Indices follow the standard gamepad layout (0 A, 1 B, 2 X, 3 Y, 4 LB, 5 RB, 8 Back, 9 Start, 12-15 d-pad).</summary>
    public void PadEdge(int i)
    {
        Touch();
        _p.PadPrompts = true; _p.HoverKey = null;
        EndSearch();
        if (_app.State == GameState.Loading) return;
        if (_app.State == GameState.Race)
        {
            if (i switch { 3 => "KeyR", 4 => "KeyE", 8 => "KeyM", 9 => "Escape", _ => "" } is { Length: > 0 } key) RaceKey(key);
            return;
        }
        if (_screen == "") return;
        if (i >= 12) { MenuKey(i switch { 12 => "ArrowUp", 13 => "ArrowDown", 14 => "ArrowLeft", _ => "ArrowRight" }); return; }
        if (i == 8) { MenuKey("KeyM"); return; }
        if (i == 9) { if (_ask == null && _screen is "pause" or "map") Resume(); return; }
        var cue = _p.ActiveCues.FirstOrDefault(q => q.Cue.Button == i);
        if (cue.Action != null) Do(cue.Action, cue.Val);
        else if (i == 0) Do("focus", null);
    }

    private int _padDir = -1;
    private double _padAgain = double.PositiveInfinity;

    /// <summary>The direction held on the D-pad or stick, as a D-pad button index, or -1. In menus a held direction repeats.</summary>
    public void PadDirection(int dir)
    {
        if (dir == _padDir) return;
        _padDir = dir; _padAgain = double.PositiveInfinity;
        if (dir < 0 || _app.State == GameState.Race || _screen == "") return;
        _padAgain = _clock + .4;
        PadEdge(dir);
    }

    private void RepeatPad()
    {
        if (_screen == "" || _app.State == GameState.Race) _padAgain = double.PositiveInfinity;
        if (_clock < _padAgain) return;
        _padAgain = _clock + .08;
        PadEdge(_padDir);
    }
}
