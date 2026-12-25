namespace Racer.Audio;

/// <summary>Car state the engine/tyre sounds need (js: run.car + car.spec.drive).</summary>
public readonly record struct CarAudio(double Rpm, double ShiftT, double Thr, double Slip, double Speed, string Drive,
    double Scrub = 0, double Lock = 0, double Roughness = 0, double Limiter = 0, double EngineScale = 1);

/// <summary>js: G.state === 'race' -> gain 1, 'attract' -> 0.25, anything else -> 0.</summary>
public enum GameMode { Race, Attract, Other }
