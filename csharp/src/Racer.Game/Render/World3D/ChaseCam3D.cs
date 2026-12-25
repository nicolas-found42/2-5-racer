using Racer.Core;
using static Racer.Core.Mathx;

namespace Racer.Game.Render.World3D;

public sealed record FollowProfile(double Height = 0, double Distance = 0, double Stiffness = 1,
    double Rotation = 1, double Fov = 46, double Speed = 1)
{
    public FollowProfile Bounded() => new(Clamp(Height, -.5, 1.5), Clamp(Distance, -1.5, 3), Clamp(Stiffness, .5, 2),
        Clamp(Rotation, 0, 1.6), Clamp(Fov, 36, 62), Clamp(Speed, 0, 1.5));
}


/// <summary>
/// Authentic Midnight Club 3 perspective chase camera parameterized directly from mc3.iso
/// (chase1/2/3 offsets, 40->60 deg speed FOV ramp, BlendTime 0.33s elastic yaw spring,
/// DriftDelay 0.30s lateral apex swing, brake dive, nitro surge, driving rumble & wall clamp).
/// Coordinate system: world X/Y = ground plane (7.5 u = 1 m), Z = elevation up.
/// </summary>
public sealed class ChaseCam3D
{
    public FollowProfile Profile { get; set; } = new();
    public double EyeX, EyeY, EyeZ;
    public double LookX, LookY, LookZ;
    public double RightX, RightY, RightZ;
    public double UpX, UpY, UpZ;
    public double FwdX, FwdY, FwdZ;
    public double FovYDeg = 48.0;
    public double TanHalfY, TanHalfX, Aspect = 16.0 / 9.0;
    public const double Near = 4.5, Far = 5200.0;

    // Spring-damper state
    public double Yaw;
    private double _yawVel;
    private double _latOffset;
    private double _distCur = 35.0;
    private double _fovCur = 46.0;
    private double _joltT;
    private double _rumblePhase;
    private double _attractAngle = -0.6;
    private bool _init;

    public void Reset() => _init = false;

    public void Update(WorldData world, Run run, Cam legacyCam, double dt, bool attract, bool snap, int viewW, int viewH)
    {
        Aspect = Math.Max(0.4, (double)viewW / Math.Max(1, viewH));
        var car = run.Car;
        const double U = ForzaPhysics.UnitsPerMeter; // 7.5 u/m

        if (attract)
        {
            // Heroic low-angle Midnight Club showroom street orbit on lit San Diego boulevard;
            // bias look slightly left so the hero car sits cleanly clear of the left-aligned Start menu!
            _attractAngle += dt * 0.22;
            double orbitYaw = car.A + Math.PI + 0.36 * Math.Sin(_attractAngle);
            double dist = 5.35 * U;
            double eyeH = 1.66 * U;
            double lookH = 0.98 * U;
            Yaw = orbitYaw - Math.PI;
            double acy = Math.Cos(Yaw), asy = Math.Sin(Yaw);
            double arx = -asy, ary = acy;
            LookX = car.X + Math.Cos(car.A) * (0.75 * U) - arx * (0.85 * U);
            LookY = car.Y + Math.Sin(car.A) * (0.75 * U) - ary * (0.85 * U);
            LookZ = car.GroundZ + car.Z + lookH;
            EyeX = car.X + Math.Cos(orbitYaw) * dist - arx * (0.45 * U);
            EyeY = car.Y + Math.Sin(orbitYaw) * dist - ary * (0.45 * U);
            EyeZ = Math.Max(car.GroundZ + 0.8 * U, LookZ + (eyeH - lookH));
            FovYDeg = 46.0;
            BuildBasis(legacyCam, car);
            return;
        }

        // Preset selection mapped cleanly onto existing Settings.Cam ("tight" | "chase" | "fixed"),
        // anchored from true world-unit rear-bumper clearance & vehicle height across all 1,262 catalog vehicles!
        double ws = Catalog.WorldScale;
        double halfLenM = (car.Spec.Sx * ws * 0.5) / U;
        double heightM = (car.Spec.Sz * ws) / U;
        double tallExtra = Math.Max(0, heightM - 1.45);
        double hOff = Clamp(heightM - 1.47, -0.45, 1.25);

        double rearGapM = (legacyCam.Tight ? 4.15 : legacyCam.Fixed ? 6.95 : 5.05) + tallExtra * (legacyCam.Tight ? 0.72 : 0.78);
        double baseDistM = halfLenM + rearGapM + Profile.Distance;
        double baseEyeHM = (legacyCam.Tight ? 1.65 : legacyCam.Fixed ? 2.70 : 2.02) + hOff * 0.50 + Profile.Height;
        double baseLookHM = (legacyCam.Tight ? 1.02 : legacyCam.Fixed ? 1.42 : 1.18) + hOff * 0.40;
        double lookAheadM = (legacyCam.Tight ? 2.5 : legacyCam.Fixed ? 3.6 : 3.0) + Math.Max(0, halfLenM - 1.9) * 0.35;

        double speedMps = car.Speed / U;
        double velAng = car.Speed > 22 && car.Vf > -8 ? Math.Atan2(car.Vy, car.Vx) : car.A;
        // Blend between car heading and velocity vector so drifts swing the car visibly across the frame!
        double driftBlend = (.34 + .24 * Math.Max(car.HbFiltered, car.SlideAmt)) * Profile.Rotation;
        double targetYaw = car.A + AngDiff(velAng, car.A) * driftBlend;
        if (car.Vf < -18) targetYaw = car.A; // reversing keeps camera behind tail smoothly

        if (snap || !_init)
        {
            _init = true;
            Yaw = targetYaw;
            _yawVel = 0;
            _latOffset = 0;
            _distCur = baseDistM * U;
            _fovCur = Profile.Fov;
            _joltT = 0;
        }
        else
        {
            // Craft ease exact analytical critically-damped yaw spring (unconditionally stable across 30/60/120/144 Hz!)
            double omega = legacyCam.Tight ? 7.8 : legacyCam.Fixed ? 5.8 : 6.6;
            CraftSpring.Critical(omega * Profile.Stiffness).StepAngle(ref Yaw, ref _yawVel, targetYaw, dt);

            // Clamp total camera lag relative to actual car heading (keeps lively <=32 deg corner flank reveal without runaway lag)
            double maxCarLag = legacyCam.Tight ? 0.42 : 0.56;
            double carLag = AngDiff(car.A, Yaw);
            if (Math.Abs(carLag) > maxCarLag)
            {
                Yaw = car.A - Sign(carLag) * maxCarLag;
                _yawVel *= 0.5;
            }
        }

        // MC3 speed-scaled FOV (44 -> 62 deg over 15 -> 65 m/s) + +7 deg Nitrous surge
        double speedT = Clamp((speedMps - 12.0) / 52.0, 0, 1);
        double targetFov = Math.Min(85, Profile.Fov + (16 * speedT + car.NitroT * 7.5) * Profile.Speed);
        _fovCur += (targetFov - _fovCur) * (snap ? 1 : Math.Min(1, dt * 8.5));
        FovYDeg = _fovCur;

        // MC3 dynamic follow distance: brake dive-in, accel pullback, nitrous kick
        double surgeM = Profile.Speed * (.35 * speedT + Clamp(car.Ax / 12, -.55, .45) + car.NitroT * .72);
        double targetDist = (baseDistM + surgeM) * U;
        double distRate = targetDist > _distCur ? 5.5 : 8.5; // MC3 AppInc vs AppDec asymmetry
        _distCur += (targetDist - _distCur) * (snap ? 1 : Math.Min(1, dt * distRate * Profile.Stiffness));

        // Lateral apex swing (MC3 DriftDelay 0.30s): shift look target into the turn so the inside apex opens up!
        double targetLat = Clamp(car.Steer * .35 + car.W * .55 + car.DriftAngle * 1.15, -1.0, 1.0) * (0.95 * U) * Profile.Rotation * Clamp(speedMps / 16.0, 0, 1);
        _latOffset += (targetLat - _latOffset) * (snap ? 1 : Math.Min(1, dt * 3.4));

        // Driving rumble (MC3 default.camfx) & impact jolt
        _rumblePhase += dt * (42.0 + speedMps * 0.8);
        if (legacyCam.Shake > 0.15) _joltT = Math.Max(_joltT, 0.35);
        _joltT = Math.Max(0, _joltT - dt);
        double rumble = Clamp((speedMps - 28.0) / 55.0, 0, 1) * 0.24 * U * 0.08 + car.NitroT * 0.35;
        double shake = legacyCam.Shake * legacyCam.Shake * 1.4 + (_joltT > 0 ? Math.Sin(_joltT * 38.0) * _joltT * 1.6 : 0);
        double jx = Math.Sin(_rumblePhase * 1.13) * (rumble + shake);
        double jz = Math.Cos(_rumblePhase * 0.87) * (rumble + shake * 0.8);

        double cy = Math.Cos(Yaw), sy = Math.Sin(Yaw);
        double rx = -sy, ry = cy; // camera-right in XY ground plane

        double groundZ = car.GroundZ + car.Z + car.HeaveM * U * .35;
        LookX = car.X + cy * (lookAheadM * U) + rx * (_latOffset * 0.65);
        LookY = car.Y + sy * (lookAheadM * U) + ry * (_latOffset * 0.65);
        LookZ = groundZ + baseLookHM * U + car.SlopePitch * (1.8 * U);

        if (world.SanDiego is { } hills)
        {
            double rise = hills.HeightAt(LookX + cy * 5 * U, LookY + sy * 5 * U) - groundZ;
            LookZ += Clamp(rise * .24, -.3 * U, .5 * U);
        }

        // Compute ideal eye position behind camera yaw (apply rumble in camera-right space, never world-X!)
        double idealX = car.X - cy * _distCur - rx * (_latOffset * 0.35 - jx);
        double idealY = car.Y - sy * _distCur - ry * (_latOffset * 0.35 - jx);

        // MC3 CollideType 1: pull camera forward if a San Diego building stands between car and camera
        if (world.SanDiego is { } sd)
            ClampCameraWalls(sd, car.X, car.Y, ref idealX, ref idealY);

        double eyeGround = world.SanDiego is { } sd0 ? sd0.HeightAt(idealX, idealY) : groundZ;
        double idealZ = Math.Max(eyeGround + 0.85 * U, groundZ + baseEyeHM * U - car.Brk * 0.14 * U + jz);

        EyeX = idealX; EyeY = idealY; EyeZ = idealZ;
        BuildBasis(legacyCam, car);
    }

    private static void ClampCameraWalls(SanDiegoMap sd, double ox, double oy, ref double ex, ref double ey)
    {
        double dx = ex - ox, dy = ey - oy;
        double len = Sim.Hypot(dx, dy);
        if (len < 6) return;
        double bestT = 1.0;
        int gx0 = Math.Clamp((int)Math.Floor((Math.Min(ox, ex) - 10) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
        int gx1 = Math.Clamp((int)Math.Floor((Math.Max(ox, ex) + 10) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
        int gy0 = Math.Clamp((int)Math.Floor((Math.Min(oy, ey) - 10) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
        int gy1 = Math.Clamp((int)Math.Floor((Math.Max(oy, ey) + 10) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
        const double pad = 4.0;
        for (int gy = gy0; gy <= gy1; gy++)
            for (int gx = gx0; gx <= gx1; gx++)
            {
                int cell = gy * sd.SpW + gx;
                for (int j = sd.BldStart[cell]; j < sd.BldStart[cell + 1]; j++)
                {
                    var b = sd.Buildings[sd.BldItems[j]];
                    if (RayBox2D(ox, oy, dx, dy, b.X - b.HalfW - pad, b.X + b.HalfW + pad, b.Y - b.HalfD - pad, b.Y + b.HalfD + pad, out double tHit) && tHit > 0.08 && tHit < bestT)
                        bestT = tHit;
                }
            }
        if (bestT < 1.0)
        {
            double s = Math.Max(0.18, bestT - 0.05);
            ex = ox + dx * s;
            ey = oy + dy * s;
        }
    }

    private static bool RayBox2D(double ox, double oy, double dx, double dy, double minX, double maxX, double minY, double maxY, out double tNear)
    {
        double t0 = 0, t1 = 1;
        if (Math.Abs(dx) < 1e-8) { if (ox < minX || ox > maxX) { tNear = 1; return false; } }
        else
        {
            double inv = 1.0 / dx;
            double a = (minX - ox) * inv, b = (maxX - ox) * inv;
            if (a > b) (a, b) = (b, a);
            t0 = Math.Max(t0, a); t1 = Math.Min(t1, b);
            if (t0 > t1) { tNear = 1; return false; }
        }
        if (Math.Abs(dy) < 1e-8) { if (oy < minY || oy > maxY) { tNear = 1; return false; } }
        else
        {
            double inv = 1.0 / dy;
            double a = (minY - oy) * inv, b = (maxY - oy) * inv;
            if (a > b) (a, b) = (b, a);
            t0 = Math.Max(t0, a); t1 = Math.Min(t1, b);
            if (t0 > t1) { tNear = 1; return false; }
        }
        tNear = t0;
        return true;
    }

    /// <summary>Builds the live camera basis from Eye/Look/FovYDeg/Aspect (shared by ChaseCam3D and headless probes).</summary>
    public void BuildOrientation()
    {
        double fx = LookX - EyeX, fy = LookY - EyeY, fz = LookZ - EyeZ;
        double fl = Math.Sqrt(fx * fx + fy * fy + fz * fz);
        if (fl < 1e-5) { fx = 1; fy = 0; fz = 0; fl = 1; }
        FwdX = fx / fl; FwdY = fy / fl; FwdZ = fz / fl;

        // In 2-5-racer XY ground plane, heading A=0 is +X and +Y is clockwise-right:
        // Right = (-FwdY, FwdX, 0) and Up = Fwd x Right so UpZ > 0.
        double rx = -FwdY, ry = FwdX;
        double rl = Math.Sqrt(rx * rx + ry * ry);
        if (rl < 1e-5) { rx = 0; ry = 1; rl = 1; }
        RightX = rx / rl; RightY = ry / rl; RightZ = 0;

        UpX = FwdY * RightZ - FwdZ * RightY;
        UpY = FwdZ * RightX - FwdX * RightZ;
        UpZ = FwdX * RightY - FwdY * RightX;

        TanHalfY = Math.Tan(FovYDeg * Math.PI / 360.0);
        TanHalfX = TanHalfY * Aspect;
    }

    private void BuildBasis(Cam legacyCam, Car car)
    {
        BuildOrientation();

        // Keep legacy Cam synchronized so Minimap & HUD stay aligned
        legacyCam.Ang = Yaw;
        legacyCam.Phi = -Math.PI / 2 - Yaw;
        legacyCam.X = car.X;
        legacyCam.Y = car.Y;
        legacyCam.Cs = Math.Cos(legacyCam.Phi);
        legacyCam.Sn = Math.Sin(legacyCam.Phi);
    }

    /// <summary>Transform world point (wx, wy, wz) into camera space (cx=right, cy=up, cz=forward depth).</summary>
    public void WorldToCam(double wx, double wy, double wz, out float cx, out float cy, out float cz)
    {
        double dx = wx - EyeX, dy = wy - EyeY, dz = wz - EyeZ;
        cx = (float)(dx * RightX + dy * RightY + dz * RightZ);
        cy = (float)(dx * UpX + dy * UpY + dz * UpZ);
        cz = (float)(dx * FwdX + dy * FwdY + dz * FwdZ);
    }

    /// <summary>Project a world point to screen pixels (sx, sy) and depth cz. Returns false if behind near plane.</summary>
    public bool Project(double wx, double wy, double wz, int screenW, int screenH, out float sx, out float sy, out float cz)
    {
        WorldToCam(wx, wy, wz, out float cx, out float cy, out cz);
        if (cz < (float)Near) { sx = 0; sy = 0; return false; }
        float invZ = 1f / cz;
        float ndcX = cx * invZ / (float)TanHalfX;
        float ndcY = cy * invZ / (float)TanHalfY;
        sx = (ndcX * 0.5f + 0.5f) * screenW;
        sy = (0.5f - ndcY * 0.5f) * screenH;
        return true;
    }
}
