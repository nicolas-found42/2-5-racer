using Racer.Core;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render;

public sealed partial class Renderer
{
    // ----- particles -----
    // kind 0 puff (fades, grows), 1 chip (solid, falls)
    public void SpawnP(int kind, double x, double y, double z, double vx, double vy, double vz, double life, double size, double grow, SKColor col)
    {
        int i = P.N < Particles.Max ? P.N++ : Rng.Next(Particles.Max);
        P.Kind[i] = (byte)kind; P.X[i] = (float)x; P.Y[i] = (float)y; P.Z[i] = (float)z; P.Vx[i] = (float)vx; P.Vy[i] = (float)vy; P.Vz[i] = (float)vz;
        P.Life[i] = (float)life; P.MaxLife[i] = (float)life; P.Size[i] = (float)size; P.Grow[i] = (float)grow; P.Col[i] = col;
    }

    private void CopyParticle(int to, int from)
    {
        P.Kind[to] = P.Kind[from]; P.X[to] = P.X[from]; P.Y[to] = P.Y[from]; P.Z[to] = P.Z[from]; P.Vx[to] = P.Vx[from]; P.Vy[to] = P.Vy[from]; P.Vz[to] = P.Vz[from];
        P.Life[to] = P.Life[from]; P.MaxLife[to] = P.MaxLife[from]; P.Size[to] = P.Size[from]; P.Grow[to] = P.Grow[from]; P.Col[to] = P.Col[from];
    }

    public void StepParticles(double dt)
    {
        for (int i = 0; i < P.N; i++)
        {
            P.Life[i] -= (float)dt;
            if (P.Life[i] <= 0)
            {
                int l = --P.N;
                if (i != l) { CopyParticle(i, l); i--; }
                continue;
            }
            P.X[i] += (float)(P.Vx[i] * dt); P.Y[i] += (float)(P.Vy[i] * dt); P.Z[i] += (float)(P.Vz[i] * dt);
            if (P.Kind[i] == 1)
            {
                P.Vz[i] -= (float)(300 * dt);
                if (P.Z[i] < 0) { P.Z[i] = 0; P.Vz[i] *= -0.3f; P.Vx[i] *= 0.5f; P.Vy[i] *= 0.5f; }
            }
            else { P.Vx[i] *= (float)(1 - 2.2 * dt); P.Vy[i] *= (float)(1 - 2.2 * dt); P.Size[i] += (float)(P.Grow[i] * dt); }
        }
    }

    private readonly Dictionary<(uint, int), SKImage> _puffs = [];
    private SKImage PuffSprite(SKColor col, int r)
    {
        if (_puffs.TryGetValue(((uint)col, r), out var s)) return s;
        int d = r * 2 + 1;
        using var bmp = Pixels.Make(d, d);
        var px = bmp.GetPixelSpan();
        for (int y = 0; y < d; y++)
            for (int x = 0; x < d; x++)
            {
                int dx = x - r, dy = y - r;
                if (dx * dx + dy * dy <= r * r + r * 0.8) Pixels.Put(px, (y * d + x) * 4, col.Red, col.Green, col.Blue, col.Alpha);
            }
        return _puffs[((uint)col, r)] = SKImage.FromBitmap(bmp);
    }

    private void DrawParticles(SKCanvas ctx)
    {
        using var fill = new SKPaint { IsAntialias = false };
        for (int i = 0; i < P.N; i++)
        {
            double sx = ScrX(P.X[i], P.Y[i]), sy = ScrY(P.X[i], P.Y[i]) - P.Z[i];
            if (sx < -12 || sy < -12 || sx > V.W + 12 || sy > V.H + 12) continue;
            double t = P.Life[i] / P.MaxLife[i];
            if (P.Kind[i] == 1)
            {
                fill.Color = P.Col[i];
                int s = ToInt32(P.Size[i]) != 0 ? ToInt32(P.Size[i]) : 1;
                ctx.DrawRect(ToInt32(sx), ToInt32(sy), s, s, fill);
            }
            else if (P.Kind[i] == 2)
            {
                double fade = P.Life[i] / P.MaxLife[i];
                int r = Math.Max(2, Math.Min(10, ToInt32(P.Size[i])));
                EffectFx.Flame(ctx, sx, sy, r * 1.8, (P.Col[i].Red << 16) | (P.Col[i].Green << 8) | P.Col[i].Blue, Math.Min(1, fade * 1.4));
            }
            else
            {
                int r = Math.Max(1, Math.Min(9, ToInt32(P.Size[i])));
                double a = RoundHalfUp(Math.Min(1, t * 1.6) * 5) / 5 * 0.62;
                var sprite = PuffSprite(P.Col[i], r);
                ctx.DrawImage(sprite, ToInt32(sx) - r, ToInt32(sy) - (float)RoundHalfUp(r * 0.8), Pixels.Nearest, Alpha(a));
            }
        }
    }

    // ----- debris (knocked props) -----
    public void StepDebris(double dt)
    {
        for (int i = Debris.Count - 1; i >= 0; i--)
        {
            var d = Debris[i];
            d.Life -= dt; d.X += d.Vx * dt; d.Y += d.Vy * dt; d.Z += d.Vz * dt; d.Vz -= 420 * dt; d.Rot += d.W * dt;
            if (d.Z < 0) { d.Z = 0; d.Vz *= -0.45; d.Vx *= 0.6; d.Vy *= 0.6; d.W *= 0.6; if (Math.Abs(d.Vz) < 20) d.Vz = 0; }
            if (d.Life <= 0) Debris.RemoveAt(i);
        }
    }

    /// <summary>Smoke and skid marks behind a sliding car.</summary>
    public void CarEffects(WorldData world, Run run)
    {
        var car = run.Car;
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        var look = PlayerLook?.Invoke(car.Spec.Id);
        var shade = PlayerShade(car, look);
        var style = Mods.ResolveStyle(look);
        // Stock smoke keeps its old grey; upgraded smoke reads the colour from the shaded car.
        int smokeRgb = shade != null ? shade.Smoke : 0xe2e2e2;
        SKColor smoke = new((byte)((smokeRgb >> 16) & 255), (byte)((smokeRgb >> 8) & 255), (byte)(smokeRgb & 255), 255);
        double ws = Catalog.WorldScale;
        var fit = CarFit.For(car.Spec.Id);
        bool isBike = fit?.IsBike == true || car.Spec.Category == "bike";
        double rearAlong = Math.Clamp(car.Spec.Sx * ws * 0.34, 4.5, 17.5);
        double frontAlong = Math.Clamp(car.Spec.Sx * ws * 0.30, 4.0, 15.5);
        double trackHalf = isBike ? 0.0 : Math.Clamp(car.Spec.Sy * ws * 0.36, 2.5, 8.2);
        double exhaustHalf = isBike ? 0.0 : Math.Clamp(trackHalf * 0.52, 1.4, 4.2);

        bool sliding = car.Slip > 26;
        bool wheelspin = car.Thr > .5 && car.Speed < 100 && run.State != RunState.Count;
        if (sliding && car.Speed > 50 && Rng.NextDouble() < .6)
            SpawnP(0, car.X - ca * rearAlong, car.Y - sa * rearAlong, 2, car.Vx * .2, car.Vy * .2, 10, .5, 2, 6, smoke);
        if ((sliding || wheelspin) && car.Speed > 15 && Rng.NextDouble() < .55)
        {
            double side = isBike ? 0.0 : (Rng.NextDouble() < .5 ? -trackHalf : trackHalf);
            SpawnP(0, car.X - ca * rearAlong - sa * side, car.Y - sa * rearAlong + ca * side, 1, car.Vx * .22 - sa * side * .2, car.Vy * .22 + ca * side * .2, 8, .42, 2, 5, smoke);
        }
        // Exhaust / nitrous flames: short additive bursts on hard throttle at the tail.
        if (style.FlameOption > 0 && style.FlameRgb >= 0 && car.Thr > .55 && run.State != RunState.Count && Rng.NextDouble() < (car.Thr > .9 ? .8 : .45))
        {
            int rgb = style.FlameRgb;
            var col = new SKColor((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
            double side = isBike ? 0.0 : (Rng.NextDouble() < .5 ? -1 : 1) * exhaustHalf;
            double vx = car.Vx * .8 - ca * 8 - sa * side * 2, vy = car.Vy * .8 - sa * 8 + ca * side * 2;
            SpawnP(2, car.X - ca * rearAlong - sa * side, car.Y - sa * rearAlong + ca * side, 3, vx, vy, 6, .14 + Rng.NextDouble() * .08, 2, 5, col);
        }
        if (car.Speed > 15 && (sliding || wheelspin || car.Hb || car.Brk > .5))
        {
            ReadOnlySpan<double> sides = isBike ? [0.0] : [-trackHalf, trackHalf];
            ReadOnlySpan<double> alongs = [-rearAlong, frontAlong];
            foreach (double side in sides)
                foreach (double along in alongs)
                    if (along < 0 || sliding)
                        Ground.Stamp(car.X + ca * along - sa * side, car.Y + sa * along + ca * side, 2, new SKColor(18, 18, 22, Pixels.Clamp8(.35 * 255)));
        }
    }
}
