using System.Globalization;
using System.Text;
using Racer.Core;

namespace Racer.Game.Platform.Playtest;

/// <summary>Writes one CSV row per 60 Hz display frame. tools/playtest.py loads the rows into SQLite and deletes the file.</summary>
public sealed class Telemetry : IDisposable
{
    /// <summary>What only a drive in the city has. Sound: dBFS, Hz, Hz, 0-2. Eye: percent of the car hidden, contrast 0-1, next bit of road in view 0/1, percent of the picture shimmering, percent of the picture the car fills.</summary>
    public static readonly string[] SceneColumns =
    [
        "gap_rl_cm", "gap_rr_cm", "gap_fl_cm", "gap_fr_cm", "gap_nose_cm", "gap_tail_cm",
        "cam_lag_deg", "cam_fov_deg", "cam_dist_m", "cam_pitch_deg", "cam_z_m", "car_z_m", "road_flow_hps", "past_edge_m", "off_line_m", "progress_m", "smoke",
        "snd_db", "snd_bright_hz", "snd_note_hz", "snd_click",
        "eye_hidden_pct", "eye_contrast", "eye_road_ahead", "eye_shimmer_pct", "eye_car_pct",
    ];
    public const int SoundAt = 17;

    /// <summary>Column order of the CSV. Distances are metres, angles degrees, tyre gaps centimetres (negative means below the drawn road).</summary>
    public static readonly string[] Columns =
    [
        "t", "x_m", "y_m", "speed_mps", "vf_mps", "vl_mps", "heading_deg", "yaw_rate_dps", "slip_angle_deg", "ax_g", "ay_g",
        "in_steer", "in_thr", "in_brk", "in_hb", "steer_deg", "wheel_steer_deg", "thr", "brk", "gear", "rpm",
        "slip_rl", "slip_rr", "slip_fl", "slip_fr", "spin_rl", "spin_rr", "spin_fl", "spin_fr",
        "pitch_deg", "roll_deg", "slope_pitch_deg", "slope_roll_deg", "surface", "hits",
        .. SceneColumns,
    ];

    private readonly StreamWriter _w;
    private readonly StringBuilder _b = new();

    public Telemetry(string path)
    {
        _w = new StreamWriter(path);
        _w.WriteLine("scenario," + string.Join(',', Columns));
    }

    public void Row(string scenario, double t, Car c, Input inp, int surface, int hits, double[]? scene = null)
    {
        const double U = ForzaPhysics.UnitsPerMeter, D = 180 / Math.PI, G = ForzaPhysics.Gravity;
        double slip = c.Speed > 7.5 ? Math.Atan2(c.Vl, c.Vf) * D : 0;
        _b.Clear(); _b.Append(scenario);
        N(t); N(c.X / U); N(c.Y / U); N(c.Speed / U); N(c.Vf / U); N(c.Vl / U); N(c.A * D); N(c.W * D); N(slip); N(c.Ax / G); N(c.Ay / G);
        N(inp.Steer); N(inp.Thr); N(inp.Brk); N(inp.Hb ? 1 : 0); N(c.SteerAngle * D); N(c.WheelSteer * D); N(c.Thr); N(c.Brk); N(c.Gear); N(c.EngineRpm);
        foreach (double s in c.WheelSlip) N(s);
        foreach (double o in c.WheelOmega) N(o);
        N(c.Pitch * D); N(c.Roll * D); N(c.SlopePitch * D); N(c.SlopeRoll * D); N(surface); N(hits);
        if (scene != null) foreach (double v in scene) N(v);
        else _b.Append(',', SceneColumns.Length);
        _w.WriteLine(_b);
    }

    private void N(double v)
    {
        _b.Append(',');
        if (double.IsFinite(v)) _b.Append(v.ToString("0.####", CultureInfo.InvariantCulture));
    }

    public void Dispose() => _w.Dispose();
}
