# Racer.Audio

Pure C# port of the procedural sound engine in `js/audio.js`. No SDL/Skia/Racer.Core dependency and no NuGet
packages: `Synth.Render(Span<float>)` fills interleaved stereo floats that any audio backend can play.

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

## Identical to the WebAudio version

- Every one-shot recipe (click, back, deny, buy, beep, chime, finish, medal, thud, crash, knock, splash, whoosh):
  same frequencies, waveforms, gains, durations, exponential gain envelopes (0.0001 -> g over 8 ms -> 0.0001),
  exponential frequency ramps, +20 ms stop, noise-burst filters/Q/frequency ramps.
- Engine voice (saw + square + saw at f, f/2, f*1.505; gains 0.5/0.35/0.3; lowpass Q 2.5 dB), skid, road roll,
  ambience, crowd (bandpass 1100 Hz Q 0.8 with a 7 Hz, 300 Hz-deep LFO) and the `update()` mapping, including
  `setTargetAtTime` time constants (per-sample one-pole), the `gainM` mode scaling and `crowdNear` smoothing.
- Biquad filters use the Web Audio spec formulas (lowpass/highpass Q in dB, bandpass Q linear, Q default 1 dB).
- Menu music: 104 bpm, 16th steps, same bass/arp/hat/snare/kick patterns, 0.5 music bus, starts 0.1 s after enabled.
- Master volume (default 0.8) and the compressor settings (threshold -14 dB, ratio 5, knee 30, attack 3 ms,
  release 250 ms, 6 ms pre-delay) and Chromium's static knee curve and makeup-gain formula.

## Differences

- **Compressor is an approximation.** Static curve matches Chromium; the detector is a log-domain attack/release
  smoother, not Chromium's adaptive multi-zone release. A soft limiter (identity below 0.9, tanh above, never
  exceeds 1) follows it as a safety net, which WebAudio does not have (the device would hard-clip instead).
- Sawtooth/square are PolyBLEP, not PeriodicWave wavetables; the triangle is naive (not band-limited).
- Noise is a seeded xorshift32 (deterministic), not `Math.random()`; burst start offsets are seeded too. All
  continuous noise layers share one read position, as the JS buffer sources all start together.
- Biquad coefficients are refreshed every 8 samples for moving frequencies instead of per render quantum.
- Mono signal path duplicated to L and R (like the JS graph on a stereo destination).
- `Music` steps are scheduled sample-exactly each block; the JS timer/lookahead (80 ms / 0.25 s) is not needed.
  Disabling music stops future steps immediately (JS lets up to 0.25 s of already scheduled notes play).
- No `init`/`suspend`/`tap` (browser autoplay and MediaStream recording concepts); the synth is always ready.
- `SetVolume` is applied instantly, like `gain.value = v`.
