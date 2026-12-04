namespace ByteGPU.Sim;

/// <summary>A chip the player designed in the workshop.</summary>
public sealed class CustomChip
{
    public string Name { get; set; } = "";
    public string[] Inputs { get; set; } = [];
    public string[] Outputs { get; set; } = [];
    /// <summary>Output bits for every input combination (input 0 is the low bit of the row index).</summary>
    public int[] Table { get; set; } = [];
    /// <summary>Price per part: the total cost of the parts inside.</summary>
    public int Cost { get; set; }
    /// <summary>The board the chip was built on, so it can be edited later.</summary>
    public CircuitData Source { get; set; } = new();
    /// <summary>Other custom chips used inside this one.</summary>
    public List<string> Uses { get; set; } = [];
    /// <summary>
    /// Bits of memory inside the chip. 0: <see cref="Table"/> holds output bits per input row.
    /// Otherwise it is indexed by (state &lt;&lt; inputs) | row and holds output bits | next state &lt;&lt; 8.
    /// </summary>
    public int StateBits { get; set; }
    /// <summary>Input bits that affect the outputs right away (memory chips only).</summary>
    public int[] DirectInputs { get; set; } = [];
    /// <summary>Bus pins: bits per input and output pin. Null when every pin is one bit (chips from ByteGPU).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? InputWidths { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? OutputWidths { get; set; }
}

/// <summary>Creating, compiling and registering custom chips.</summary>
public static class Workshop
{
    public const int MaxPins = 8, MaxNameLength = 10, MaxPinLength = 8, MaxPinWidth = 8;
    /// <summary>Output bits a chip may have: its table keeps them in the low 8 bits of each entry.</summary>
    public const int MaxOutputBits = 8;
    /// <summary>Memory a chip may hold, and the most inputs plus memory bits its table can cover.</summary>
    public const int MaxStateBits = 6, MaxTableBits = 14;

    /// <summary>
    /// The editing session for a chip, as a level without tests. Pins are names, or "NAME:4" for a bus pin
    /// (as <see cref="ParsePins"/> reads them).
    /// </summary>
    public static Level LevelFor(string name, string[] inputs, string[] outputs)
    {
        var (ins, inWidths) = SplitPins(inputs);
        var (outs, outWidths) = SplitPins(outputs);
        return LevelFor(name, ins, outs, inWidths, outWidths);
    }

    static Level LevelFor(string name, string[] inputs, string[] outputs, int[]? inWidths, int[]? outWidths) => new()
    {
        Id = "workshop:" + name,
        Kind = LevelKind.Workshop,
        Title = name,
        Inputs = inputs,
        Outputs = outputs,
        InputWidths = inWidths,
        OutputWidths = outWidths,
        Description = "Build the inside of your chip. The terminals on the left and right become its pins. "
                    + "When it does what you want, save it: it turns into a part you can use in contracts and the sandbox, "
                    + "priced at what its parts cost.",
    };

    public static Level LevelFor(CustomChip c) => LevelFor(c.Name, c.Inputs, c.Outputs, c.InputWidths, c.OutputWidths);

    /// <summary>"A:4" → name A, 4 bits. Widths come back null when every pin is a single bit.</summary>
    public static (string[] Names, int[]? Widths) SplitPins(string[] pins)
    {
        var names = new string[pins.Length];
        var widths = new int[pins.Length];
        for (int i = 0; i < pins.Length; i++)
        {
            int colon = pins[i].IndexOf(':');
            names[i] = colon < 0 ? pins[i] : pins[i][..colon];
            widths[i] = colon < 0 ? 1 : int.TryParse(pins[i][(colon + 1)..], out var w) ? w : 0;
        }
        return (names, widths.All(w => w == 1) ? null : widths);
    }

    /// <summary>A pin as the player writes it: "A", or "A:4" for a 4-bit bus.</summary>
    public static string PinLabel(string name, int width) => width == 1 ? name : $"{name}:{width}";

    public static IEnumerable<string> PinLabels(string[] names, int[]? widths) =>
        names.Select((n, i) => PinLabel(n, widths?[i] ?? 1));

    public static void RegisterAll(SaveGame save)
    {
        RenameClashes(save);
        foreach (var c in save.CustomChips) Register(c);
    }

    /// <summary>
    /// A chip saved before a built-in part of the same name existed (NOR, XNOR) gets a free name,
    /// and every board and chip that uses it follows.
    /// </summary>
    static void RenameClashes(SaveGame save)
    {
        foreach (var c in save.CustomChips.Where(c => c.Name is "IN" or "OUT" || IsBuiltIn(c.Name)).ToList())
        {
            string old = c.Name, name;
            int n = 2;
            do
            {
                string suffix = " " + n++;
                name = old[..Math.Min(old.Length, MaxNameLength - suffix.Length)] + suffix;
            } while (IsBuiltIn(name) || save.CustomChips.Any(o => o.Name == name));
            c.Name = name;
            var boards = save.Circuits.Values.Concat(save.CustomChips.Select(o => o.Source));
            foreach (var node in boards.SelectMany(b => b.Nodes).Where(nd => nd.Type == old)) node.Type = name;
            foreach (var o in save.CustomChips)
                for (int i = 0; i < o.Uses.Count; i++) if (o.Uses[i] == old) o.Uses[i] = name;
            if (save.Circuits.Remove("workshop:" + old, out var own)) save.Circuits["workshop:" + name] = own;
        }
    }

    static bool IsBuiltIn(string name) => Library.Chips.TryGetValue(name, out var s) && s.Category != ChipCategory.Custom;

    public static void Register(CustomChip c)
    {
        var table = c.Table;
        int outs = c.OutputWidths?.Sum() ?? c.Outputs.Length; // output bits
        if (c.StateBits > 0)
        {
            int n = c.InputWidths?.Sum() ?? c.Inputs.Length;
            int Index(bool[] ins, int state)
            {
                int row = 0;
                for (int i = 0; i < ins.Length; i++) if (ins[i]) row |= 1 << i;
                return (state << n) | row;
            }
            Library.Chips[c.Name] = new ChipSpec
            {
                Name = c.Name,
                Inputs = c.Inputs,
                Outputs = c.Outputs,
                InWidths = c.InputWidths,
                OutWidths = c.OutputWidths,
                Category = ChipCategory.Custom,
                Summary = "Your own chip, built in the workshop.",
                Cost = c.Cost,
                StateBits = c.StateBits,
                DirectInputs = c.DirectInputs,
                Next = (ins, state) => table[Index(ins, state)] >> 8,
                StateEval = (ins, state) =>
                {
                    int bits = table[Index(ins, state)];
                    var o = new bool[outs];
                    for (int i = 0; i < outs; i++) o[i] = ((bits >> i) & 1) == 1;
                    return o;
                },
                Eval = ins => new bool[outs],
            };
            return;
        }
        Library.Chips[c.Name] = new ChipSpec
        {
            Name = c.Name,
            Inputs = c.Inputs,
            Outputs = c.Outputs,
            InWidths = c.InputWidths,
            OutWidths = c.OutputWidths,
            Category = ChipCategory.Custom,
            Summary = "Your own chip, built in the workshop.",
            Cost = c.Cost,
            Eval = ins =>
            {
                int row = 0;
                for (int i = 0; i < ins.Length; i++) if (ins[i]) row |= 1 << i;
                int bits = row < table.Length ? table[row] : 0;
                var o = new bool[outs];
                for (int i = 0; i < outs; i++) o[i] = ((bits >> i) & 1) == 1;
                return o;
            },
        };
    }

    public static void Unregister(string name) => Library.Chips.Remove(name);

    public static bool IsCustom(string type) => Library.Chips.TryGetValue(type, out var s) && s.Category == ChipCategory.Custom;

    public sealed record Compiled(int[] Table, int Cost, List<string> Uses, bool Cycle, int StateBits, int[] DirectInputs);

    /// <summary>
    /// Turns a board into a chip: its table, price and the custom chips it uses. Boards with memory are
    /// tabulated for every combination of stored state and inputs.
    /// </summary>
    public static Compiled Compile(CircuitData board, Level level)
    {
        var parts = board.Nodes.Where(x => !x.IsIO && Library.Chips.ContainsKey(x.Type)).ToList();
        int cost = parts.Sum(x => Library.Chips[x.Type].Cost);
        var uses = parts.Where(x => IsCustom(x.Type)).Select(x => x.Type).Distinct().ToList();
        int n = level.InputBits;

        // Memory parts, each given a slice of the chip's state bits.
        var memory = parts.Where(x => Library.Chips[x.Type].IsStateful).OrderBy(x => x.Id).ToList();
        var offsets = new Dictionary<int, int>();
        int k = 0;
        foreach (var m in memory)
        {
            offsets[m.Id] = k;
            k += Library.Chips[m.Type].StateBits;
        }
        if (k > MaxStateBits || n + k > MaxTableBits) return new Compiled([], cost, uses, false, k, []);

        var table = new int[1 << (n + k)];
        bool cycle = false;
        for (int s = 0; s < 1 << k; s++)
        {
            var st = new Dictionary<int, int>();
            foreach (var m in memory) st[m.Id] = (s >> offsets[m.Id]) & ((1 << Library.Chips[m.Type].StateBits) - 1);
            var ev = new Evaluator(board, level, st);
            for (int r = 0; r < 1 << n; r++)
            {
                var o = ev.Run(Evaluator.Row(r, n));
                int bits = 0;
                for (int i = 0; i < o.Length; i++) if (o[i]) bits |= 1 << i;
                if (k > 0)
                {
                    int next = 0;
                    foreach (var (id, v) in ev.NextState()) next |= v << offsets[id];
                    bits |= next << 8;
                }
                table[(s << n) | r] = bits;
            }
            cycle |= ev.HasCycle;
        }

        // Which inputs change an output right away (for any stored state)?
        var direct = new List<int>();
        if (k > 0)
            for (int i = 0; i < n; i++)
            {
                bool matters = false;
                for (int idx = 0; idx < table.Length && !matters; idx++)
                    matters = ((table[idx] ^ table[idx ^ (1 << i)]) & 0xFF) != 0;
                if (matters) direct.Add(i);
            }
        return new Compiled(table, cost, uses, cycle, k, direct.ToArray());
    }

    /// <summary>Saves a chip from its workshop board, then rebuilds every chip that depends on it.</summary>
    public static string? Save(SaveGame save, Level level, CircuitData board)
    {
        var compiled = Compile(board, level);
        if (compiled.StateBits > MaxStateBits)
            return Loc.F("This chip holds {0} bits of memory. A chip can hold at most {1} (for example 6 REGs or 3 COUNT2s).", compiled.StateBits, MaxStateBits);
        if (level.InputBits + compiled.StateBits > MaxTableBits)
            return Loc.F("Too many inputs for this much memory: inputs plus memory bits can be at most {0}.", MaxTableBits);
        if (compiled.Cycle) return Loc.T("A trace loops back into its own chain without passing through memory. Remove it before saving.");

        var chip = save.CustomChips.FirstOrDefault(c => c.Name == level.Title);
        if (chip is null)
        {
            chip = new CustomChip
            {
                Name = level.Title, Inputs = level.Inputs, Outputs = level.Outputs,
                InputWidths = level.InputWidths, OutputWidths = level.OutputWidths,
            };
            save.CustomChips.Add(chip);
        }
        chip.Table = compiled.Table;
        chip.Cost = compiled.Cost;
        chip.Uses = compiled.Uses;
        chip.StateBits = compiled.StateBits;
        chip.DirectInputs = compiled.DirectInputs;
        chip.Source = Clone(board);
        Register(chip);
        RebuildDependents(save, chip.Name);
        return null;
    }

    /// <summary>Chips that contain <paramref name="name"/>, directly or through other chips.</summary>
    public static HashSet<string> Dependents(SaveGame save, string name)
    {
        var found = new HashSet<string>();
        var queue = new Queue<string>([name]);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var c in save.CustomChips.Where(c => c.Uses.Contains(current)))
                if (found.Add(c.Name)) queue.Enqueue(c.Name);
        }
        return found;
    }

    /// <summary>Recompiles chips built on top of an edited chip, inner chips first.</summary>
    static void RebuildDependents(SaveGame save, string name)
    {
        var pending = Dependents(save, name);
        while (pending.Count > 0)
        {
            var next = save.CustomChips.First(c => pending.Contains(c.Name) && !c.Uses.Any(pending.Contains));
            var compiled = Compile(next.Source, LevelFor(next));
            next.Table = compiled.Table;
            next.Cost = compiled.Cost;
            next.Uses = compiled.Uses;
            next.StateBits = compiled.StateBits;
            next.DirectInputs = compiled.DirectInputs;
            Register(next);
            pending.Remove(next.Name);
        }
    }

    /// <summary>Custom chips allowed on a board: all of them, except a chip and the chips built from it while it's being edited.</summary>
    public static IEnumerable<string> AvailableFor(SaveGame save, Level level)
    {
        if (level.Kind is not (LevelKind.Contract or LevelKind.Sandbox or LevelKind.Workshop)) return [];
        var excluded = new HashSet<string>();
        if (level.Kind == LevelKind.Workshop)
        {
            excluded.Add(level.Title);
            excluded.UnionWith(Dependents(save, level.Title));
        }
        return save.CustomChips.Select(c => c.Name).Where(n => !excluded.Contains(n));
    }

    public static bool Delete(SaveGame save, string name)
    {
        if (save.CustomChips.Any(c => c.Uses.Contains(name))) return false;
        save.CustomChips.RemoveAll(c => c.Name == name);
        save.Circuits.Remove("workshop:" + name);
        Unregister(name);
        return true;
    }

    /// <summary>Checks a new chip's name and pins. Returns a message for the player, or null when it's fine.</summary>
    public static string? Validate(SaveGame save, string name, string[] inputPins, string[] outputPins)
    {
        var (inputs, inWidths) = SplitPins(inputPins);
        var (outputs, outWidths) = SplitPins(outputPins);
        if (name.Length == 0) return Loc.T("Give the chip a name.");
        if (name.Length > MaxNameLength) return Loc.F("Keep the name to {0} characters.", MaxNameLength);
        if (!name.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is ' ' or '-' or '_')) return Loc.T("Use letters, digits, spaces, - or _ in the name.");
        if (name is "IN" or "OUT" || Library.Chips.ContainsKey(name)) return Loc.F("There's already a part called {0}.", name);
        if (inputs.Length is 0 or > MaxPins) return Loc.F("A chip needs 1 to {0} inputs.", MaxPins);
        if (outputs.Length is 0 or > MaxPins) return Loc.F("A chip needs 1 to {0} outputs.", MaxPins);
        var all = inputs.Concat(outputs).ToList();
        if (all.Any(p => p.Length is 0 or > MaxPinLength)) return Loc.F("Pin names need 1 to {0} characters.", MaxPinLength);
        if (all.Any(p => !p.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_'))) return Loc.T("Use letters, digits or _ in pin names.");
        if (all.Distinct().Count() != all.Count) return Loc.T("Every pin needs its own name.");
        var widths = (inWidths ?? []).Concat(outWidths ?? []).ToList();
        if (widths.Any(w => w is < 1 or > MaxPinWidth)) return Loc.F("A bus pin carries 1 to {0} bits, like A:4.", MaxPinWidth);
        if ((inWidths?.Sum() ?? inputs.Length) > MaxTableBits) return Loc.F("A chip can have at most {0} input bits in all.", MaxTableBits);
        if ((outWidths?.Sum() ?? outputs.Length) > MaxOutputBits) return Loc.F("A chip can have at most {0} output bits in all.", MaxOutputBits);
        return null;
    }

    /// <summary>Splits "a:4, b cin" into upper-case pins; a pin with ":4" is a 4-bit bus.</summary>
    public static string[] ParsePins(string text) =>
        text.Replace(" :", ":").Replace(": ", ":")
            .Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim().ToUpperInvariant()).ToArray();

    static CircuitData Clone(CircuitData c) =>
        System.Text.Json.JsonSerializer.Deserialize<CircuitData>(System.Text.Json.JsonSerializer.Serialize(c))!;
}
