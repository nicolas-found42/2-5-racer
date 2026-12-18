# Racer.Audio

A standalone procedural sound engine. `Synth.Render(Span<float>)` fills interleaved stereo floats that any audio backend can play.

```csharp
var synth = new Synth(48000);
synth.Music(true);
synth.Update(new CarAudio(rpm, shiftT, thr, slip, speed, "awd"), GameMode.Race, crowdNear01, dt);
synth.Buy();
synth.Render(buffer);   // audio thread; allocation-free
```

Threading: control calls (game thread) go through a short lock over preallocated arrays; `Render` takes the same
lock only to copy pending commands. One-shots start at the beginning of the next `Render` call (so up to one
buffer of latency); multi-note sounds are scheduled on the synth's own sample clock.

Rendering to WAV for human listening lives in the test project (`ScenarioWavTests`, writes
`racer-audio-scenario.wav` to `$RACER_AUDIO_OUT` or the temp dir). `WavWriter` is in the library.

## Signal chain

- One-shots use pitched oscillators or filtered noise with short gain envelopes.
- The engine combines three oscillators. Separate voices add tire skid, road noise, ambience, and crowd sound.
- Menu music runs at 104 bpm and schedules notes on the sample clock.
- Noise and burst offsets use a seeded xorshift32. Sawtooth and square waves use PolyBLEP.
- The master bus defaults to 80% volume and uses a soft-knee compressor with lookahead and a final soft limiter. Mono voices are mixed into both stereo channels.
