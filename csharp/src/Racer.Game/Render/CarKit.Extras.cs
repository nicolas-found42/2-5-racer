using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Fender flares, roof add-ons, canards and exhaust tips, each sized from the car's measurements.</summary>
    private static void Extras(Builder b, CarFit fit, CarLook look, int color)
    {
        int fenders = look["fenders"], roof = look["roof"], canards = look["canards"], exhaust = look["exhaust"];
        if (look.Build is { } sheet)
        {
            if (sheet.At("roof") == null) roof = 0;
            if (sheet.At("front") == null) canards = 0;
            if (sheet.At("exhaust") == null) exhaust = 0;
            else if (exhaust == 0 && sheet.At("muffler") is { Color: > 0 } muffler)
                exhaust = muffler.Name == "Sport" ? 1 : 2;
        }
        if (fenders > 0 && fit.HasWheels) Fenders(b, fit, fenders, Stance.For(fit, look));
        if (roof > 0) RoofKit(b, fit, roof);
        if (canards > 0) CanardKit(b, fit, canards);
        if (exhaust > 0) ExhaustKit(b, fit, exhaust);
    }

    /// <summary>Overall size factor for small add-ons: 1 for a typical 4.4 m car, smaller for kei cars, larger for big trucks.</summary>
    private static double Scale(CarFit f) => Clamp(f.L / 160.0, 0.66, 1.15);

    /// <summary>Draws in the kit colour with the builder's own flags, so body-coloured panels repaint with the body.</summary>
    private static void Painted(Builder b, int gloss, Action draw) => b.With(b.Rgb, draw, gloss);

    /// <summary>Draws a detail (hole, bolt, rubber, lamp, chrome) in a fixed colour that the paint shop never touches.</summary>
    private static void Detail(Builder b, int rgb, int gloss, Action draw) => b.With(rgb, draw, gloss, 0);

    /// <summary>
    /// Where roof parts mount. Closed cars: the roof plateau from <see cref="Rear"/> (trailing edge) to <see cref="Front"/>
    /// (windscreen header), <see cref="Half"/> wide. Open cars have no roof: <see cref="Open"/> is set and parts mount on a
    /// roll hoop at <see cref="HoopX"/> whose top bar is at <see cref="HoopZ"/>, its feet on the shoulders at <see cref="HoopHalf"/>.
    /// </summary>
    private readonly record struct RoofMount(double Rear, double Front, double Half, double Peak, bool Open, double HoopX, double HoopZ, double HoopHalf);

    private static RoofMount RoofOf(CarFit f)
    {
        double L = Math.Max(20, f.X1 - f.X0), yc = f.Yc;
        double Avg(double x) => (f.TopAt(x, yc) + f.TopAt(x, yc + 0.22 * f.Hw) + f.TopAt(x, yc + 0.44 * f.Hw)) / 3;
        // The roof peak lies in the middle of the car; tail wings and nose scoops are ignored.
        double pkX = f.X0 + 0.2 * L, peak = double.MinValue;
        for (double x = f.X0 + 0.2 * L; x <= f.X1 - 0.25 * L; x += 1)
        {
            double z = f.TopAt(x, yc);
            if (z > peak) { peak = z; pkX = x; }
        }
        (double A, double B) Plateau(double drop)
        {
            double th = peak - drop, a = pkX, bx = pkX;
            while (a > f.X0 + 1 && f.TopAt(a - 1, yc) >= th) a -= 1;
            while (bx < f.X1 - 1 && f.TopAt(bx + 1, yc) >= th) bx += 1;
            return (a, bx);
        }
        var (wa, _) = Plateau(Math.Max(2.5, 0.1 * peak));
        // Open cars: right behind the windscreen header the cockpit drops far below it. Only scan
        // inside the car: closed hatchbacks/vans whose roof reaches the tail have wa near x0 and
        // previously sampled past the tail, clamping to tail height and falsely reading as open.
        double low = double.MaxValue, lowX = wa;
        double scanFrom = Math.Max(f.X0 + 1, wa - 0.12 * L);
        for (double x = scanFrom; x <= wa; x += 1)
        {
            double z = Avg(x);
            if (z < low) { low = z; lowX = x; }
        }
        bool open = !f.IsPickup && wa >= f.X0 + 0.24 * L && (peak - low) / Math.Max(1, peak) >= 0.42;
        var (ra, rb) = Plateau(Math.Max(1.5, 0.05 * peak));
        if (rb - ra < 6) { double m = (ra + rb) * 0.5; ra = m - 3; rb = m + 3; }
        double xm = (ra + rb) * 0.5, zc = f.TopAt(xm, yc), half = 0.3 * f.Hw;
        for (double y = 0.3 * f.Hw; y <= 0.84 * f.Hw; y += 0.5)
            if (f.TopAt(xm, yc + y) >= zc - Math.Max(2.0, 0.05 * peak) && f.TopAt(xm, yc - y) >= zc - Math.Max(2.0, 0.05 * peak)) half = y;
        half = Clamp(half, 0.3 * f.Hw, 0.74 * f.Hw);
        if (!open) return new RoofMount(ra, rb, half, peak, false, 0, 0, 0);

        // Roll hoop just behind the seats: past the lowest point of the cockpit, where the deck climbs back up.
        double seatX = lowX, seat = low;
        for (double x = wa - 0.4 * L; x <= wa - 0.04 * L; x += 1)
        {
            double z = Avg(x);
            if (z < seat) { seat = z; seatX = x; }
        }
        double hoopX = seatX - 0.08 * L;
        for (double x = seatX; x >= Math.Max(f.X0 + 0.12 * L, seatX - 0.3 * L); x -= 1)
            if (Avg(x) >= seat + 0.55 * (peak - seat)) { hoopX = x + 1.5; break; }
        hoopX = Clamp(hoopX, f.X0 + 0.14 * L, wa - 0.12 * L);
        double hoopHalf = Math.Min(0.8 * f.Hw, f.Hw - 2.5);
        double hoopZ = Math.Max(peak + 1.2, Math.Max(f.TopAt(hoopX, yc), f.TopAt(hoopX, yc + 0.44 * f.Hw)) + 6);
        hoopZ = Math.Min(hoopZ, f.H + 6);
        return new RoofMount(ra, rb, half, peak, true, hoopX, hoopZ, hoopHalf);
    }
}
