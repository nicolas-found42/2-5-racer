using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>Route along the current road to a cross street (js/navigation.js). Shops sit halfway along horizontal blocks.</summary>
public static class Navigation
{
    private static double Grid(double v) => Clamp(JsRound(v / Street.Block) * Street.Block, 0, Street.Size);

    public static List<Pt> Route(Car car, Place target)
    {
        double x = Grid(car.X), y = Grid(car.Y);
        bool horizontal = Math.Abs(car.Y - y) <= Math.Abs(car.X - x);
        bool shop = Array.IndexOf(Street.Shops, target) >= 0;
        double tx = shop ? Grid(Clamp(x, target.X - Street.Block / 2.0, target.X + Street.Block / 2.0)) : target.X;
        var bend = horizontal ? new Pt(tx, y) : new Pt(x, target.Y);
        var carPt = new Pt(car.X, car.Y);
        var points = new[] { carPt, bend, new Pt(tx, target.Y), new Pt(target.X, target.Y) };
        if (horizontal && y == target.Y) return [carPt, new Pt(target.X, target.Y)];
        var result = new List<Pt>();
        for (int i = 0; i < points.Length; i++)
            if (i == 0 || i == 3 || Street.Distance(points[i], carPt) > 42) result.Add(points[i]);
        return result;
    }
}
