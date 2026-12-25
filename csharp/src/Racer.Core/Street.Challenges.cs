namespace Racer.Core;

public enum EventMode { Race, Sprint, TimeTrial, Drift }

public static partial class Street
{
    private static Place? _course;
    private static Place[] _challenges = [];
    public static Place[] Challenges
    {
        get
        {
            var course = Races[0];
            if (_course == course) return _challenges;
            var gates = course.Gates!;
            Place Section(string id, string name, EventMode mode, int start, int end, int prize, int target, int paint)
            {
                Pt from = start == 0 ? new(course.X, course.Y) : gates[start - 1];
                return new Place
                {
                    Id = id, Name = name, Mode = mode, Color = course.Color, X = from.X, Y = from.Y,
                    Gates = gates[start..end], Speed = 111, Prize = prize, Goal = target, RewardPaint = paint
                };
            }
            _challenges =
            [
                Section("sprint", "Gaslamp Sprint", EventMode.Sprint, 0, 2, 1800, 0, 5),
                Section("time", "Harbor Time Trial", EventMode.TimeTrial, 2, 5, 2400, 77, 6),
                Section("drift", "Marina Drift", EventMode.Drift, 5, 8, 3200, 300, 7)
            ];
            _course = course;
            return _challenges;
        }
    }

    public static int SeriesWins(SaveData data) => Challenges.TakeWhile(e => Won(data, e)).Count();

    private static void ScoreDrift(Run run)
    {
        var car = run.Car;
        double angle = Math.Abs(car.DriftAngle) * 180 / Math.PI;
        if (car.HitT > 0 || car.Vf < 6 * CityPlan.UnitsPerMetre || angle is < 10 or > 65)
        {
            run.Combo = 0;
            return;
        }
        run.Combo = Math.Min(3, run.Combo + Sim.Dt);
        run.Points += Math.Min(35, angle - 8) * car.Speed / CityPlan.UnitsPerMetre * (1 + run.Combo / 3) * Sim.Dt;
    }
}
