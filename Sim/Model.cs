namespace ByteGPU.Sim;

/// <summary>A placed component. Type is "IN", "OUT" or the name of a chip in <see cref="Library.Chips"/>.</summary>
public sealed class Node
{
    public int Id { get; set; }
    public string Type { get; set; } = "";
    /// <summary>For IN/OUT nodes: which level pin this node represents.</summary>
    public int Index { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    /// <summary>Player-picked color tag for the part's body, 0 for the default. Same palette as <see cref="Wire.Color"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Color { get; set; }

    public bool IsIO => Type is "IN" or "OUT";
}

public sealed class Wire
{
    public int FromNode { get; set; }
    public int FromPin { get; set; }
    public int ToNode { get; set; }
    public int ToPin { get; set; }
    /// <summary>Player-picked color tag, 0 for the default. Shared by every wire from the same output pin.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Color { get; set; }
}

/// <summary>A text label on the board.</summary>
public sealed class Note
{
    public int Id { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public string Text { get; set; } = "";
}

public sealed class CircuitData
{
    public List<Node> Nodes { get; set; } = [];
    public List<Wire> Wires { get; set; } = [];
    public List<Note> Notes { get; set; } = [];
    public int NextId { get; set; } = 1;

    public Node Add(string type, double x, double y, int index = 0)
    {
        var n = new Node { Id = NextId++, Type = type, X = x, Y = y, Index = index };
        Nodes.Add(n);
        return n;
    }

    public void Remove(Node n)
    {
        Nodes.Remove(n);
        Wires.RemoveAll(w => w.FromNode == n.Id || w.ToNode == n.Id);
    }

    public int PartCount => Nodes.Count(n => !n.IsIO);
}

public enum ChipCategory { Gate, Arithmetic, Routing, Shader, Custom, Memory }

/// <summary>A component type: its pins and its logic.</summary>
public sealed class ChipSpec
{
    public required string Name { get; init; }
    public required string[] Inputs { get; init; }
    public required string[] Outputs { get; init; }
    public required Func<bool[], bool[]> Eval { get; init; }
    public required ChipCategory Category { get; init; }
    /// <summary>Small gates are drawn compact without pin labels.</summary>
    public bool IsGate { get; init; }
    /// <summary>Price per part in contracts, in credits.</summary>
    public int Cost { get; init; }
    /// <summary>One or two plain sentences on what the part does (shown when hovering it in the parts list).</summary>
    public string Summary { get; init; } = "";

    /// <summary>
    /// Memory parts: how many bits of state they keep and how the state changes on each clock tick.
    /// Their outputs are the state bits, so a loop through a memory part is allowed.
    /// </summary>
    public int StateBits { get; init; }
    public Func<bool[], int, int>? Next { get; init; }
    public bool IsStateful => Next is not null;

    /// <summary>
    /// Custom chips with memory: outputs from (inputs, state). Null for plain memory parts, whose
    /// outputs are just their state bits.
    /// </summary>
    public Func<bool[], int, bool[]>? StateEval { get; init; }
    /// <summary>Input bits (flat, as for <see cref="Eval"/>) that affect the outputs right away (the rest only change the stored state).</summary>
    public int[] DirectInputs { get; init; } = [];

    /// <summary>
    /// Bus pins: how many bits each pin carries (null: one each). <see cref="Eval"/>, <see cref="Next"/> and
    /// <see cref="StateEval"/> always see flat bits, pin after pin with each pin's low bit first, so a 4-bit
    /// pin A is just four bits in a row.
    /// </summary>
    public int[]? InWidths { get; init; }
    public int[]? OutWidths { get; init; }

    public int InWidth(int pin) => InWidths?[pin] ?? 1;
    public int OutWidth(int pin) => OutWidths?[pin] ?? 1;
    public int InBits => InWidths?.Sum() ?? Inputs.Length;
    public int OutBits => OutWidths?.Sum() ?? Outputs.Length;
    public int InOffset(int pin) => InWidths?.Take(pin).Sum() ?? pin;
    public int OutOffset(int pin) => OutWidths?.Take(pin).Sum() ?? pin;
}

/// <summary>Moving values between flat bits and bus values.</summary>
public static class Bits
{
    public static ulong Mask(int width) => width >= 64 ? ulong.MaxValue : (1UL << width) - 1;

    /// <summary>Reads <paramref name="width"/> bits starting at <paramref name="offset"/> as a number (low bit first).</summary>
    public static ulong Get(bool[] flat, int offset, int width)
    {
        ulong v = 0;
        for (int b = 0; b < width && offset + b < flat.Length; b++) if (flat[offset + b]) v |= 1UL << b;
        return v;
    }

    /// <summary>Writes a number into <paramref name="width"/> bits starting at <paramref name="offset"/>.</summary>
    public static void Set(bool[] flat, int offset, int width, ulong v)
    {
        for (int b = 0; b < width && offset + b < flat.Length; b++) flat[offset + b] = ((v >> b) & 1) == 1;
    }
}

public enum LevelKind { Lesson, Contract, Sandbox, Workshop }

/// <summary>
/// A clocked test: the inputs for each tick and the outputs a correct circuit shows on each tick
/// (read after the logic settles, before memory stores the new values). State starts at zero.
/// </summary>
public sealed record SequenceTest(bool[][] Inputs, bool[][] Expected)
{
    public int Ticks => Inputs.Length;
}

public sealed class Level
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string[] Inputs { get; init; }
    public required string[] Outputs { get; init; }
    /// <summary>
    /// Bus terminals: how many bits each input and output terminal carries (null: one each). Tests and
    /// <see cref="Spec"/> work on flat bits, terminal after terminal, each terminal's low bit first.
    /// </summary>
    public int[]? InputWidths { get; init; }
    public int[]? OutputWidths { get; init; }
    /// <summary>Expected behaviour. Null for the sandbox.</summary>
    public Func<bool[], bool[]>? Spec { get; init; }
    /// <summary>Chip that becomes available after solving this level.</summary>
    public string? Unlocks { get; init; }
    /// <summary>Inputs are X0..X2,Y0..Y2 and the result is shown on an 8x8 screen.</summary>
    public bool Screen { get; init; }
    public LevelKind Kind { get; init; }
    /// <summary>Contracts: the client company and the person who wrote the brief.</summary>
    public string? Client { get; init; }
    public string? Contact { get; init; }
    /// <summary>Contracts: credits paid on completion.</summary>
    public int Payout { get; init; }
    /// <summary>Contracts: career credits needed before the client will hire you.</summary>
    public int MinCredits { get; init; }
    /// <summary>Contracts that must be finished first (e.g. the chips a job builds on).</summary>
    public string[] Requires { get; init; } = [];
    /// <summary>Contracts: what a sensible build costs. No longer enforced (any build is accepted); kept as a yardstick.</summary>
    public int Budget { get; init; }
    /// <summary>Contracts: part of the fixed storyline (always offered in order) rather than the random board.</summary>
    public bool Story { get; init; }
    /// <summary>Clocked levels are tested tick by tick instead of with a truth table.</summary>
    public SequenceTest? Sequence { get; init; }
    /// <summary>
    /// Levels with too many inputs to try every combination: the input rows to test (input 0 is the low
    /// bit, as in <see cref="Evaluator.Row(long, int)"/>). Null tests every combination.
    /// </summary>
    public long[]? Cases { get; init; }
    /// <summary>Lessons: "Basics" (the tutorial that opens the contract board) or a later chapter.</summary>
    public string Chapter { get; init; } = "Basics";

    public bool IsSequential => Sequence is not null;

    public int InWidth(int terminal) => InputWidths?[terminal] ?? 1;
    public int OutWidth(int terminal) => OutputWidths?[terminal] ?? 1;
    /// <summary>Input bits in all, counting every bit of a bus terminal.</summary>
    public int InputBits => InputWidths?.Sum() ?? Inputs.Length;
    public int OutputBits => OutputWidths?.Sum() ?? Outputs.Length;
    public int InOffset(int terminal) => InputWidths?.Take(terminal).Sum() ?? terminal;
    public int OutOffset(int terminal) => OutputWidths?.Take(terminal).Sum() ?? terminal;
    public bool HasBuses => InputWidths?.Any(w => w > 1) == true || OutputWidths?.Any(w => w > 1) == true;
    /// <summary>Shader levels: inputs beyond X0..Y2 are the frame number, so 9 inputs make 8 frames.</summary>
    public int Frames => Screen ? 1 << Math.Max(0, InputBits - 6) : 1;
    public bool HasTests => Spec is not null || Sequence is not null;
    /// <summary>Tested on a chosen list of cases rather than every input combination.</summary>
    public bool IsSampled => Cases is not null;

    /// <summary>The input rows a truth-table test feeds through the board: <see cref="Cases"/>, or every combination.</summary>
    public bool[][] TestRows() =>
        Cases is { } cases
            ? cases.Select(r => Evaluator.Row(r, InputBits)).ToArray()
            : Evaluator.AllRows(InputBits);

    /// <summary>Sidebar group the level is listed under.</summary>
    public string Section => Kind switch
    {
        LevelKind.Lesson => "Tutorial",
        LevelKind.Contract => "Contracts",
        LevelKind.Workshop => "Workshop",
        _ => "Free build",
    };

    public bool IsSandbox => Kind == LevelKind.Sandbox;
}
