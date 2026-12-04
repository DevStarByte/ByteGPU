using System.Globalization;
using Avalonia;
using Avalonia.Media;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>
/// Schematic symbols: ANSI/IEEE distinctive shapes for the gates (AND, NAND, OR, NOR, XOR, XNOR, NOT),
/// IEC block symbols for composite chips (Σ adders, = comparator, MUX trapezoid) and a
/// rendered 8x8 preview for shader chips.
/// </summary>
public static class Symbols
{
    const double Bubble = 3.5;

    /// <summary>Natural size of a part's symbol in board units.</summary>
    public static Size BoxSize(string type) => type switch
    {
        "NOT" => new Size(36, 26),
        "NAND" or "AND" or "OR" or "NOR" or "XOR" or "XNOR" => new Size(46, 40),
        _ => new Size(40, 40),
    };

    public static bool IsGateShape(string type) => type is "NOT" or "NAND" or "AND" or "OR" or "NOR" or "XOR" or "XNOR";

    /// <summary>Where an input lead at height <paramref name="y"/> meets the symbol outline.</summary>
    public static double InputX(string type, Rect b, double y)
    {
        double f = Math.Clamp((y - b.Y) / b.Height, 0, 1);
        return type switch
        {
            "OR" => b.X + 4 * OrBackDepth(b.Width) * f * (1 - f),
            "NOR" => b.X + 4 * OrBackDepth(b.Width - Bubble * 2) * f * (1 - f),
            "XOR" => b.X + 4 * OrBackDepth(b.Width - 6) * f * (1 - f),
            "XNOR" => b.X + 4 * OrBackDepth(b.Width - 6 - Bubble * 2) * f * (1 - f),
            "NOT" => b.X,
            _ => b.X,
        };
    }

    static double OrBackDepth(double w) => w * 0.15;

    public static Point Output(Rect b) => new(b.Right, b.Center.Y);

    public static void Draw(DrawingContext ctx, string type, Rect b, IPen pen, IBrush? fill = null)
    {
        switch (type)
        {
            case "AND":
                ctx.DrawGeometry(fill, pen, And(b));
                break;
            case "NAND":
                ctx.DrawGeometry(fill, pen, And(b.WithWidth(b.Width - Bubble * 2)));
                ctx.DrawEllipse(fill, pen, new Point(b.Right - Bubble, b.Center.Y), Bubble, Bubble);
                break;
            case "OR":
                ctx.DrawGeometry(fill, pen, Or(b));
                break;
            case "NOR":
                ctx.DrawGeometry(fill, pen, Or(b.WithWidth(b.Width - Bubble * 2)));
                ctx.DrawEllipse(fill, pen, new Point(b.Right - Bubble, b.Center.Y), Bubble, Bubble);
                break;
            case "XOR":
                ctx.DrawGeometry(fill, pen, Or(new Rect(b.X + 6, b.Y, b.Width - 6, b.Height)));
                ctx.DrawGeometry(null, pen, OrBack(new Rect(b.X, b.Y, b.Width - 6, b.Height)));
                break;
            case "XNOR":
                ctx.DrawGeometry(fill, pen, Or(new Rect(b.X + 6, b.Y, b.Width - 6 - Bubble * 2, b.Height)));
                ctx.DrawGeometry(null, pen, OrBack(new Rect(b.X, b.Y, b.Width - 6 - Bubble * 2, b.Height)));
                ctx.DrawEllipse(fill, pen, new Point(b.Right - Bubble, b.Center.Y), Bubble, Bubble);
                break;
            case "NOT":
                ctx.DrawGeometry(fill, pen, Triangle(b.WithWidth(b.Width - Bubble * 2)));
                ctx.DrawEllipse(fill, pen, new Point(b.Right - Bubble, b.Center.Y), Bubble, Bubble);
                break;
            case "HALF ADD" or "FULL ADD" or "ADD2":
                Block(ctx, b, pen, fill, "Σ");
                break;
            case "EQ3":
                Block(ctx, b, pen, fill, "=");
                break;
            case "HIGH":
                Block(ctx, b, pen, fill, "1");
                break;
            case "SPLIT4":
                Fan(ctx, b, pen, split: true);
                break;
            case "JOIN4":
                Fan(ctx, b, pen, split: false);
                break;
            case "CLK":
                ClockSource(ctx, b, pen, fill);
                break;
            case "MUX":
                ctx.DrawGeometry(fill, pen, Mux(b));
                break;
            default:
                if (Library.Chips.TryGetValue(type, out var spec))
                {
                    if (spec.Category == ChipCategory.Shader) ShaderPreview(ctx, spec, b, pen);
                    else if (spec.Category == ChipCategory.Custom)
                    {
                        Package(ctx, b, pen, fill);
                        if (spec.IsStateful) ClockMark(ctx, b.Deflate(new Thickness(7, 2)), pen);
                    }
                    else if (spec.Category == ChipCategory.Memory) FlipFlop(ctx, b, pen, fill, type switch
                    {
                        "TOGGLE" => "T",
                        "HOLD" => "H",
                        "COUNT2" => "+1",
                        _ => "D",
                    });
                }
                break;
        }
    }

    static StreamGeometry And(Rect b)
    {
        double r = b.Height / 2;
        var g = new StreamGeometry();
        using var c = g.Open();
        c.BeginFigure(b.TopLeft, true);
        c.LineTo(new Point(b.Right - r, b.Y));
        c.ArcTo(new Point(b.Right - r, b.Bottom), new Size(r, r), 0, false, SweepDirection.Clockwise);
        c.LineTo(b.BottomLeft);
        c.EndFigure(true);
        return g;
    }

    static StreamGeometry Or(Rect b)
    {
        double back = OrBackDepth(b.Width) * 2;
        var g = new StreamGeometry();
        using var c = g.Open();
        c.BeginFigure(b.TopLeft, true);
        c.QuadraticBezierTo(new Point(b.X + b.Width * 0.62, b.Y), new Point(b.Right, b.Center.Y));
        c.QuadraticBezierTo(new Point(b.X + b.Width * 0.62, b.Bottom), b.BottomLeft);
        c.QuadraticBezierTo(new Point(b.X + back, b.Center.Y), b.TopLeft);
        c.EndFigure(true);
        return g;
    }

    static StreamGeometry OrBack(Rect b)
    {
        double back = OrBackDepth(b.Width) * 2;
        var g = new StreamGeometry();
        using var c = g.Open();
        c.BeginFigure(b.BottomLeft, false);
        c.QuadraticBezierTo(new Point(b.X + back, b.Center.Y), b.TopLeft);
        c.EndFigure(false);
        return g;
    }

    static StreamGeometry Triangle(Rect b)
    {
        var g = new StreamGeometry();
        using var c = g.Open();
        c.BeginFigure(b.TopLeft, true);
        c.LineTo(new Point(b.Right, b.Center.Y));
        c.LineTo(b.BottomLeft);
        c.EndFigure(true);
        return g;
    }

    static StreamGeometry Mux(Rect b)
    {
        var g = new StreamGeometry();
        using var c = g.Open();
        c.BeginFigure(b.TopLeft, true);
        c.LineTo(new Point(b.Right, b.Y + b.Height * 0.22));
        c.LineTo(new Point(b.Right, b.Bottom - b.Height * 0.22));
        c.LineTo(b.BottomLeft);
        c.EndFigure(true);
        return g;
    }

    /// <summary>The clock-input triangle on the left edge of a block.</summary>
    static void ClockMark(DrawingContext ctx, Rect body, IPen pen)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(body.X, body.Bottom - 13), false);
            c.LineTo(new Point(body.X + 7, body.Bottom - 9));
            c.LineTo(new Point(body.X, body.Bottom - 5));
            c.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, g);
    }

    /// <summary>A flip-flop block: the clock input marked with the usual triangle on its left edge.</summary>
    static void FlipFlop(DrawingContext ctx, Rect b, IPen pen, IBrush? fill, string mark)
    {
        ctx.DrawRectangle(fill, pen, b);
        var clock = new StreamGeometry();
        using (var g = clock.Open())
        {
            g.BeginFigure(new Point(b.X, b.Bottom - 15), false);
            g.LineTo(new Point(b.X + 8, b.Bottom - 10));
            g.LineTo(new Point(b.X, b.Bottom - 5));
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, clock);
        var t = new FormattedText(mark, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(Tokens.Display, FontStyle.Normal, FontWeight.Bold), b.Height * 0.42, pen.Brush);
        ctx.DrawText(t, new Point(b.Center.X - t.Width / 2 + 2, b.Y + b.Height * 0.12));
    }

    /// <summary>A generic IC package: body with an orientation notch and pin stubs on both sides.</summary>
    static void Package(DrawingContext ctx, Rect b, IPen pen, IBrush? fill)
    {
        var body = b.Deflate(new Thickness(7, 2));
        ctx.DrawRectangle(fill, pen, body);
        var notch = new StreamGeometry();
        using (var g = notch.Open())
        {
            g.BeginFigure(new Point(body.Center.X - 5, body.Y), false);
            g.ArcTo(new Point(body.Center.X + 5, body.Y), new Size(5, 5), 0, false, SweepDirection.CounterClockwise);
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, notch);
        for (int i = 0; i < 3; i++)
        {
            double y = body.Y + body.Height * (i + 1) / 4;
            ctx.DrawLine(pen, new Point(b.X, y), new Point(body.X, y));
            ctx.DrawLine(pen, new Point(body.Right, y), new Point(b.Right, y));
        }
    }

    /// <summary>A clock generator: a box with a square wave in it.</summary>
    static void ClockSource(DrawingContext ctx, Rect b, IPen pen, IBrush? fill)
    {
        ctx.DrawRectangle(fill, pen, b);
        double x0 = b.X + b.Width * 0.18, x1 = b.Right - b.Width * 0.18, lo = b.Y + b.Height * 0.68, hi = b.Y + b.Height * 0.32;
        double step = (x1 - x0) / 4;
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(x0, lo), false);
            c.LineTo(new Point(x0 + step, lo));
            c.LineTo(new Point(x0 + step, hi));
            c.LineTo(new Point(x0 + step * 2, hi));
            c.LineTo(new Point(x0 + step * 2, lo));
            c.LineTo(new Point(x0 + step * 3, lo));
            c.LineTo(new Point(x0 + step * 3, hi));
            c.LineTo(new Point(x1, hi));
            c.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, g);
    }

    /// <summary>A bus splitting into four wires (or four wires joining into a bus): a thick stem and a fan of thin lines.</summary>
    static void Fan(DrawingContext ctx, Rect b, IPen pen, bool split)
    {
        double stemX = split ? b.X + b.Width * 0.3 : b.Right - b.Width * 0.3;
        double edge = split ? b.X : b.Right, far = split ? b.Right : b.X;
        var thick = new Pen(pen.Brush, pen.Thickness * 2.4, lineCap: PenLineCap.Flat);
        ctx.DrawLine(thick, new Point(edge, b.Center.Y), new Point(stemX, b.Center.Y));
        ctx.DrawLine(new Pen(pen.Brush, pen.Thickness * 1.6), new Point(stemX, b.Y + b.Height * 0.15), new Point(stemX, b.Bottom - b.Height * 0.15));
        for (int i = 0; i < 4; i++)
        {
            double y = b.Y + b.Height * (0.15 + 0.7 * i / 3);
            ctx.DrawLine(pen, new Point(stemX, y), new Point(far, y));
        }
    }

    static void Block(DrawingContext ctx, Rect b, IPen pen, IBrush? fill, string mark)
    {
        ctx.DrawRectangle(fill, pen, b);
        var t = new FormattedText(mark, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(Tokens.Display, FontStyle.Normal, FontWeight.Bold), b.Height * 0.55, pen.Brush);
        ctx.DrawText(t, new Point(b.Center.X - t.Width / 2, b.Center.Y - t.Height / 2));
    }

    static readonly Dictionary<string, bool[]> PreviewCache = [];

    /// <summary>The shader's actual output for all 64 pixels, as a tiny screen.</summary>
    static void ShaderPreview(DrawingContext ctx, ChipSpec spec, Rect b, IPen pen)
    {
        if (!PreviewCache.TryGetValue(spec.Name, out var px))
        {
            px = new bool[64];
            for (int i = 0; i < 64; i++) px[i] = spec.Eval(Evaluator.Row(i, 6))[0];
            PreviewCache[spec.Name] = px;
        }
        ctx.DrawRectangle(null, pen, b);
        double cell = (b.Width - 4) / 8;
        for (int i = 0; i < 64; i++)
            if (px[i])
                ctx.FillRectangle(pen.Brush!, new Rect(b.X + 2 + (i & 7) * cell, b.Y + 2 + (i >> 3) * cell, cell - 0.6, cell - 0.6));
    }
}
