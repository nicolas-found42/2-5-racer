using Racer.Core;
using Racer.Game.App;

namespace Racer.Game.Tests;

public class RumbleTests
{
    [Fact]
    public void LockedBrakesPulseBothMotorsWithoutOverridingImpactOrOptOut()
    {
        using var g = new Scripted();
        var car = Car.Make("cobra", 0);
        car.Speed = 130;
        car.LockAmount = .8;
        car.WheelAbsT[0] = .06;
        g.App.Keys.PadOn = true;
        int pulses = 0;
        g.App.Ui.RoadRumble = (fine, heavy) => { Assert.True(fine > 0 && heavy > 0); pulses++; };
        void Frame(double dt) => g.App.Ui.Feel(car, DriverFeedback.Read(car), dt);
        g.Save.D.Set.Vib = 1;
        Frame(.01); Frame(.01);
        car.HitT = .15;
        Frame(.2);
        car.HitT = 0;
        g.Save.D.Set.Vib = 0;
        Frame(.2);
        Assert.Equal(1, pulses);
    }
}
