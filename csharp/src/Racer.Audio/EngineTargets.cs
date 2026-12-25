namespace Racer.Audio;

/// <summary>
/// The AudioParam targets js Audio2.update computes from the car state (before the setTargetAtTime
/// time constants are applied on the audio thread).
/// </summary>
internal readonly struct EngineTargets
{
    public readonly double Freq, EngFilt, EngGain, SkidFreq, SkidGain, RollGain, AmbGain, CrowdGain;

    EngineTargets(double freq, double engFilt, double engGain, double skidFreq, double skidGain,
        double rollGain, double ambGain, double crowdGain)
    {
        Freq = freq; EngFilt = engFilt; EngGain = engGain; SkidFreq = skidFreq; SkidGain = skidGain;
        RollGain = rollGain; AmbGain = ambGain; CrowdGain = crowdGain;
    }

    public static EngineTargets From(in CarAudio car, GameMode mode, double crowdNear)
    {
        double gainM = mode == GameMode.Race ? 1 : mode == GameMode.Attract ? 0.25 : 0;
        double rpm = Fin(car.Rpm), thr = Fin(car.Thr), slip = Fin(car.Slip), speed = Fin(car.Speed);
        double bas = car.Drive == "awd" ? 52 : car.Drive == "fwd" ? 62 : 56;
        double f = bas * Clamp(Fin(car.EngineScale), .72, 1.24) * (1 + rpm * 2.3) * (Fin(car.ShiftT) > 0 ? 0.9 : 1);
        double slide = Math.Max(Clamp((slip - 18) / 90, 0, 1), Clamp(Fin(car.Scrub), 0, 1));
        double locked = Clamp(Fin(car.Lock), 0, 1);
        double rough = Clamp(Fin(car.Roughness), 0, 1);
        double cut = Clamp(Fin(car.Limiter), 0, 1);
        return new EngineTargets(
            freq: f,
            engFilt: 260 + rpm * 1500 + thr * 900 + cut * 650,
            engGain: (0.045 + thr * 0.075 + rpm * 0.03) * gainM * (1 - cut * .42),
            skidFreq: 950 + slip * 3 + 650 * locked - 300 * rough,
            skidGain: Math.Max(slide, locked) * 0.2 * gainM * (1 - rough * .55),
            rollGain: Clamp(speed / 280, 0, 1) * (0.07 + rough * .115) * gainM,
            ambGain: 0.012 * gainM,
            crowdGain: crowdNear * 0.11 * gainM);
    }

    static double Fin(double v) => double.IsFinite(v) ? v : 0;
    public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v; // js util.clamp
}
