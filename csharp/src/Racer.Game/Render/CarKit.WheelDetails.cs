using Racer.Core;

namespace Racer.Game.Render;

/// <summary>Wheel details that sit on the rim face: custom lips, rotor faces, centre caps and spinners.</summary>
public static partial class CarKit
{
    private readonly record struct WheelTrim(int Lip, int Cap, int Rotor, int Spinner, int BodyRgb, bool Chrome);

    private static int Pick(CarLook look, string id) => Mods.ById.TryGetValue(id, out var c) ? look[c] : 0;

    private static (int Rgb, int Gloss, double Inner) LipLook(WheelTrim t, int rimRgb)
    {
        switch (t.Lip)
        {
            case 1: return (0x9fa6b0, 145, .92); // polished
            case 2: return (0x939ca8, 155, .92); // chrome
            case 3: return (Shade(t.BodyRgb, .86), 95, .92); // body colour
            case 4: return (0x14161a, 145, .92); // gloss black
            case 5: return (0x25282e, 25, .92);  // matte black
            case 6: return (0x7c6832, 115, .93); // gold
            case 7: return (0x604c35, 105, .93); // bronze
            case 8: return (0x6b2427, 105, .93); // red
            case 9: return (0xa9abaf, 90, .93);  // white
            case 10: return (0x223b6d, 115, .93); // blue
            default: return (t.Chrome ? rimRgb : Shade(rimRgb, 1.10), t.Chrome ? 175 : 124, .90);
        }
    }

    /// <summary>Rotor ring and face pattern, drawn behind the spokes at a depth the gaps expose.</summary>
    private static void Rotor(Corner w, double r, int style)
    {
        int baseRgb = style == 4 ? 0x383e46 : 0x535861;
        int baseGloss = style == 4 ? 55 : 25;
        // Compact darker rotor leaves a dark backdrop behind the spokes so every rim design reads clearly.
        w.Ring(r * .34, r * .68, .12, baseRgb, baseGloss);
        w.Turn(.33 * r, .17, .4 * r, .13, 0x323740, 55);
        w.Turn(.63 * r, .123, .67 * r, .123, 0x808892, 68);
        w.Turn(.67 * r, .123, .7 * r, .08, 0x252930, 50);
        if (style == 0)
        {
            w.Ring(r * .47, r * .49, .13, 0x484f59, 42);
            for (int i = 0; i < 14; i++)
                w.Hole(i * Math.Tau / 14, r * .57, .024 * r, .14, 0x27292e, 5);
            return;
        }
        const int dark = 0x17191d;
        double d = .15;
        switch (style)
        {
            case 1: // slotted: curved grooves across the braking face
                for (int i = 0; i < 8; i++)
                {
                    double a = Math.PI * 2 * i / 8;
                    w.Spoke(a, r * .38, r * .65, .068, .047, d, dark, 10, .18, 2, bevel: false);
                }
                break;
            case 2: // drilled: rings of small holes
                for (int ring = 0; ring < 3; ring++)
                {
                    double rr = r * (.43 + ring * .095);
                    for (int i = 0; i < 8; i++)
                        w.Hole(Math.PI * 2 * i / 8 + ring * .22, rr, r * .042, d, dark, 8);
                }
                break;
            case 3: // cross-drilled: two hole rings plus short slots
                for (int ring = 0; ring < 2; ring++)
                {
                    double rr = r * (.44 + ring * .11);
                    for (int i = 0; i < 9; i++)
                        w.Hole(Math.PI * 2 * i / 9 + ring * .18, rr, r * .040, d, dark, 8);
                }
                for (int i = 0; i < 6; i++)
                    w.Spoke(Math.PI * 2 * i / 6 + .26, r * .40, r * .65, .052, .035, d + .005, 0x30343b, 20, .12, 2, bevel: false);
                break;
            case 4: // carbon-ceramic: dark disc with a bright swept wear band
                w.Ring(r * .42, r * .67, d, 0x69717c, 70);
                w.Ring(r * .54, r * .59, d + .01, 0x282c33, 55);
                for (int i = 0; i < 8; i++)
                    w.Sector(r * .43, r * .53, Math.PI * 2 * i / 8 + .08, Math.PI * 2 * i / 8 + .32, d + .01, 0x343941, 60);
                break;
            case 5: // wave: alternating light and dark outer segments
                for (int i = 0; i < 12; i++)
                {
                    double a = Math.PI * 2 * i / 12;
                    bool hi = i % 2 == 0;
                    w.Sector(r * (hi ? .57 : .52), r * (hi ? .68 : .63), a, a + Math.PI * 2 / 12 - .06, d, hi ? 0x555c65 : 0x2a303a, 55);
                }
                w.Ring(r * .34, r * .48, d, 0x424750, 46);
                break;
        }
    }

    private static void Caliper(Corner w, double r, int rgb)
    {
        // Follow the rotor arc. The casting wraps both faces of the disc
        // and has rolled ends, two piston bosses and a bridge.
        var rings = new List<V3[]>();
        for (int i = 0; i <= 6; i++)
        {
            double a = Math.PI * (.57 + .27 * i / 6);
            double taper = i is 0 or 6 ? .055 : 0;
            double ri = r * (.46 + taper), ro = r * (.747 - taper);
            double d = .15 + w.Flange * (i is 0 or 6 ? .05 : .13);
            rings.Add([w.At(a, ri, .08), w.At(a, ri, d - .04), w.At(a, ri + .035 * r, d),
                w.At(a, ro - .04 * r, d), w.At(a, ro, d - .06), w.At(a, ro, .08)]);
        }
        w.B.With(rgb, () => w.B.Loft(rings, shadow: false, smooth: true), 55);
        foreach (double a in new[] { .64 * Math.PI, .77 * Math.PI })
            w.Hole(a, r * .6, .055 * r, .16 + w.Flange * .13, Shade(rgb, .61), 8);
    }

    private static void Nut(Corner w, double radius, double depth, int rgb, int gloss, int sides = 6)
    {
        var pts = new V3[sides];
        for (int i = 0; i < sides; i++)
        {
            double t = Math.PI * 2 * i / sides + Math.PI / 6;
            pts[i] = w.Local(Math.Cos(t) * radius, depth, Math.Sin(t) * radius);
        }
        w.B.With(rgb, gloss, () => w.B.Poly(pts, w.Out));
    }

    /// <summary>Hub cap; option 0 keeps the stock shaded cap and five lug holes.</summary>
    private static void CenterCap(Corner w, double r, double hub, double spokeDepth, int shade, int rimRgb, int gloss, WheelTrim t)
    {
        double d = spokeDepth + .08;
        const int dark = 0x1a1c20;
        if (t.Cap == 0)
        {
            w.Disc(hub, d, shade, gloss);
            w.Turn(hub * .83, d, hub, d - .055, Shade(rimRgb, 1.36), 120);
            w.Turn(hub * .31, d + .06, hub * .45, d, 0xb2bac3, 125);
            w.Disc(hub * .31, d + .06, dark, 75);
            w.Disc(hub * .18, d + .07, Shade(rimRgb, 1.32), 90);
            for (int i = 0; i < 5; i++)
            {
                double angle = i * Math.Tau / 5 + .3;
                w.Hole(angle, hub * .65, hub * .194, d + .01, 0x0e1014, 8);
                w.Hole(angle, hub * .65, hub * .104, d + .04, 0xcdd2dc, 6);
            }
            return;
        }
        double cap = hub * 1.12;
        int metal = t.Chrome ? 0xe6ebf2 : Shade(rimRgb, 1.18);
        switch (t.Cap)
        {
            case 1: // plain painted cap
                w.Disc(cap, d, Shade(rimRgb, .82), gloss);
                w.Ring(cap * .66, cap * .82, d + .01, Shade(rimRgb, 1.2), gloss);
                break;
            case 2: // star crest
                w.Disc(cap, d, dark, 40);
                for (int i = 0; i < 5; i++)
                    w.Spoke(Math.PI * 2 * i / 5 + Math.PI / 2, cap * .12, cap * .86, cap * .16, cap * .04, d + .015, metal, 130, bevel: false);
                w.Disc(cap * .17, d + .03, 0xf2f3f5, 150);
                break;
            case 3: // hex nut
                w.Disc(cap, d, Shade(rimRgb, .9), gloss);
                Nut(w, cap * .78, d + .015, 0xd0d4da, 130);
                w.Disc(cap * .32, d + .03, 0x555a63, 80);
                break;
            case 4: // race badge
                w.Disc(cap, d, 0xd01f25, 100);
                w.Ring(cap * .60, cap * .82, d + .015, 0xf2f0ea, 100);
                w.Disc(cap * .30, d + .025, 0xf2f0ea, 100);
                break;
            case 5: // carbon cap
                w.Disc(cap, d, 0x272a30, 80);
                for (int i = 0; i < 4; i++)
                    w.Sector(cap * .18, cap * .96, Math.PI * 2 * i / 4 + .15, Math.PI * 2 * i / 4 + .55, d + .015, 0x4a4f58, 95);
                w.Disc(cap * .24, d + .025, 0xb9bec6, 120);
                break;
            case 6: // gold crest
                w.Disc(cap, d, 0xd4a53a, 145);
                w.Ring(cap * .54, cap * .74, d + .015, 0x3a2a10, 75);
                for (int i = 0; i < 4; i++)
                    w.Spoke(Math.PI * 2 * i / 4 + Math.PI / 4, cap * .16, cap * .60, cap * .10, cap * .03, d + .025, 0x3a2a10, 75, bevel: false);
                w.Disc(cap * .22, d + .035, 0xffd978, 155);
                break;
            case 7: // chrome dome
                w.Disc(cap, d, 0xdde2e8, 180);
                w.Disc(cap * .68, d + .02, 0xf4f7fb, 200);
                w.Ring(cap * .34, cap * .42, d + .03, 0x8f96a0, 110);
                break;
        }
    }

    /// <summary>Spinner over the cap; shaped and sized to read from a distance at garage preview resolution.</summary>
    private static void Spinner(Corner w, double hub, double spokeDepth, int rimRgb, WheelTrim t)
    {
        if (t.Spinner == 0) return;
        // Stand the cap proud of the spoke ridges, including at plus-four sizes.
        double cap = hub * 1.25, d = spokeDepth + .24 * w.Flange + .06;
        w.Turn(hub * .82, spokeDepth + .08, hub * .82, d, 0x252a33, 60);
        const int dark = 0x181a1f;
        int metal = t.Chrome ? 0xe6ebf2 : Shade(rimRgb, 1.18);
        switch (t.Spinner)
        {
            case 1: // three-point star spinner
                w.Disc(cap, d, dark, 40);
                for (int i = 0; i < 3; i++)
                    w.Spoke(Math.PI * 2 * i / 3 + .4, cap * .12, cap * .95, .53, .16, d + .02, metal, 135, bevel: false);
                w.Disc(cap * .24, d + .04, 0xf2f3f5, 155);
                break;
            case 2: // turbine spinner
                w.Disc(cap * .88, d, dark, 40);
                for (int i = 0; i < 8; i++)
                    w.Spoke(Math.PI * 2 * i / 8, cap * .30, cap * .90, .31, .092, d + .02, metal, 125, .55, 2, bevel: false);
                w.Disc(cap * .28, d + .04, metal, 145);
                break;
            case 3: // knock-off with three ears
                w.Disc(cap * .82, d, 0x2c2f35, 60);
                Nut(w, cap * .72, d + .02, metal, 125);
                for (int i = 0; i < 3; i++)
                {
                    double a = Math.PI * 2 * i / 3;
                    w.Sector(cap * .78, cap * .98, a - .13, a + .13, d + .03, metal, 125);
                }
                w.Disc(cap * .30, d + .04, dark, 40);
                break;
            case 4: // aero disc spinner
                w.Turn(cap * .82, d, cap * 1.05, d - .08, 0x6b747e, 135);
                w.Turn(cap * .38, d + .03, cap * .82, d, 0x999fa7, 115);
                w.Turn(cap * .26, d + .07, cap * .38, d + .03, 0xcdd4d9, 160);
                w.Disc(cap * .26, d + .07, dark, 60);
                for (int i = 0; i < 5; i++)
                    w.Hole(Math.PI * 2 * i / 5, cap * .60, cap * .055, d + .035, 0x3a3f48, 8);
                break;
        }
    }
}
