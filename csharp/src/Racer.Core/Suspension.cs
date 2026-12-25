namespace Racer.Core;

public sealed partial class Car
{
    private double[] _compression = new double[4], _velocity = new double[4];
    public double HeaveM { get; private set; }
    public double KerbHit { get; private set; }

    // Four sprung masses about their static equilibrium. Positive travel closes the wheel arch.
    internal void Suspend(ForzaVehicle fm, Run run, double dt)
    {
        double front = fm.NormalizedWeightDistFront;
        double ca = Math.Cos(A), sa = Math.Sin(A);
        double u = CityPlan.UnitsPerMetre;
        KerbHit = Math.Max(0, KerbHit - dt * 6);
        int raised = 0;
        for (int i = 0; i < 4; i++)
        {
            bool nose = i >= 2;
            double x = fm.WheelbaseM * ((nose ? 1 : 0) - front);
            double y = (nose ? fm.TrackFrontM : fm.TrackRearM) * (i % 2 == 0 ? -.5 : .5);
            double kerb = run.World.SanDiego?.Plan.KerbLift(X / u + x * ca - y * sa, Y / u + x * sa + y * ca) ?? 0;
            double mass = fm.MassKg * (nose ? front : 1 - front) * .5;
            double spring = Math.Max(15000, (nose ? fm.SpringFrontKNm : fm.SpringRearKNm) * 1000 * Setup.Spring);
            double bump = nose ? fm.BumpFrontKNsm : fm.BumpRearKNsm;
            double rebound = nose ? fm.ReboundFrontKNsm : fm.ReboundRearKNsm;
            double damping = Math.Clamp((_velocity[i] > 0 ? bump : rebound * Setup.Rebound) * 1000, 1200, 11000);
            double load = WheelLoadN[i] - mass * ForzaPhysics.Gravity;
            double target = Math.Clamp(load / spring, -.105, .105) - kerb;
            double accel = (spring * (target - _compression[i]) - damping * _velocity[i]) / mass;
            _velocity[i] += accel * dt;
            _compression[i] = Math.Clamp(_compression[i] + dt * _velocity[i], -.28, .14);
            if (kerb > 0)
            {
                raised++;
                KerbHit = Math.Max(KerbHit, Math.Clamp(Math.Abs(_velocity[i]) * .65, 0, 1));
            }
            if (run.Sensors is { } s)
                s.Wheels[i] = s.Wheels[i] with { TravelMm = (_compression[i] + kerb) * 1000, RoadStepMm = kerb * 1000 };
        }
        Roughness = Math.Max(Roughness, raised * .2);
        double rear = (_compression[0] + _compression[1]) * .5, noseAvg = (_compression[2] + _compression[3]) * .5;
        double left = (_compression[0] + _compression[2]) * .5, right = (_compression[1] + _compression[3]) * .5;
        HeaveM = Setup.RideOffsetM - (rear + noseAvg) * .5;
        Pitch = Math.Clamp((noseAvg - rear) / fm.WheelbaseM, -.095, .095);
        Roll = Math.Clamp(2 * (right - left) / (fm.TrackFrontM + fm.TrackRearM), -.11, .11);
    }
}
