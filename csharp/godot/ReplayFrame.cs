using Racer.Core;

namespace RacerGodot;

internal readonly record struct RecordedCar(double X, double Y, double Z, double A, double Pitch, double Roll,
    double RL, double RR, double FL, double FR, double Steer, double Brake, bool Visible, double Heave = 0, double Speed = 0)
{
    public static RecordedCar Read(Car c) => new(c.X, c.Y, c.Z, c.A, c.Pitch - c.SlopePitch, c.Roll - c.SlopeRoll,
        c.WheelSpin[0], c.WheelSpin[1], c.WheelSpin[2], c.WheelSpin[3], c.WheelSteer, c.Brk, c.Sink < .2, c.HeaveM, c.Speed / 7.5);

    public void Show(Vehicle car)
    {
        car.Body.Visible = Visible;
        car.Place(X, Y, Z, A, Pitch, Roll, [RL, RR, FL, FR], Steer, Brake, Heave, Speed);
    }
}

internal readonly record struct ReplayFrame(RecordedCar Player, RecordedCar First, RecordedCar Second, RecordedCar? Ghost)
{
    public static ReplayFrame Capture(Run run, Car? ghost)
    {
        RecordedCar RivalAt(int i)
        {
            if (run.Rivals.Count <= i) return default;
            var r = run.Rivals[i];
            var (pitch, roll) = run.World.SanDiego!.SlopeAt(r.X, r.Y, r.A);
            double w = r.WheelSpin;
            return new(r.X, r.Y, 0, r.A, pitch, roll, w, w, w, w, r.WheelSteer, r.Braking ? 1 : 0, true, Speed: r.Speed / 7.5);
        }
        return new(RecordedCar.Read(run.Car), RivalAt(0), RivalAt(1), ghost == null ? null : RecordedCar.Read(ghost));
    }
}

internal readonly record struct Comparison(bool DrivingB, Dynamics SetupB, double GapM, double DeltaKmh);

/// <summary>Sandbox only. Fork before a step, then feed identical controls to two isolated cars.</summary>
internal sealed class TrialPair
{
    private Run? _source, _shadow;
    private Dynamics _previous;
    private bool _previousB;
    public bool Active, DrivingB;
    public Dynamics B = Dynamics.Standard with { Grip = 1.08 };
    public Car? Other => _shadow?.Car;

    public void Step(Run run, Racer.Core.Input input)
    {
        if (_source != run)
        {
            _source = run;
            _shadow = null;
            Active = DrivingB = false;
        }
        if (!run.FreeRoam) return;
        if (!Active)
        {
            if (_shadow != null) run.Car.Setup = Dynamics.Standard;
            _shadow = null;
            return;
        }
        if (_shadow == null || _previous != B || _previousB != DrivingB || run.Sensors!.Recovered)
        {
            _shadow = new Run { Car = run.Car.Fork(), World = run.World, FreeRoam = true };
            _previous = B;
            _previousB = DrivingB;
            _shadow.Car.Setup = DrivingB ? Dynamics.Standard : B;
            run.Car.Setup = DrivingB ? B : Dynamics.Standard;
        }
        Street.StepStreet(_shadow, input, null);
    }

    public Comparison? Compare(Car car) => Other is { } g
        ? new(DrivingB, B, Sim.Hypot(g.X - car.X, g.Y - car.Y) / CityPlan.UnitsPerMetre,
            (car.Speed - g.Speed) * 3.6 / CityPlan.UnitsPerMetre) : null;
}
