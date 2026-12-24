using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using SDL;
using SkiaSharp;
using static SDL.SDL3;

namespace Racer.Game.Platform;

/// <summary>The desktop window: SDL3 for the window, input, game controllers and sound; the game draws into two bitmaps that SDL shows.</summary>
public static unsafe class Window
{
    private static SDL_Window* _win;
    private static SDL_Renderer* _ren;
    private static SDL_Texture* _worldTex, _uiTex;
    private static int _worldW, _worldH, _uiW, _uiH;
    private static SDL_Gamepad* _pad;
    private static bool _fullscreen, _uiStale;

    public static bool TryMapScancode(SDL_Scancode scancode, out string code) => Codes.TryGetValue(scancode, out code!);
    internal static IReadOnlyCollection<string> MappedCodes => Codes.Values;

    private static readonly Dictionary<SDL_Scancode, string> Codes = new()
    {
        [SDL_Scancode.SDL_SCANCODE_ESCAPE] = "Escape", [SDL_Scancode.SDL_SCANCODE_P] = "KeyP", [SDL_Scancode.SDL_SCANCODE_M] = "KeyM",
        [SDL_Scancode.SDL_SCANCODE_E] = "KeyE", [SDL_Scancode.SDL_SCANCODE_R] = "KeyR", [SDL_Scancode.SDL_SCANCODE_C] = "KeyC",
        [SDL_Scancode.SDL_SCANCODE_RETURN] = "Enter", [SDL_Scancode.SDL_SCANCODE_KP_ENTER] = "NumpadEnter", [SDL_Scancode.SDL_SCANCODE_SPACE] = "Space",
        [SDL_Scancode.SDL_SCANCODE_LSHIFT] = "ShiftLeft", [SDL_Scancode.SDL_SCANCODE_RSHIFT] = "ShiftRight", [SDL_Scancode.SDL_SCANCODE_TAB] = "Tab",
        [SDL_Scancode.SDL_SCANCODE_LEFT] = "ArrowLeft", [SDL_Scancode.SDL_SCANCODE_RIGHT] = "ArrowRight",
        [SDL_Scancode.SDL_SCANCODE_UP] = "ArrowUp", [SDL_Scancode.SDL_SCANCODE_DOWN] = "ArrowDown",
        [SDL_Scancode.SDL_SCANCODE_W] = "KeyW", [SDL_Scancode.SDL_SCANCODE_A] = "KeyA", [SDL_Scancode.SDL_SCANCODE_S] = "KeyS", [SDL_Scancode.SDL_SCANCODE_D] = "KeyD",
        [SDL_Scancode.SDL_SCANCODE_Q] = "KeyQ", [SDL_Scancode.SDL_SCANCODE_B] = "KeyB", [SDL_Scancode.SDL_SCANCODE_V] = "KeyV", [SDL_Scancode.SDL_SCANCODE_F] = "KeyF", [SDL_Scancode.SDL_SCANCODE_T] = "KeyT", [SDL_Scancode.SDL_SCANCODE_N] = "KeyN", [SDL_Scancode.SDL_SCANCODE_SLASH] = "Slash",
    };

    /// <param name="maxFrames">Exit after this many frames (0 runs until closed); used to smoke-test with SDL's dummy drivers.</param>
    /// <param name="muted">Do not open an audio device.</param>
    public static int Run(int maxFrames, string? capture, bool muted, float? renderDprOverride)
    {
        var flags = SDL_InitFlags.SDL_INIT_VIDEO | SDL_InitFlags.SDL_INIT_GAMEPAD | (muted ? 0 : SDL_InitFlags.SDL_INIT_AUDIO);
        if (!SDL_Init(flags)) { Console.Error.WriteLine("SDL_Init failed: " + SDL_GetError()); return 2; }
        _win = SDL_CreateWindow("2-5 Racer", 1280, 800, SDL_WindowFlags.SDL_WINDOW_RESIZABLE | SDL_WindowFlags.SDL_WINDOW_HIGH_PIXEL_DENSITY);
        if (_win == null) { Console.Error.WriteLine("window failed: " + SDL_GetError()); return 2; }
        SDL_SetWindowMinimumSize(_win, 800, 520);
        _ren = SDL_CreateRenderer(_win, (byte*)null);
        if (_ren == null) { Console.Error.WriteLine("renderer failed: " + SDL_GetError()); return 2; }
        SDL_SetRenderVSync(_ren, 1);

        var synth = new Synth();
        var save = new Save(Save.DefaultPath());
        using var host = new Host(Paths.DataDir(), synth, save);
        var app = host.App;
        app.R.World3D.FitToFrame = maxFrames == 0;
        SDL_AudioStream* audio = muted ? null : AudioOut.Open(synth);
        app.Ui.ToggleFullscreen = () => { _fullscreen = !_fullscreen; SDL_SetWindowFullscreen(_win, _fullscreen); app.Ui.Refresh(); };
        app.Ui.IsFullscreen = () => _fullscreen;
        app.Ui.Rumble = ms => { if (_pad != null) SDL_RumbleGamepad(_pad, 0x7000, 0x7000, (uint)ms); };
        app.Ui.TextInputWanted = on => { if (on) SDL_StartTextInput(_win); else SDL_StopTextInput(_win); };

        float forced = renderDprOverride ?? 0; bool lowRes = false; int slow = 0; double avgMs = 8;
        void Layout()
        {
            int w, h, pw, ph; SDL_GetWindowSize(_win, &w, &h); SDL_GetWindowSizeInPixels(_win, &pw, &ph);
            float dpr = w > 0 ? (float)pw / w : 1;
            host.Resize(w, h, dpr, forced > 0 ? Math.Min(forced, dpr) : lowRes ? 1 : dpr);
        }
        Layout();
        host.Boot();
        OpenFirstPad();

        var clock = System.Diagnostics.Stopwatch.StartNew();
        int frame = 0;
        bool running = true;
        app.Ui.Exit = () => running = false;
        while (running)
        {
            SDL_Event e;
            while (SDL_PollEvent(&e))
            {
                switch ((SDL_EventType)e.type)
                {
                    case SDL_EventType.SDL_EVENT_QUIT: running = false; break;
                    case SDL_EventType.SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED: Layout(); break;
                    case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_LOST:
                        app.Ui.FocusLost(); if (audio != null) SDL_PauseAudioStreamDevice(audio); break;
                    case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_GAINED: if (audio != null) SDL_ResumeAudioStreamDevice(audio); break;
                    case SDL_EventType.SDL_EVENT_KEY_DOWN:
                    case SDL_EventType.SDL_EVENT_KEY_UP:
                    {
                        var k = e.key;
                        if (k.down && k.scancode == SDL_Scancode.SDL_SCANCODE_F11 && !k.repeat) { app.Ui.ToggleFullscreen!(); break; }
                        if (k.down && k.scancode == SDL_Scancode.SDL_SCANCODE_BACKSPACE) { app.Ui.Backspace(); break; }
                        if (!Codes.TryGetValue(k.scancode, out var code)) break;
                        if (k.down) app.Ui.KeyDown(code, k.repeat); else app.Ui.KeyUp(code);
                        break;
                    }
                    case SDL_EventType.SDL_EVENT_TEXT_INPUT: app.Ui.TextInput(System.Runtime.InteropServices.Marshal.PtrToStringUTF8((IntPtr)e.text.text) ?? ""); break;
                    case SDL_EventType.SDL_EVENT_MOUSE_MOTION: app.Ui.PointerMove(e.motion.x, e.motion.y); break;
                    case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN: if (e.button.button == 1) app.Ui.PointerDown(e.button.x, e.button.y); break;
                    case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP: if (e.button.button == 1) app.Ui.PointerUp(e.button.x, e.button.y); break;
                    case SDL_EventType.SDL_EVENT_MOUSE_WHEEL: app.Ui.Wheel(e.wheel.y); break;
                    case SDL_EventType.SDL_EVENT_GAMEPAD_ADDED: if (_pad == null) OpenFirstPad(); break;
                    case SDL_EventType.SDL_EVENT_GAMEPAD_REMOVED:
                        if (_pad == null || SDL_GetGamepadID(_pad) != e.gdevice.which) break;
                        ClosePad(); OpenFirstPad(); app.Ui.PadLost(); break;
                    case SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_DOWN:
                        if (PadIndex((SDL_GamepadButton)e.gbutton.button) is int idx and < 12) app.Ui.PadEdge(idx);
                        break;
                }
            }
            ReadPad(app.Keys);
            app.Ui.PadDirection(Direction());

            var t0 = clock.Elapsed.TotalMilliseconds;
            host.Step(clock.Elapsed.TotalSeconds);
            Present(host);
            double ms = clock.Elapsed.TotalMilliseconds - t0;
            avgMs += (ms - avgMs) * .05;
            // a slow machine drawing in software at the screen's full pixel density drops the world to half: the menus stay sharp
            if (!lowRes && !app.R.World3D.OnGraphicsCard && forced <= 0 && host.Dpr > 1 && app.State is GameState.Race or GameState.Attract && avgMs > 20 && ++slow > 90) { lowRes = true; Layout(); }
            frame++;
            if (maxFrames > 0 && frame >= maxFrames) running = false;
        }
        if (capture != null)
        {
            using var bmp = host.Composite();
            using var img = SKImage.FromBitmap(bmp);
            using var data = img.Encode(SKEncodedImageFormat.Png, 90);
            File.WriteAllBytes(capture, data.ToArray());
        }
        Console.WriteLine($"{frame} frames, avg {avgMs:F1} ms (world {host.WorldMs:F1}, menus {host.UiMs:F1}), world {host.App.R.V.PixelW}x{host.App.R.V.PixelH}, ui {host.UiBitmap.Width}x{host.UiBitmap.Height}");
        host.Dispose(); // the world's pictures live on the graphics card, which SDL_Quit closes
        ClosePad();
        if (audio != null) SDL_DestroyAudioStream(audio);
        if (_worldTex != null) SDL_DestroyTexture(_worldTex);
        if (_uiTex != null) SDL_DestroyTexture(_uiTex);
        SDL_DestroyRenderer(_ren); SDL_DestroyWindow(_win); SDL_Quit();
        return 0;
    }

    private static void Present(Host host)
    {
        var world = host.App.R.Frame; var ui = host.UiBitmap;
        if (_worldTex == null || _worldW != world.Width || _worldH != world.Height)
        {
            if (_worldTex != null) SDL_DestroyTexture(_worldTex);
            _worldTex = SDL_CreateTexture(_ren, SDL_PixelFormat.SDL_PIXELFORMAT_ARGB8888, SDL_TextureAccess.SDL_TEXTUREACCESS_STREAMING, world.Width, world.Height);
            SDL_SetTextureScaleMode(_worldTex, SDL_ScaleMode.SDL_SCALEMODE_NEAREST);
            _worldW = world.Width; _worldH = world.Height;
        }
        if (_uiTex == null || _uiW != ui.Width || _uiH != ui.Height)
        {
            if (_uiTex != null) SDL_DestroyTexture(_uiTex);
            _uiTex = SDL_CreateTexture(_ren, SDL_PixelFormat.SDL_PIXELFORMAT_ARGB8888, SDL_TextureAccess.SDL_TEXTUREACCESS_STREAMING, ui.Width, ui.Height);
            // the menus are drawn with premultiplied alpha
            SDL_SetTextureBlendMode(_uiTex, SDL_ComposeCustomBlendMode(SDL_BlendFactor.SDL_BLENDFACTOR_ONE, SDL_BlendFactor.SDL_BLENDFACTOR_ONE_MINUS_SRC_ALPHA, SDL_BlendOperation.SDL_BLENDOPERATION_ADD,
                SDL_BlendFactor.SDL_BLENDFACTOR_ONE, SDL_BlendFactor.SDL_BLENDFACTOR_ONE_MINUS_SRC_ALPHA, SDL_BlendOperation.SDL_BLENDOPERATION_ADD));
            _uiW = ui.Width; _uiH = ui.Height; _uiStale = true;
        }
        SDL_UpdateTexture(_worldTex, null, world.GetPixels(), world.RowBytes);
        if (host.UiChanged || _uiStale) { SDL_UpdateTexture(_uiTex, null, ui.GetPixels(), ui.RowBytes); _uiStale = false; }
        SDL_RenderTexture(_ren, _worldTex, null, null);
        SDL_RenderTexture(_ren, _uiTex, null, null);
        SDL_RenderPresent(_ren);
    }

    // ----- game controller -----
    private static void OpenFirstPad()
    {
        int n; var ids = SDL_GetGamepads(&n);
        if (ids != null && n > 0) _pad = SDL_OpenGamepad(ids[0]);
        if (ids != null) SDL_free((IntPtr)ids);
    }

    private static void ClosePad() { if (_pad != null) { SDL_CloseGamepad(_pad); _pad = null; } }

    private static int? PadIndex(SDL_GamepadButton b) => b switch
    {
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH => 0,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST => 1,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST => 2,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH => 3,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER => 4,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER => 5,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK => 8,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START => 9,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP => 12,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN => 13,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT => 14,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT => 15,
        _ => null,
    };

    /// <summary>The direction held on the D-pad or pushed on the left stick, as a D-pad button index, or -1.</summary>
    private static int Direction()
    {
        if (_pad == null) return -1;
        for (int i = 0; i < 4; i++) if (SDL_GetGamepadButton(_pad, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP + i)) return 12 + i;
        double x = SDL_GetGamepadAxis(_pad, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX) / 32767.0, y = SDL_GetGamepadAxis(_pad, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY) / 32767.0;
        if (Math.Max(Math.Abs(x), Math.Abs(y)) < .6) return -1;
        return Math.Abs(y) >= Math.Abs(x) ? y < 0 ? 12 : 13 : x < 0 ? 14 : 15;
    }

    /// <summary>Reads the stick with a dead zone, plus the D-pad, triggers and buttons.</summary>
    private static void ReadPad(InputState k)
    {
        if (_pad == null) { k.PadOn = false; return; }
        static double Dz(double v) => Math.Abs(v) < .14 ? 0 : (v - Math.Sign(v) * .14) / .86;
        bool B(SDL_GamepadButton b) => SDL_GetGamepadButton(_pad, b);
        double Ax(SDL_GamepadAxis a) => SDL_GetGamepadAxis(_pad, a) / 32767.0;
        k.PadOn = true;
        k.PadSteer = Dz(Ax(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX)) + (B(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT) ? 1 : 0) - (B(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT) ? 1 : 0);
        k.PadThr = Math.Max(Math.Max(0, Ax(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER)), B(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH) ? 1 : 0);
        k.PadBrk = Math.Max(Math.Max(0, Ax(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER)), B(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST) ? 1 : 0);
        k.PadHb = B(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST);
        k.PadNitro = B(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER);
    }
}
