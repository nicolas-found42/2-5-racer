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
            case 1: return (0xdde2e8, 175, .83); // polished
            case 2: return (0xc9d2dc, 200, .82); // chrome
            case 3: return (t.BodyRgb, 95, .82); // body colour
            case 4: return (0x121418, 160, .82); // gloss black
            case 5: return (0x26292e, 25, .83);  // matte black
            case 6: return (0xd4a53a, 150, .82); // gold
            case 7: return (0x9a6a3a, 140, .82); // bronze
            case 8: return (0xd01f25, 140, .83); // red
            case 9: return (0xf2f3f5, 120, .83); // white
            case 10: return (0x1f5bd6, 150, .83); // blue
            default: return (t.Chrome ? rimRgb : Shade(rimRgb, 1.08), t.Chrome ? 160 : 70, .88);
        }
    }

    /// <summary>Rotor ring and face pattern, drawn behind the spokes at a depth the gaps expose.</summary>
    private static void Rotor(Corner w, double r, int style)
    {
        int baseRgb = style == 4 ? 0x555a63 : 0x7c8088;
        int baseGloss = style == 4 ? 95 : 40;
        w.Ring(r * .32, r * .80, .12, baseRgb, baseGloss);
        if (style == 0) return;
        const int dark = 0x17191d;
        double d = .15;
        switch (style)
        {
            case 1: // slotted: curved grooves across the braking face
                for (int i = 0; i < 10; i++)
                {
                    double a = Math.PI * 2 * i / 10;
                    w.Spoke(a, r * .38, r * .77, r * .022, r * .016, d, dark, 10, .20, 2);
                }
                break;
            case 2: // drilled: rings of small holes
                for (int ring = 0; ring < 3; ring++)
                {
                    double rr = r * (.46 + ring * .14);
                    for (int i = 0; i < 8; i++)
                        w.Hole(Math.PI * 2 * i / 8 + ring * .22, rr, r * .042, d, dark, 8);
                }
                break;
            case 3: // cross-drilled: two hole rings plus short slots
                for (int ring = 0; ring < 2; ring++)
                {
                    double rr = r * (.47 + ring * .17);
                    for (int i = 0; i < 9; i++)
                        w.Hole(Math.PI * 2 * i / 9 + ring * .18, rr, r * .038, d, dark, 8);
                }
                for (int i = 0; i < 6; i++)
                    w.Spoke(Math.PI * 2 * i / 6 + .26, r * .40, r * .74, r * .016, r * .012, d + .005, 0x30343b, 20, .12, 2);
                break;
            case 4: // carbon-ceramic: dark disc with a bright swept wear band
                w.Ring(r * .42, r * .76, d, 0x7f8792, 80);
                w.Ring(r * .58, r * .63, d + .01, 0x30343b, 55);
                for (int i = 0; i < 8; i++)
                    w.Sector(r * .44, r * .57, Math.PI * 2 * i / 8 + .08, Math.PI * 2 * i / 8 + .32, d + .01, 0x3c414a, 60);
                break;
            case 5: // wave: alternating light and dark outer segments
                for (int i = 0; i < 12; i++)
                {
                    double a = Math.PI * 2 * i / 12;
                    bool hi = i % 2 == 0;
                    w.Sector(r * (hi ? .64 : .59), r * (hi ? .78 : .71), a, a + Math.PI * 2 / 12 - .06, d, hi ? 0xa8b0ba : 0x4a4e56, 55);
                }
                w.Ring(r * .34, r * .56, d, 0x8f96a0, 50);
                break;
        }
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
            for (int i = 0; i < 5; i++) w.Hole(Math.PI * 2 * i / 5 + .3, hub * .62, hub * .12, spokeDepth + .1, dark);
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
                    w.Spoke(Math.PI * 2 * i / 5 + Math.PI / 2, cap * .12, cap * .86, cap * .16, cap * .04, d + .015, metal, 130);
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
                    w.Spoke(Math.PI * 2 * i / 4 + Math.PI / 4, cap * .16, cap * .60, cap * .10, cap * .03, d + .025, 0x3a2a10, 75);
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
    private static void Spinner(Corner w, double r, double hub, double spokeDepth, int rimRgb, WheelTrim t)
    {
        if (t.Spinner == 0) return;
        double cap = hub * 1.48, d = spokeDepth + .12;
        const int dark = 0x181a1f;
        int metal = t.Chrome ? 0xe6ebf2 : Shade(rimRgb, 1.18);
        switch (t.Spinner)
        {
            case 1: // three-point star spinner
                w.Disc(cap, d, dark, 40);
                for (int i = 0; i < 3; i++)
                    w.Spoke(Math.PI * 2 * i / 3 + .4, cap * .12, cap * .95, cap * .18, cap * .05, d + .02, metal, 135);
                w.Disc(cap * .24, d + .04, 0xf2f3f5, 155);
                break;
            case 2: // turbine spinner
                w.Disc(cap * .88, d, dark, 40);
                for (int i = 0; i < 8; i++)
                    w.Spoke(Math.PI * 2 * i / 8, cap * .30, cap * .90, cap * .11, cap * .03, d + .02, metal, 125, .55, 2);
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
                w.Disc(cap * 1.05, d, 0xc8ced6, 175);
                w.Ring(cap * .72, cap * .82, d + .02, 0x5c626c, 95);
                w.Disc(cap * .42, d + .03, 0xe8edf2, 175);
                for (int i = 0; i < 5; i++)
                    w.Hole(Math.PI * 2 * i / 5, cap * .60, cap * .055, d + .035, 0x3a3f48, 8);
                break;
        }
        _ = r;
    }
}
