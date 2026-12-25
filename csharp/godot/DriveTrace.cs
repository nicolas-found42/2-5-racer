using System.Text.Json;
using System.Text.Json.Serialization;
using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

[Flags]
internal enum DriveEvent
{
    None = 0, Start = 1, Go = 2, Shift = 4, Handbrake = 8, Release = 16, Abs = 32, Impact = 64,
    Gate = 128, Finish = 256, Surface = 512, Nitro = 1024, Recover = 2048, Brake = 4096, Slide = 8192, Reverse = 16384, Marker = 32768
}

internal readonly record struct DriverDemand(SteerAssist Assist, double Steer, double Throttle, double Brake, bool Handbrake, bool Nitro);

internal readonly record struct LabFrame(
    double? IntervalMs, double SimulationMs, double TimeScale, float Hour, string Weather, float Exposure,
    bool HighQuality, bool FreeCamera, int DrawCalls, int Objects, double VideoMiB);

/// <summary>A value snapshot, including four independent wheel readings rather than references to the live arrays.</summary>
internal struct DriveSample
{
    public int Tick, Frame;
    [JsonIgnore] public ReplayFrame Scene;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Comparison? Trial;
    [JsonIgnore] public Guid RunId;
    public double Seconds, RunSeconds, CountdownS;
    public string CarId, PhysicsModel, Race;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LabFrame? Lab;
    public RunState State;
    public bool StockRoam, Solved;
    public DriveEvent Events;
    public SanDiegoSurface Surface;
    public int Hits, Gates, GateCount;
    public EventMode? Mode;
    public double DriftPoints, ComboSeconds, HeaveMm, KerbHit;
    public double? LastSplitS;
    public int? Position;
    public double? NextGateM;
    public double EastM, SouthM, HeadingDeg, SpeedKmh, ForwardMps, RightMps, ForwardG, RightG;
    public double YawDegS, DriftDeg, PitchDeg, RollDeg, SteerDeg, VisualSteerDeg, GradeDeg, BankDeg;
    public double EngineRpm, RedlineRpm, ShiftCutMs, ClutchOutMs, NitroFraction, ImpactMps;
    public int Gear;
    public bool NitroOn;
    public ForzaDrive Drive;
    public double MassKg, FrontSpringKNm, RearSpringKNm;
    public DriverDemand Input;
    public PowerReading Power;
    public ChassisReading Chassis;
    public ContactReading? Contact;
    public WheelReading FL, FR, RL, RR;

    [JsonIgnore] public readonly bool Abs => FL.AbsMs > 0 || FR.AbsMs > 0 || RL.AbsMs > 0 || RR.AbsMs > 0;
    [JsonIgnore] public readonly double PeakSlip => Math.Max(Math.Max(FL.NormalizedSlip, FR.NormalizedSlip), Math.Max(RL.NormalizedSlip, RR.NormalizedSlip));

    internal static DriveSample Read(Run run, Racer.Core.Input input, int tick, int frame)
    {
        const double u = ForzaPhysics.UnitsPerMeter, deg = 180 / Math.PI;
        var c = run.Car;
        var s = run.Sensors!;
        var fm = ForzaPhysics.For(c.Spec);
        bool race = run.Event != null;
        return new DriveSample
        {
            Tick = tick, Frame = frame, Seconds = tick * Sim.Dt, RunSeconds = run.T, CountdownS = Math.Max(0, run.Count),
            CarId = c.Spec.Id, PhysicsModel = fm.Media, Race = run.Event?.Name ?? "", State = run.State, StockRoam = run.FreeRoam,
            Solved = c.WheelsInitialized, Hits = run.Hits, ImpactMps = s.Contact?.NormalMps ?? 0, Contact = s.Contact, Chassis = s.Chassis,
            Gates = run.Gate, GateCount = run.Event?.Gates?.Length ?? 0,
            Mode = run.Event?.Mode, DriftPoints = run.Points, ComboSeconds = run.Combo,
            LastSplitS = run.Splits.Count > 0 ? run.Splits[^1] : null, HeaveMm = c.HeaveM * 1000, KerbHit = c.KerbHit,
            Position = !race || run.Rivals.Count == 0 ? null : run.State == RunState.Done ? 1 + run.Rivals.Count(r => r.Finished) : Street.Position(run),
            NextGateM = race && run.State != RunState.Done ? Street.Distance(c, run.Target) / u : null,
            Surface = run.World.SanDiego!.SurfaceAt(c.X, c.Y),
            EastM = c.X / u, SouthM = c.Y / u, HeadingDeg = (c.A * deg % 360 + 360) % 360,
            SpeedKmh = c.Speed * 3.6 / u, ForwardMps = c.Vf / u, RightMps = c.Vl / u,
            ForwardG = c.Ax / ForzaPhysics.Gravity, RightG = c.Ay / ForzaPhysics.Gravity,
            YawDegS = c.W * deg, DriftDeg = c.DriftAngle * deg, PitchDeg = c.Pitch * deg, RollDeg = c.Roll * deg,
            SteerDeg = c.SteerAngle * deg, VisualSteerDeg = c.WheelSteer * deg, GradeDeg = c.SlopePitch * deg, BankDeg = c.SlopeRoll * deg,
            EngineRpm = c.EngineRpm, RedlineRpm = fm.EffectiveRedlineRpm(c.NitroOn), Gear = c.Gear, Drive = fm.Drive,
            ShiftCutMs = c.ShiftCutT * 1000, ClutchOutMs = c.ClutchOutT * 1000, NitroFraction = c.Nitro, NitroOn = c.NitroOn,
            MassKg = fm.MassKg, FrontSpringKNm = fm.SpringFrontKNm * c.Setup.Spring, RearSpringKNm = fm.SpringRearKNm * c.Setup.Spring,
            Input = new(input.Assist, input.Steer, input.Thr, input.Brk, input.Hb, input.Nitro),
            Power = s.Power, FL = s.Wheels[2], FR = s.Wheels[3], RL = s.Wheels[0], RR = s.Wheels[1]
        };
    }

    internal readonly DriveEvent Changes(in DriveSample last)
    {
        var e = DriveEvent.None;
        if (State == RunState.Run && last.State == RunState.Count) e |= DriveEvent.Go;
        if (Hits > last.Hits) e |= DriveEvent.Impact;
        if (Gear != last.Gear) e |= DriveEvent.Shift;
        if (Power.Reverse && !last.Power.Reverse) e |= DriveEvent.Reverse;
        if (Input.Handbrake != last.Input.Handbrake) e |= Input.Handbrake ? DriveEvent.Handbrake : DriveEvent.Release;
        if (Power.Brake > 0 && last.Power.Brake == 0) e |= DriveEvent.Brake;
        if (Abs && !last.Abs) e |= DriveEvent.Abs;
        if (NitroOn && !last.NitroOn) e |= DriveEvent.Nitro;
        if (Gates > last.Gates) e |= DriveEvent.Gate;
        if (State == RunState.Done) e |= DriveEvent.Finish;
        if (Surface != last.Surface) e |= DriveEvent.Surface;
        if (Math.Abs(DriftDeg) >= 12 && Math.Abs(last.DriftDeg) < 12) e |= DriveEvent.Slide;
        return e;
    }
}

/// <summary>One bounded, tick-indexed history per drive. Scripted exports drain each frame outside StepGame.</summary>
internal sealed class DriveTrace : IDisposable
{
    internal static readonly JsonSerializerOptions Json = new()
    {
        IncludeFields = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };
    internal const int Capacity = 30 * 120;
    private readonly DriveSample[] _history = new DriveSample[Capacity];
    private readonly DriveLog? _writer;
    private LabRecorder? _recorder;
    private bool _mark;
    public readonly TrialPair Trials = new();
    public bool LogFailed => _recorder?.Error != null;
    public void StartRecording(string root) => _recorder = new LabRecorder(root);
    public void Mark() => _mark = true;
    private Run? _run;
    private Guid _runId;
    private int _frame, _processed;
    public int Last { get; private set; }
    public int First => Math.Max(1, Last - Capacity + 1);

    public DriveTrace(GameApp app, string? path = null)
    {
        if (path != null) _writer = new DriveLog(path, false);
        app.StepRecorded = Record;
        if (path == null) app.BeforeStep = Trials.Step;
    }

    public ref readonly DriveSample At(int tick)
    {
        if (tick < First || tick > Last) throw new ArgumentOutOfRangeException(nameof(tick));
        return ref _history[tick % Capacity];
    }

    private void BeginRun(Run run)
    {
        if (_run == run) return;
        _run = run;
        _runId = Guid.NewGuid();
        Last = _frame = _processed = 0;
    }

    private void Record(Run run, Racer.Core.Input input)
    {
        BeginRun(run);
        int tick = Last + 1;
        ref var sample = ref _history[tick % Capacity];
        sample = DriveSample.Read(run, input, tick, _frame + 1);
        sample.RunId = _runId;
        if (_recorder != null)
        {
            sample.Scene = ReplayFrame.Capture(run, Trials.Other);
            sample.Trial = Trials.Compare(run.Car);
        }
        sample.Events = Last == 0 ? DriveEvent.Start : sample.Changes(At(Last));
        if (run.Sensors!.Recovered)
        {
            sample.Events |= DriveEvent.Recover;
            run.Sensors.Recovered = false;
        }
        if (_mark) { sample.Events |= DriveEvent.Marker; _mark = false; }
        Last = tick;
    }

    public void EndFrame(Run run, LabFrame? context)
    {
        // At 0.1× speed multiple rendered frames may precede the first step of a new drive.
        BeginRun(run);
        _frame++;
        while (_processed < Last)
        {
            int tick = ++_processed;
            ref var sample = ref _history[tick % Capacity];
            sample.Lab = context;
            _writer?.Write(sample);
            _recorder?.Append(sample);
        }
    }

    public string Export(string root, int selected)
    {
        string path = Path.Combine(root, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(path);
        using var writer = new DriveLog(path, false);
        for (int i = First; i <= Last; i++) writer.Write(At(i));
        File.WriteAllText(Path.Combine(path, "snapshot.json"), JsonSerializer.Serialize(At(selected), Json));
        return path;
    }

    public void Dispose()
    {
        _writer?.Dispose();
        _recorder?.Dispose();
    }
}
