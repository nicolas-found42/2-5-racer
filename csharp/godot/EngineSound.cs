using System.Runtime.InteropServices;
using Godot;
using Racer.Audio;

namespace RacerGodot;

internal sealed class EngineSound : IDisposable
{
    private readonly Vector2[] _samples = new Vector2[256];
    private readonly AudioStreamPlayer _player;
    private readonly AudioStreamGeneratorPlayback _playback;
    private readonly Synth _synth;

    public EngineSound(Node parent, Synth synth)
    {
        _synth = synth;
        using var stream = new AudioStreamGenerator { MixRate = synth.SampleRate, BufferLength = .05f };
        _player = new AudioStreamPlayer { Stream = stream };
        parent.AddChild(_player);
        _player.Play();
        _playback = (AudioStreamGeneratorPlayback)_player.GetStreamPlayback();
    }

    public void Dispose()
    {
        _player.Stop();
        _player.Stream = null;
        _playback.Dispose();
    }

    public void Pause(bool paused) => _player.StreamPaused = paused;

    public long Submitted { get; private set; }

    public void Fill()
    {
        int available = _playback.GetFramesAvailable();
        while (available >= _samples.Length)
        {
            _synth.Render(MemoryMarshal.Cast<Vector2, float>(_samples.AsSpan()));
            if (!_playback.PushBuffer(_samples)) break;
            Submitted += _samples.Length;
            available -= _samples.Length;
        }
    }
}
