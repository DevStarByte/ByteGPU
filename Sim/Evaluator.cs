namespace ByteGPU.Sim;

/// <summary>
/// Evaluates a circuit for one set of input values. Memory parts output their stored state,
/// which comes from <c>state</c>; <see cref="NextState"/> works out what they store on the next tick.
/// </summary>
/// <remarks>
/// On clocked boards (and the sandbox) gates may also be wired in loops, so latches and flip-flops can be
/// built from NANDs. The loop is settled by evaluating it again and again until nothing changes; the values
/// a loop holds are kept in <c>state</c> under the gate's node id, like a memory part's bits. The CLK part is
/// 0 while the logic settles and the outputs are read, then pulses to 1 and back inside <see cref="NextState"/>.
/// </remarks>
public sealed class Evaluator
{
    /// <summary>Passes over a loop before giving up on it settling (it oscillates).</summary>
    const int MaxPasses = 64;

    readonly CircuitData circuit;
    readonly Dictionary<int, Node> byId;
    readonly Dictionary<(int node, int pin), (int node, int pin)> source = [];
    readonly Dictionary<int, bool[]> memo = [];
    readonly HashSet<int> visiting = [];
    readonly int outputCount;
    readonly IReadOnlyDictionary<int, int> state;
    /// <summary>What every gate in a loop held when this evaluation started.</summary>
    readonly Dictionary<int, bool[]> held = [];
    /// <summary>The previous pass's outputs, read where a loop closes on itself.</summary>
    Dictionary<int, bool[]> previous = [];
    bool[] inputs = [];
    bool clock, loopHit;

    /// <summary>A trace loops back on itself where that isn't allowed, or a loop never settles.</summary>
    public bool HasCycle { get; private set; }
    /// <summary>Gates may be wired in loops on this board (clocked levels and the sandbox).</summary>
    public bool LoopsAllowed { get; }
    /// <summary>The board has a loop through plain gates (after <see cref="Run"/>).</summary>
    public bool HasLoops { get; private set; }
    /// <summary>Output pin values of every evaluated node (after <see cref="Run"/>).</summary>
    public IReadOnlyDictionary<int, bool[]> Values => memo;

    public Evaluator(CircuitData circuit, Level level, IReadOnlyDictionary<int, int>? state = null)
    {
        this.circuit = circuit;
        this.state = state ?? new Dictionary<int, int>();
        outputCount = level.Outputs.Length;
        LoopsAllowed = level.IsSequential || level.IsSandbox;
        byId = circuit.Nodes.ToDictionary(n => n.Id);
        foreach (var w in circuit.Wires)
            if (byId.ContainsKey(w.FromNode) && byId.ContainsKey(w.ToNode))
                source[(w.ToNode, w.ToPin)] = (w.FromNode, w.FromPin);
        if (LoopsAllowed)
            foreach (var n in circuit.Nodes)
                if (IsGate(n) && this.state.TryGetValue(n.Id, out var bits))
                    held[n.Id] = Unpack(bits, Library.OutCount(n));
    }

    public bool[] Run(bool[] inputValues, bool evaluateAll = false)
    {
        inputs = inputValues;
        clock = false;
        previous = new Dictionary<int, bool[]>(held);
        HasLoops = false;
        return Settle(evaluateAll);
    }

    /// <summary>Evaluates the board, going round its loops until every value stays put.</summary>
    bool[] Settle(bool evaluateAll)
    {
        for (int pass = 0; ; pass++)
        {
            memo.Clear();
            loopHit = false;
            var result = new bool[outputCount];
            foreach (var n in circuit.Nodes)
                if (n.Type == "OUT" && n.Index < outputCount)
                    result[n.Index] = InputValue(n.Id, 0);
            if (evaluateAll || LoopsAllowed)
                foreach (var n in circuit.Nodes)
                    if (n.Type != "OUT") Outputs(n.Id);

            if (!loopHit) return result;
            HasLoops = true;
            // Feedback loop: not allowed in the combinational puzzles.
            if (!LoopsAllowed)
            {
                HasCycle = true;
                return result;
            }
            if (Settled()) return result;
            if (pass == MaxPasses)
            {
                HasCycle = true; // it keeps flipping, like a NOT wired to itself
                return result;
            }
            previous = new Dictionary<int, bool[]>(memo);
        }
    }

    bool Settled()
    {
        foreach (var (id, v) in memo)
        {
            var p = previous.TryGetValue(id, out var x) ? x : null;
            for (int i = 0; i < v.Length; i++)
                if (v[i] != (p is not null && i < p.Length && p[i])) return false;
        }
        return true;
    }

    public bool InputValue(int nodeId, int pin) =>
        source.TryGetValue((nodeId, pin), out var s) && Outputs(s.node) is var o && s.pin < o.Length && o[s.pin];

    bool[] Outputs(int id)
    {
        if (memo.TryGetValue(id, out var cached)) return cached;
        var node = byId[id];
        if (!visiting.Add(id))
        {
            // The trace loops back here: use what this part showed on the previous pass.
            loopHit = true;
            return previous.TryGetValue(id, out var p) ? p : new bool[Library.OutCount(node)];
        }

        bool[] outs;
        if (node.Type == "IN")
            outs = [node.Index < inputs.Length && inputs[node.Index]];
        else if (node.Type == "OUT")
            outs = [];
        else if (node.Type == "CLK")
            outs = [clock];
        else if (Library.Chips[node.Type] is { IsStateful: true } mem)
        {
            int bits = state.TryGetValue(id, out var v) ? v : 0;
            if (mem.StateEval is { } eval)
            {
                // A custom chip with memory: only the inputs that reach its outputs right away are read now,
                // so a loop through its memory is allowed, just like a loop through a REG.
                var ins = new bool[mem.Inputs.Length];
                foreach (int i in mem.DirectInputs) ins[i] = InputValue(id, i);
                outs = eval(ins, bits);
            }
            else
            {
                // A memory part shows what it stored on the last tick; it doesn't look at its inputs now.
                outs = new bool[mem.Outputs.Length];
                for (int i = 0; i < outs.Length; i++) outs[i] = ((bits >> i) & 1) == 1;
            }
        }
        else
        {
            var spec = Library.Chips[node.Type];
            var ins = new bool[spec.Inputs.Length];
            for (int i = 0; i < ins.Length; i++) ins[i] = InputValue(id, i);
            outs = spec.Eval(ins);
        }

        visiting.Remove(id);
        memo[id] = outs;
        return outs;
    }

    /// <summary>
    /// What every memory part stores on the next clock tick (call after <see cref="Run"/>). Boards with loops
    /// also get the clock pulse: CLK goes to 1, everything settles, CLK drops back to 0 and settles again,
    /// and what the loops then hold is kept for the next tick.
    /// </summary>
    public Dictionary<int, int> NextState()
    {
        var next = new Dictionary<int, int>();
        foreach (var n in circuit.Nodes)
        {
            if (n.IsIO || !Library.Chips.TryGetValue(n.Type, out var spec) || !spec.IsStateful) continue;
            var ins = new bool[spec.Inputs.Length];
            for (int i = 0; i < ins.Length; i++) ins[i] = InputValue(n.Id, i);
            next[n.Id] = spec.Next!(ins, state.TryGetValue(n.Id, out var v) ? v : 0) & ((1 << spec.StateBits) - 1);
        }
        if (LoopsAllowed && HasLoops && !HasCycle)
        {
            previous = new Dictionary<int, bool[]>(memo);
            clock = true;
            Settle(false);
            previous = new Dictionary<int, bool[]>(memo);
            clock = false;
            Settle(false);
            foreach (var (id, v) in memo)
                if (IsGate(byId[id])) next[id] = Pack(v);
        }
        return next;
    }

    /// <summary>
    /// The stored state with what the loops hold right now (after <see cref="Run"/>), so a latch keeps
    /// its value when an input changes between ticks.
    /// </summary>
    public Dictionary<int, int> CurrentState()
    {
        var now = new Dictionary<int, int>(state);
        if (LoopsAllowed && HasLoops && !HasCycle)
            foreach (var (id, v) in memo)
                if (IsGate(byId[id])) now[id] = Pack(v);
        return now;
    }

    /// <summary>Plain logic: not a terminal, the clock or a memory part.</summary>
    static bool IsGate(Node n) =>
        !n.IsIO && n.Type != "CLK" && Library.Chips.TryGetValue(n.Type, out var s) && !s.IsStateful;

    static int Pack(bool[] v)
    {
        int bits = 0;
        for (int i = 0; i < v.Length; i++) if (v[i]) bits |= 1 << i;
        return bits;
    }

    static bool[] Unpack(int bits, int count)
    {
        var v = new bool[count];
        for (int i = 0; i < count; i++) v[i] = ((bits >> i) & 1) == 1;
        return v;
    }

    /// <summary>Input row number <paramref name="row"/> in binary counting order (input 0 is the low bit).</summary>
    public static bool[] Row(long row, int inputCount)
    {
        var v = new bool[inputCount];
        for (int i = 0; i < inputCount; i++) v[i] = ((row >> i) & 1) == 1;
        return v;
    }

    /// <summary>Every input combination, in binary counting order.</summary>
    public static bool[][] AllRows(int inputCount) =>
        Enumerable.Range(0, 1 << inputCount).Select(r => Row(r, inputCount)).ToArray();

    /// <summary>The row number of a set of input values (the inverse of <see cref="Row"/>).</summary>
    public static long RowOf(bool[] inputs)
    {
        long row = 0;
        for (int i = 0; i < inputs.Length; i++) if (inputs[i]) row |= 1L << i;
        return row;
    }
}
