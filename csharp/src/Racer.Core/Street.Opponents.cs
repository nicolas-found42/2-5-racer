using static Racer.Core.Mathx;

namespace Racer.Core;

public static partial class Street
{
    private static double ChooseLine(Run run, Rival r, double limit, double apex)
    {
        double ca = Math.Cos(r.A), sa = Math.Sin(r.A);
        r.PassTime = Math.Max(0, r.PassTime - Sim.Dt);
        void Watch(double x, double y, double speed)
        {
            double ahead = (x - r.X) * ca + (y - r.Y) * sa;
            double side = (y - r.Y) * ca - (x - r.X) * sa;
            if (ahead < 0 || ahead > 65 + r.Speed * .7 || Math.Abs(side) > 18 || speed >= limit) return;
            if (r.PassTime == 0)
            {
                // Commit to one side until clear. Prefer the open space towards the centre of the street.
                r.PassSide = Math.Abs(side) > 4 ? -Sign(side) : r == run.Rivals[0] ? 1 : -1;
                r.PassTime = 1.45;
            }
            double gap = 42 + (1 - r.Aggression) * 25;
            if (ahead < gap) limit = Math.Min(limit, Math.Max(0, speed + (ahead - 36) * 1.7));
        }
        Watch(run.Car.X, run.Car.Y, run.Car.Vx * ca + run.Car.Vy * sa);
        foreach (var other in run.Rivals)
            if (r != other && !other.Finished) Watch(other.X, other.Y, other.Speed);
        double offset = r.PassTime > 0 ? r.PassSide * 23 : apex;
        if (run.World.SanDiego is { } map && Math.Abs(offset) > 0)
        {
            double x = r.X + ca * 25 - sa * (offset - r.Offset);
            double y = r.Y + sa * 25 + ca * (offset - r.Offset);
            if (map.Plan.KerbLift(x / 7.5, y / 7.5) > 0) offset = 0;
        }
        double lateral = (15 + 12 * r.Aggression) * Sim.Dt;
        r.Offset += Clamp(offset - r.Offset, -lateral, lateral);
        return limit;
    }

    private static void ResolveTraffic(Run run, IEffects? fx)
    {
        var car = run.Car;
        for (int i = 0; i < run.Rivals.Count; i++)
        {
            var b = run.Rivals[i];
            if (b.Finished) continue;
            for (int j = -1; j < i; j++)
            {
                Rival? a = j == -1 ? null : run.Rivals[j];
                if (a?.Finished == true) continue;
                double x = a?.X ?? car.X, y = a?.Y ?? car.Y, heading = a?.A ?? car.A;
                if (Math.Abs(x - b.X) > 54 || Math.Abs(y - b.Y) > 54) continue;
                double ca = Math.Cos(heading), sa = Math.Sin(heading), cb = Math.Cos(b.A), sb = Math.Sin(b.A);
                var (ra, la) = Sim.CollisionShape(a == null ? car.Spec : Catalog.ById[a.CarId]);
                var (rb, lb) = Sim.CollisionShape(Catalog.ById[b.CarId]);
                double best = ra + rb, nx = 0, ny = 0;
                int hit = 0;
                for (int u = -1; u <= 1; u++)
                    for (int v = -1; v <= 1; v++)
                    {
                        double dx = x + ca * la * u - b.X - cb * lb * v;
                        double dy = y + sa * la * u - b.Y - sb * lb * v;
                        double d = Sim.Hypot(dx, dy);
                        if (d >= best) continue;
                        best = d; hit = u;
                        nx = d < 1e-5 ? -sa : dx / d;
                        ny = d < 1e-5 ? ca : dy / d;
                    }
                double shift = (ra + rb - best) * .5;
                if (shift <= 0) continue;
                double vx = a == null ? car.Vx : ca * a.Speed, vy = a == null ? car.Vy : sa * a.Speed;
                double closing = Math.Max(0, (cb * b.Speed - vx) * nx + (sb * b.Speed - vy) * ny);
                double impulse = closing * .56;
                void Push(Rival rival, double sign, double projection)
                {
                    rival.PushX += sign * shift * nx; rival.X += sign * shift * nx;
                    rival.PushY += sign * shift * ny; rival.Y += sign * shift * ny;
                    rival.Speed = Clamp(rival.Speed + sign * impulse * projection, 0, rival.Pace * 1.25);
                }
                Push(b, -1, cb * nx + sb * ny);
                if (a != null) { Push(a, 1, ca * nx + sa * ny); continue; }
                car.X += nx * shift; car.Y += ny * shift;
                car.Vx += nx * impulse; car.Vy += ny * impulse;
                car.W += Clamp(hit * (ca * ny - sa * nx) * impulse * .009, -.85, .85);
                car.Vf = car.Vx * ca + car.Vy * sa;
                car.Vl = car.Vy * ca - car.Vx * sa;
                car.Speed = Sim.Hypot(car.Vx, car.Vy);
                car.Slip = Math.Abs(car.Vl);
                if (closing <= 25 || car.HitT > 0) continue;
                car.HitT = .25; run.Hits++;
                double px = car.X + ca * hit * la - nx * ra, py = car.Y + sa * hit * la - ny * ra;
                if (run.Sensors is { } s)
                    s.Contact = new(closing / 7.5, px / 7.5, py / 7.5, nx, ny, hit + 1, -2 - i);
                fx?.Crash(car, closing, px, py, -2 - i);
            }
        }
    }
}
