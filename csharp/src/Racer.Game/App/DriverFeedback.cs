using Racer.Audio;
using Racer.Core;

namespace Racer.Game.App;

public static class DriverFeedback
{
    public static CarAudio Read(Car car)
    {
        var model = ForzaPhysics.For(car.Spec);
        double rolling = Math.Clamp((car.Speed / CityPlan.UnitsPerMetre - 1) / 5, 0, 1);
        double scrub = Math.Clamp((car.PeakSlip - .68) / 1.25, 0, 1) * rolling;
        double limiter = Math.Clamp((car.EngineRpm / Math.Max(1, model.RedlineRpm) - .95) * 20, 0, 1);
        // Use available engine data as a timbre proxy. The catalogue has no cylinder counts.
        double scale = Math.Clamp(model.RedlineRpm / 6800 - (model.TorqueScaleNm - 300) * .00035, .76, 1.2);
        return new(car.Rpm, car.ShiftT, car.ThrFiltered, car.Slip, car.Speed, car.Spec.Drive,
            scrub, car.LockAmount * rolling, Math.Max(car.Roughness, car.KerbHit), limiter, scale);
    }
}
