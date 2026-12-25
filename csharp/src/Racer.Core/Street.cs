using static Racer.Core.Mathx;

namespace Racer.Core;

public readonly record struct Pt(double X, double Y);

/// <summary>A shop or a race start. Races have gates; shops do not.</summary>
public sealed class Place
{
    public string Id = "", Name = "", Color = "";
    public double X, Y, A;
    public Pt[]? Gates;
    public double Speed;
    public int Prize, Goal, RewardPaint;
    public EventMode Mode;
    public bool IsRace => Gates != null;
}

public enum RunState { Free, Count, Run, Done }

public sealed class Rival
{
    public double X, Y, A, Travel, Speed, Pace;
    public double WheelSpin, WheelSteer;
    public double Aggression, Offset, PassTime, PassSide, PushX, PushY;
    public bool Braking;
    public int Segment, Gate;
    public bool Finished;
    /// <summary>The race clock when this rival crossed the line.</summary>
    public double Time;
    public List<PathPoint> Path = [];
    public string CarId = "";
    public int Paint;
}

public readonly record struct PathPoint(double X, double Y, double Length);

public sealed class Reward
{
    public int Place;
    public double Pay;
    public bool FirstWin;
}

/// <summary>One drive: free roam in the city, or a race with its countdown, gates and rivals.</summary>
public sealed class Run
{
    public WorldData World = null!;
    public Car Car = null!;
    public RunState State = RunState.Free;
    public bool FreeRoam;
    public double T, Count, Points, Combo;
    public int Hits, Gate;
    public Place Target = null!;
    public Place? Event;
    public List<Rival> Rivals = [];
    public Reward? Reward;
    public readonly List<double> Splits = [];
    public DriveSensors? Sensors;
}

/// <summary>San Diego street layout, MC3 races, shops, road-following rivals, and progression rules.</summary>
public static partial class Street
{
    public const int Block = 384, Size = 6 * Block;
    public static double MapW => SanDiegoMap.Current.MapW;
    public static double MapH => SanDiegoMap.Current.MapH;
    public static double Distance(double ax, double ay, double bx, double by) => Sim.Hypot(ax - bx, ay - by);
    public static double Distance(Pt a, Pt b) => Distance(a.X, a.Y, b.X, b.Y);
    public static double Distance(Car a, Place b) => Distance(a.X, a.Y, b.X, b.Y);
    public static double Angle(double ax, double ay, double bx, double by) => Math.Atan2(by - ay, bx - ax);

    public static Place[] Shops => SanDiegoMap.Current.Shops;
    public static Place[] Races => SanDiegoMap.Current.Races;
    public static Place[] Places { get; } = [.. SanDiegoMap.Current.Races, .. SanDiegoMap.Current.Shops];

    public static bool Won(SaveData data, Place race) => data.Street.TryGetValue(race.Id, out var r) && r.Place == 1;
    public static bool Unlocked(SaveData data, Place place)
    {
        if (!place.IsRace) return true;
        var series = place.Mode == EventMode.Race ? Races : Challenges;
        int i = Array.IndexOf(series, place);
        return i == 0 || i > 0 && Won(data, series[i - 1]);
    }
    public static Place NextRace(SaveData data) => Races.FirstOrDefault(r => !Won(data, r)) ?? Shops[0];
    public static int Price(CarSpec car) => car.Price;
    public static double Resale(CarSpec car) => Price(car) * 0.6;
    public static double Resale(SaveData data, CarSpec car) => Resale(car) + (Mods.Spent(data, car) + (data.Shop.Cars.GetValueOrDefault(car.Id)?.Parts.Values.Sum(p => p.Cost) ?? 0)) * 0.6;

    public static bool Buy(SaveData data, CarSpec car)
    {
        if (data.Owned.ContainsKey(car.Id) && data.Owned[car.Id] != 0 || Price(car) > data.Credits) return false;
        data.Credits -= Price(car);
        data.Owned[car.Id] = 1;
        return true;
    }

    public static bool InstallMod(SaveData data, CarSpec car, ModCategory c, int option)
    {
        if (option < 0 || option >= c.Options.Length || !Mods.Fits(car.Id, c)) return false;
        if (!data.Owned.TryGetValue(car.Id, out int has) || has == 0 || !Mods.Owns(data, car.Id, c, option)) return false;
        if (option != 0 && Mods.HardwareConflict(data.Shop.Cars.GetValueOrDefault(car.Id), c.Id) != null) return false;
        Mods.Put(data, car.Id, c, option);
        return true;
    }

    public static bool BuyMod(SaveData data, CarSpec car, ModCategory c, int option)
    {
        if (option <= 0 || option >= c.Options.Length || option > 62 || !Mods.Fits(car.Id, c)) return false;
        if (!data.Owned.TryGetValue(car.Id, out int has) || has == 0) return false;
        if (Mods.HardwareConflict(data.Shop.Cars.GetValueOrDefault(car.Id), c.Id) != null) return false;
        if (!Mods.Owns(data, car.Id, c, option))
        {
            int price = Mods.Price(car, c, option);
            if (price > data.Credits) return false;
            data.Credits -= price;
            Mods.Own(data, car.Id, c, option);
        }
        return InstallMod(data, car, c, option);
    }

    public static bool Sell(SaveData data, CarSpec car)
    {
        string? other = data.Owned.Where(kv => kv.Key != car.Id && kv.Value != 0 && Catalog.ById.ContainsKey(kv.Key)).Select(kv => kv.Key).FirstOrDefault();
        if (other == null || !(data.Owned.TryGetValue(car.Id, out int has) && has != 0)) return false;
        data.Owned.Remove(car.Id);
        data.Paint.Remove(car.Id);
        data.Credits += Resale(data, car);
        data.Shop.Cars.Remove(car.Id);
        data.Mods.Remove(car.Id); data.ModsOwned.Remove(car.Id);
        if (data.Car == car.Id) data.Car = other;
        return true;
    }

    public static Run Roam(WorldData w, SaveData data, Place? location = null)
    {
        location ??= w.SanDiego?.Spawns.FirstOrDefault() ?? Shops[0];
        var car = Car.Make(data.Car, data.Paint.GetValueOrDefault(data.Car));
        if (data.Shop.Cars.TryGetValue(data.Car, out var build)) car.Setup = build.Profile();
        car.X = location.X; car.Y = location.Y; car.A = location.A;
        if (w.SanDiego is { } sd) car.GroundZ = sd.HeightAt(car.X, car.Y);
        return new Run { World = w, Car = car, State = RunState.Free, Target = NextRace(data) };
    }

    /// <summary>Pure stock free-roam session for testing any catalog car with no modifications and no races.</summary>
    public static Run FreeRoam(WorldData w, string carId, Place? location = null)
    {
        location ??= w.SanDiego?.Spawns.FirstOrDefault() ?? Shops[0];
        var car = Car.Make(carId, 0);
        car.Setup = Dynamics.Standard;
        car.X = location.X; car.Y = location.Y; car.A = location.A;
        if (w.SanDiego is { } sd) car.GroundZ = sd.HeightAt(car.X, car.Y);
        return new Run { World = w, Car = car, State = RunState.Free, FreeRoam = true, Target = Shops[0] };
    }

    public static Place? Nearby(Car car) => Places.FirstOrDefault(p => Distance(car, p) < (p.IsRace ? 135 : 115));

    public static Place? InBay(Car car)
    {
        // Trigger bay entry when the driver steers into the offset side bay next to a shop
        foreach (var p in Shops)
        {
            double nx = -Math.Sin(p.A), ny = Math.Cos(p.A);
            double bx = p.X + nx * 82, by = p.Y + ny * 82;
            if (Distance(car.X, car.Y, bx, by) < 32) return p;
        }
        return null;
    }

    public static void ResetStreet(Run run)
    {
        if (run.State == RunState.Count || run.State == RunState.Done) return;
        run.Combo = 0;
        var car = run.Car; var ev = run.Event; int gate = run.Gate;
        double px, py, pa;
        if (ev != null)
        {
            if (gate != 0) { px = ev.Gates![gate - 1].X; py = ev.Gates[gate - 1].Y; }
            else { px = ev.X; py = ev.Y; }
            var route = SanDiegoMap.Current.FindRoute(px, py, ev.Gates![gate].X, ev.Gates[gate].Y);
            pa = route.Count >= 2 ? Angle(px, py, route[1].X, route[1].Y) : Angle(px, py, ev.Gates[gate].X, ev.Gates[gate].Y);
            run.T += 1;
        }
        else { px = Shops[0].X; py = Shops[0].Y; pa = Shops[0].A; }
        car.X = px; car.Y = py; car.A = pa;
        if (run.World.SanDiego is { } sdReset) { car.GroundZ = sdReset.HeightAt(px, py); car.Z = 0; }
        car.ResetPhysicsState();
        if (run.Sensors is { } sensors) sensors.Recovered = true;
    }

    private static readonly Dictionary<Place, List<Pt>[]> RaceLegCache = [];

    /// <summary>Precomputed road-following polylines for every leg of a race (start->gate0, gate0->gate1, ...).</summary>
    public static List<Pt>[] RaceLegs(Place ev)
    {
        if (RaceLegCache.TryGetValue(ev, out var cached)) return cached;
        var sd = SanDiegoMap.Current;
        var gates = ev.Gates!;
        var legs = new List<Pt>[gates.Length];
        double px = ev.X, py = ev.Y;
        for (int i = 0; i < gates.Length; i++)
        {
            legs[i] = sd.FindRoute(px, py, gates[i].X, gates[i].Y);
            px = gates[i].X; py = gates[i].Y;
        }
        RaceLegCache[ev] = legs;
        return legs;
    }

    /// <summary>Complete road-following polyline for a race (used by map preview, minimap, and rivals).</summary>
    public static List<Pt> CoursePath(Place ev, int fromLeg = 0)
    {
        var legs = RaceLegs(ev);
        var pts = new List<Pt>();
        for (int i = Math.Max(0, fromLeg); i < legs.Length; i++)
            for (int k = pts.Count == 0 ? 0 : 1; k < legs[i].Count; k++)
                pts.Add(legs[i][k]);
        return pts;
    }

    /// <summary>Road-graph path following real San Diego streets between race gates, offset to a racing lane.</summary>
    private static List<PathPoint> Lane(Place ev, double offset)
    {
        var raw = CoursePath(ev, 0);
        if (raw.Count < 2) raw = [new Pt(ev.X, ev.Y), .. ev.Gates!];

        var path = new List<PathPoint>(raw.Count);
        double length = 0;
        for (int i = 0; i < raw.Count; i++)
        {
            var prev = raw[Math.Max(0, i - 1)];
            var next = raw[Math.Min(raw.Count - 1, i + 1)];
            double a = Angle(prev.X, prev.Y, next.X, next.Y);
            double ox = raw[i].X - Math.Sin(a) * offset;
            double oy = raw[i].Y + Math.Cos(a) * offset;
            if (path.Count > 0) length += Distance(path[^1].X, path[^1].Y, ox, oy);
            path.Add(new PathPoint(ox, oy, length));
        }
        return path;
    }

    public static Run StartRace(WorldData w, SaveData data, Place ev)
    {
        var run = Roam(w, data, ev);
        run.Event = ev;
        var center = Lane(ev, 0);
        run.Car.A = center.Count >= 2 ? Angle(center[0].X, center[0].Y, center[1].X, center[1].Y) : Angle(ev.X, ev.Y, ev.Gates![0].X, ev.Gates[0].Y);
        run.State = RunState.Count;
        run.Count = 3;
        run.Gate = 0;
        run.Target = GateTarget(ev, 0);
        if (ev.Mode is EventMode.TimeTrial or EventMode.Drift) return run;
        string[] ids = ["cobra", "ford_gt"];
        for (int i = 0; i < 2; i++)
        {
            var path = Lane(ev, i != 0 ? 25 : -25);
            // Stagger rivals slightly ahead on left/right lanes so both cars sit cleanly inside the 16:9 launch frame!
            double startTravel = i == 0 ? 24.0 : 32.0;
            int seg = 1;
            while (seg < path.Count - 1 && path[seg].Length < startTravel) seg++;
            var p0 = path[seg - 1]; var p1 = path[seg];
            double t = Clamp((startTravel - p0.Length) / Math.Max(0.001, p1.Length - p0.Length), 0, 1);
            run.Rivals.Add(new Rival
            {
                X = p0.X + (p1.X - p0.X) * t,
                Y = p0.Y + (p1.Y - p0.Y) * t,
                A = Angle(p0.X, p0.Y, p1.X, p1.Y),
                Travel = startTravel,
                Path = path,
                Aggression = i == 0 ? .85 : .35,
                Segment = seg,
                Pace = ev.Speed * (i != 0 ? 0.88 : 1),
                CarId = ids[i],
                Paint = i != 0 ? 3 : 1,
            });
        }
        return run;
    }

    private static readonly Dictionary<Place, Place[]> GatePlaces = [];
    public static Place GateTarget(Place ev, int gate)
    {
        if (!GatePlaces.TryGetValue(ev, out var list))
            GatePlaces[ev] = list = ev.Gates!.Select(g => new Place { Id = ev.Id, Name = ev.Name, Color = ev.Color, X = g.X, Y = g.Y }).ToArray();
        return list[gate];
    }

    private static bool Inside(double x, double y, Pt gate) => Distance(x, y, gate.X, gate.Y) < 125;

    private static void DriveRival(Run run, Rival r, Pt[] gates)
    {
        if (r.Finished) return;
        var path = r.Path;
        if (path.Count < 2) { r.Finished = true; return; }
        double cornerFactor = 1.0;
        double apex = 0;
        if (r.Segment < path.Count - 1)
        {
            var p0 = path[Math.Max(0, r.Segment - 1)];
            var p1 = path[r.Segment];
            var p2 = path[r.Segment + 1];
            double dAng = Math.Abs(AngDiff(Angle(p1.X, p1.Y, p2.X, p2.Y), Angle(p0.X, p0.Y, p1.X, p1.Y)));
            double remaining = p1.Length - r.Travel;
            if (dAng > .18 && remaining < 55 + r.Speed * 1.45)
            {
                cornerFactor = Clamp(1 - dAng * (.49 - .11 * r.Aggression), .42, 1);
                double cross = (p1.X - p0.X) * (p2.Y - p1.Y) - (p1.Y - p0.Y) * (p2.X - p1.X);
                apex = Math.Sign(cross) * Math.Min(9, 7 * dAng) * Clamp(1 - remaining / 115, 0, 1);
            }
        }
        double limit = ChooseLine(run, r, r.Pace * cornerFactor, apex);
        r.Braking = r.Speed > limit + 3;
        r.Speed += Clamp(limit - r.Speed, -125 * Sim.Dt, (67 + 48 * r.Aggression) * Sim.Dt);
        r.Travel += r.Speed * Sim.Dt;
        while (r.Segment < path.Count - 1 && path[r.Segment].Length < r.Travel) r.Segment++;
        var p = path[r.Segment - 1]; var q = path[r.Segment];
        double segLen = Math.Max(0.001, q.Length - p.Length);
        double t = Clamp((r.Travel - p.Length) / segLen, 0, 1);
        double prevA = r.A;
        double angle = Angle(p.X, p.Y, q.X, q.Y);
        r.A += Clamp(AngDiff(angle, r.A), -3.6 * Sim.Dt, 3.6 * Sim.Dt);
        r.PushX *= 1 - 2 * Sim.Dt;
        r.PushY *= 1 - 2 * Sim.Dt;
        r.X = p.X + t * (q.X - p.X) - Math.Sin(r.A) * r.Offset + r.PushX;
        r.Y = p.Y + t * (q.Y - p.Y) + Math.Cos(r.A) * r.Offset + r.PushY;
        // Animate rival wheel spin (world speed / ~2.55u radius) & front wheel steering from road curvature
        r.WheelSpin = (r.WheelSpin + (r.Speed / 2.55) * Sim.Dt) % Math.Tau;
        double targetSteer = Clamp(AngDiff(r.A, prevA) * 28.0, -0.52, 0.52);
        r.WheelSteer += (targetSteer - r.WheelSteer) * Math.Min(1.0, Sim.Dt * 10.0);
        if (Inside(r.X, r.Y, gates[r.Gate])) r.Finished = ++r.Gate == gates.Length;
        else if (r.Segment >= path.Count - 1 && t >= 0.999) { r.Gate = gates.Length; r.Finished = true; }
    }

    public static int Position(Run run)
    {
        double d = Distance(run.Car.X, run.Car.Y, run.Target.X, run.Target.Y);
        return 1 + run.Rivals.Count(r => r.Gate > run.Gate || (r.Gate == run.Gate && Distance(r.X, r.Y, run.Target.X, run.Target.Y) < d));
    }

    public static void BankStreet(SaveData data, Run run)
    {
        if (run.State != RunState.Done || run.Reward != null) return;
        var ev = run.Event!;
        int place = ev.Mode switch
        {
            EventMode.TimeTrial => run.T <= ev.Goal ? 1 : 2,
            EventMode.Drift => run.Points >= ev.Goal ? 1 : 2,
            _ => 1 + run.Rivals.Count(r => r.Finished)
        };
        double pay = ev.Mode is EventMode.Drift or EventMode.TimeTrial && place != 1 ? 0
            : RoundHalfUp(ev.Prize * new[] { 0, 1, .6, .35 }[place]);
        data.Street.TryGetValue(ev.Id, out var previous);
        data.Credits += pay;
        data.Street[ev.Id] = new StreetRecord
        {
            Place = Math.Min(previous?.Place ?? 3, place), Time = Math.Min(previous?.Time ?? double.PositiveInfinity, run.T),
            Score = Math.Max(previous?.Score ?? 0, (int)run.Points),
            Splits = previous == null || run.T < previous.Time ? run.Splits.ToArray() : previous.Splits
        };
        run.Reward = new Reward { Place = place, Pay = pay, FirstWin = place == 1 && previous?.Place != 1 };
    }

    public static void StepStreet(Run run, Input input, IEffects? fx)
    {
        if (run.State == RunState.Done) return;
        if (run.State == RunState.Count)
        {
            int n = (int)Math.Ceiling(run.Count);
            run.Count -= Sim.Dt;
            if ((int)Math.Ceiling(run.Count) != n) fx?.Beep(n - 1);
            if (run.Count <= 0) run.State = RunState.Run;
            return;
        }
        run.T += Sim.Dt;
        var car = run.Car; var ev = run.Event;
        Sim.StepCar(run, car, input, Sim.Dt, fx);
        double maxX = run.World.SanDiego != null ? MapW - 40 : Size + 62;
        double maxY = run.World.SanDiego != null ? MapH - 40 : Size + 62;
        double minB = run.World.SanDiego != null ? 40 : -62;
        double bx = Clamp(car.X, minB, maxX);
        bool clamped = false;
        if (bx != car.X) { car.X = bx; car.Vx *= -0.2; clamped = true; }
        double by = Clamp(car.Y, minB, maxY);
        if (by != car.Y) { car.Y = by; car.Vy *= -0.2; clamped = true; }
        if (clamped)
        {
            double ca = Math.Cos(car.A), sa = Math.Sin(car.A);
            car.Vf = car.Vx * ca + car.Vy * sa;
            car.Vl = car.Vy * ca - car.Vx * sa;
            car.Slip = Math.Abs(car.Vl);
            car.Speed = Sim.Hypot(car.Vx, car.Vy);
        }
        if (ev == null) return;
        if (ev.Mode == EventMode.Drift) ScoreDrift(run);
        foreach (var r in run.Rivals)
        {
            DriveRival(run, r, ev.Gates!);
            if (r.Finished && r.Time == 0) r.Time = run.T;
        }
        ResolveTraffic(run, fx);
        if (!(Distance(car.X, car.Y, run.Target.X, run.Target.Y) < 125)) return;
        run.Splits.Add(run.T);
        if (++run.Gate == ev.Gates!.Length)
        {
            run.State = RunState.Done;
            fx?.Finish();
        }
        else
        {
            run.Target = GateTarget(ev, run.Gate);
            fx?.Split();
        }
    }
}
