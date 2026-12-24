using System.Text.Json;

namespace Racer.Core;

public record Socket(string Id, string Name, string? Parent = null, bool Required = false, bool Empty = false);
public record SurfaceMark(int Color, int Shape, int U, int V, int Radius, int Angle, bool Flip);
public record Component(string Slot, string Name, int Cost = 0, int Diameter = 0, int Width = 0, int Offset = 0,
    int Color = 0, int Power = 0, int Grams = 0)
{
    public List<SurfaceMark> Marks { get; init; } = [];
}
public record AssemblyItem(Component Root, List<Component> Children)
{
    public IEnumerable<Component> Parts() => Children.Prepend(Root);
}
public record Dial(string Name, int Min, int Max, int Step, int Stock, string Unit);
public readonly record struct Dynamics(double Power, double Limit, double Grip, double Spring, double Rebound, double FinalDriveScale = 1.0, double RideOffsetM = 0)
{
    public static Dynamics Standard => new(1, 1, 1, 1, 1, 1);
}

public sealed class BuildSheet
{
    public Dictionary<string, Component> Parts { get; init; } = [];
    public int[] Tune { get; set; } = Workshop.Dials.Select(d => d.Stock).ToArray();
    public Component? At(string slot) => Parts.GetValueOrDefault(slot);
    public string? Blocker() => Workshop.Sockets.FirstOrDefault(s => s.Required && !Parts.ContainsKey(s.Id))?.Name;
    public int MassDelta()
    {
        int total = 0;
        foreach (var p in Parts.Values) total += p.Grams;
        return total;
    }

    public Dynamics Profile(int[]? draft = null)
    {
        var t = draft ?? Tune;
        double gearing = t[3] / 3730.0;
        int partPower = 0, massDelta = 0;
        foreach (var p in Parts.Values) { partPower += p.Power; massDelta += p.Grams; }
        double power = (1 + partPower / 100.0 + (t[4] - 850) * .00012)
                       / (1 + massDelta / 1400000.0);
        return new(power, 1 / gearing,
            1 - Math.Abs(t[5] - 32000) * .00001, t[0] / 68000.0, t[1] / 650.0, gearing, (t[2] - 128000) / 1e6);
    }

    public BuildSheet Copy() => new() { Parts = new(Parts), Tune = (int[])Tune.Clone() };
    public void Stamp(string id, SurfaceMark mark)
    {
        var part = Parts[id];
        Parts[id] = part with { Marks = [.. part.Marks, mark] };
    }
}

public enum Job { Remove, Fit, Buy, Swap, Sell, Tune, Paint, Undo, Sheet }
public record WorkOrder(string Car, Job Job, string Target, int Index, System.Collections.Immutable.ImmutableArray<int> Tune, SurfaceMark? Mark,
    int Price, int Seconds, double Until, string Snapshot);

/// <summary>One inventory per career. Slot ids are stable save keys. A removed subtree travels as one item.</summary>
public sealed class Workshop
{
    public Dictionary<string, BuildSheet> Cars { get; init; } = [];
    public List<AssemblyItem> Bin { get; init; } = [];
    public int Stamps { get; set; } = 5;
    public long Labor { get; set; }
    public static readonly Dial[] Dials =
    [
        new("Spring",30000,140000,2000,68000,"N/mm"), new("Rebound",200,1500,50,650,""),
        new("Ride height",85000,175000,1000,128000,"mm"), new("Final drive",2800,4900,10,3730,""),
        new("Boost",400,2200,50,850,"bar"), new("Pressure",22000,42000,1000,32000,"psi"),
    ];
    public static readonly string[] Panels = ["left", "right", "hood", "roof", "trunk"];
    public static readonly Socket[] Sockets =
    [
        new("left","Left door"), new("lg","Left glass","left"), new("lm","Left mirror","left"),
        new("right","Right door"), new("rg","Right glass","right"), new("rm","Right mirror","right"),
        new("hood","Hood"), new("roof","Roof"), new("trunk","Rear deck"),
        new("driver","Driver seat",null,true), new("passenger","Passenger seat"), new("steer","Steering wheel",null,true),
        new("dash","Dashboard"), new("gauge","Gauges","dash"), new("charm","Pendant","dash",Empty:true),
        new("box1","Cabin bay L",Empty:true), new("box2","Cabin bay R",Empty:true),
        new("front","Front bumper"), new("rear","Rear bumper"), new("plate","Plate","rear"),
        new("nf","Front neon","front",Empty:true), new("nl","Left neon",Empty:true),
        new("nr","Right neon",Empty:true), new("ne","Engine neon","block",Empty:true),
        new("fw","Front rims",null,true), new("ft","Front tires","fw",true),
        new("rw","Rear rims",null,true), new("rt","Rear tires","rw",true),
        new("fb","Front brakes",null,true), new("rb","Rear brakes",null,true),
        new("block","Engine block",null,true), new("head","Cylinder head","block",true),
        new("intake","Intake","head",true), new("fuel","Fuel rail","intake",true),
        new("exhaust","Exhaust","head"), new("muffler","Muffler","exhaust"),
        new("lightL","Left lamp","front"), new("lightR","Right lamp","front"),
        new("tailL","Left tail lamp","rear"), new("tailR","Right tail lamp","rear"),
        new("sillL","Left skirt"), new("sillR","Right skirt")
    ];
    public static Socket Mount(string id) => Sockets.First(s => s.Id == id);
    public static bool Supported(string id) => CarFit.For(id) is { IsBike: false, HasWheels: true };
    public static BuildSheet Factory() => new()
    {
        Parts = Sockets.Where(s => !s.Empty).ToDictionary(s => s.Id, s => new Component(s.Id, "Factory"))
    };
    public BuildSheet Read(string id) => Cars.GetValueOrDefault(id) ?? Factory();

    public static readonly Component[] Catalog = Designs().ToArray();
    private static IEnumerable<Component> Designs()
    {
        int[] colors = [0x37dcfa, 0xf73c55, 0xffad35, 0x66ed77, 0xb87fff, 0xff55ce, 0xeaefff, 0x4986ff, 0xd7ff34, 0xff7733];
        string[] names = ["Ice", "Ruby", "Gold", "Lime", "Violet", "Pink", "White", "Blue", "Acid", "Orange"];
        foreach (var s in Sockets)
        {
            string id = s.Id;
            if (!s.Empty) yield return new(id, "Replacement", 120);
            if (id is "fw" or "rw" or "ft" or "rt")
            {
                bool rim = id.EndsWith('w');
                foreach (int d in Enumerable.Range(15, 7))
                    foreach (int width in new[] { 65, 75, 85, 95, 110, 130, 150 })
                        foreach (int et in rim ? new[] { 0, 15, 30, -15, -35, -60, -100 } : new[] { 0 })
                            yield return new(id, rim ? FormattableString.Invariant($"{d}×{width / 10.0:g} ET{et}") : FormattableString.Invariant($"R{d} · {width / 10.0:g} in"),
                                (rim ? 390 : 160) + width + (d - 15) * 50, d, width, et);
                continue;
            }
            if (id is "nf" or "nl" or "nr" or "ne")
            {
                for (int i = 0; i < colors.Length; i++) yield return new(id, names[i], 95, Color: colors[i]);
                continue;
            }
            string[] styles = id switch
            {
                "box1" or "box2" => ["Subwoofer", "Nitrous", "Twin sub", "Bass tube", "Studio", "Large nitrous"],
                "charm" => ["Dice", "Star", "Orb"],
                "driver" or "passenger" => ["Bucket", "Harness", "Touring", "Recliner", "Club", "Rally"],
                "steer" => ["Dished", "Three spoke", "Yoke", "Flat bottom", "Twin spoke", "Deep dish", "Wood", "Drift", "Classic", "Track"],
                "fb" or "rb" => ["Sport", "Big brake"],
                "lg" or "rg" => ["Smoke", "Blue glass"],
                "lm" or "rm" => ["Aero", "Bullet"],
                "gauge" => ["Digital", "White dial"],
                "plate" => ["Blackout", "Euro"],
                _ => ["Sport", "Carbon"]
            };
            for (int i = 0; i < styles.Length; i++)
            {
                bool engine = id is "block" or "head" or "intake" or "fuel" or "exhaust" or "muffler";
                int power = engine ? 2 + i : styles[i] == "Nitrous" ? 4 : styles[i] == "Large nitrous" ? 6 : 0;
                yield return new(id, styles[i], (engine ? 650 : 200) * (i + 1), Color: colors[i],
                    Power: power, Grams: s.Empty ? 3500 : -(i + 1) * 900);
            }
        }
    }

    private static bool Under(string id, string root)
    {
        for (string? cursor = id; cursor != null; cursor = Mount(cursor).Parent)
            if (cursor == root) return true;
        return false;
    }
    public static AssemblyItem Group(BuildSheet b, string slot) => new(b.Parts[slot],
        [.. b.Parts.Values.Where(p => p.Slot != slot && Under(p.Slot, slot))]);

    // Width is in tenths of an inch. Stock parts adapt to the original mesh. Custom sets
    // retain their bead diameter and offset when transferred to another car.
    public static string? Check(BuildSheet b, CarFit fit)
    {
        foreach (var s in Sockets)
            if (b.Parts.ContainsKey(s.Id) && s.Parent is string parent && !b.Parts.ContainsKey(parent))
                return "Needs: " + Mount(parent).Name.ToLowerInvariant();
        for (int i = 0; i < 2; i++)
        {
            string a = i == 0 ? "r" : "f";
            var rim = b.At(a + "w"); var tyre = b.At(a + "t");
            if (rim == null) continue;
            var w = fit.WheelAt(i)!.Value;
            int diameter = rim.Diameter == 0 ? StockDiameter(w) : rim.Diameter;
            int width = Math.Max(rim.Width, tyre?.Width ?? 0);
            if ((rim.Diameter > 0 && diameter * .0254 * 18 > w.R * .91) || width * 2.54 > (w.Face - w.Inner + 3) * 28 ||
                -rim.Offset + width * 1.27 > (fit.Hw + 3 - (w.Face + w.Inner) / 2) * 28)
                return "Too large for the wheel arch";
            if (tyre is { Diameter: > 0 } && tyre.Diameter != diameter) return $"Needs R{diameter} tires";
            if (tyre is { Width: > 0 } && Math.Abs(tyre.Width - (rim.Width == 0 ? StockWidth(w) : rim.Width)) > 10)
                return "Tire width does not match the rim";
            if (diameter < 18 && b.At(a + "b")?.Name == "Big brake") return "Big brakes need 18 in rims or larger";
        }
        return null;
    }
    public static int StockDiameter(Wheel w) => Math.Clamp((int)Math.Round(w.Rim / (.0254 * 18)), 15, 21);
    public static int StockWidth(Wheel w) => Math.Clamp((int)Math.Round((w.Face - w.Inner) * 28 / 2.54), 65, 150);
    public static string? Fit(BuildSheet b, CarFit fit, AssemblyItem item, bool replace, out BuildSheet next)
    {
        next = b.Copy();
        if (!replace && b.At(item.Root.Slot) != null) return "Remove the fitted part first";
        foreach (var p in item.Parts()) next.Parts[p.Slot] = p;
        return Check(next, fit);
    }

    private string Signature(string car) => JsonSerializer.Serialize(new { car, build = Cars.GetValueOrDefault(car), Bin, Stamps, Labor });
    public string? Quote(SaveData d, string car, Job job, string target, int index, double now, out WorkOrder? order,
        int[]? tune = null, SurfaceMark? mark = null)
    {
        order = null;
        if (d.Shop != this || !Supported(car) || d.Owned.GetValueOrDefault(car) == 0) return "This car cannot use the workbench";
        var b = Read(car);
        var fit = CarFit.For(car)!;
        int price = 0, seconds = 0;
        switch (job)
        {
            case Job.Remove:
                if (b.At(target) == null) return "Nothing is fitted here";
                seconds = 30 + 15 * Group(b, target).Children.Count;
                break;
            case Job.Fit:
            case Job.Sell:
                if ((uint)index >= Bin.Count) return "Storage is empty";
                if (job == Job.Sell) price = -Bin[index].Parts().Sum(p => p.Cost) / 2;
                else
                {
                    if (Fit(b, fit, Bin[index], false, out _) is string why) return why;
                    seconds = 30;
                }
                break;
            case Job.Buy:
            case Job.Swap:
                if ((uint)index >= Catalog.Length) return "Unknown part";
                var part = Catalog[index];
                price = part.Cost;
                if (job == Job.Swap)
                {
                    if (Fit(b, fit, new(part, []), true, out _) is string reason) return reason;
                    seconds = b.At(part.Slot) == null ? 30 : 60;
                }
                break;
            case Job.Tune:
                if (!ValidTune(tune)) return "Invalid setting";
                seconds = 45;
                break;
            case Job.Paint:
            case Job.Undo:
                if (!Panels.Contains(target) || b.At(target) is not Component panel) return "Fit this panel first";
                if (job == Job.Undo) { if (panel.Marks.Count == 0) return "Nothing to undo on this panel"; break; }
                if (mark == null || !ValidMark(mark)) return "Invalid paint";
                if (panel.Marks.Count >= 64) return "This panel is full";
                if (mark.Shape >= 2 && Stamps == 0) return "You are out of decals";
                price = mark.Shape == 0 ? 35 : mark.Shape == 1 ? 5 : 0;
                break;
            case Job.Sheet: price = 20; break;
            default: return "Unknown operation";
        }
        if (price > d.Credits) return "Not enough cash";
        order = new(car, job, target, index, [.. tune ?? []], mark, price, seconds, now + 8, Signature(car));
        return null;
    }
    public string? Confirm(SaveData d, string car, WorkOrder o, double now)
    {
        if (car != o.Car || now > o.Until || o.Snapshot != Signature(car)) return "Something changed, try again";
        var error = Quote(d, car, o.Job, o.Target, o.Index, now, out var fresh, o.Tune.ToArray(), o.Mark);
        if (error != null || fresh!.Price != o.Price || fresh.Seconds != o.Seconds) return error ?? "The price changed, try again";
        var b = Read(car).Copy();
        switch (o.Job)
        {
            case Job.Remove:
                var group = Group(b, o.Target);
                Bin.Add(group);
                foreach (var p in group.Parts()) b.Parts.Remove(p.Slot);
                break;
            case Job.Fit:
                foreach (var p in Bin[o.Index].Parts()) b.Parts.Add(p.Slot, p);
                Bin.RemoveAt(o.Index);
                break;
            case Job.Sell: Bin.RemoveAt(o.Index); break;
            case Job.Buy: Bin.Add(new(Catalog[o.Index], [])); break;
            case Job.Swap:
                var part = Catalog[o.Index];
                if (b.At(part.Slot) is Component old) Bin.Add(new(old, []));
                b.Parts[part.Slot] = part;
                break;
            case Job.Tune: b.Tune = o.Tune.ToArray(); break;
            case Job.Paint:
                b.Stamp(o.Target, o.Mark!);
                if (o.Mark!.Shape >= 2) Stamps--;
                break;
            case Job.Undo:
                var panel = b.Parts[o.Target];
                b.Parts[o.Target] = panel with { Marks = [.. panel.Marks.SkipLast(1)] };
                break;
            case Job.Sheet: Stamps += 5; break;
        }
        Cars[car] = b;
        Labor += o.Seconds;
        d.Credits -= o.Price;
        return null;
    }
    public static bool ValidTune(int[]? t) => t?.Length == Dials.Length && t.Select((v, i) => v >= Dials[i].Min && v <= Dials[i].Max).All(x => x);
    public static bool ValidMark(SurfaceMark m) => m is { Color: >= 0 and <= 0xffffff, Shape: >= 0 and <= 5, U: >= 0 and <= 100, V: >= 0 and <= 100, Radius: >= 1 and <= 100, Angle: >= 0 and < 360 };
    private static bool ValidPart(Component p)
    {
        if (!Sockets.Any(s => s.Id == p.Slot) || p.Marks.Count > 64 || !p.Marks.All(ValidMark)) return false;
        if (p.Marks.Count != 0 && !Panels.Contains(p.Slot)) return false;
        if (p.Name == "Factory") return !Mount(p.Slot).Empty && p == new Component(p.Slot, "Factory") { Marks = p.Marks };
        return Catalog.Any(c => c.Slot == p.Slot && c.Name == p.Name && c with { Marks = p.Marks } == p);
    }

    public bool Valid(SaveData d)
    {
        return Stamps >= 0 && Labor >= 0 && Cars.All(k => Supported(k.Key) && d.Owned.GetValueOrDefault(k.Key) != 0 &&
            ValidTune(k.Value.Tune) && k.Value.Parts.All(p => p.Key == p.Value.Slot && ValidPart(p.Value)) && Check(k.Value, CarFit.For(k.Key)!) == null)
            && Bin.All(item => item.Parts().All(ValidPart) && item.Parts().Select(p => p.Slot).Distinct().Count() == item.Children.Count + 1
                && item.Children.All(p => Under(p.Slot, item.Root.Slot) && item.Parts().Any(a => a.Slot == Mount(p.Slot).Parent)));
    }
}
