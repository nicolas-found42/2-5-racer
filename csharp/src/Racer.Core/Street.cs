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
    public int Prize;
    public bool IsRace => Gates != null;
}

public enum RunState { Free, Count, Run, Done }

public sealed class Rival
{
    public double X, Y, A, Travel, Speed, Pace;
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
    public double T, Count;
    public int Hits, Gate;
    public Place Target = null!;
    public Place? Event;
    public List<Rival> Rivals = [];
    public Reward? Reward;
}

/// <summary>Street layout, races, shops, rivals and the money rules.</summary>
public static class Street
{
    public const int Block = 384, Size = 6 * Block;
    private static Pt P(double x, double y) => new(x * Block, y * Block);
    public static double Distance(double ax, double ay, double bx, double by) => Sim.Hypot(ax - bx, ay - by);
    public static double Distance(Pt a, Pt b) => Distance(a.X, a.Y, b.X, b.Y);
    public static double Distance(Car a, Place b) => Distance(a.X, a.Y, b.X, b.Y);
    public static double Angle(double ax, double ay, double bx, double by) => Math.Atan2(by - ay, bx - ax);

    public static readonly Place[] Shops =
    [
        new() { Id = "garage", Name = "Garage", Color = "#63edca", X = 1.5 * Block, Y = 4 * Block },
        new() { Id = "dealer", Name = "Dealer", Color = "#7fcaff", X = 3.5 * Block, Y = 4 * Block },
    ];

    private static Place Race(string name, int number, int prize, double speed, double[][] points)
    {
        var pts = points.Select(p => P(p[0], p[1])).ToArray();
        return new Place { Id = number.ToString(), Name = name, Color = "#ffd23f", X = pts[0].X, Y = pts[0].Y, Gates = pts[1..], Speed = speed, Prize = prize };
    }

    public static readonly Place[] Races =
    [
        Race("Harbor Run", 1, 3200, 138, [[2, 4], [4, 4], [5, 4], [5, 6], [3, 6], [1, 6]]),
        Race("Market Mile", 2, 5200, 182, [[1, 5], [1, 3], [1, 1], [3, 1], [3, 3], [5, 3], [5, 1]]),
        Race("Skyline Cup", 3, 8400, 228, [[5, 0], [3, 0], [0, 0], [0, 3], [2, 3], [2, 5], [4, 5], [6, 5], [6, 2], [3, 2]]),
    ];

    public static readonly Place[] Places = [.. Races, .. Shops];

    public static bool Won(SaveData data, Place race) => data.Street.TryGetValue(race.Id, out var r) && r.Place == 1;
    public static bool Unlocked(SaveData data, Place place) =>
        !place.IsRace || place == Races[0] || Won(data, Races[Array.IndexOf(Races, place) - 1]);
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

    /// <summary>Installs an option the car owns, or the stock look. False for an option that is not owned or does not fit.</summary>
    public static bool InstallMod(SaveData data, CarSpec car, ModCategory c, int option)
    {
        if (option < 0 || option >= c.Options.Length || !Mods.Fits(car.Id, c)) return false;
        if (!data.Owned.TryGetValue(car.Id, out int has) || has == 0 || !Mods.Owns(data, car.Id, c, option)) return false;
        if (option != 0 && Mods.HardwareConflict(data.Shop.Cars.GetValueOrDefault(car.Id), c.Id) != null) return false;
        Mods.Put(data, car.Id, c, option);
        return true;
    }

    /// <summary>Pays for an option on first use, then installs it. Owned options cost nothing to swap back.</summary>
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
        location ??= Shops[0];
        var car = Car.Make(data.Car, data.Paint.GetValueOrDefault(data.Car));
        if (data.Shop.Cars.TryGetValue(data.Car, out var build)) car.Setup = build.Profile();
        car.X = location.X; car.Y = location.Y; car.A = location.A;
        return new Run { World = w, Car = car, State = RunState.Free, Target = NextRace(data) };
    }

    public static Place? Nearby(Car car) => Places.FirstOrDefault(p => Distance(car, p) < (p.IsRace ? 104 : 88));

    public static Place? InBay(Car car) =>
        Shops.FirstOrDefault(p => Math.Abs(car.X - p.X) < 34 && car.Y < p.Y - 62 && car.Y > p.Y - 108);

    public static void ResetStreet(Run run)
    {
        if (run.State == RunState.Count || run.State == RunState.Done) return;
        var car = run.Car; var ev = run.Event; int gate = run.Gate;
        double px, py;
        if (ev != null) { if (gate != 0) { px = ev.Gates![gate - 1].X; py = ev.Gates[gate - 1].Y; } else { px = ev.X; py = ev.Y; } }
        else { px = Shops[0].X; py = Shops[0].Y; }
        if (ev != null) run.T += 1;
        car.X = px; car.Y = py;
        car.A = ev != null ? Angle(px, py, ev.Gates![gate].X, ev.Gates[gate].Y) : 0;
        car.Vx = 0; car.Vy = 0; car.Speed = 0; car.Vf = 0; car.W = 0; car.Steer = 0; car.Lerp = false;
    }

    /// <summary>Follow an offset lane, rounding the last 64 units of each approach with a quadratic bend.</summary>
    private static List<PathPoint> Lane(Place ev, double offset)
    {
        var nodes = new List<Pt> { new(ev.X, ev.Y) };
        nodes.AddRange(ev.Gates!);
        var path = new List<PathPoint>();
        double length = 0;
        void Append(double x, double y)
        {
            if (path.Count > 0) { var prev = path[^1]; length += Sim.Hypot(x - prev.X, y - prev.Y); }
            path.Add(new PathPoint(x, y, length));
        }
        for (int i = 0; i < nodes.Count; i++)
        {
            var p = nodes[i];
            double a = i != 0 ? Angle(nodes[i - 1].X, nodes[i - 1].Y, p.X, p.Y) : Angle(p.X, p.Y, nodes[1].X, nodes[1].Y);
            double b = i + 1 < nodes.Count ? Angle(p.X, p.Y, nodes[i + 1].X, nodes[i + 1].Y) : a;
            double turn = Math.Sin(b - a);
            double radius = 64 - offset * turn;
            double x = p.X - offset * (Math.Sin(a) + turn * Math.Cos(a));
            double y = p.Y + offset * (Math.Cos(a) - turn * Math.Sin(a));
            if (turn == 0) Append(x, y);
            else
                for (int j = 0; j <= 16; j++)
                {
                    double t = j / 16.0, u = 1 - t;
                    Append(x + radius * (t * t * Math.Cos(b) - u * u * Math.Cos(a)), y + radius * (t * t * Math.Sin(b) - u * u * Math.Sin(a)));
                }
        }
        return path;
    }

    public static Run StartRace(WorldData w, SaveData data, Place ev)
    {
        var run = Roam(w, data, ev);
        run.Event = ev;
        run.Car.A = Angle(ev.X, ev.Y, ev.Gates![0].X, ev.Gates[0].Y);
        run.State = RunState.Count;
        run.Count = 3;
        run.Gate = 0;
        run.Target = GateTarget(ev, 0);
        string[] ids = ["cobra", "ford_gt"];
        for (int i = 0; i < 2; i++)
        {
            var path = Lane(ev, i != 0 ? 28 : -28);
            run.Rivals.Add(new Rival { X = path[0].X, Y = path[0].Y, A = run.Car.A, Path = path, Segment = 1, Pace = ev.Speed * (i != 0 ? 0.88 : 1), CarId = ids[i], Paint = i != 0 ? 3 : 1 });
        }
        return run;
    }

    // Gates are targets too: the HUD and the map read name, colour and position from run.Target.
    private static readonly Dictionary<Place, Place[]> GatePlaces = [];
    public static Place GateTarget(Place ev, int gate)
    {
        if (!GatePlaces.TryGetValue(ev, out var list))
            GatePlaces[ev] = list = ev.Gates!.Select(g => new Place { Id = ev.Id, Name = ev.Name, Color = ev.Color, X = g.X, Y = g.Y }).ToArray();
        return list[gate];
    }

    private static bool Inside(double x, double y, Pt gate) => Distance(x, y, gate.X, gate.Y) < 80;

    private static void DriveRival(Rival r, Pt[] gates)
    {
        if (r.Finished) return;
        var path = r.Path;
        double toBend = path[r.Segment].Length - r.Travel;
        bool corner = r.Segment + 1 < path.Count && Distance(path[r.Segment].X, path[r.Segment].Y, path[r.Segment + 1].X, path[r.Segment + 1].Y) < 20;
        double limit = corner ? Math.Sqrt(88 * 88 + 240 * toBend) : r.Pace;
        r.Speed = Math.Min(Math.Min(r.Speed + 105 * Sim.Dt, r.Pace), limit);
        r.Travel += r.Speed * Sim.Dt;
        while (r.Segment < path.Count - 1 && path[r.Segment].Length < r.Travel) r.Segment++;
        var p = path[r.Segment - 1]; var q = path[r.Segment];
        double t = (r.Travel - p.Length) / (q.Length - p.Length);
        r.X = p.X + t * (q.X - p.X);
        r.Y = p.Y + t * (q.Y - p.Y);
        r.A = Angle(p.X, p.Y, q.X, q.Y);
        if (Inside(r.X, r.Y, gates[r.Gate])) r.Finished = ++r.Gate == gates.Length;
    }

    /// <summary>Your place in the race, 1 to 3.</summary>
    public static int Position(Run run)
    {
        double d = Distance(run.Car.X, run.Car.Y, run.Target.X, run.Target.Y);
        return 1 + run.Rivals.Count(r => r.Gate > run.Gate || (r.Gate == run.Gate && Distance(r.X, r.Y, run.Target.X, run.Target.Y) < d));
    }

    public static void BankStreet(SaveData data, Run run)
    {
        if (run.State != RunState.Done || run.Reward != null) return;
        var ev = run.Event!;
        int place = 1 + run.Rivals.Count(r => r.Finished);
        double pay = RoundHalfUp(ev.Prize * new[] { 0, 1, .6, .35 }[place]);
        data.Street.TryGetValue(ev.Id, out var previous);
        data.Credits += pay;
        data.Street[ev.Id] = new StreetRecord { Place = Math.Min(previous?.Place ?? 3, place), Time = Math.Min(previous?.Time ?? double.PositiveInfinity, run.T) };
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
        double bx = Clamp(car.X, -62, Size + 62);
        if (bx != car.X) { car.X = bx; car.Vx *= -0.2; }
        double by = Clamp(car.Y, -62, Size + 62);
        if (by != car.Y) { car.Y = by; car.Vy *= -0.2; }
        if (ev == null) return;
        foreach (var r in run.Rivals)
        {
            DriveRival(r, ev.Gates!);
            if (r.Finished && r.Time == 0) r.Time = run.T;
        }
        if (!(Distance(car.X, car.Y, run.Target.X, run.Target.Y) < 80)) return;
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
