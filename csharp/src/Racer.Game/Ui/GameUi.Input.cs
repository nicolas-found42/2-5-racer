using Racer.Audio;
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
        ["ShiftLeft"] = "hb",
        ["ShiftRight"] = "hb",
    };

    /// <summary>The pad and keyboard fold into one steering reading per physics step.</summary>
    public void ReadInput(ref Input inp)
    {
        var k = _app.Keys;
        double steer = (k.Right ? 1 : 0) - (k.Left ? 1 : 0);
        double brk = k.Down ? 1 : 0, thr = k.Up ? 1 : 0;
        bool hb = k.Hb;
        if (k.PadOn)
        {
            if (Math.Abs(k.PadSteer) > Math.Abs(steer)) steer = Clamp(k.PadSteer, -1, 1);
            thr = Math.Max(thr, k.PadThr); brk = Math.Max(brk, k.PadBrk); hb = hb || k.PadHb;
        }
        if (AutoAccel && brk == 0 && !hb) thr = 1;
        if (AutoAccel && hb) thr = Math.Max(thr, .6);
        inp.Steer = steer; inp.Thr = thr; inp.Brk = brk; inp.Hb = hb;
    }

    // ----- keyboard -----
    public void KeyDown(string code, bool repeat)
    {
        Touch();
        var k = _app.Keys;
        bool racing = _app.State == GameState.Race;
        if (_searchFocus)
        {
            if (code is "Escape" or "Enter") { _searchFocus = false; TextInputWanted?.Invoke(false); }
            return;
        }
        if (KeyMap.TryGetValue(code, out var dir) && racing)
        {
            switch (dir) { case "left": k.Left = true; break; case "right": k.Right = true; break; case "up": k.Up = true; break; case "down": k.Down = true; break; case "hb": k.Hb = true; break; }
        }
        if (repeat && !(_screen != "" && code is "ArrowUp" or "ArrowDown" or "ArrowLeft" or "ArrowRight" or "Tab")) return;
        if (_app.State == GameState.Loading) return;
        if (_screen == "help" && code == "Escape") { Show("title"); return; }
        if (_screen == "custom" && !racing && code is "Escape" or "Backspace") { CustomKey("Escape"); return; }
        if (code is "Escape" or "KeyP")
        {
            if (racing) Pause();
            else if (_app.State == GameState.Paused && _screen == "pause") Resume();
            else if (_screen != "" && _screen != "title") GoBack();
        }
        else if (code == "KeyM") { if (_screen == "map") Resume(); else OpenMap(); }
        else if (racing && code is "KeyE" or "Enter") Interact();
        else if (code == "KeyR" && racing) Recover();
        else if (code == "KeyC" && racing)
        {
            Set.Cam = Set.Cam switch { "fixed" => "chase", "chase" => "tight", "tight" => "fixed", _ => "chase" };
            _app.Save.Store(); ApplySettings();
            Toast(Set.Cam switch { "chase" => "Steady camera", "tight" => "Tight camera", _ => "Fixed camera" });
        }
        else if (_screen == "custom" && CustomKey(code)) { }
        else if (_screen != "") MenuKey(code);
    }

    public void KeyUp(string code)
    {
        Touch();
        if (!KeyMap.TryGetValue(code, out var dir)) return;
        var k = _app.Keys;
        switch (dir) { case "left": k.Left = false; break; case "right": k.Right = false; break; case "up": k.Up = false; break; case "down": k.Down = false; break; case "hb": k.Hb = false; break; }
    }

    private void GoBack()
    {
        if (_screen == "garage" && _selling) { Act("cancel", null); return; }
        string back = _screen switch { "settings" => _settingsFrom == "pause" ? "pause" : "title", "map" => "resume", "garage" or "dealer" => "leave", _ => "" };
        if (back != "") Act(back, null);
    }

    /// <summary>Tab and arrows move the focus ring; Enter or Space presses it.</summary>
    private void MenuKey(string code)
    {
        var hits = _p.Active;
        if (hits.Count == 0) return;
        int idx = hits.FindIndex(h => h.Key == _p.FocusKey);
        _p.FocusVisible = true;
        switch (code)
        {
            case "Tab":
            case "ArrowDown":
            case "ArrowRight":
                if (code == "ArrowRight" && idx >= 0 && hits[idx].Action == "vol") { NudgeVolume(.05); return; }
                _p.FocusKey = hits[(idx + 1) % hits.Count].Key; break;
            case "ArrowUp":
            case "ArrowLeft":
                if (code == "ArrowLeft" && idx >= 0 && hits[idx].Action == "vol") { NudgeVolume(-.05); return; }
                _p.FocusKey = hits[(idx + hits.Count - 1 + (idx < 0 ? 1 : 0)) % hits.Count].Key; break;
            case "Enter":
            case "Space":
            case "NumpadEnter":
                if (idx >= 0) Press(hits[idx]);
                else if (hits.FirstOrDefault(h => h.Action is "go" or "drive" or "custom" or "cancel") is { } go) Press(go);
                break;
        }
    }

    private void NudgeVolume(double d)
    {
        Set.Vol = Math.Round(Math.Clamp(Set.Vol + d, 0, 1) * 20) / 20;
        _app.Audio.SetVolume(Set.Vol); _app.Save.Store();
    }

    private void Press(Hit h)
    {
        switch (h.Action)
        {
            case "vol": break;
            case "hud-pause": _app.Audio.Click(); Pause(); break;
            case "hud-map": OpenMap(); break;
            case "hud-action": Interact(); break;
            case "search": _searchFocus = true; TextInputWanted?.Invoke(true); break;
            default: Act(h.Action, h.Val); break;
        }
    }

    // ----- text field -----
    public void TextInput(string s)
    {
        Touch();
        if (!_searchFocus) return;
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
        _scroll = 0;
    }

    // ----- pointer -----
    private bool _dragVol;

    public void PointerMove(float x, float y)
    {
        Touch();
        _p.FocusVisible = false;
        _p.HoverKey = _p.HitAt(x, y)?.Key;
        if (_dragVol && _p.Active.FirstOrDefault(h => h.Action == "vol") is { } v) SetVolumeFrom(v, x);
    }

    public void PointerDown(float x, float y)
    {
        Touch();
        _p.FocusVisible = false;
        var h = _p.HitAt(x, y);
        if (_searchFocus && h?.Action != "search") { _searchFocus = false; TextInputWanted?.Invoke(false); }
        _p.PressKey = h?.Key;
        if (h?.Action == "vol") { _dragVol = true; SetVolumeFrom(h, x); }
    }

    public void PointerUp(float x, float y)
    {
        Touch();
        var h = _p.HitAt(x, y);
        string? pressed = _p.PressKey;
        _p.PressKey = null;
        bool wasDrag = _dragVol; _dragVol = false;
        if (wasDrag) { _app.Save.Store(); return; }
        if (h?.Action == "bpick" && h.Key == pressed) { PickPaint(x, y); return; }
        if (h != null && h.Key == pressed) { _p.FocusKey = h.Key; Press(h); }
    }

    private void SetVolumeFrom(Hit h, float x)
    {
        double v = Math.Round(Math.Clamp((x - (h.R.Left + 8)) / (h.R.Width - 16), 0, 1) * 20) / 20;
        Set.Vol = v; _app.Audio.SetVolume(v);
    }

    public void Wheel(float dy)
    {
        Touch();
        if (_screen == "custom" && _bench) { BenchKey(dy > 0 ? "ArrowUp" : "ArrowDown"); return; }
        if (_screen == "custom" && !_confirmPart) { CustomAction(dy > 0 ? "cprev" : "cnext", null); return; }
        if (_screen == "") return;
        _scroll = Math.Clamp(_scroll - dy * 40, 0, _scrollMax);
    }

    /// <summary>Press the control with this action as a click would (used by scripted runs). False if it is not on screen.</summary>
    public bool ClickAction(string action, string? val = null)
    {
        var h = _p.Active.FirstOrDefault(x => x.Action == action && (val == null || x.Val == val));
        if (h == null) return false;
        float x = h.R.MidX, y = h.R.MidY;
        PointerMove(x, y); PointerDown(x, y); PointerUp(x, y);
        return true;
    }

    /// <summary>Scripted text entry into the dealer's search box.</summary>
    public void TypeSearch(string s) { _searchFocus = true; TextInput(s); _searchFocus = false; }

    // ----- gamepad -----
    /// <summary>A pad button went down. Indices follow the standard gamepad layout (0 A, 1 B, 2 X, 3 Y, 4 LB, 8 Back, 9 Start, 12-15 d-pad).</summary>
    public void PadEdge(int i)
    {
        Touch();
        switch (i)
        {
            case 3 when _screen == "custom": CustomKey(_bench ? "KeyF" : "KeyB"); break;
            case 4 or 5 when _screen == "custom" && _bench: CustomKey(i == 4 ? "KeyQ" : "KeyE"); break;
            case 9: if (_app.State == GameState.Race) Pause(); else if (_screen == "pause") Resume(); break;
            case 3: if (_app.State == GameState.Race) Recover(); break;
            case 4 when _screen == "": Interact(); break;
            case 8: if (_screen == "map") Resume(); else OpenMap(); break;
            case 12 or 13 or 14 or 15 when _screen == "custom":
                CustomKey(i switch { 12 => "ArrowUp", 13 => "ArrowDown", 14 => "ArrowLeft", _ => "ArrowRight" }); break;
            case 1 when _screen is "garage" or "dealer": GoBack(); break;
            case 4 or 5 when _screen is "garage" or "dealer" && !_selling:
                if (_p.Active.FirstOrDefault(h => h.Action == (i == 4 ? "prev" : "next")) is { } arrow) Press(arrow);
                break;
            case 4 or 5 when _screen == "custom": CustomKey(i == 4 ? "KeyQ" : "KeyE"); break;
            case 1 when _screen == "custom": CustomKey("Escape"); break;
            case 2 when _screen == "custom": CustomKey("KeyV"); break;
            case 0 when _screen == "custom": CustomKey("Enter"); break;
            case 12: case 14: if (_screen != "") MenuKey("ArrowUp"); break;
            case 13: case 15: if (_screen != "") MenuKey("ArrowDown"); break;
            case 0 when _screen is "garage" or "dealer": MenuKey("Enter"); break;
            case 0:
                if (_screen == "") break;
                _p.FocusVisible = true;
                var hit = _p.Active.FirstOrDefault(h => h.Key == _p.FocusKey) ?? _p.Active.FirstOrDefault(h => h.Action is "go" or "drive");
                if (hit != null) Press(hit);
                break;
        }
    }
}
