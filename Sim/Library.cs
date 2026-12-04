namespace ByteGPU.Sim;

/// <summary>All chip types and the campaign levels.</summary>
public static class Library
{
    static readonly string[] XY = ["X0", "X1", "X2", "Y0", "Y1", "Y2"];
    /// <summary>Animated shaders: pixel position plus the frame number F (0 to 7).</summary>
    static readonly string[] XYF = ["X0", "X1", "X2", "Y0", "Y1", "Y2", "F0", "F1", "F2"];

    static int X(bool[] i) => (i[0] ? 1 : 0) | (i[1] ? 2 : 0) | (i[2] ? 4 : 0);
    static int Y(bool[] i) => (i[3] ? 1 : 0) | (i[4] ? 2 : 0) | (i[5] ? 4 : 0);
    static bool Bit(int v, int b) => ((v >> b) & 1) == 1;

    /// <summary>Pin names for a number: Pins("B", 4) is B0, B1, B2, B3 (B0 is the low bit).</summary>
    static string[] Pins(string name, int count) => Enumerable.Range(0, count).Select(b => name + b).ToArray();

    static bool Checker(bool[] i) => i[1] ^ i[4];
    static bool Diag(bool[] i) => X(i) == Y(i);
    static bool Frame(bool[] i) => X(i) is 0 or 7 || Y(i) is 0 or 7;
    static bool Stripes(bool[] i) => Bit(X(i) + Y(i), 1);
    static int F(bool[] i) => (i[6] ? 1 : 0) | (i[7] ? 2 : 0) | (i[8] ? 4 : 0);
    static bool Scroll(bool[] i) => X(i) == F(i);
    static bool March(bool[] i) => Bit((X(i) & 3) + (F(i) & 3), 1);
    static bool Cursor(bool[] i) => X(i) < 2 && Y(i) >= 6 && !i[6];

    public static readonly Dictionary<string, ChipSpec> Chips = new ChipSpec[]
    {
        new() { Name = "NAND", Summary = "Y is 0 only when A and B are both 1, otherwise 1. \"Not AND\": every other gate can be built from NANDs.", Cost = 2, Inputs = ["A", "B"], Outputs = ["Y"], Eval = i => [!(i[0] && i[1])], Category = ChipCategory.Gate, IsGate = true },
        new() { Name = "NOT", Summary = "Flips the signal: Y is 1 when A is 0, and 0 when A is 1.", Cost = 2,  Inputs = ["A"], Outputs = ["Y"], Eval = i => [!i[0]], Category = ChipCategory.Gate, IsGate = true },
        new() { Name = "AND", Summary = "Y is 1 only when A and B are both 1.", Cost = 3,  Inputs = ["A", "B"], Outputs = ["Y"], Eval = i => [i[0] && i[1]], Category = ChipCategory.Gate, IsGate = true },
        new() { Name = "OR", Summary = "Y is 1 when A or B (or both) is 1.", Cost = 3,   Inputs = ["A", "B"], Outputs = ["Y"], Eval = i => [i[0] || i[1]], Category = ChipCategory.Gate, IsGate = true },
        new() { Name = "NOR", Summary = "Y is 1 only when A and B are both 0. \"Not OR\": like NAND, every other gate can be built from NORs.", Cost = 4, Inputs = ["A", "B"], Outputs = ["Y"], Eval = i => [!(i[0] || i[1])], Category = ChipCategory.Gate, IsGate = true },
        new() { Name = "XOR", Summary = "Y is 1 when A and B differ, 0 when they are the same.", Cost = 4,  Inputs = ["A", "B"], Outputs = ["Y"], Eval = i => [i[0] ^ i[1]], Category = ChipCategory.Gate, IsGate = true },
        new() { Name = "XNOR", Summary = "Y is 1 when A and B are the same, 0 when they differ. An equality check for one bit.", Cost = 5, Inputs = ["A", "B"], Outputs = ["Y"], Eval = i => [i[0] == i[1]], Category = ChipCategory.Gate, IsGate = true },
        new() { Name = "HALF ADD", Summary = "Adds two bits. SUM is the low bit of A + B, CARRY is 1 when both are 1 (1 + 1 = 10 in binary).", Cost = 6, Inputs = ["A", "B"], Outputs = ["SUM", "CARRY"], Eval = i => [i[0] ^ i[1], i[0] && i[1]], Category = ChipCategory.Arithmetic },
        new() { Name = "FULL ADD", Summary = "Adds three bits: A + B + CIN. SUM is the low bit, COUT the carry into the next column.", Cost = 9, Inputs = ["A", "B", "CIN"], Outputs = ["SUM", "COUT"],
                Eval = i => { int s = (i[0] ? 1 : 0) + (i[1] ? 1 : 0) + (i[2] ? 1 : 0); return [Bit(s, 0), Bit(s, 1)]; }, Category = ChipCategory.Arithmetic },
        new() { Name = "MUX", Summary = "A switch: OUT follows A when SEL is 0, and B when SEL is 1.", Cost = 6, Inputs = ["SEL", "A", "B"], Outputs = ["OUT"], Eval = i => [i[0] ? i[2] : i[1]], Category = ChipCategory.Routing },
        new() { Name = "ADD2", Summary = "Adds two 2-bit numbers (0 to 3 each). A0 and B0 are the low bits; S2 S1 S0 is the sum (0 to 6).", Cost = 14, Inputs = ["A0", "A1", "B0", "B1"], Outputs = ["S0", "S1", "S2"],
                Eval = i => { int s = (i[0] ? 1 : 0) + (i[1] ? 2 : 0) + (i[2] ? 1 : 0) + (i[3] ? 2 : 0); return [Bit(s, 0), Bit(s, 1), Bit(s, 2)]; }, Category = ChipCategory.Arithmetic },
        new() { Name = "EQ3", Summary = "EQ is 1 when the 3-bit numbers A and B are equal.", Cost = 12, Inputs = ["A0", "A1", "A2", "B0", "B1", "B2"], Outputs = ["EQ"],
                Eval = i => [i[0] == i[3] && i[1] == i[4] && i[2] == i[5]], Category = ChipCategory.Routing },
        // Buses (shared with ByteCPU): splitting a 4-bit bus into its wires and joining wires into a bus. Only wiring, so free.
        // A steady 1 (shared with ByteCPU): an unwired input already reads 0. Free, like a wire.
        new() { Name = "HIGH", Summary = "Always 1. Wire it to an input that should stay on, like a LOAD that stores on every tick. An input with nothing wired to it reads 0.", Cost = 0,
                Inputs = [], Outputs = ["Y"], Eval = _ => [true], Category = ChipCategory.Routing },
        new() { Name = "SPLIT4", Summary = "Splits a 4-bit bus into its four wires: B0 is the low bit (worth 1), B3 the high bit (worth 8).", Cost = 0,
                Inputs = ["IN"], InWidths = [4], Outputs = Pins("B", 4), Eval = i => i, Category = ChipCategory.Routing },
        new() { Name = "JOIN4", Summary = "Joins four wires into a 4-bit bus: B0 is the low bit (worth 1), B3 the high bit (worth 8).", Cost = 0,
                Inputs = Pins("B", 4), Outputs = ["OUT"], OutWidths = [4], Eval = i => i, Category = ChipCategory.Routing },
        new() { Name = "CHECKER", Summary = "Shader: ON for every other 2-by-2 square of the 8-by-8 screen, giving a checkerboard.", Cost = 20, Inputs = XY, Outputs = ["ON"], Eval = i => [Checker(i)], Category = ChipCategory.Shader },
        new() { Name = "DIAG", Summary = "Shader: ON where X equals Y, drawing a diagonal line.", Cost = 20,    Inputs = XY, Outputs = ["ON"], Eval = i => [Diag(i)], Category = ChipCategory.Shader },
        new() { Name = "FRAME", Summary = "Shader: ON along the outer edge of the screen (X or Y is 0 or 7).", Cost = 20,   Inputs = XY, Outputs = ["ON"], Eval = i => [Frame(i)], Category = ChipCategory.Shader },
        new() { Name = "STRIPES", Summary = "Shader: diagonal stripes two pixels wide.", Cost = 20, Inputs = XY, Outputs = ["ON"], Eval = i => [Stripes(i)], Category = ChipCategory.Shader },
        new() { Name = "SCROLL", Summary = "Shader: lights the column X that equals the frame number F, so a line sweeps across over time.", Cost = 20, Inputs = ["X0", "X1", "X2", "F0", "F1", "F2"], Outputs = ["ON"], Category = ChipCategory.Shader,
                Eval = i => [(i[0] ? 1 : 0) + (i[1] ? 2 : 0) + (i[2] ? 4 : 0) == (i[3] ? 1 : 0) + (i[4] ? 2 : 0) + (i[5] ? 4 : 0)] },
        new() { Name = "MARCH", Summary = "Shader: stripes that move one step each frame.", Cost = 20, Inputs = ["X0", "X1", "F0", "F1"], Outputs = ["ON"], Category = ChipCategory.Shader,
                Eval = i => [Bit((i[0] ? 1 : 0) + (i[1] ? 2 : 0) + (i[2] ? 1 : 0) + (i[3] ? 2 : 0), 1)] },
        // Memory parts: their outputs are what they stored on the previous clock tick.
        new() { Name = "REG", Summary = "Memory: on each clock tick, stores D. Q shows what D was one tick ago.", Cost = 5, Inputs = ["D"], Outputs = ["Q"], Category = ChipCategory.Memory,
                StateBits = 1, Next = (i, s) => i[0] ? 1 : 0, Eval = _ => [false] },
        new() { Name = "TOGGLE", Summary = "Memory: on each clock tick where T is 1, Q flips. When T is 0, Q stays.", Cost = 8, Inputs = ["T"], Outputs = ["Q"], Category = ChipCategory.Memory,
                StateBits = 1, Next = (i, s) => s ^ (i[0] ? 1 : 0), Eval = _ => [false] },
        new() { Name = "HOLD", Summary = "Memory: on a tick where LOAD is 1, stores D. Otherwise Q keeps its value.", Cost = 10, Inputs = ["D", "LOAD"], Outputs = ["Q"], Category = ChipCategory.Memory,
                StateBits = 1, Next = (i, s) => i[1] ? (i[0] ? 1 : 0) : s, Eval = _ => [false] },
        new() { Name = "COUNT2", Summary = "Memory: a 2-bit counter. On each tick where EN is 1, Q1 Q0 counts up by one (0, 1, 2, 3, then back to 0).", Cost = 16, Inputs = ["EN"], Outputs = ["Q0", "Q1"], Category = ChipCategory.Memory,
                StateBits = 2, Next = (i, s) => i[0] ? s + 1 : s, Eval = _ => [false, false] },
        // The clock itself, for building memory from NAND gates. The evaluator drives its output.
        new() { Name = "CLK", Summary = "The clock signal: 0 while the logic settles, then a short pulse of 1 on every tick. With it, NAND gates wired in loops can remember, just like a REG.", Cost = 1,
                Inputs = [], Outputs = ["CLK"], Category = ChipCategory.Memory, Eval = _ => [false] },
    }.ToDictionary(c => c.Name);

    /// <summary>
    /// Builds a clocked test from one 0/1 pattern per input and a reference model of the device:
    /// given this tick's inputs and the current state, the model returns the outputs and the next state.
    /// </summary>
    static SequenceTest Seq(string[] patterns, Func<bool[], int, (bool[] Out, int Next)> model)
    {
        int ticks = patterns[0].Length;
        var ins = new bool[ticks][];
        var exp = new bool[ticks][];
        int state = 0;
        for (int t = 0; t < ticks; t++)
        {
            ins[t] = patterns.Select(p => p[t] == '1').ToArray();
            (exp[t], state) = model(ins[t], state);
        }
        return new SequenceTest(ins, exp);
    }

    static int N(bool[] i, int from, int count)
    {
        int v = 0;
        for (int b = 0; b < count; b++) if (i[from + b]) v |= 1 << b;
        return v;
    }

    public static readonly Level[] Levels =
    [
        // ---------- Tutorial: build the basic chips, one lesson at a time ----------
        new() { Id = "not", Kind = LevelKind.Lesson, Title = "NOT", Unlocks = "NOT",
            Inputs = ["A"], Outputs = ["OUT"], Spec = Chips["NOT"].Eval,
            Description = "Every chip starts with a single gate. A NAND outputs 0 only when both of its inputs are 1.\n\nBuild a NOT: OUT must always be the opposite of A. The coach on the board will walk you through it." },
        new() { Id = "and", Kind = LevelKind.Lesson, Title = "AND", Unlocks = "AND",
            Inputs = ["A", "B"], Outputs = ["OUT"], Spec = Chips["AND"].Eval,
            Description = "OUT is 1 only when A and B are both 1.\n\nYou now have NOT. NAND means \"not AND\"..." },
        new() { Id = "or", Kind = LevelKind.Lesson, Title = "OR", Unlocks = "OR",
            Inputs = ["A", "B"], Outputs = ["OUT"], Spec = Chips["OR"].Eval,
            Description = "OUT is 1 when A or B (or both) is 1.\n\nHint: A OR B is the same as NOT(NOT A AND NOT B)." },
        new() { Id = "nor", Kind = LevelKind.Lesson, Title = "NOR", Unlocks = "NOR",
            Inputs = ["A", "B"], Outputs = ["OUT"], Spec = Chips["NOR"].Eval,
            Description = "OUT is 1 only when A and B are both 0.\n\nNOR means \"not OR\", just as NAND means \"not AND\"." },
        new() { Id = "xor", Kind = LevelKind.Lesson, Title = "XOR", Unlocks = "XOR",
            Inputs = ["A", "B"], Outputs = ["OUT"], Spec = Chips["XOR"].Eval,
            Description = "OUT is 1 when A and B differ.\n\nXOR is the heart of binary addition." },
        new() { Id = "xnor", Kind = LevelKind.Lesson, Title = "XNOR", Unlocks = "XNOR",
            Inputs = ["A", "B"], Outputs = ["OUT"], Spec = Chips["XNOR"].Eval,
            Description = "OUT is 1 when A and B are the same.\n\nXNOR is the opposite of XOR: a one-bit equality check." },
        new() { Id = "half", Kind = LevelKind.Lesson, Title = "HALF ADD", Unlocks = "HALF ADD",
            Inputs = ["A", "B"], Outputs = ["SUM", "CARRY"], Spec = Chips["HALF ADD"].Eval,
            Description = "Add two 1-bit numbers. 1 + 1 = 10 in binary: SUM is the low bit, CARRY the high bit." },
        new() { Id = "full", Kind = LevelKind.Lesson, Title = "FULL ADD", Unlocks = "FULL ADD",
            Inputs = ["A", "B", "CIN"], Outputs = ["SUM", "COUT"], Spec = Chips["FULL ADD"].Eval,
            Description = "Add three bits: A + B + CIN. Chain these and you can add numbers of any width.\n\nHint: two half adders and one more gate." },
        new() { Id = "mux", Kind = LevelKind.Lesson, Title = "MUX", Unlocks = "MUX",
            Inputs = ["SEL", "A", "B"], Outputs = ["OUT"], Spec = Chips["MUX"].Eval,
            Description = "A multiplexer routes data. When SEL is 0, OUT = A. When SEL is 1, OUT = B." },
        new() { Id = "add2", Kind = LevelKind.Lesson, Title = "ADD2", Unlocks = "ADD2",
            Inputs = ["A0", "A1", "B0", "B1"], Outputs = ["S0", "S1", "S2"], Spec = Chips["ADD2"].Eval,
            Description = "Add two 2-bit numbers (0 to 3). A0 and B0 are the low bits. The result S2 S1 S0 goes up to 6." },
        new() { Id = "eq3", Kind = LevelKind.Lesson, Title = "EQ3", Unlocks = "EQ3",
            Inputs = ["A0", "A1", "A2", "B0", "B1", "B2"], Outputs = ["EQ"], Spec = Chips["EQ3"].Eval,
            Description = "EQ is 1 when the 3-bit numbers A and B are equal.\n\nTwo bits are equal when they are NOT different. Finish this and the contract board opens." },

        // ---------- Memory chapter: clocked circuits ----------
        new() { Id = "m-delay", Kind = LevelKind.Lesson, Chapter = "Memory", Title = "Delay line",
            Inputs = ["IN"], Outputs = ["OUT"],
            Sequence = Seq(["0110100111010010"], (i, s) => ([s == 1], i[0] ? 1 : 0)),
            Description = "Until now every circuit answered instantly. Real chips also remember.\n\nThis board runs on a clock. On every tick the logic settles, then each REG stores what's on its D input and shows it on Q until the next tick.\n\nMake OUT show what IN was one tick ago.\n\nFeeling brave? Skip the REG: the CLK part hands you the clock signal, and NAND gates wired in loops can hold a bit. Two latches in a row, one open while CLK is 0 and one while it is 1, make a flip-flop." },
        new() { Id = "m-toggle", Kind = LevelKind.Lesson, Chapter = "Memory", Title = "TOGGLE", Unlocks = "TOGGLE",
            Inputs = ["T"], Outputs = ["Q"],
            Sequence = Seq(["1101001110110100"], (i, s) => ([s == 1], s ^ (i[0] ? 1 : 0))),
            Description = "Q starts at 0. On every tick where T is 1, Q flips for the next tick. When T is 0 it keeps its value.\n\nHint: feed the REG's own output back into it, through a gate that flips it only when T is 1." },
        new() { Id = "m-hold", Kind = LevelKind.Lesson, Chapter = "Memory", Title = "HOLD", Unlocks = "HOLD",
            Inputs = ["D", "LOAD"], Outputs = ["Q"],
            Sequence = Seq(["1011001101011100", "1000100010010001"], (i, s) => ([s == 1], i[1] ? (i[0] ? 1 : 0) : s)),
            Description = "A register that only listens when told to.\n\nOn a tick where LOAD is 1, store D. Otherwise keep the old value. Q shows what's stored.\n\nHint: a selector can choose between the old value and the new one." },
        new() { Id = "m-count", Kind = LevelKind.Lesson, Chapter = "Memory", Title = "COUNT2", Unlocks = "COUNT2",
            Inputs = ["EN"], Outputs = ["Q0", "Q1"],
            Sequence = Seq(["1111011101111011"], (i, s) => ([(s & 1) == 1, (s & 2) == 2], i[0] ? (s + 1) & 3 : s)),
            Description = "Count clock ticks. Q1 Q0 is a 2-bit number that goes up by one on every tick where EN is 1, wrapping from 3 back to 0.\n\nHint: two REGs hold the count. Adding 1 is a job for a half adder." },

        // ---------- Graphics chapter: how a GPU draws, ending with the splash screen for Lumen Games ----------
        new() { Id = "g-top", Kind = LevelKind.Lesson, Chapter = "Graphics", Title = "Top half", Screen = true,
            Inputs = XY, Outputs = ["ON"], Spec = i => [!i[5]],
            Description = "Your circuit is now a pixel shader. It runs once for every pixel of an 8×8 screen, given that pixel's X and Y (3 bits each), and decides whether the pixel lights up.\n\nLight the top half of the screen." },
        new() { Id = "g-corner", Kind = LevelKind.Lesson, Chapter = "Graphics", Title = "Corner square", Screen = true,
            Inputs = XY, Outputs = ["ON"], Spec = i => [!i[2] && !i[5]],
            Description = "Light the 4×4 square in the top-left corner: the pixels where X is less than 4 and Y is less than 4." },
        new() { Id = "g-quads", Kind = LevelKind.Lesson, Chapter = "Graphics", Title = "Quarters", Screen = true,
            Inputs = XY, Outputs = ["ON"], Spec = i => [i[2] ^ i[5]],
            Description = "Light the top-right and bottom-left quarters, so the screen becomes a big checkerboard of four squares." },
        new() { Id = "g-color", Kind = LevelKind.Lesson, Chapter = "Graphics", Title = "Colours", Screen = true,
            Inputs = XY, Outputs = ["R", "G", "B"], Spec = i => [!i[5], i[2], !i[2] && !i[5]],
            Description = "Pixels have colour. With three outputs, R, G and B, each pixel mixes red, green and blue light.\n\nR = the top half\nG = the right half\nB = the top-left corner square" },
        new() { Id = "checker", Kind = LevelKind.Lesson, Chapter = "Graphics", Title = "Splash screen", Screen = true, Unlocks = "CHECKER",
            Inputs = XY, Outputs = ["ON"], Spec = Chips["CHECKER"].Eval,
            Description = "Lumen Games is building a game console and wants its own graphics chip. Before they hire anyone, they ask for a test piece: the boot screen.\n\nRender a checkerboard of 2×2 squares." },

        // ---------- Contracts: real devices for (fictional) clients ----------
        new() { Id = "fridge-door", Kind = LevelKind.Contract, Budget = 18, Title = "Fridge door module",
            Client = "FrostLine Appliances", Contact = "Mara Lind, product lead", Payout = 150,
            Inputs = ["DOOR", "TIMER", "MUTE"], Outputs = ["LIGHT", "ALARM"],
            Spec = i => [i[0], i[0] && i[1] && !i[2]],
            Description = "Our new smart fridge needs its door logic.\n\nWhen the DOOR is open (1), the LIGHT comes on. TIMER goes to 1 once the door has been open for 30 seconds: if the door is open and the timer has run out, sound the ALARM. Owners can silence the alarm with the MUTE button." },
        new() { Id = "brew", Kind = LevelKind.Contract, Budget = 36, Title = "Espresso interlock",
            Client = "Brewmaster", Contact = "Teo Vance, hardware", Payout = 200,
            Inputs = ["WATER", "BEANS", "CUP", "BUTTON"], Outputs = ["BREW", "REFILL", "NO_CUP"],
            Spec = i => [i[0] && i[1] && i[2] && i[3], !i[0] || !i[1], i[3] && !i[2]],
            Description = "Customers keep brewing onto the drip tray.\n\nOnly BREW when there is WATER, there are BEANS, a CUP is in place and the BUTTON is pressed. Light the REFILL lamp whenever the water or the beans run out. If someone presses the BUTTON without a CUP, light the NO_CUP lamp so they know why nothing happens." },
        new() { Id = "fridge-cool", Kind = LevelKind.Contract, Budget = 28, Title = "Compressor control",
            Client = "FrostLine Appliances", Contact = "Mara Lind, product lead", Payout = 250,
            Inputs = ["TEMP_HI", "DEFROST", "DOOR"], Outputs = ["COOL", "FAN"],
            Spec = i => { bool cool = i[0] && !i[1]; return [cool, cool || (i[2] && !i[1])]; },
            Description = "The door module was perfect. Now the cooling.\n\nRun the compressor (COOL) when the temperature is too high (TEMP_HI), but never during a DEFROST cycle. The FAN runs whenever the compressor does, and also while the DOOR is open so cold air keeps circulating, except during a defrost, when it would blow warm air onto the food." },
        new() { Id = "garage", Kind = LevelKind.Contract, Budget = 40, Title = "Garage door safety",
            Client = "SafeHaven Doors", Contact = "Ruth Okafor, safety engineer", Payout = 300, MinCredits = 250,
            Inputs = ["OPEN", "CLOSE", "BLOCKED"], Outputs = ["UP", "DOWN"],
            Spec = i => [i[0] || (i[1] && i[2]), i[1] && !i[2] && !i[0]],
            Description = "Safety first. The door has two buttons and a light beam that reports BLOCKED when something is under it.\n\nDrive the motor UP when OPEN is pressed, or when CLOSE is pressed but the path is blocked (back off!). Drive it DOWN only when CLOSE is pressed, nothing is blocking, and OPEN is not pressed." },
        new() { Id = "keypad", Kind = LevelKind.Contract, Budget = 35, Title = "Keypad lock",
            Client = "Harbor Security", Contact = "Ines Duarte, field ops", Payout = 350, MinCredits = 250,
            Inputs = ["K0", "K1", "K2", "ARMED"], Outputs = ["UNLOCK", "ALARM"],
            Spec = i => { bool code = i[0] && !i[1] && i[2]; return [code, i[3] && !code]; },
            Description = "Our warehouse keypad sends a 3-bit code on K0 (low bit) to K2. The secret code is 5, which is 101 in binary.\n\nUNLOCK when the code is exactly 5. If the system is ARMED and the code is wrong, raise the ALARM." },
        new() { Id = "elevator", Kind = LevelKind.Contract, Budget = 30, Title = "Floor arrival",
            Client = "Skyward Lifts", Contact = "Jun Park, controls", Payout = 400, MinCredits = 700,
            Inputs = ["CUR0", "CUR1", "CUR2", "DST0", "DST1", "DST2"], Outputs = ["STOP"],
            Spec = i => [N(i, 0, 3) == N(i, 3, 3)],
            Description = "Our lifts serve 8 floors. The car reports its current floor on CUR (3 bits, CUR0 is the low bit) and the passenger's destination on DST.\n\nSignal STOP when the car has arrived at the destination floor." },
        new() { Id = "icemaker", Kind = LevelKind.Contract, Budget = 30, Title = "Ice dispenser",
            Client = "FrostLine Appliances", Contact = "Mara Lind, product lead", Payout = 380, MinCredits = 700,
            Inputs = ["MODE", "CUBED", "CRUSHED", "LOCK"], Outputs = ["CHUTE"],
            Spec = i => [!i[3] && (i[0] ? i[2] : i[1])],
            Description = "Premium models dispense two kinds of ice.\n\nMODE picks the type: 0 means cubed, 1 means crushed. Open the CHUTE when the selected type is requested (CUBED or CRUSHED), unless the child LOCK is on." },
        new() { Id = "vending", Kind = LevelKind.Contract, Budget = 50, Title = "Coin counter",
            Client = "CoinOp Vending", Contact = "Sal Moreno, owner", Payout = 450, MinCredits = 700,
            Inputs = ["A0", "A1", "B0", "B1"], Outputs = ["T0", "T1", "T2", "VEND"],
            Spec = i => { int t = N(i, 0, 2) + N(i, 2, 2); return [Bit(t, 0), Bit(t, 1), Bit(t, 2), t >= 3]; },
            Description = "Our machines take coins in two slots. Each slot reports how many coins it holds, 0 to 3, as a 2-bit number (A1 A0 and B1 B0).\n\nShow the TOTAL on T2 T1 T0 and VEND once the total reaches 3 coins, the price of a snack." },
        new() { Id = "crossing", Kind = LevelKind.Contract, Budget = 40, Title = "Pedestrian crossing",
            Client = "Metro Transit", Contact = "Dana Wiik, traffic systems", Payout = 500, MinCredits = 700,
            Inputs = ["WALK", "NIGHT", "SIREN"], Outputs = ["WALK_GO", "CAR_GO", "ALL_RED"],
            Spec = i => { bool walk = i[0] && !i[1] && !i[2]; return [walk, !walk && !i[2], i[2]]; },
            Description = "A crossing for a busy street.\n\nPedestrians get WALK_GO when someone pressed WALK, except at NIGHT (the crossing is closed) and whenever an emergency SIREN is near. Cars get CAR_GO whenever pedestrians don't, except during a siren: then every light shows ALL_RED." },

        // ---------- More jobs for the random contract board ----------
        new() { Id = "seatbelt", Kind = LevelKind.Contract, Budget = 26, Title = "Seatbelt chime",
            Client = "Northway Motors", Contact = "Ola Brandt, cabin electronics", Payout = 160,
            Inputs = ["IGNITION", "SEAT", "BELT", "DOOR"], Outputs = ["CHIME"],
            Spec = i => [i[0] && ((i[1] && !i[2]) || i[3])],
            Description = "Every car needs one.\n\nSound the CHIME when the IGNITION is on and someone is in the SEAT, but their BELT isn't buckled. With the ignition on, it also chimes while a DOOR is open." },
        new() { Id = "stairs", Kind = LevelKind.Contract, Budget = 30, Title = "Three-way stair light",
            Client = "Casa Lights", Contact = "Pia Romero, installer", Payout = 180,
            Inputs = ["DOWN_SW", "MID_SW", "UP_SW", "MASTER"], Outputs = ["LIGHT"],
            Spec = i => [(i[0] ^ i[1] ^ i[2]) && !i[3]],
            Description = "A light switch at the bottom of the stairs, one on the landing and one at the top. Flipping any one of them must toggle the LIGHT.\n\nThe house also has a MASTER off switch: when it's on, the light stays off whatever the stair switches say." },
        new() { Id = "doorbell", Kind = LevelKind.Contract, Budget = 20, Title = "Smart doorbell",
            Client = "Porchlight", Contact = "Eli Hart, firmware", Payout = 170,
            Inputs = ["PRESS", "MOTION", "NIGHT"], Outputs = ["CHIME", "CAMERA", "LAMP"],
            Spec = i => [i[0], i[0] || i[1], (i[0] || i[1]) && i[2]],
            Description = "Our doorbell does three things.\n\nCHIME when the button is PRESSed. Turn the CAMERA on when the button is pressed or there is MOTION on the porch. Switch the porch LAMP on for motion or a press, but only at NIGHT." },
        new() { Id = "sprinkler", Kind = LevelKind.Contract, Budget = 30, Title = "Garden sprinkler",
            Client = "GreenThumb", Contact = "Noor Aziz, irrigation", Payout = 190,
            Inputs = ["DRY", "RAIN", "DAY", "MANUAL"], Outputs = ["WATER"],
            Spec = i => [!i[1] && ((i[0] && !i[2]) || i[3])],
            Description = "Water the lawn only when it needs it.\n\nOpen the valve (WATER) when the soil is DRY, it isn't RAINing, and it isn't DAYtime (watering at night wastes less). The gardener can also turn it on by hand with MANUAL, but never while it's raining." },
        new() { Id = "washer", Kind = LevelKind.Contract, Budget = 24, Title = "Washer door lock",
            Client = "Spinner Home", Contact = "Lena Voss, appliance safety", Payout = 260, MinCredits = 250,
            Inputs = ["RUNNING", "WATER", "HANDLE"], Outputs = ["LOCKED", "OPEN"],
            Spec = i => { bool locked = i[0] || i[1]; return [locked, i[2] && !locked]; },
            Description = "Nobody wants a flooded laundry room.\n\nKeep the door LOCKED while the drum is RUNNING or there is still WATER inside. When the HANDLE is pulled and the door isn't locked, OPEN it." },
        new() { Id = "microwave", Kind = LevelKind.Contract, Budget = 32, Title = "Microwave interlock",
            Client = "Kitchenly", Contact = "Omar Said, product safety", Payout = 280, MinCredits = 250,
            Inputs = ["SHUT", "START", "TIME_LEFT"], Outputs = ["HEAT", "LAMP"],
            Spec = i => { bool heat = i[0] && i[1] && i[2]; return [heat, !i[0] || heat]; },
            Description = "The magnetron must never run with the door open.\n\nHEAT only when the door is SHUT, START was pressed and there is TIME_LEFT on the timer. The inside LAMP is on while the door is open, and while heating." },
        new() { Id = "charger", Kind = LevelKind.Contract, Budget = 32, Title = "Battery charger",
            Client = "VoltCell", Contact = "Tariq Lund, power systems", Payout = 300, MinCredits = 250,
            Inputs = ["PLUGGED", "FULL", "HOT"], Outputs = ["CHARGE", "GREEN", "RED"],
            Spec = i => [i[0] && !i[1] && !i[2], i[0] && i[1], i[2]],
            Description = "A charger for our power banks.\n\nCHARGE while PLUGGED in, unless the battery is already FULL or running HOT. Light the GREEN lamp when it's plugged in and full. Light the RED lamp whenever it's too hot." },
        new() { Id = "drone", Kind = LevelKind.Contract, Budget = 24, Title = "Return-to-home",
            Client = "SkyBee Drones", Contact = "Mei Tan, flight software", Payout = 280, MinCredits = 250,
            Inputs = ["BATT_LOW", "NO_SIG", "MANUAL"], Outputs = ["RETURN", "BEEP"],
            Spec = i => [(i[0] || i[1]) && !i[2], i[0]],
            Description = "Our drones keep flying away.\n\nFly home (RETURN) when the battery is low (BATT_LOW) or the controller signal is lost (NO_SIG), unless the pilot has taken MANUAL control. BEEP whenever the battery is low." },
        new() { Id = "pool", Kind = LevelKind.Contract, Budget = 24, Title = "Pool gate alarm",
            Client = "AquaSafe", Contact = "Ivo Petrov, safety", Payout = 260, MinCredits = 250,
            Inputs = ["GATE", "ADULT", "NIGHT"], Outputs = ["ALARM"],
            Spec = i => [i[0] && (!i[1] || i[2])],
            Description = "Kids and pools don't mix.\n\nSound the ALARM when the pool GATE opens and no ADULT is nearby. At NIGHT the alarm sounds for any open gate, adult or not." },
        new() { Id = "voter", Kind = LevelKind.Contract, Budget = 40, Title = "Triple-redundant sensor",
            Client = "Orbital Avionics", Contact = "Freya Holm, avionics", Payout = 480, MinCredits = 700,
            Inputs = ["A", "B", "C"], Outputs = ["VOTE", "FAULT"],
            Spec = i => { int n = (i[0] ? 1 : 0) + (i[1] ? 1 : 0) + (i[2] ? 1 : 0); return [n >= 2, n is 1 or 2]; },
            Description = "Aircraft carry three copies of every critical sensor.\n\nVOTE is whatever at least two of A, B and C agree on. Raise FAULT when the three sensors don't all agree.\n\nHint: count the ones. You have a chip that counts three bits." },
        new() { Id = "parity", Kind = LevelKind.Contract, Budget = 30, Title = "Parity bit",
            Client = "DataStream Networks", Contact = "Sana Iqbal, protocols", Payout = 420, MinCredits = 700,
            Inputs = ["D0", "D1", "D2", "D3"], Outputs = ["PARITY"],
            Spec = i => [i[0] ^ i[1] ^ i[2] ^ i[3]],
            Description = "We add a check bit to every packet so we can spot flipped bits.\n\nPARITY must be 1 when an odd number of D0 to D3 are 1, so the total count of ones (data plus parity) is always even." },
        new() { Id = "decoder", Kind = LevelKind.Contract, Budget = 60, Title = "Sign segment decoder",
            Client = "Lumina Signs", Contact = "Rafael Cruz, LED signs", Payout = 520, MinCredits = 700,
            Inputs = ["S0", "S1", "EN"], Outputs = ["L0", "L1", "L2", "L3"],
            Spec = i => { int s = N(i, 0, 2); return [i[2] && s == 0, i[2] && s == 1, i[2] && s == 2, i[2] && s == 3]; },
            Description = "Our shop sign has four lamps. The controller sends a lamp number on S1 S0 (0 to 3).\n\nLight exactly that lamp (L0 to L3) while the sign is ENabled, and none of them when it isn't." },
        new() { Id = "greenhouse", Kind = LevelKind.Contract, Budget = 30, Title = "Greenhouse climate",
            Client = "GreenThumb", Contact = "Noor Aziz, irrigation", Payout = 450, MinCredits = 700,
            Inputs = ["T0", "T1", "WIND"], Outputs = ["VENT", "HEATER"],
            Spec = i => { int t = N(i, 0, 2); return [t >= 2 && !i[2], t == 0]; },
            Description = "The sprinklers worked out. Now the greenhouse.\n\nThe thermometer reports a temperature level from 0 (cold) to 3 (hot) on T1 T0. Open the VENT at level 2 or above, but never in strong WIND. Run the HEATER at level 0." },
        new() { Id = "mux4", Kind = LevelKind.Contract, Budget = 45, Title = "4-way data selector",
            Client = "DataStream Networks", Contact = "Sana Iqbal, protocols", Payout = 650, MinCredits = 1400,
            Inputs = ["SEL0", "SEL1", "D0", "D1", "D2", "D3"], Outputs = ["OUT"],
            Spec = i => [i[2 + N(i, 0, 2)]],
            Description = "Our router picks one of four data lines.\n\nSEL1 SEL0 is a line number from 0 to 3. Pass that data line (D0 to D3) through to OUT." },
        new() { Id = "pinball", Kind = LevelKind.Contract, Budget = 45, Title = "Score adder",
            Client = "Arcadia Pinball", Contact = "Bea Lindqvist, cabinet hardware", Payout = 650, MinCredits = 1400,
            Inputs = ["A0", "A1", "B0", "B1", "CIN"], Outputs = ["S0", "S1", "COUT"],
            Spec = i => { int t = N(i, 0, 2) + N(i, 2, 2) + (i[4] ? 1 : 0); return [Bit(t, 0), Bit(t, 1), Bit(t, 2)]; },
            Description = "Our score counter is built from 2-bit slices chained together.\n\nAdd A (A1 A0) and B (B1 B0) plus the carry coming in from the slice below (CIN). Output the 2-bit sum on S1 S0 and the carry out to the next slice on COUT." },
        new() { Id = "vault", Kind = LevelKind.Contract, Budget = 36, Title = "Two-person vault",
            Client = "Ironclad Bank", Contact = "Victor Hale, security", Payout = 600, MinCredits = 1400,
            Inputs = ["KEY_A", "KEY_B", "TIMELOCK"], Outputs = ["OPEN", "ALERT"],
            Spec = i => [i[0] && i[1] && !i[2], i[2] && (i[0] || i[1])],
            Description = "Our vault needs two managers turning their keys at the same time.\n\nOPEN only when KEY_A and KEY_B are both turned and the TIMELOCK isn't active. If anyone turns a key while the time lock is active, send an ALERT to the security desk." },

        // ---------- Clocked contracts (need the memory chapter) ----------
        new() { Id = "bike-light", Kind = LevelKind.Contract, Budget = 16, Title = "Bike light",
            Client = "Pedalo Bikes", Contact = "Finn Ekberg, e-bikes", Payout = 140,
            Inputs = ["DARK", "MOVING", "BUTTON", "BRAKE"], Outputs = ["LIGHT", "REAR"],
            Spec = i => { bool light = i[2] || (i[0] && i[1]); return [light, light || i[3]]; },
            Description = "Our e-bike lights should look after themselves.\n\nSwitch the LIGHT on when it's DARK and the bike is MOVING. The rider can also force it on with the BUTTON at any time. The REAR light is on whenever the headlight is, and also while the BRAKE is pulled." },
        new() { Id = "dryer", Kind = LevelKind.Contract, Budget = 12, Title = "Hand dryer",
            Client = "DryJet", Contact = "Kim Sandoval, product design", Payout = 130,
            Inputs = ["HANDS", "HOT"], Outputs = ["FAN", "HEATER"],
            Spec = i => [i[0] || i[1], i[0] && !i[1]],
            Description = "A dryer for public washrooms.\n\nRun the FAN while HANDS are under it. The HEATER runs too, except when the element is already too HOT. While the element is too hot, keep the FAN running to cool it down, even with no hands there." },
        new() { Id = "gray", Kind = LevelKind.Contract, Budget = 14, Title = "Rotary encoder",
            Client = "Rotor Instruments", Contact = "Hugo Feld, sensors", Payout = 400, MinCredits = 700,
            Inputs = ["B0", "B1", "B2"], Outputs = ["G0", "G1", "G2"],
            Spec = i => [i[0] ^ i[1], i[1] ^ i[2], i[2]],
            Description = "Our volume knob reports its position as a 3-bit number on B2 B1 B0. When two bits flip at once, the reader sometimes catches one before the other and the volume jumps.\n\nConvert the position to Gray code, where only one bit changes per step: G2 = B2, G1 = B2 XOR B1 and G0 = B1 XOR B0." },
        new() { Id = "press", Kind = LevelKind.Contract, Budget = 20, Title = "Press detector",
            Client = "Porchlight", Contact = "Eli Hart, firmware", Payout = 460, MinCredits = 700, Requires = ["m-delay"],
            Inputs = ["PRESS"], Outputs = ["PULSE"],
            Sequence = Seq(["0111001101000111"], (i, s) => ([i[0] && s == 0], i[0] ? 1 : 0)),
            Description = "Holding the doorbell button rings it over and over. We only want one ring per press.\n\nSend a PULSE on the tick the button goes from released to PRESSed, and only on that tick." },
        new() { Id = "blinker", Kind = LevelKind.Contract, Budget = 24, Title = "Turn signal",
            Client = "Northway Motors", Contact = "Ola Brandt, cabin electronics", Payout = 500, MinCredits = 700, Requires = ["m-toggle"],
            Inputs = ["TURN"], Outputs = ["LAMP"],
            Sequence = Seq(["0111111100111110"], (i, s) => ([s == 1], i[0] ? 1 - s : 0)),
            Description = "The seatbelt chime was spot on. Now the indicator.\n\nWhile the TURN stalk is on, the LAMP blinks: on one tick, off the next, starting with off. When the stalk goes back, the lamp turns off and the next blink starts from off again." },
        new() { Id = "turnstile", Kind = LevelKind.Contract, Budget = 30, Title = "Metro turnstile",
            Client = "Metro Transit", Contact = "Dana Wiik, traffic systems", Payout = 520, MinCredits = 700, Requires = ["m-hold"],
            Inputs = ["COIN", "PUSH"], Outputs = ["OPEN"],
            Sequence = Seq(["0100001000100100", "0010010100110010"], (i, s) => ([s == 1], i[0] ? 1 : i[1] ? 0 : s)),
            Description = "The classic.\n\nThe turnstile starts locked. A COIN unlocks it (OPEN from the next tick). Pushing through (PUSH) while it's open locks it again. Pushing a locked turnstile does nothing, and a coin always wins if both happen at once." },
        new() { Id = "traffic", Kind = LevelKind.Contract, Budget = 50, Title = "Traffic light cycle",
            Client = "Metro Transit", Contact = "Dana Wiik, traffic systems", Payout = 650, MinCredits = 1400, Requires = ["m-count"],
            Inputs = ["RUN"], Outputs = ["GREEN", "AMBER", "RED"],
            Sequence = Seq(["1111111101111111"], (i, s) => ([s == 0, s is 1 or 3, s is 2 or 3], i[0] ? (s + 1) & 3 : s)),
            Description = "A four-phase traffic light: GREEN, then AMBER, then RED, then RED and AMBER together, then back to GREEN.\n\nThe light moves to the next phase on every tick while RUN is on, and stays put while it's off. It starts on GREEN." },
        new() { Id = "credit", Kind = LevelKind.Contract, Budget = 50, Title = "Coin credit",
            Client = "CoinOp Vending", Contact = "Sal Moreno, owner", Payout = 620, MinCredits = 1400, Requires = ["m-count"],
            Inputs = ["COIN"], Outputs = ["VEND"],
            Sequence = Seq(["0101101100111010"], (i, s) => ([i[0] && s == 2], i[0] ? (s == 2 ? 0 : s + 1) : s)),
            Description = "The coin counter was a hit. The new machines take one coin at a time.\n\nCount the coins as they come in. On the tick the third coin arrives, VEND, and start counting from zero again." },

        new() { Id = "debounce", Kind = LevelKind.Contract, Budget = 16, Title = "Button debouncer",
            Client = "Arcadia Pinball", Contact = "Bea Lindqvist, cabinet hardware", Payout = 460, MinCredits = 700, Requires = ["m-delay"],
            Inputs = ["IN"], Outputs = ["OUT"],
            Sequence = Seq(["0101100111011110"], (i, s) => ([i[0] && s == 1], i[0] ? 1 : 0)),
            Description = "Our flipper buttons chatter: one press flickers on and off for a moment before it settles.\n\nOnly pass a press through when it's real: OUT is 1 on a tick where IN is 1 and was also 1 on the tick before." },

        // Bitsy Robotics: a garage startup and its parcel robot, from the first job to the production run.
        new() { Id = "bitsy-bump", Kind = LevelKind.Contract, Budget = 20, Story = true, Title = "Bumpers",
            Client = "Bitsy Robotics", Contact = "Juno Reyes, founder", Payout = 200,
            Inputs = ["BUMP_L", "BUMP_R"], Outputs = ["STOP", "TURN_L", "TURN_R"],
            Spec = i => [i[0] || i[1], i[1] && !i[0], i[0] && !i[1]],
            Description = "We're two people in a garage building Bitsy, a little robot that carries parcels around offices. Our prototype keeps driving into walls.\n\nBitsy has a bumper on each side. STOP whenever either one is pressed. If only the left bumper (BUMP_L) hits, TURN_R away from it; if only the right one hits, TURN_L. If both hit, just stop." },
        new() { Id = "bitsy-line", Kind = LevelKind.Contract, Budget = 20, Story = true, Title = "Line follower",
            Client = "Bitsy Robotics", Contact = "Juno Reyes, founder", Payout = 240, Requires = ["bitsy-bump"],
            Inputs = ["SEN_L", "SEN_C", "SEN_R"], Outputs = ["MOTOR_L", "MOTOR_R", "LOST"],
            Spec = i => [i[1] || i[2], i[1] || i[0], !i[0] && !i[1] && !i[2]],
            Description = "No more dents in the walls, thank you! Next, Bitsy should follow the tape lines we stuck on the office floor.\n\nThree sensors look down: SEN_L, SEN_C and SEN_R are 1 when they see the line. Run the left motor (MOTOR_L) when the centre or right sensor sees it, and the right motor (MOTOR_R) when the centre or left one does. That steers Bitsy back onto the line. If no sensor sees it, Bitsy is LOST." },
        new() { Id = "bitsy-battery", Kind = LevelKind.Contract, Budget = 24, Story = true, Title = "Battery check",
            Client = "Bitsy Robotics", Contact = "Juno Reyes, founder", Payout = 320, MinCredits = 250, Requires = ["bitsy-line"],
            Inputs = ["B0", "B1", "DOCKED"], Outputs = ["GO_HOME", "CHARGE", "LOW"],
            Spec = i => { int b = N(i, 0, 2); return [b <= 1 && !i[2], i[2] && b < 3, b == 0]; },
            Description = "We showed Bitsy to our first real customer, and it ran out of power halfway across their office. Embarrassing.\n\nThe battery reports its level from 0 (empty) to 3 (full) on B1 B0. At level 1 or below, GO_HOME unless Bitsy is already DOCKED. While docked, CHARGE until the level reaches 3. Light the LOW lamp at level 0." },
        new() { Id = "bitsy-brake", Kind = LevelKind.Contract, Budget = 32, Story = true, Title = "Safe distance",
            Client = "Bitsy Robotics", Contact = "Juno Reyes, founder", Payout = 460, MinCredits = 700, Requires = ["bitsy-battery"],
            Inputs = ["D0", "D1", "S0", "S1"], Outputs = ["BRAKE"],
            Spec = i => [N(i, 0, 2) < N(i, 2, 2)],
            Description = "Good news: we signed our first customer, and Bitsy now drives between real people with real coffee.\n\nThe front sensor reports the distance to whatever is ahead on D1 D0 (0 to 3), and the wheels report the speed on S1 S0 (0 to 3). BRAKE when the distance is less than the speed." },
        new() { Id = "bitsy-warn", Kind = LevelKind.Contract, Budget = 22, Story = true, Title = "Bump memory",
            Client = "Bitsy Robotics", Contact = "Juno Reyes, founder", Payout = 520, MinCredits = 700, Requires = ["bitsy-brake", "m-hold"],
            Inputs = ["HIT", "RESET"], Outputs = ["WARN"],
            Sequence = Seq(["0100000010001000", "0000100000000110"], (i, s) => ([s == 1], i[1] ? 0 : i[0] ? 1 : s)),
            Description = "A customer says Bitsy nudged their desk while nobody was watching. They want to know when it happens.\n\nWhen HIT is 1, turn the WARN lamp on from the next tick and keep it on, even after the bump is over, until someone presses RESET. If both happen on the same tick, RESET wins." },
        new() { Id = "bitsy-parcels", Kind = LevelKind.Contract, Budget = 80, Story = true, Title = "Parcel slots",
            Client = "Bitsy Robotics", Contact = "Juno Reyes, founder", Payout = 950, MinCredits = 1400, Requires = ["bitsy-warn", "m-count"],
            Inputs = ["LOAD", "DROP"], Outputs = ["FULL", "EMPTY"],
            Sequence = Seq(["1101100011101000", "0000110110010111"], (i, s) =>
                ([s == 3, s == 0], i[0] && !i[1] ? Math.Min(s + 1, 3) : i[1] && !i[0] ? Math.Max(s - 1, 0) : s)),
            Description = "Bitsy is going into production! One last job before the first hundred roll off the line.\n\nBitsy carries up to 3 parcels. Keep count: LOAD adds one and DROP takes one away. The count can't go above 3 or below 0, and if both happen on the same tick it stays the same. Light FULL at 3 parcels and EMPTY at 0. The count starts at 0." },

        // Lumen Games hires you for graphics work: the shader jobs.
        new() { Id = "diag", Kind = LevelKind.Contract, Budget = 30, Story = true, Title = "Loading bar", Screen = true, Unlocks = "DIAG",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 600, MinCredits = 1400, Requires = ["checker"],
            Inputs = XY, Outputs = ["ON"], Spec = Chips["DIAG"].Eval,
            Description = "Your splash screen won us over. We're building a console and we want our own graphics chip, and you're the first engineer we've hired for it.\n\nThe loading screen needs a diagonal sweep: light up the pixels where X equals Y. You built something for this already." },
        new() { Id = "frame", Kind = LevelKind.Contract, Budget = 70, Story = true, Title = "HUD border", Screen = true, Unlocks = "FRAME",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 700, MinCredits = 1400, Requires = ["diag"],
            Inputs = XY, Outputs = ["ON"], Spec = Chips["FRAME"].Eval,
            Description = "Draw a 1-pixel border around the screen for the HUD: X is 0 or 7, or Y is 0 or 7.\n\n7 is 111 in binary, 0 is 000." },
        new() { Id = "stripes", Kind = LevelKind.Contract, Budget = 40, Story = true, Title = "Speed lines", Screen = true, Unlocks = "STRIPES",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 700, MinCredits = 1400, Requires = ["frame"],
            Inputs = XY, Outputs = ["ON"], Spec = Chips["STRIPES"].Eval,
            Description = "Racing mode needs diagonal speed lines: a pixel is ON when bit 1 of (X + Y) is set.\n\nOnly the low two bits of X and Y matter. Your adder can help." },
        new() { Id = "final", Kind = LevelKind.Contract, Budget = 100, Story = true, Title = "First frame (RGB)", Screen = true,
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 1500, MinCredits = 1400,
            Requires = ["diag", "frame", "stripes"],
            Inputs = XY, Outputs = ["R", "G", "B"],
            Spec = i => [Frame(i), Diag(i), Stripes(i) && !Frame(i)],
            Description = "The big one: the first full-colour frame from our own chip. Each pixel now has three outputs.\n\nR = border\nG = diagonal\nB = speed lines, but not on the border\n\nYour shader chips will make this quick." },

        // Lumen Games, part two: animation. The frame number joins X and Y as shader inputs.
        new() { Id = "frame-timer", Kind = LevelKind.Contract, Budget = 50, Story = true, Title = "Frame timer",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 900, MinCredits = 1400, Requires = ["final", "m-count"],
            Inputs = ["VSYNC"], Outputs = ["F0", "F1", "F2"],
            Sequence = Seq(["1111101111111111"], (i, s) => ([(s & 1) == 1, (s & 2) == 2, (s & 4) == 4], i[0] ? (s + 1) & 7 : s)),
            Description = "The still frame shipped. Now we want things to move.\n\nThe screen sends VSYNC each time it finishes drawing a frame. Count frames on F2 F1 F0: go up by one on every tick with VSYNC, wrapping from 7 back to 0. Your shaders will get this frame number as an input." },
        new() { Id = "scroll", Kind = LevelKind.Contract, Budget = 30, Story = true, Screen = true, Unlocks = "SCROLL", Title = "Scrolling column",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 900, MinCredits = 1400, Requires = ["frame-timer"],
            Inputs = XYF, Outputs = ["ON"], Spec = i => [Scroll(i)],
            Description = "Your first animated shader. Besides X and Y, it now gets the frame number F (3 bits, 0 to 7) and runs for every pixel of all 8 frames.\n\nLight the column where X equals F, so a bar sweeps from left to right." },
        new() { Id = "march", Kind = LevelKind.Contract, Budget = 40, Story = true, Screen = true, Unlocks = "MARCH", Title = "Marching stripes",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 1000, MinCredits = 1400, Requires = ["scroll"],
            Inputs = XYF, Outputs = ["ON"], Spec = i => [March(i)],
            Description = "Loading screens need marching stripes.\n\nA pixel is ON when bit 1 of (X + F) is set, using only the low two bits of X and F. The stripes shuffle along by one column every frame." },
        new() { Id = "cursor", Kind = LevelKind.Contract, Budget = 36, Story = true, Screen = true, Title = "Blinking cursor",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 1000, MinCredits = 1400, Requires = ["march"],
            Inputs = XYF, Outputs = ["ON"], Spec = i => [Cursor(i)],
            Description = "The text console needs a cursor.\n\nDraw a 2×2 block in the bottom-left corner (X is 0 or 1, Y is 6 or 7) that blinks: visible on even frames (F0 is 0), hidden on odd ones." },
        new() { Id = "anim-final", Kind = LevelKind.Contract, Budget = 110, Story = true, Screen = true, Title = "Animated title (RGB)",
            Client = "Lumen Games", Contact = "Kira Sato, tech art", Payout = 2500, MinCredits = 1400, Requires = ["cursor"],
            Inputs = XYF, Outputs = ["R", "G", "B"],
            Spec = i => [Frame(i), Scroll(i), March(i) && !Frame(i)],
            Description = "The console's boot animation, in full colour.\n\nR = border\nG = the scrolling column\nB = marching stripes, but not on the border\n\nYour shader chips will do most of the work." },

        new() { Id = "sandbox", Kind = LevelKind.Sandbox, Title = "Sandbox",
            Inputs = ["IN0", "IN1", "IN2", "IN3"], Outputs = ["OUT0", "OUT1", "OUT2", "OUT3"],
            Description = "Free build with every chip you've unlocked. No tests: click inputs to toggle them and watch the signals flow." },
    ];

    public static int InCount(Node n) => n.Type switch
    {
        "IN" => 0,
        "OUT" => 1,
        _ => Chips[n.Type].Inputs.Length,
    };

    public static int OutCount(Node n) => n.Type switch
    {
        "IN" => 1,
        "OUT" => 0,
        _ => Chips[n.Type].Outputs.Length,
    };

    /// <summary>Parts the player may use in a level: NAND plus everything unlocked by other solved levels.</summary>
    public static List<string> Available(Level level, ISet<string> completed)
    {
        var list = new List<string> { "NAND" };
        // Memory parts come with the memory chapter and are then usable in contracts, the sandbox and the workshop
        // (not in the basics lessons).
        bool memory = Career.TutorialDone(completed) &&
            (level.Kind == LevelKind.Lesson && level.Chapter == "Memory" || level.Kind is LevelKind.Contract or LevelKind.Sandbox or LevelKind.Workshop);
        if (memory) list.Add("REG");
        // Buses: where chips with bus pins get built and tried out, and on any level with bus terminals.
        if (level.HasBuses || Career.TutorialDone(completed) && level.Kind is LevelKind.Sandbox or LevelKind.Workshop)
            list.AddRange(["SPLIT4", "JOIN4"]);
        if (Career.TutorialDone(completed) && level.Kind is LevelKind.Contract or LevelKind.Sandbox or LevelKind.Workshop) list.Add("HIGH");
        // The bare clock signal, for latches built from gates: only where loops are allowed.
        if (memory && (level.IsSequential || level.IsSandbox)) list.Add("CLK");
        foreach (var l in Levels)
            if (l.Unlocks is { } u && completed.Contains(l.Id) && u != level.Unlocks)
                list.Add(u);
        if (!memory) list.RemoveAll(p => Chips[p].IsStateful);
        return list;
    }

    public static CircuitData NewCircuit(Level level)
    {
        var c = new CircuitData();
        double inTop = 48, outTop = 48 + (level.Inputs.Length - level.Outputs.Length) * 36;
        for (int i = 0; i < level.Inputs.Length; i++) c.Add("IN", 0, inTop + i * 72, i);
        for (int i = 0; i < level.Outputs.Length; i++) c.Add("OUT", 528, Math.Max(48, outTop) + i * 72, i);
        return c;
    }

    /// <summary>Checks that a saved circuit still matches the level definition.</summary>
    public static bool IsValid(CircuitData c, Level level)
    {
        if (c.Nodes.Any(n => !n.IsIO && !Chips.ContainsKey(n.Type))) return false;
        var ins = c.Nodes.Where(n => n.Type == "IN").Select(n => n.Index).Order().ToList();
        var outs = c.Nodes.Where(n => n.Type == "OUT").Select(n => n.Index).Order().ToList();
        return ins.SequenceEqual(Enumerable.Range(0, level.Inputs.Length))
            && outs.SequenceEqual(Enumerable.Range(0, level.Outputs.Length));
    }
}
