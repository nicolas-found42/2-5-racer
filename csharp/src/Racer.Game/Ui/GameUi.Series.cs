using Racer.Core;
using Racer.Game.Render;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private static string Objective(Place stage) => stage.Mode switch
    {
        EventMode.TimeTrial => $"Finish in {FmtTime(stage.Goal)} or less",
        EventMode.Drift => $"Score {stage.Goal} drift points",
        _ => "Finish first"
    };

    private void DrawSeries()
    {
        var p = _p;
        int wins = Street.SeriesWins(D);
        float y = Panel("Challenge series", $"San Diego    /    {wins} of 3 paints unlocked", Unit.Wide);
        var stages = Street.Challenges;
        for (int i = 0; i < stages.Length; i++, y += 116)
        {
            var ev = stages[i];
            bool open = Street.Unlocked(D, ev), won = Street.Won(D, ev);
            var row = RowAt(y, Unit.Wide, 108);
            string key = i.ToString();
            var (ink, soft) = p.RowFill(row, p.Focused("challenge", key), false, open);
            var paint = Catalog.ById[D.Car].Paints[ev.RewardPaint];
            p.Box(SkiaSharp.SKRect.Create(row.Left, y, 6, row.Height), Pixels.Color(paint.Body));
            p.Label($"{i + 1:00}    {ev.Name}", row.Left + 22, y + 32, Face.Body700, Unit.Lead, ink);
            p.Label(Cash(ev.Prize), row.Right - 20, y + 32, Face.Body700, Unit.Lead, ink, Align.Right);
            string task = open ? Objective(ev) : $"Win {stages[i - 1].Name} to open";
            p.Label(task, row.Left + 22, y + 60, Face.Body600, Unit.Body, ink);
            p.Label($"{paint.Name} paint" + (won ? "   ✓" : ""), row.Right - 20, y + 60, Face.Body600, Unit.Body, soft, Align.Right);
            string record = ev.Mode == EventMode.Drift ? "Slide above 10° at over 22 km/h. Hold a clean slide for a multiplier."
                : $"{ev.Gates!.Length} gates    /    {(ev.Mode == EventMode.Sprint ? "Two rivals" : "Solo run")}";
            if (D.Street.TryGetValue(ev.Id, out var best))
                record = ev.Mode == EventMode.Drift ? $"Best score    {best.Score} pts" : $"Best time    {FmtTime(best.Time)}";
            p.Label(record, row.Left + 22, y + 88, Face.Body500, Unit.Small + 1, soft);
            if (open) p.AddHit(row, "challenge", key, true);
        }
        p.Label("Win each event to unlock a new color for every car in your garage.", Unit.Edge, y + 28, Face.Body600, Unit.Body, Col.Dim);
        p.DefaultFocusOn("challenge", Math.Min(wins, stages.Length - 1).ToString());
        bool results = Run?.Event != null;
        Foot(Hint(Cue.Select, "Start event", "focus"), Hint(Cue.Back, results ? "Back to the road" : "Map", results ? "quit" : "series-back"));
    }
}
