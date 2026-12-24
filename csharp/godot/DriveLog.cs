using System.IO.Compression;
using System.Text.Json;
using System.Threading.Channels;
using Racer.Core;

namespace RacerGodot;

/// <summary>One directory per run or saved window. Periodic flushes also leave a usable event index on interruption.</summary>
internal sealed class DriveLog : IDisposable
{
    private readonly string _dir;
    private readonly StreamWriter _data, _events;
    private readonly FileStream _file;
    private int _first, _last, _eventsWritten, _absTicks, _tcTicks;
    private double _distance, _speed, _drift, _braking, _lat;
    private bool _failed;
    public bool Interrupted { get; set; }
    public long Bytes => _file.Position + _events.BaseStream.Position;

    public DriveLog(string path, bool compress)
    {
        _dir = path;
        Directory.CreateDirectory(path);
        _file = File.Create(Path.Combine(path, compress ? "telemetry.jsonl.gz" : "telemetry.jsonl"));
        try
        {
            _events = new StreamWriter(Path.Combine(path, "events.jsonl"));
            _data = new StreamWriter(compress ? new GZipStream(_file, CompressionLevel.Fastest) : _file);
        }
        catch { _events?.Dispose(); _file.Dispose(); throw; }
    }

    public void Write(in DriveSample s)
    {
        _failed = true;
        if (_first == 0)
        {
            _first = s.Tick;
            WriteJson("session.json", new
            {
                schema = 1, hz = 120, s.RunId, firstTick = _first, s.CarId, s.PhysicsModel, s.Drive,
                s.Race, s.StockRoam, s.MassKg, s.FrontSpringKNm, s.RearSpringKNm, s.Input.Assist
            });
        }
        _data.WriteLine(JsonSerializer.Serialize(s, DriveTrace.Json));
        _last = s.Tick;
        _distance += s.SpeedKmh / 3.6 * Sim.Dt;
        _speed = Math.Max(_speed, s.SpeedKmh);
        _drift = Math.Max(_drift, Math.Abs(s.DriftDeg));
        _braking = Math.Max(_braking, -s.ForwardG);
        _lat = Math.Max(_lat, Math.Abs(s.RightG));
        if (s.Abs) _absTicks++;
        if (s.Power.TractionCut > 0) _tcTicks++;
        if (s.Events != DriveEvent.None)
        {
            _events.WriteLine(JsonSerializer.Serialize(new
            {
                s.Tick, s.Frame, s.Seconds, s.Events, s.SpeedKmh, s.Gear, s.DriftDeg,
                s.Surface, s.Gates, s.Hits, s.ImpactMps, s.EastM, s.SouthM
            }, DriveTrace.Json));
            _eventsWritten++;
        }
        if (_last % 120 == 0 || s.Events != DriveEvent.None) { _data.Flush(); _events.Flush(); }
        _failed = false;
    }

    private void WriteJson(string name, object value) =>
        File.WriteAllText(Path.Combine(_dir, name), JsonSerializer.Serialize(value, DriveTrace.Json));

    public void Dispose()
    {
        try { _data.Dispose(); }
        finally { _events.Dispose(); }
        if (_first > 0 && !_failed)
            WriteJson("summary.json", new
            {
                interrupted = Interrupted, firstTick = _first, lastTick = _last, samples = _last - _first + 1, events = _eventsWritten,
                distanceM = _distance, topKmh = _speed, maxDriftDeg = _drift, peakBrakingG = _braking, peakLateralG = _lat,
                absSeconds = _absTicks * Sim.Dt, tractionCutSeconds = _tcTicks * Sim.Dt
            });
    }
}

/// <summary>Keep compression and disk access off the driving thread. Never silently drop a section of a drive.</summary>
internal sealed class LabRecorder : IDisposable
{
    private readonly Channel<DriveSample> _queue = Channel.CreateBounded<DriveSample>(2048);
    private readonly Task _worker;
    private string? _error;
    public string? Error => Volatile.Read(ref _error);
    private const long Limit = 512L * 1024 * 1024;

    public LabRecorder(string root)
    {
        string launch = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N")[..6];
        _worker = Task.Run(() => Drain(Path.Combine(root, "sessions", launch)));
    }

    public void Append(in DriveSample sample)
    {
        if (Error == null && !_queue.Writer.TryWrite(sample))
        {
            Interlocked.CompareExchange(ref _error, "Recording stopped. Storage could not keep up.", null);
            _queue.Writer.TryComplete();
        }
    }

    private async Task Drain(string root)
    {
        try
        {
            int run = 0;
            long previous = 0;
            DriveLog? log = null;
            void FinishRun()
            {
                if (log == null) return;
                previous += log.Bytes;
                var finished = log;
                log = null;
                finished.Dispose();
            }
            try
            {
                await foreach (var sample in _queue.Reader.ReadAllAsync())
                {
                    if (sample.Tick == 1)
                    {
                        FinishRun();
                        log = new DriveLog(Path.Combine(root, $"run-{++run:D3}"), true);
                    }
                    log!.Write(sample);
                    if (previous + log.Bytes >= Limit)
                        throw new IOException("Recording reached the 512 MiB launch limit.");
                    if (sample.State == RunState.Done) FinishRun();
                }
            }
            catch
            {
                if (log != null) log.Interrupted = true;
                throw;
            }
            finally
            {
                if (log != null)
                {
                    if (Error != null) log.Interrupted = true;
                    log.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            Interlocked.CompareExchange(ref _error, ex.Message, null);
            _queue.Writer.TryComplete();
        }
    }

    public void Dispose()
    {
        _queue.Writer.TryComplete();
        _worker.GetAwaiter().GetResult();
        if (Error != null) Godot.GD.PrintErr($"Telemetry recording stopped: {Error}");
    }
}
