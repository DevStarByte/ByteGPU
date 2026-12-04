using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>
/// Input rows (every combination, or a level's test cases) with the wanted and actual outputs. The row
/// matching the inputs currently toggled on the board is highlighted; failing rows are tinted.
/// </summary>
public sealed class TruthTable : Control
{
    const double RowH = 20, HeaderH = 40, Pad = 10;

    string[] inputs = [], outputs = [];
    bool[][] ins = [], want = [], got = [];
    bool[]? liveInputs;
    /// <summary>No spec to compare against (chip workshop): just inputs and what the board outputs.</summary>
    bool resultsOnly;

    /// <param name="wanted">Expected outputs, or null to show results only.</param>
    public void Set(string[] inputNames, string[] outputNames, bool[][] inRows, bool[][]? wanted, bool[][] actual)
    {
        inputs = inputNames;
        outputs = outputNames;
        ins = inRows;
        resultsOnly = wanted is null;
        want = wanted ?? actual;
        got = actual;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>Rows whose results are shown. Results stay hidden until tests run.</summary>
    public int Revealed
    {
        get => revealed;
        set { revealed = value; InvalidateVisual(); }
    }
    int revealed;

    /// <summary>
    /// Results-only tables (sandbox, workshop): rows whose outputs are shown, for the run through every
    /// input. Everything is shown when no run is going.
    /// </summary>
    public int ResultsUpTo
    {
        get => resultsUpTo;
        set { resultsUpTo = value; InvalidateVisual(); }
    }
    int resultsUpTo = int.MaxValue;

    /// <summary>The inputs toggled on the board; their row is highlighted (if the table has one).</summary>
    public bool[]? LiveInputs
    {
        get => liveInputs;
        set { liveInputs = value; InvalidateVisual(); }
    }

    static readonly Typeface MonoFace = new(Tokens.Mono, FontStyle.Normal, FontWeight.Medium);
    static readonly Typeface UiFace = new(Tokens.Ui);

    static FormattedText Mono(string s, IBrush b, double size = 12) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, MonoFace, size, b);

    static FormattedText Ui(string s, IBrush b) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, UiFace, 11, b);

    static double ColW(string name) => Math.Max(22, name.Length * 6.9 + 12);

    const double Gap = 18, MarkW = 24;

    /// <summary>Width the table needs at full size.</summary>
    public static double NaturalWidth(string[] inputs, string[] outputs, bool resultsOnly = false) =>
        resultsOnly
            ? Pad + inputs.Sum(ColW) + Gap + outputs.Sum(ColW) + Pad
            : Pad + inputs.Sum(ColW) + Gap + 2 * outputs.Sum(ColW) + Gap + MarkW;

    /// <summary>Shrink factor when the table is wider than the space it gets.</summary>
    double Fit(double width) => Math.Min(1, width / NaturalWidth(inputs, outputs, resultsOnly));

    protected override Size MeasureOverride(Size available)
    {
        double w = double.IsInfinity(available.Width) ? 320 : available.Width;
        return new Size(w, (HeaderH + ins.Length * RowH + Pad) * Fit(w));
    }

    enum Col { In, Want, Got }

    public override void Render(DrawingContext ctx)
    {
        if (ins.Length == 0) return;
        double fit = Fit(Bounds.Width);
        using var _ = ctx.PushTransform(Matrix.CreateScale(fit, fit));
        double width = Bounds.Width / fit;

        (string Label, string[] Names, Col Kind)[] groups = resultsOnly
            ? [("Inputs", inputs, Col.In), ("Outputs", outputs, Col.Got)]
            : [("Inputs", inputs, Col.In), ("Wanted", outputs, Col.Want), ("Yours", outputs, Col.Got)];

        // Lay out the columns group by group.
        var cols = new List<(double X, Col Kind, int Index)>();
        var groupStarts = new List<double>();
        double x = Pad;
        foreach (var g in groups)
        {
            if (groupStarts.Count > 0) x += Gap;
            groupStarts.Add(x);
            ctx.DrawText(Ui(Loc.T(g.Label), Tokens.TextMuted), new Point(x, 2));
            for (int i = 0; i < g.Names.Length; i++)
            {
                ctx.DrawText(Mono(g.Names[i], Tokens.TextSecondary, 11), new Point(x, 18));
                cols.Add((x, g.Kind, i));
                x += ColW(g.Names[i]);
            }
        }
        double markX = x + 6;
        int liveRow = liveInputs is { } live ? Array.FindIndex(ins, r => r.AsSpan().SequenceEqual(live)) : -1;
        ctx.FillRectangle(Tokens.BorderDefault, new Rect(0, HeaderH - 3, width, 1));
        var sep = new Pen(Tokens.BorderSubtle, 1);
        foreach (var gx in groupStarts.Skip(1))
            ctx.DrawLine(sep, new Point(gx - Gap / 2, 18), new Point(gx - Gap / 2, HeaderH + ins.Length * RowH));

        for (int r = 0; r < ins.Length; r++)
        {
            double y = HeaderH + r * RowH;
            bool shown = resultsOnly ? r < resultsUpTo : r < revealed;
            bool pass = resultsOnly || !shown || want[r].AsSpan().SequenceEqual(got[r]);
            var row = new Rect(0, y, width, RowH);
            if (r == liveRow)
            {
                ctx.FillRectangle(Tokens.BgSelected, row);
                ctx.FillRectangle(Tokens.Accent, new Rect(0, y, 2, RowH));
            }
            else if (!pass) ctx.FillRectangle(Tokens.DangerMuted, row);

            foreach (var (cx, kind, i) in cols)
            {
                bool value = kind switch { Col.In => ins[r][i], Col.Want => want[r][i], _ => got[r][i] };
                bool isGot = kind == Col.Got;
                if (isGot && !shown)
                {
                    ctx.DrawText(Mono("·", Tokens.TextFaint), new Point(cx, y + 2));
                    continue;
                }
                IBrush b = isGot && !pass ? Tokens.Danger : value ? Tokens.Accent : Tokens.TextFaint;
                ctx.DrawText(Mono(value ? "1" : "0", b), new Point(cx, y + 2));
            }
            if (shown && !resultsOnly)
                ctx.DrawText(Mono(pass ? "✓" : "✗", pass ? Tokens.Accent : Tokens.Danger), new Point(markX, y + 2));
        }
    }
}
