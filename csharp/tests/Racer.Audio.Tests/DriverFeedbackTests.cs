using Racer.Audio;

namespace Racer.Audio.Tests;

public class DriverFeedbackTests
{
    [Fact]
    public void ExistingMixerSeparatesRollingScrubbingAndLockingAtTheSameSpeed()
    {
        var c = new CarAudio(.83, 0, .8, 0, 145, "rwd");
        static EngineTargets Read(CarAudio car) => EngineTargets.From(car, GameMode.Race, 0);
        var road = Read(c);
        var scrub = Read(c with { Scrub = .5 });
        var locked = Read(c with { Lock = 1 });
        Assert.True(road.SkidGain < scrub.SkidGain && scrub.SkidGain < locked.SkidGain);
        Assert.True(locked.SkidFreq > scrub.SkidFreq);
        Assert.True(Read(c with { Roughness = 1 }).RollGain > road.RollGain);
        Assert.True(Read(c with { Limiter = 1 }).EngGain < road.EngGain);
        Assert.True(Read(c with { Thr = 0 }).EngFilt < road.EngFilt);
        Assert.True(Read(c with { EngineScale = .8 }).Freq < road.Freq);
    }
}
