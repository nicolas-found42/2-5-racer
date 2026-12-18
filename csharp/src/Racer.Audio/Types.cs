namespace Racer.Audio;

/// <summary>Car state the engine/tyre sounds need (js: run.car + car.spec.drive).</summary>
public readonly record struct CarAudio(double Rpm, double ShiftT, double Thr, double Slip, double Speed, string Drive);

/// <summary>js: G.state === 'race' -> gain 1, 'attract' -> 0.25, anything else -> 0.</summary>
public enum GameMode { Race, Attract, Other }
