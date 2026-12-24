using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

/// <summary>Follow the same centre line the minimap uses, through normal analog inputs.</summary>
internal sealed class RouteDriver(List<Pt> path)
{
    private const double U = CityPlan.UnitsPerMetre;
    private int _leg = 1;
    public bool Finished { get; private set; }

    public void Steer(Car car, InputState k)
    {
        double v = car.Speed / U;
        Pt here = new(car.X, car.Y);
        // Project onto the current leg only. A shortcut to a later crossing could miss a gate.
        Pt closest;
        while (true)
        {
            var a = path[_leg - 1]; var b = path[_leg];
            double dx = b.X - a.X, dy = b.Y - a.Y;
            double f = ((car.X - a.X) * dx + (car.Y - a.Y) * dy) / Math.Max(1, dx * dx + dy * dy);
            closest = new(a.X + dx * Math.Clamp(f, 0, 1), a.Y + dy * Math.Clamp(f, 0, 1));
            if (_leg == path.Count - 1 || (f < 1 && Street.Distance(here, b) > 4 * U)) break;
            _leg++;
        }
        Finished = _leg == path.Count - 1 && Street.Distance(here, path[^1]) < 6 * U;
        double look = (5 + .36 * v) * U, speed = 19;
        double distance = 0;
        Pt aim = closest;
        for (int j = _leg; j < path.Count && distance < 80 * U; j++)
        {
            var a = j == _leg ? closest : path[j - 1]; var b = path[j];
            double length = Street.Distance(a, b);
            if (distance < look)
            {
                double t = Math.Min(1, (look - distance) / Math.Max(.01, length));
                aim = new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
            }
            distance += length;
            if (j + 1 == path.Count) break;
            var c = path[j + 1]; var prev = path[j - 1];
            double bend = Math.Abs(Mathx.AngDiff(Street.Angle(b.X, b.Y, c.X, c.Y), Street.Angle(prev.X, prev.Y, b.X, b.Y)));
            if (bend > .28) speed = Math.Min(speed, Math.Sqrt(36 + 8 * Math.Max(0, distance / U - 9)));
        }
        double error = Mathx.AngDiff(Street.Angle(car.X, car.Y, aim.X, aim.Y), car.A);
        if (Math.Abs(error) > .45) speed = 5;
        k.PadSteer = Math.Clamp(error * 2.7 - .22 * car.W, -1, 1);
        k.PadThr = Math.Clamp((speed - v) * .6, 0, 1);
        k.PadBrk = Math.Clamp((v - speed - .4) * .45, 0, 1);
    }
}
