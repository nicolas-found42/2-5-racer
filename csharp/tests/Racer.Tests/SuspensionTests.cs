using Racer.Core;
using Xunit;

namespace Racer.Tests;

public class SuspensionTests
{
    [Fact]
    public void BrakingCompressesTheFrontAndTheShadowDoesNotMoveTheSourceSprings()
    {
        var c = Car.Make("cobra", 0);
        c.ResetPhysicsState();
        c.Vx = c.Vf = c.Speed = 25 * CityPlan.UnitsPerMetre;
        var run = new Run { Car = c, World = WorldData.Pavement(), FreeRoam = true, Sensors = new() };
        for (int i = 0; i < 60; i++)
            Sim.StepCar(run, c, new Input { Brk = .8 }, Sim.Dt, null);
        var w = run.Sensors.Wheels;
        Assert.True(w[2].TravelMm > w[0].TravelMm);
        Assert.True(c.Pitch > 0);
        var shadow = c.Fork();
        shadow.ResetPhysicsState();
        Sim.StepCar(run, c, default, Sim.Dt, null);
        Assert.True(c.Pitch > .005);
        c.ResetPhysicsState();
        Assert.Equal(0, c.HeaveM);
        Assert.Equal(0, c.Pitch);
    }

    [Fact]
    public void GarageRideHeightUsesMillimetresRelativeToStock()
    {
        var build = new BuildSheet();
        Assert.Equal(0, build.Profile().RideOffsetM);
        build.Tune[2] = 108000;
        Assert.Equal(-.02, build.Profile().RideOffsetM, 6);
    }
}
