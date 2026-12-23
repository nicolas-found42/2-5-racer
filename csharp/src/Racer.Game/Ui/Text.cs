using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>Bundled families: Saira Extra Condensed (display), Barlow Semi Condensed (UI), and Craft Liberation Mono (telemetry).</summary>
public enum Face { Disp600, Disp800, Disp900, Body500, Body600, Body700, Mono500, Mono700 }

public enum Align { Left, Center, Right }

/// <summary>Menu typography with letter spacing, glyph fallback, and wrapping.</summary>
public static class Text
{
    private static readonly Dictionary<Face, SKTypeface> Faces = [];
    private static readonly Dictionary<(Face, float), SKFont> Fonts = [];
    private static readonly Dictionary<int, SKTypeface?> Fallbacks = [];
    private static readonly SKPaint Ink = new() { IsAntialias = true };

    private static readonly Dictionary<Face, string> Files = new()
    {
        [Face.Disp600] = "sairaextracondensed_SairaExtraCondensed-SemiBold.ttf",
        [Face.Disp800] = "sairaextracondensed_SairaExtraCondensed-ExtraBold.ttf",
        [Face.Disp900] = "sairaextracondensed_SairaExtraCondensed-Black.ttf",
        [Face.Body500] = "barlowsemicondensed_BarlowSemiCondensed-Medium.ttf",
        [Face.Body600] = "barlowsemicondensed_BarlowSemiCondensed-SemiBold.ttf",
        [Face.Body700] = "barlowsemicondensed_BarlowSemiCondensed-Bold.ttf",
        [Face.Mono500] = "LiberationMono-Regular.ttf",
        [Face.Mono700] = "LiberationMono-Bold.ttf",
    };

    public static SKTypeface Typeface(Face f)
    {
        if (Faces.TryGetValue(f, out var t)) return t;
        using var s = typeof(Text).Assembly.GetManifestResourceStream("fonts/" + Files[f])
            ?? throw new FileNotFoundException("missing font " + Files[f]);
        return Faces[f] = SKTypeface.FromStream(s) ?? SKTypeface.Default;
    }

    public static SKFont Font(Face f, float size, float skew = 0)
    {
        if (skew == 0 && Fonts.TryGetValue((f, size), out var hit)) return hit;
        var font = new SKFont(Typeface(f), size) { Edging = SKFontEdging.SubpixelAntialias, Subpixel = true, SkewX = skew };
        if (skew == 0) Fonts[(f, size)] = font;
        return font;
    }

    /// <summary>The glyph's own face, or a system face that has it (arrows, quotes, ellipses).</summary>
    private static SKTypeface PickFace(Face f, int cp)
    {
        var tf = Typeface(f);
        if (cp < 0x80 || tf.ContainsGlyph(cp)) return tf;
        if (!Fallbacks.TryGetValue(cp, out var fb))
            Fallbacks[cp] = fb = SKFontManager.Default.MatchCharacter(cp);
        return fb ?? tf;
    }

    private static List<(SKTypeface Tf, string Run)> Runs(Face f, string s)
    {
        var runs = new List<(SKTypeface, string)>();
        var sb = new System.Text.StringBuilder();
        SKTypeface? cur = null;
        for (int i = 0; i < s.Length; i++)
        {
            int cp = char.ConvertToUtf32(s, i);
            if (char.IsHighSurrogate(s[i])) i++;
            var tf = PickFace(f, cp);
            if (cur != null && !ReferenceEquals(tf, cur)) { runs.Add((cur, sb.ToString())); sb.Clear(); }
            cur = tf; sb.Append(char.ConvertFromUtf32(cp));
        }
        if (cur != null) runs.Add((cur, sb.ToString()));
        return runs;
    }

    private static SKFont RunFont(Face f, SKTypeface tf, float size, float skew)
        => ReferenceEquals(tf, Typeface(f)) ? Font(f, size, skew) : new SKFont(tf, size) { Edging = SKFontEdging.SubpixelAntialias, Subpixel = true, SkewX = skew };

    /// <summary>Width of the text, with `spacing` points after every character.</summary>
    public static float Measure(string s, Face f, float size, float spacing = 0)
    {
        if (s.Length == 0) return 0;
        float w = 0;
        foreach (var (tf, run) in Runs(f, s))
        {
            var font = RunFont(f, tf, size, 0);
            w += spacing == 0 ? font.MeasureText(run) : run.Sum(c => font.MeasureText(c.ToString()) + spacing);
        }
        return w;
    }

    public static void Draw(SKCanvas c, string s, float x, float baseline, Face f, float size, SKColor col, float spacing = 0, Align align = Align.Left, float skew = 0)
    {
        if (s.Length == 0) return;
        float w = align == Align.Left ? 0 : Measure(s, f, size, spacing);
        if (align == Align.Center) x -= (w - (spacing != 0 ? spacing : 0)) / 2; else if (align == Align.Right) x -= w;
        Ink.Color = col;
        foreach (var (tf, run) in Runs(f, s))
        {
            var font = RunFont(f, tf, size, skew);
            if (spacing == 0) { c.DrawText(run, x, baseline, SKTextAlign.Left, font, Ink); x += font.MeasureText(run); continue; }
            foreach (char ch in run)
            {
                string g = ch.ToString();
                c.DrawText(g, x, baseline, SKTextAlign.Left, font, Ink);
                x += font.MeasureText(g) + spacing;
            }
        }
    }

    // Changing readouts keep every digit in a cell as wide as the widest one, so a clock or a speed never shuffles sideways.
    private static float Cell(Face f, float size) => Font(f, size).MeasureText("0123456789".MaxBy(d => Font(f, size).MeasureText(d.ToString())).ToString());

    public static float MeasureFigures(string s, Face f, float size)
        => s.Sum(ch => char.IsAsciiDigit(ch) ? Cell(f, size) : Measure(ch.ToString(), f, size));

    public static void DrawFigures(SKCanvas c, string s, float x, float baseline, Face f, float size, SKColor col, Align align = Align.Left)
    {
        float w = MeasureFigures(s, f, size), cell = Cell(f, size);
        if (align == Align.Center) x -= w / 2; else if (align == Align.Right) x -= w;
        foreach (char ch in s)
        {
            string g = ch.ToString();
            float own = Measure(g, f, size), step = char.IsAsciiDigit(ch) ? cell : own;
            Draw(c, g, x + (step - own) / 2, baseline, f, size, col);
            x += step;
        }
    }

    /// <summary>Baseline that centres capitals and figures on `cy`. Labels in rows and buttons look centred this way; accents do not count.</summary>
    public static float CapBaseline(Face f, float size, float cy) => cy + Font(f, size).Metrics.CapHeight / 2;

    /// <summary>Default line height for the face at this size.</summary>
    public static float LineHeight(Face f, float size)
    {
        var m = Font(f, size).Metrics;
        return m.Descent - m.Ascent + m.Leading;
    }

    /// <summary>The baseline for a line of height `lineH` whose top is at `top`, with extra line spacing split above and below the text.</summary>
    public static float Baseline(Face f, float size, float top, float lineH)
    {
        var m = Font(f, size).Metrics;
        return top + (lineH - (m.Descent - m.Ascent)) / 2 - m.Ascent;
    }

    /// <summary>Baseline that vertically centres the face's ascent+descent on `cy`.</summary>
    public static float BaselineCentered(Face f, float size, float cy)
    {
        var m = Font(f, size).Metrics;
        return cy - (m.Ascent + m.Descent) / 2;
    }

    /// <summary>The text, cut with an ellipsis when it is wider than <paramref name="maxWidth"/>.</summary>
    public static string Fit(string s, Face f, float size, float maxWidth)
    {
        if (Measure(s, f, size) <= maxWidth) return s;
        while (s.Length > 1 && Measure(s + "…", f, size) > maxWidth) s = s[..^1];
        return s.TrimEnd(' ', '(', ',', '-') + "…";
    }

    /// <summary>Greedy word wrap.</summary>
    public static List<string> Wrap(string s, Face f, float size, float maxWidth)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in s.Split(' '))
        {
            string t = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Measure(t, f, size) > maxWidth) { lines.Add(line); line = word; }
            else line = t;
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }
}
