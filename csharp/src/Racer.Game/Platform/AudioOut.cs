using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Racer.Audio;
using SDL;
using static SDL.SDL3;

namespace Racer.Game.Platform;

/// <summary>Plays the synth through an SDL audio stream. SDL asks for more samples from its own thread; the synth renders them on demand.</summary>
public static unsafe class AudioOut
{
    private static Synth? _synth;
    private static readonly float[] Buf = new float[2048 * 2];

    public static SDL_AudioStream* Open(Synth synth)
    {
        _synth = synth;
        var spec = new SDL_AudioSpec { format = SDL_AudioFormat.SDL_AUDIO_F32LE, channels = 2, freq = synth.SampleRate };
        var stream = SDL_OpenAudioDeviceStream(SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK, &spec, &Callback, IntPtr.Zero);
        if (stream == null) { Console.Error.WriteLine("audio unavailable: " + SDL_GetError()); return null; }
        SDL_ResumeAudioStreamDevice(stream);
        return stream;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Callback(IntPtr userdata, SDL_AudioStream* stream, int additional, int total)
    {
        var synth = _synth; if (synth == null) return;
        int frames = additional / 8;
        while (frames > 0)
        {
            int n = Math.Min(frames, Buf.Length / 2);
            var span = Buf.AsSpan(0, n * 2);
            synth.Render(span);
            fixed (float* p = span) SDL_PutAudioStreamData(stream, (IntPtr)p, n * 8);
            frames -= n;
        }
    }
}
