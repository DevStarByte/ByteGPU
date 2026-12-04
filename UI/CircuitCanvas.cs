using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>The interactive board: place chips, route traces, toggle inputs, watch signals.</summary>
public sealed class CircuitCanvas : Control
{
    public CircuitData Circuit { get; private set; } = new();
    public Level Level { get; private set; } = Library.Levels[0];
    public bool[] LiveInputs { get; private set; } = [];
    public bool HasCycle { get; private set; }
    bool loopsAllowed;

    /// <summary>Index of the truth-table row matching the live inputs.</summary>
    public int LiveRow => LiveInputs.Select((b, i) => b ? 1 << i : 0).Sum();

    string? placingType;
    public string? PlacingType
    {
        get => placingType;
        set
        {
            placingType = value;
            InvalidateVisual();
            PlacingChanged?.Invoke();
        }
    }

    public event Action? PlacingChanged;

    /// <summary>A wire was refused because its ends carry different numbers of bits (output width, input width).</summary>
    public event Action<int, int>? WidthMismatch;

    /// <summary>Raised whenever the circuit structure or layout changes (used for re-testing and saving).</summary>
    public event Action? CircuitChanged;
    /// <summary>Raised when an input terminal is toggled.</summary>
    public event Action? InputsChanged;
    /// <summary>Raised when parts are only moved (logic unchanged): save, but keep test results.</summary>
    public event Action? LayoutChanged;

    /// <summary>While a test run plays back, the board can't be edited (and plays its own sounds).</summary>
    public bool Locked { get; set; }

    /// <summary>Show the wanted value under each output (only once tests have run).</summary>
    public bool ShowWanted
    {
        get => showWanted;
        set { showWanted = value; InvalidateVisual(); }
    }
    bool showWanted;

    /// <summary>Drive the input terminals from outside (test playback).</summary>
    public void SetInputs(bool[] values)
    {
        LiveInputs = (bool[])values.Clone();
        Recompute();
        InputsChanged?.Invoke();
    }

    /// <summary>Global setting: animated dots on live wires.</summary>
    public static bool FlowEnabled { get; set; } = true;

    /// <summary>Global setting: wires run straight from pin to pin instead of as routed traces.</summary>
    public static bool StraightWires { get; set; }

    /// <summary>Show the control hints along the bottom edge.</summary>
    public bool ShowHints { get; set; } = true;

    // Signal flow: dots travel along high wires from output to input.
    const double FlowSpacing = 18, FlowSpeed = 46;
    static readonly IBrush FlowBrush = Tokens.TextPrimary;
    double flowTime;
    bool hasLiveWire, frameRequested, attached;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        attached = true;
        RequestFrame();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        attached = false;
        base.OnDetachedFromVisualTree(e);
    }

    void RequestFrame()
    {
        if (frameRequested || !attached || TopLevel.GetTopLevel(this) is not { } top) return;
        frameRequested = true;
        top.RequestAnimationFrame(t =>
        {
            frameRequested = false;
            flowTime = t.TotalSeconds;
            if (hasLiveWire && FlowEnabled) InvalidateVisual();
            RequestFrame();
        });
    }

    const double GridMinor = 24, GridMajor = 120, Snap = 12;

    Evaluator? live;
    bool[] liveOutputs = [], liveWanted = [];
    Vector pan = new(60, 40);
    double zoom = 1;
    /// <summary>Keep fitting the circuit to the view on resize until the player pans or zooms.</summary>
    bool autoFit = true;

    enum DragMode { None, Node, Wire, Pan, Marquee, Note }
    record struct PinRef(Node Node, int Pin, bool Output);

    DragMode drag;
    Node? dragNode;
    Point dragAnchor, marqueeStart;
    readonly Dictionary<int, Point> dragStart = [];
    string? pendingMoveSnapshot;

    // Selection, undo history and a clipboard shared by every level.
    readonly HashSet<int> selected = [];
    readonly List<string> undo = [], redo = [];
    const int HistoryLimit = 100;
    static CircuitData? clipboard;

    public bool CanUndo => undo.Count > 0;
    /// <summary>Raised after an undo (for the "Second thoughts" counter).</summary>
    public event Action? Undone;
    public bool CanRedo => redo.Count > 0;
    public event Action? HistoryChanged;

    /// <summary>Part types allowed on this board; pasted parts outside this set are dropped.</summary>
    public IReadOnlyCollection<string> AvailableParts { get; set; } = [];
    Point pressScreen, mouseScreen, mouseWorld;
    bool moved;
    PinRef wireStart;
    /// <summary>A wire was dropped on a pin with Ctrl held: it stays on the cursor for more connections until Ctrl is let go.</summary>
    bool wireHeld;
    Node? hoverNode;
    Wire? hoverWire;
    PinRef? hoverPin;
    Note? dragNote, hoverNote;

    /// <summary>The player wants to type into a note (new, or double-clicked).</summary>
    public event Action<Note>? NoteEditRequested;
    /// <summary>A part was double-clicked: show what's inside it.</summary>
    public event Action<string>? PartOpened;
    /// <summary>A board shown only to look at (inside a part): locked, but it can still be panned.</summary>
    public bool ViewOnly { get; set; }

    // Pens and faces are built once from tokens.
    static readonly IPen GridMinorPen = new Pen(new SolidColorBrush(Color.Parse("#0B6FA8D3")), 1);
    static readonly IPen GridMajorPen = new Pen(new SolidColorBrush(Color.Parse("#3300E5FF")), 1);
    static readonly IPen DieBorder = new Pen(Tokens.BorderStrong, 1);
    static readonly IPen DieHover = new Pen(Tokens.Accent, 1);
    static readonly IPen PadBorder = new Pen(Tokens.BorderStrong, 1);
    static readonly IPen WireLowPen = new Pen(Tokens.WireLow, 2, lineJoin: PenLineJoin.Miter);
    static readonly IPen WireHighPen = new Pen(Tokens.Accent, 2, lineJoin: PenLineJoin.Miter);
    static readonly IPen WireGlowPen = new Pen(Tokens.WireGlow, 8, lineJoin: PenLineJoin.Round);
    static readonly IPen WireHoverPen = new Pen(new SolidColorBrush(Tokens.GetColor("TextPrimaryColor"), 0.6), 6, lineJoin: PenLineJoin.Round);
    /// <summary>Pens for each wire color tag: dimmed when low, bright with a glow when high.</summary>
    static readonly (IPen Low, IPen High, IPen Glow)[] WireTagPens = Tokens.WireTags.Select(c => (
        (IPen)new Pen(new SolidColorBrush(c, 0.4), 2, lineJoin: PenLineJoin.Miter),
        (IPen)new Pen(new SolidColorBrush(c), 2, lineJoin: PenLineJoin.Miter),
        (IPen)new Pen(new SolidColorBrush(c, 0.2), 8, lineJoin: PenLineJoin.Round))).ToArray();
    static (IPen Low, IPen High, IPen Glow)? WireTag(int color) =>
        color >= 1 && color <= WireTagPens.Length ? WireTagPens[color - 1] : null;
    /// <summary>Body fill, border and hover border for each part color tag.</summary>
    static readonly (IBrush Fill, IPen Border, IPen Hover)[] PartTagStyles = Tokens.WireTags.Select(c => (
        (IBrush)new SolidColorBrush(Blend(((ISolidColorBrush)Tokens.BgPanel).Color, c, 0.18)),
        (IPen)new Pen(new SolidColorBrush(c, 0.7), 1),
        (IPen)new Pen(new SolidColorBrush(c), 1.5))).ToArray();
    static Color Blend(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    static (IBrush Fill, IPen Border, IPen Hover)? PartTag(int color) =>
        color >= 1 && color <= PartTagStyles.Length ? PartTagStyles[color - 1] : null;
    /// <summary>Debug mode: a wire the signal hasn't reached yet, and the outline round parts it just reached.</summary>
    static readonly Dictionary<IPen, IPen> BusPens = [];

    /// <summary>Buses are drawn as thicker traces.</summary>
    static IPen Bus(IPen pen, bool bus)
    {
        if (!bus) return pen;
        if (!BusPens.TryGetValue(pen, out var thick))
            BusPens[pen] = thick = new Pen(pen.Brush, pen.Thickness * 2.2, lineJoin: pen.LineJoin);
        return thick;
    }

    /// <summary>A bus shows its value as a small tag near where it leaves its pin.</summary>
    void DrawBusValue(DrawingContext ctx, List<Point> pts, ulong v, bool on)
    {
        if (pts.Count < 2) return;
        var t = Text(Show(v), MonoBold, 10, on ? Tokens.AccentForeground : Tokens.TextMuted);
        var at = pts[0] + (pts[1] - pts[0]) * Math.Min(1, 22 / Math.Max(1, Dist(pts[0], pts[1])));
        var box = new Rect(at.X, at.Y - t.Height / 2 - 1, t.Width + 8, t.Height + 2);
        ctx.FillRectangle(on ? Tokens.Accent : Tokens.BgRaised, box);
        ctx.DrawText(t, new Point(box.X + 4, box.Y + 1));
    }

    static readonly IPen WireUnknownPen = new Pen(Tokens.WireLow, 1.5, new DashStyle([2, 4], 0));
    static readonly IPen DebugActivePen = new Pen(Tokens.Warning, 1.5);
    static readonly IPen WireDraftPen = new Pen(Tokens.AccentHover, 1.5, new DashStyle([4, 3], 0));
    static readonly Typeface DisplayBold = new(Tokens.Display, FontStyle.Normal, FontWeight.Bold);
    static readonly Typeface DisplaySemi = new(Tokens.Display, FontStyle.Normal, FontWeight.SemiBold);
    static readonly Typeface MonoMedium = new(Tokens.Mono, FontStyle.Normal, FontWeight.Medium);
    static readonly Typeface MonoBold = new(Tokens.Mono, FontStyle.Normal, FontWeight.Bold);
    static readonly Typeface UiFace = new(Tokens.Ui);
    static readonly IPen LeadLow = new Pen(Tokens.WireLow, 1.5);
    static readonly IPen LeadHigh = new Pen(Tokens.Accent, 1.5);
    static readonly IBrush TerminalOn = new SolidColorBrush(Color.Parse("#2600E5FF"));

    public CircuitCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    public void Load(Level level, CircuitData circuit)
    {
        Level = level;
        Circuit = circuit;
        LiveInputs = new bool[level.InputBits];
        liveOutputs = [];
        State = [];
        TickCount = 0;
        placingType = null;
        hoverNode = null;
        hoverWire = null;
        hoverPin = null;
        drag = DragMode.None;
        wireHeld = false;
        selected.Clear();
        undo.Clear();
        redo.Clear();
        HistoryChanged?.Invoke();
        autoFit = true;
        if (Bounds.Width > 0) FitView();
        Recompute();
    }

    // ---------- undo / redo ----------

    static string Snapshot(CircuitData c) => JsonSerializer.Serialize(c);

    /// <summary>Call before every edit so it can be undone.</summary>
    void Record() => PushUndo(Snapshot(Circuit));

    void PushUndo(string snapshot)
    {
        undo.Add(snapshot);
        if (undo.Count > HistoryLimit) undo.RemoveAt(0);
        redo.Clear();
        HistoryChanged?.Invoke();
    }

    /// <summary>Puts a snapshot back into the same circuit object (the save holds a reference to it).</summary>
    void Restore(string snapshot)
    {
        var c = JsonSerializer.Deserialize<CircuitData>(snapshot)!;
        Circuit.Nodes = c.Nodes;
        Circuit.Wires = c.Wires;
        Circuit.NextId = c.NextId;
        selected.Clear();
        hoverNode = null;
        hoverWire = null;
        hoverPin = null;
        Changed();
        HistoryChanged?.Invoke();
    }

    public void Undo()
    {
        if (Locked || undo.Count == 0) return;
        redo.Add(Snapshot(Circuit));
        var s = undo[^1];
        undo.RemoveAt(undo.Count - 1);
        Restore(s);
        Sound.Play(Sfx.UiBack);
        Undone?.Invoke();
    }

    public void Redo()
    {
        if (Locked || redo.Count == 0) return;
        undo.Add(Snapshot(Circuit));
        var s = redo[^1];
        redo.RemoveAt(redo.Count - 1);
        Restore(s);
        Sound.Play(Sfx.UiSelect);
    }

    /// <summary>Replace the board with a fresh layout as one undoable step (Clear board).</summary>
    public void ResetBoard(CircuitData fresh) => ReplaceBoard(fresh, Sfx.Remove);

    /// <summary>Swap in a whole board (clearing, importing a code) as one undoable step.</summary>
    public void ReplaceBoard(CircuitData board, Sfx sound)
    {
        if (Locked) return;
        Record();
        Circuit.Nodes = board.Nodes;
        Circuit.Wires = board.Wires;
        Circuit.NextId = board.NextId;
        selected.Clear();
        Sound.Play(sound);
        autoFit = true;
        FitView();
        Changed();
    }

    // ---------- selection & clipboard ----------

    IEnumerable<Node> SelectedParts => Circuit.Nodes.Where(n => selected.Contains(n.Id) && !n.IsIO);

    public void SelectAll()
    {
        selected.Clear();
        foreach (var n in Circuit.Nodes.Where(n => !n.IsIO)) selected.Add(n.Id);
        InvalidateVisual();
    }

    public void DeleteSelection()
    {
        var parts = SelectedParts.ToList();
        if (Locked || parts.Count == 0) return;
        Record();
        foreach (var n in parts) Circuit.Remove(n);
        selected.Clear();
        Sound.Play(Sfx.Remove);
        Changed();
    }

    /// <summary>The selected parts and the wires between them.</summary>
    CircuitData? CopySelection()
    {
        var parts = SelectedParts.ToList();
        if (parts.Count == 0) return null;
        var ids = parts.Select(n => n.Id).ToHashSet();
        return new CircuitData
        {
            Nodes = parts.Select(n => new Node { Id = n.Id, Type = n.Type, X = n.X, Y = n.Y, Color = n.Color }).ToList(),
            Wires = Circuit.Wires.Where(w => ids.Contains(w.FromNode) && ids.Contains(w.ToNode))
                .Select(w => new Wire { FromNode = w.FromNode, FromPin = w.FromPin, ToNode = w.ToNode, ToPin = w.ToPin, Color = w.Color }).ToList(),
        };
    }

    public void Copy()
    {
        if (CopySelection() is not { } copy) return;
        clipboard = copy;
        Sound.Play(Sfx.UiMove);
    }

    public void Cut()
    {
        if (Locked || !SelectedParts.Any()) return;
        Copy();
        DeleteSelection();
    }

    /// <summary>Paste at the pointer when it's over the board, otherwise next to where the parts were copied.</summary>
    public void Paste()
    {
        if (clipboard is null || clipboard.Nodes.Count == 0) return;
        Point? at = IsPointerOver ? mouseWorld : null;
        PasteData(clipboard, at);
    }

    /// <summary>Copy the selection right next to itself, leaving the clipboard alone.</summary>
    public void Duplicate()
    {
        if (CopySelection() is { } copy) PasteData(copy, null);
    }

    /// <summary>Adds a copy of <paramref name="data"/> with fresh ids and selects it.</summary>
    void PasteData(CircuitData data, Point? at)
    {
        if (Locked) return;
        var nodes = data.Nodes.Where(n => AvailableParts.Count == 0 || AvailableParts.Contains(n.Type)).ToList();
        if (nodes.Count == 0) return;

        double minX = nodes.Min(n => n.X), minY = nodes.Min(n => n.Y);
        var origin = at ?? new Point(minX + 48, minY + 48);
        Record();
        var map = new Dictionary<int, int>();
        selected.Clear();
        foreach (var n in nodes)
        {
            var added = Circuit.Add(n.Type, SnapTo(origin.X + n.X - minX), SnapTo(origin.Y + n.Y - minY));
            added.Color = n.Color;
            map[n.Id] = added.Id;
            selected.Add(added.Id);
        }
        foreach (var w in data.Wires)
            if (map.TryGetValue(w.FromNode, out var f) && map.TryGetValue(w.ToNode, out var t))
                Circuit.Wires.Add(new Wire { FromNode = f, FromPin = w.FromPin, ToNode = t, ToPin = w.ToPin, Color = w.Color });
        Sound.Play(Sfx.Place);
        Changed();
    }

    // ---------- clock ----------

    /// <summary>What each memory part currently stores, by node id.</summary>
    public Dictionary<int, int> State { get; private set; } = [];
    public int TickCount { get; private set; }
    public bool[] LiveOutputs => liveOutputs;
    public event Action? Ticked;

    public bool HasMemory => Circuit.Nodes.Any(n => n.Type == "CLK" || !n.IsIO && Library.Chips.TryGetValue(n.Type, out var s) && s.IsStateful);

    /// <summary>Advance the clock: every memory part stores its inputs.</summary>
    public void Tick()
    {
        if (live is null) return;
        State = live.NextState();
        TickCount++;
        Recompute();
        Ticked?.Invoke();
    }

    // ---------- debug: watch the signal travel one layer of parts at a time ----------

    int? debugStep;
    Dictionary<int, int> depth = [];

    /// <summary>
    /// Debug mode: null when off. Otherwise how many layers of parts the signal has reached; parts further
    /// along are greyed out and their wires show no value yet. Any change to the board or its inputs starts
    /// the walk again from the inputs.
    /// </summary>
    public int? DebugStep
    {
        get => debugStep;
        set
        {
            debugStep = value is { } v ? Math.Clamp(v, 0, DebugSteps) : null;
            InvalidateVisual();
            DebugChanged?.Invoke();
        }
    }

    /// <summary>Steps until the signal has reached every part and output.</summary>
    public int DebugSteps => depth.Count == 0 ? 0 : depth.Values.Max();
    public event Action? DebugChanged;

    /// <summary>Parts that settle on the current debug step (the ones the signal just reached).</summary>
    public int DebugActiveCount => debugStep is { } d ? depth.Count(kv => kv.Value == d && Circuit.Nodes.Any(n => n.Id == kv.Key && !n.IsIO)) : 0;

    bool Reached(Node n) => debugStep is not { } d || !depth.TryGetValue(n.Id, out var x) || x <= d;

    /// <summary>
    /// How far each part is from the inputs: inputs, the clock, memory outputs and unwired parts are 0, every
    /// other part is one more than the furthest part feeding it. Loops are cut where they close.
    /// </summary>
    void ComputeDepth()
    {
        depth = [];
        var byId = Circuit.Nodes.ToDictionary(n => n.Id);
        var feeds = Circuit.Wires.Where(w => byId.ContainsKey(w.FromNode)).ToLookup(w => w.ToNode, w => w.FromNode);
        var visiting = new HashSet<int>();
        int Depth(Node n)
        {
            if (depth.TryGetValue(n.Id, out var known)) return known;
            if (n.Type is "IN" or "CLK" || !n.IsIO && Library.Chips.TryGetValue(n.Type, out var spec) && spec.IsStateful) return depth[n.Id] = 0;
            if (!visiting.Add(n.Id)) return 0; // closes a loop
            // Nothing wired in: the part's value is known from the start, so it isn't a step of its own.
            int d = feeds[n.Id].Any() ? 1 + feeds[n.Id].Select(id => Depth(byId[id])).Max() : 0;
            visiting.Remove(n.Id);
            return depth[n.Id] = d;
        }
        foreach (var n in Circuit.Nodes) Depth(n);
    }

    /// <summary>Clear all memory back to zero.</summary>
    public void ResetState()
    {
        State = [];
        TickCount = 0;
        Recompute();
        Ticked?.Invoke();
    }

    public void Recompute()
    {
        live = new Evaluator(Circuit, Level, State);
        var previous = liveOutputs;
        liveOutputs = live.Run(LiveInputs, evaluateAll: true);
        PlayOutputChange(previous, liveOutputs);
        liveWanted = Level.Spec?.Invoke(LiveInputs) ?? [];
        HasCycle = live.HasCycle;
        // Latches built from gates keep what they settled on, so flipping an input back doesn't undo it.
        if (live.HasLoops) State = live.CurrentState();
        loopsAllowed = live.LoopsAllowed;
        ComputeDepth();
        if (debugStep is not null)
        {
            debugStep = 0;
            DebugChanged?.Invoke();
        }
        hasLiveWire = Circuit.Wires.Any(w => Circuit.Nodes.Find(n => n.Id == w.FromNode) is { } f && OutValue(f, w.FromPin) != 0);
        InvalidateVisual();
    }

    /// <summary>A ping when an output terminal flips, pitched by the direction it went.</summary>
    void PlayOutputChange(bool[] before, bool[] after)
    {
        if (Locked || before.Length != after.Length) return;
        bool rose = false, fell = false;
        for (int i = 0; i < after.Length; i++)
        {
            rose |= after[i] && !before[i];
            fell |= !after[i] && before[i];
        }
        if (rose) Sound.Play(Sfx.OutputUp, 40);
        else if (fell) Sound.Play(Sfx.OutputDown, 40);
    }

    void Changed()
    {
        Recompute();
        CircuitChanged?.Invoke();
    }

    /// <summary>Zooms and pans so the whole circuit is visible.</summary>
    public void FitView()
    {
        if (Circuit.Nodes.Count == 0 || Bounds.Width <= 0) return;
        var box = Circuit.Nodes.Select(NodeRect).Concat(Circuit.Notes.Select(NoteRect)).Aggregate((a, b) => a.Union(b)).Inflate(new Thickness(48, 48, 48, 72));
        zoom = Math.Clamp(Math.Min(Bounds.Width / box.Width, Bounds.Height / box.Height), 0.3, 1.5);
        pan = new Vector(
            (Bounds.Width - box.Width * zoom) / 2 - box.X * zoom,
            (Bounds.Height - box.Height * zoom) / 2 - box.Y * zoom);
        InvalidateVisual();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (autoFit) FitView();
    }

    // ---------- geometry ----------

    const double HeaderH = 24;

    Size NodeSize(Node n)
    {
        if (n.IsIO)
        {
            var names = n.Type == "IN" ? Level.Inputs : Level.Outputs;
            string label = n.Index < names.Length ? names[n.Index] : "";
            return new Size(Math.Max(96, Math.Ceiling((52 + label.Length * 8.5) / Snap) * Snap), 36);
        }
        var spec = Library.Chips[n.Type];
        int rows = Math.Max(Math.Max(spec.Inputs.Length, spec.Outputs.Length), 1);
        double body = spec.IsGate ? Math.Max(48, rows * 24 + 24) : Math.Max(60, rows * 24 + 12);
        return new Size(spec.IsGate ? 144 : 168, HeaderH + body);
    }

    Rect NodeRect(Node n) => new(new Point(n.X, n.Y), NodeSize(n));

    /// <summary>Chips have a header row; their pins are spread over the body below it.</summary>
    Point PinPos(Node n, int pin, bool output)
    {
        var s = NodeSize(n);
        int count = output ? Library.OutCount(n) : Library.InCount(n);
        double top = n.IsIO ? n.Y : n.Y + HeaderH;
        double h = n.IsIO ? s.Height : s.Height - HeaderH;
        double y = top + Math.Round(h * (pin + 1) / (count + 1));
        return new Point(output ? n.X + s.Width : n.X, y);
    }

    /// <summary>Where the schematic symbol sits inside a chip card.</summary>
    Rect SymbolRect(Node n)
    {
        var r = NodeRect(n);
        var size = Symbols.BoxSize(n.Type);
        double cy = r.Y + HeaderH + (r.Height - HeaderH) / 2;
        return new Rect(r.Center.X - size.Width / 2, cy - size.Height / 2, size.Width, size.Height);
    }

    Point ToWorld(Point p) => new((p.X - pan.X) / zoom, (p.Y - pan.Y) / zoom);

    public Point ToScreen(double x, double y) => new(x * zoom + pan.X, y * zoom + pan.Y);

    // ---------- notes ----------

    const double NoteMaxWidth = 260, NotePad = 10;
    static readonly IBrush NoteFill = new SolidColorBrush(Color.Parse("#14F5A524"));
    static readonly IPen NotePen = new Pen(new SolidColorBrush(Color.Parse("#66F5A524")), 1, new DashStyle([3, 3], 0));
    static readonly IPen NoteHoverPen = new Pen(Tokens.Warning, 1);

    static FormattedText NoteText(Note n)
    {
        var t = new FormattedText(n.Text.Length == 0 ? " " : n.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, UiFace, 13, Tokens.TextPrimary)
        {
            MaxTextWidth = NoteMaxWidth,
        };
        return t;
    }

    static Rect NoteRect(Note n)
    {
        var t = NoteText(n);
        return new Rect(n.X, n.Y, t.WidthIncludingTrailingWhitespace + NotePad * 2, t.Height + NotePad * 2);
    }

    Note? HitNote(Point w)
    {
        for (int i = Circuit.Notes.Count - 1; i >= 0; i--)
            if (NoteRect(Circuit.Notes[i]).Contains(w)) return Circuit.Notes[i];
        return null;
    }

    /// <summary>Adds a note in the middle of the view and asks for its text.</summary>
    public void AddNote()
    {
        if (Locked) return;
        Record();
        var center = ToWorld(new Point(Bounds.Width / 2 - 60, Bounds.Height / 2 - 20));
        var note = new Note { Id = Circuit.NextId++, X = SnapTo(center.X), Y = SnapTo(center.Y), Text = "" };
        Circuit.Notes.Add(note);
        Sound.Play(Sfx.Place);
        Changed();
        NoteEditRequested?.Invoke(note);
    }

    /// <summary>Sets a note's text; an empty note is removed.</summary>
    public void SetNoteText(Note note, string text)
    {
        text = text.Trim();
        if (text == note.Text) return;
        Record();
        if (text.Length == 0) Circuit.Notes.Remove(note);
        else note.Text = text;
        Changed();
    }

    /// <summary>Removes a note that was added but never given any text (no undo step).</summary>
    public void DiscardEmptyNote(Note note)
    {
        if (note.Text.Length > 0) return;
        Circuit.Notes.Remove(note);
        if (undo.Count > 0) undo.RemoveAt(undo.Count - 1);
        HistoryChanged?.Invoke();
        Changed();
    }

    void DeleteNote(Note n)
    {
        Record();
        Circuit.Notes.Remove(n);
        hoverNote = null;
        Sound.Play(Sfx.Remove);
        Changed();
    }

    void DrawNote(DrawingContext ctx, Note n)
    {
        var r = NoteRect(n);
        ctx.DrawRectangle(NoteFill, n == hoverNote ? NoteHoverPen : NotePen, r);
        ctx.DrawText(NoteText(n), new Point(r.X + NotePad, r.Y + NotePad));
    }

    PinRef? HitPin(Point w)
    {
        double r = Math.Max(9, 9 / zoom);
        for (int i = Circuit.Nodes.Count - 1; i >= 0; i--)
        {
            var n = Circuit.Nodes[i];
            for (int p = 0; p < Library.OutCount(n); p++)
                if (Dist(PinPos(n, p, true), w) < r) return new PinRef(n, p, true);
            for (int p = 0; p < Library.InCount(n); p++)
                if (Dist(PinPos(n, p, false), w) < r) return new PinRef(n, p, false);
        }
        return null;
    }

    Node? HitNode(Point w)
    {
        for (int i = Circuit.Nodes.Count - 1; i >= 0; i--)
            if (NodeRect(Circuit.Nodes[i]).Contains(w)) return Circuit.Nodes[i];
        return null;
    }

    Wire? HitWire(Point w)
    {
        double tol = 6 / Math.Min(zoom, 1);
        foreach (var wire in Circuit.Wires)
        {
            if (WireEnds(wire) is not var (a, b)) continue;
            var pts = Trace(a, b);
            for (int i = 1; i < pts.Count; i++)
                if (SegmentDist(w, pts[i - 1], pts[i]) < tol) return wire;
        }
        return null;
    }

    (Point, Point)? WireEnds(Wire w)
    {
        var from = Circuit.Nodes.Find(n => n.Id == w.FromNode);
        var to = Circuit.Nodes.Find(n => n.Id == w.ToNode);
        if (from is null || to is null) return null;
        return (PinPos(from, w.FromPin, true), PinPos(to, w.ToPin, false));
    }

    /// <summary>
    /// Routes a PCB-style trace from an output pad to an input pad: horizontal runs and
    /// vertical risers joined by 45° chamfers. Backward connections detour around.
    /// </summary>
    static List<Point> Trace(Point a, Point b)
    {
        if (StraightWires) return [a, b];
        const double lead = 18;
        List<Point> corners;
        if (b.X - a.X >= lead * 2)
        {
            double mx = Math.Round((a.X + b.X) / 2 / Snap) * Snap;
            corners = [a, new(mx, a.Y), new(mx, b.Y), b];
        }
        else
        {
            double my = (a.Y + b.Y) / 2;
            if (Math.Abs(b.Y - a.Y) < 30) my = Math.Max(a.Y, b.Y) + 48;
            corners = [a, new(a.X + lead, a.Y), new(a.X + lead, my), new(b.X - lead, my), new(b.X - lead, b.Y), b];
        }

        var pts = new List<Point> { corners[0] };
        for (int i = 1; i < corners.Count - 1; i++)
        {
            Point p = corners[i], q = corners[i - 1], r = corners[i + 1];
            double din = Dist(q, p), dout = Dist(p, r);
            if (din < 0.5 || dout < 0.5) continue;
            double c = Math.Min(8, Math.Min(din, dout) / 2);
            pts.Add(p + (q - p) / din * c);
            pts.Add(p + (r - p) / dout * c);
        }
        pts.Add(corners[^1]);
        return pts;
    }

    static double Dist(Point a, Point b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    static double SegmentDist(Point p, Point a, Point b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, len = dx * dx + dy * dy;
        double t = len == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len, 0, 1);
        return Dist(p, new Point(a.X + t * dx, a.Y + t * dy));
    }

    static double SnapTo(double v) => Math.Round(v / Snap) * Snap;

    // ---------- values ----------

    /// <summary>An output pin's value: 0 or 1, or a bus pin's number.</summary>
    ulong OutValue(Node n, int pin) =>
        Reached(n) && live is not null && live.Values.TryGetValue(n.Id, out var v) && pin < v.Length ? v[pin] : 0;

    ulong InValue(Node n, int pin)
    {
        if (debugStep is not null && Circuit.Wires.Find(w => w.ToNode == n.Id && w.ToPin == pin) is { } w
            && Circuit.Nodes.Find(x => x.Id == w.FromNode) is { } from && !Reached(from)) return 0;
        return live?.InputValue(n.Id, pin) ?? 0;
    }

    int PinWidth(Node n, int pin, bool output) => Evaluator.PinWidth(n, pin, output, Level);

    /// <summary>An input terminal's value, from the live input bits.</summary>
    ulong InputTerminal(int index) =>
        index < Level.Inputs.Length ? Bits.Get(LiveInputs, Level.InOffset(index), Level.InWidth(index)) : 0;

    /// <summary>
    /// Clicking an input terminal: a single bit flips, a bus counts up by one (down with Ctrl), wrapping
    /// around at its width.
    /// </summary>
    void StepInput(int index, bool down)
    {
        if (index >= Level.Inputs.Length) return;
        int width = Level.InWidth(index);
        ulong v = InputTerminal(index);
        ulong next = width == 1 ? v ^ 1 : (down ? v - 1 : v + 1) & Bits.Mask(width);
        Bits.Set(LiveInputs, Level.InOffset(index), width, next);
        Sound.Play(width == 1 ? next == 1 ? Sfx.FlipUp : Sfx.FlipDown : down ? Sfx.FlipDown : Sfx.FlipUp);
        Recompute();
    }

    /// <summary>A value as shown on the board: 0 or 1 for a wire, a number for a bus.</summary>
    static string Show(ulong v) => v.ToString(CultureInfo.InvariantCulture);

    // ---------- input ----------

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        Focus();
        var pt = e.GetCurrentPoint(this);
        var props = pt.Properties;

        // Double-click a part to look inside it (also on a locked board).
        if (e.ClickCount >= 2 && props.IsLeftButtonPressed && PlacingType is null && !wireHeld
            && HitNode(ToWorld(pt.Position)) is { IsIO: false } opened)
        {
            drag = DragMode.None;
            PartOpened?.Invoke(opened.Type);
            return;
        }
        if (Locked)
        {
            // A board you can only look at: inputs still flip, and it pans with the right or middle button.
            if (ViewOnly && props.IsLeftButtonPressed && HitNode(ToWorld(pt.Position)) is { Type: "IN" } input)
                StepInput(input.Index, e.KeyModifiers.HasFlag(KeyModifiers.Control));
            else if (ViewOnly && (props.IsRightButtonPressed || props.IsMiddleButtonPressed))
            {
                mouseScreen = pressScreen = pt.Position;
                mouseWorld = ToWorld(mouseScreen);
                moved = false;
                StartDrag(DragMode.Pan, e);
            }
            return;
        }
        mouseScreen = pressScreen = pt.Position;
        mouseWorld = ToWorld(mouseScreen);
        moved = false;

        if (wireHeld)
        {
            // A held wire: clicking a pin connects it too (and keeps holding while Ctrl is down); any other click lets go.
            if (props.IsLeftButtonPressed && HitPin(mouseWorld) is { } target)
            {
                Connect(wireStart, target);
                if (!IsCtrl(e.KeyModifiers)) EndHeldWire();
            }
            else EndHeldWire();
            return;
        }

        if (props.IsRightButtonPressed)
        {
            if (PlacingType is not null) { PlacingType = null; return; }
            var n = HitNode(mouseWorld);
            if (n is not null && !n.IsIO) { DeleteNode(n); return; }
            var w = HitWire(mouseWorld);
            if (w is not null) { DeleteWire(w); return; }
            var note = HitNote(mouseWorld);
            if (note is not null) { DeleteNote(note); return; }
            StartDrag(DragMode.Pan, e);
            return;
        }
        if (props.IsMiddleButtonPressed) { StartDrag(DragMode.Pan, e); return; }
        if (!props.IsLeftButtonPressed) return;

        if (PlacingType is { } type)
        {
            PlacePart(type, mouseWorld);
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift)) PlacingType = null;
            return;
        }

        if (HitPin(mouseWorld) is { } pin)
        {
            wireStart = pin;
            StartDrag(DragMode.Wire, e);
            return;
        }

        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var node = HitNode(mouseWorld);
        if (node is not null)
        {
            // Shift-click toggles a part in the selection; a plain click on an unselected part selects just it.
            if (shift)
            {
                if (!selected.Remove(node.Id)) selected.Add(node.Id);
            }
            else if (!selected.Contains(node.Id))
            {
                selected.Clear();
                selected.Add(node.Id);
            }

            dragNode = node;
            dragAnchor = mouseWorld;
            dragStart.Clear();
            foreach (var n in Circuit.Nodes.Where(n => selected.Contains(n.Id) || n == node))
                dragStart[n.Id] = new Point(n.X, n.Y);
            pendingMoveSnapshot = Snapshot(Circuit);
            Circuit.Nodes.Remove(node); // bring to front
            Circuit.Nodes.Add(node);
            StartDrag(DragMode.Node, e);
            return;
        }

        if (HitNote(mouseWorld) is { } hitNote)
        {
            if (e.ClickCount >= 2)
            {
                NoteEditRequested?.Invoke(hitNote);
                return;
            }
            dragNote = hitNote;
            dragAnchor = mouseWorld;
            dragStart.Clear();
            dragStart[hitNote.Id] = new Point(hitNote.X, hitNote.Y);
            pendingMoveSnapshot = Snapshot(Circuit);
            StartDrag(DragMode.Note, e);
            return;
        }

        // Empty space: drag a selection box (Shift adds to the current selection).
        if (!shift) selected.Clear();
        marqueeStart = mouseWorld;
        StartDrag(DragMode.Marquee, e);
    }

    /// <summary>Adds a part centred on a world point as one undoable step.</summary>
    void PlacePart(string type, Point world)
    {
        var s = NodeSize(new Node { Type = type });
        Record();
        Circuit.Add(type, SnapTo(world.X - s.Width / 2), SnapTo(world.Y - s.Height / 2));
        Sound.Play(Sfx.Place);
        Changed();
    }

    // ---------- drag from the parts list ----------

    bool paletteOver;

    /// <summary>A part is being dragged in from the parts list; <paramref name="pos"/> is in canvas coordinates.</summary>
    public void PaletteDragMove(string type, Point pos)
    {
        if (Locked) return;
        if (placingType != type) PlacingType = type;
        mouseScreen = pos;
        mouseWorld = ToWorld(pos);
        paletteOver = new Rect(Bounds.Size).Contains(pos);
        InvalidateVisual();
    }

    /// <summary>Ends a drag from the parts list: drops the part if released over the board.</summary>
    public void PaletteDrop(string type, Point pos)
    {
        paletteOver = false;
        PlacingType = null;
        if (Locked || !new Rect(Bounds.Size).Contains(pos)) return;
        PlacePart(type, ToWorld(pos));
        Focus();
    }

    void StartDrag(DragMode mode, PointerEventArgs e)
    {
        drag = mode;
        e.Pointer.Capture(this);
        InvalidateVisual();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var pos = e.GetPosition(this);
        var delta = pos - mouseScreen;
        mouseScreen = pos;
        mouseWorld = ToWorld(pos);
        if (Dist(pos, pressScreen) > 3) moved = true;
        // Ctrl let go while focus was elsewhere: stop holding the wire.
        if (wireHeld && !IsCtrl(e.KeyModifiers)) EndHeldWire();

        switch (drag)
        {
            case DragMode.Pan:
                pan += delta;
                if (moved) autoFit = false;
                break;
            case DragMode.Node when dragNode is not null:
                var d = mouseWorld - dragAnchor;
                foreach (var n in Circuit.Nodes)
                    if (dragStart.TryGetValue(n.Id, out var start))
                    {
                        n.X = SnapTo(start.X + d.X);
                        n.Y = SnapTo(start.Y + d.Y);
                    }
                break;
            case DragMode.Note when dragNote is not null && dragStart.TryGetValue(dragNote.Id, out var noteStart):
                var nd = mouseWorld - dragAnchor;
                dragNote.X = SnapTo(noteStart.X + nd.X);
                dragNote.Y = SnapTo(noteStart.Y + nd.Y);
                break;
            case DragMode.None:
                hoverPin = HitPin(mouseWorld);
                hoverNode = hoverPin is null ? HitNode(mouseWorld) : null;
                hoverWire = hoverPin is null && hoverNode is null ? HitWire(mouseWorld) : null;
                hoverNote = hoverPin is null && hoverNode is null && hoverWire is null ? HitNote(mouseWorld) : null;
                Cursor = hoverPin is not null || hoverNode?.Type == "IN" ? new Cursor(StandardCursorType.Hand) : Cursor.Default;
                break;
        }
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        switch (drag)
        {
            case DragMode.Wire when wireHeld:
                return; // keep holding the wire
            case DragMode.Wire:
                if (HitPin(mouseWorld) is { } end)
                {
                    Connect(wireStart, end);
                    if (IsCtrl(e.KeyModifiers))
                    {
                        wireHeld = true;
                        e.Pointer.Capture(null);
                        InvalidateVisual();
                        return;
                    }
                }
                break;
            case DragMode.Note:
                if (moved && pendingMoveSnapshot is not null)
                {
                    PushUndo(pendingMoveSnapshot);
                    LayoutChanged?.Invoke();
                }
                pendingMoveSnapshot = null;
                dragNote = null;
                break;
            case DragMode.Marquee:
                var box = new Rect(marqueeStart, mouseWorld).Normalize();
                if (moved)
                    foreach (var n in Circuit.Nodes)
                        if (box.Intersects(NodeRect(n))) selected.Add(n.Id);
                break;
            case DragMode.Node when dragNode is not null:
                if (!moved && dragNode.Type == "IN" && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                {
                    StepInput(dragNode.Index, e.KeyModifiers.HasFlag(KeyModifiers.Control));
                    InputsChanged?.Invoke();
                }
                else if (moved)
                {
                    if (pendingMoveSnapshot is not null) PushUndo(pendingMoveSnapshot);
                    LayoutChanged?.Invoke();
                }
                pendingMoveSnapshot = null;
                break;
        }
        drag = DragMode.None;
        dragNode = null;
        e.Pointer.Capture(null);
        InvalidateVisual();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        var p = e.GetPosition(this);
        var before = ToWorld(p);
        zoom = Math.Clamp(zoom * (e.Delta.Y > 0 ? 1.1 : 1 / 1.1), 0.3, 3);
        autoFit = false;
        pan = new Vector(p.X - before.X * zoom, p.Y - before.Y * zoom);
        mouseWorld = ToWorld(p);
        InvalidateVisual();
        e.Handled = true;
    }

    /// <summary>Ctrl on Windows/Linux, Cmd on macOS.</summary>
    static bool IsCtrl(KeyModifiers m) => m.HasFlag(KeyModifiers.Control) || m.HasFlag(KeyModifiers.Meta);

    void EndHeldWire()
    {
        wireHeld = false;
        drag = DragMode.None;
        InvalidateVisual();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (wireHeld && e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LWin or Key.RWin) EndHeldWire();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        bool cmd = IsCtrl(e.KeyModifiers);
        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        if (cmd)
        {
            if (wireHeld && e.Key is not (Key.LeftCtrl or Key.RightCtrl or Key.LWin or Key.RWin)) EndHeldWire();
            switch (e.Key)
            {
                case Key.Z when shift: Redo(); break;
                case Key.Z: Undo(); break;
                case Key.Y: Redo(); break;
                case Key.A: SelectAll(); break;
                case Key.C: Copy(); break;
                case Key.X: Cut(); break;
                case Key.V: Paste(); break;
                case Key.D: Duplicate(); break;
                default: return;
            }
            e.Handled = true;
            return;
        }
        switch (e.Key)
        {
            // Esc cancels placing here; otherwise it bubbles up and opens the pause menu.
            case Key.Escape when PlacingType is not null || drag != DragMode.None:
                PlacingType = null;
                drag = DragMode.None;
                wireHeld = false;
                e.Handled = true;
                break;
            case Key.Delete or Key.Back when !Locked:
                if (SelectedParts.Any()) DeleteSelection();
                else if (hoverNote is not null) DeleteNote(hoverNote);
                else if (hoverNode is { IsIO: false } n) DeleteNode(n);
                else if (hoverWire is not null) DeleteWire(hoverWire);
                e.Handled = true;
                break;
            case Key.C when !Locked && !shift && hoverWire is not null:
                CycleColor(hoverWire);
                e.Handled = true;
                break;
            case Key.C when !Locked && !shift && hoverNode is { IsIO: false } part:
                CycleColor(part);
                e.Handled = true;
                break;
            case Key.Escape when selected.Count > 0:
                selected.Clear();
                InvalidateVisual();
                e.Handled = true;
                break;
            case Key.Home:
                autoFit = true;
                FitView();
                break;
        }
    }

    void Connect(PinRef a, PinRef b)
    {
        if (a.Output == b.Output || a.Node == b.Node) return;
        var (o, i) = a.Output ? (a, b) : (b, a);
        if (PinWidth(o.Node, o.Pin, true) != PinWidth(i.Node, i.Pin, false))
        {
            // A bus only connects to a bus of the same width; SPLIT4 and JOIN4 go between.
            Sound.Play(Sfx.CaseFail);
            WidthMismatch?.Invoke(PinWidth(o.Node, o.Pin, true), PinWidth(i.Node, i.Pin, false));
            return;
        }
        Record();
        Circuit.Wires.RemoveAll(w => w.ToNode == i.Node.Id && w.ToPin == i.Pin); // an input takes one wire
        // A new branch takes the color its output pin's other wires already have.
        int color = Circuit.Wires.FirstOrDefault(w => w.FromNode == o.Node.Id && w.FromPin == o.Pin)?.Color ?? 0;
        Circuit.Wires.Add(new Wire { FromNode = o.Node.Id, FromPin = o.Pin, ToNode = i.Node.Id, ToPin = i.Pin, Color = color });
        Sound.Play(Sfx.Connect);
        Changed();
    }

    void DeleteNode(Node n)
    {
        Record();
        selected.Remove(n.Id);
        Circuit.Remove(n);
        Sound.Play(Sfx.Remove);
        hoverNode = null;
        Changed();
    }

    void DeleteWire(Wire w)
    {
        Record();
        Circuit.Wires.Remove(w);
        Sound.Play(Sfx.Remove);
        hoverWire = null;
        Changed();
    }

    /// <summary>Steps the color of a wire and every other wire from the same output pin. Logic is unchanged, so tests stay.</summary>
    void CycleColor(Wire w)
    {
        int next = (w.Color + 1) % (Tokens.WireTags.Length + 1);
        Record();
        foreach (var x in Circuit.Wires)
            if (x.FromNode == w.FromNode && x.FromPin == w.FromPin) x.Color = next;
        Sound.Play(Sfx.UiMove);
        InvalidateVisual();
        LayoutChanged?.Invoke();
    }

    /// <summary>Steps a part's body color. Over a selected part, every selected part takes the same new color.</summary>
    void CycleColor(Node n)
    {
        int next = (n.Color + 1) % (Tokens.WireTags.Length + 1);
        Record();
        if (selected.Contains(n.Id))
            foreach (var p in SelectedParts) p.Color = next;
        else n.Color = next;
        Sound.Play(Sfx.UiMove);
        InvalidateVisual();
        LayoutChanged?.Invoke();
    }

    // ---------- rendering ----------

    static FormattedText Text(string s, Typeface face, double size, IBrush brush) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, brush);

    public override void Render(DrawingContext ctx)
    {
        var bounds = new Rect(Bounds.Size);
        ctx.FillRectangle(Tokens.BgBase, bounds);

        using (ctx.PushTransform(Matrix.CreateScale(zoom, zoom) * Matrix.CreateTranslation(pan.X, pan.Y)))
        {
            DrawGrid(ctx, bounds);
            foreach (var n in Circuit.Notes) DrawNote(ctx, n);

            foreach (var w in Circuit.Wires)
            {
                if (WireEnds(w) is not var (a, b)) continue;
                var from = Circuit.Nodes.Find(n => n.Id == w.FromNode)!;
                bool on = OutValue(from, w.FromPin) != 0;
                bool bus = PinWidth(from, w.FromPin, true) > 1;
                var geo = Polyline(Trace(a, b));
                if (!Reached(from))
                {
                    ctx.DrawGeometry(null, WireUnknownPen, geo);
                    continue;
                }
                var tag = WireTag(w.Color);
                // Hover adds a halo under the wire instead of replacing it, so its color stays visible while recoloring.
                if (w == hoverWire) ctx.DrawGeometry(null, WireHoverPen, geo);
                if (on)
                {
                    ctx.DrawGeometry(null, Bus(tag?.Glow ?? WireGlowPen, bus), geo);
                    ctx.DrawGeometry(null, Bus(tag?.High ?? WireHighPen, bus), geo);
                    if (FlowEnabled) DrawFlow(ctx, Trace(a, b));
                }
                else ctx.DrawGeometry(null, Bus(tag?.Low ?? WireLowPen, bus), geo);
                if (bus) DrawBusValue(ctx, Trace(a, b), OutValue(from, w.FromPin), on);
            }

            if (drag == DragMode.Wire)
            {
                var start = PinPos(wireStart.Node, wireStart.Pin, wireStart.Output);
                var (a, b) = wireStart.Output ? (start, mouseWorld) : (mouseWorld, start);
                ctx.DrawGeometry(null, WireDraftPen, Polyline(Trace(a, b)));
            }

            foreach (var n in Circuit.Nodes) DrawNode(ctx, n);

            if (drag == DragMode.Marquee && moved)
            {
                var box = new Rect(marqueeStart, mouseWorld).Normalize();
                ctx.DrawRectangle(Tokens.AccentMuted, new Pen(Tokens.Accent, 1 / zoom, new DashStyle([4, 3], 0)), box);
            }

            if (PlacingType is { } t && (IsPointerOver || paletteOver) && drag == DragMode.None)
            {
                var ghost = new Node { Type = t };
                var s = NodeSize(ghost);
                ghost.X = SnapTo(mouseWorld.X - s.Width / 2);
                ghost.Y = SnapTo(mouseWorld.Y - s.Height / 2);
                using (ctx.PushOpacity(0.5)) DrawNode(ctx, ghost, ghost: true);
            }
        }

        if (ShowHints)
        {
            string hint = wireHeld
                ? Loc.T("Click more pins to connect this wire to them. Let go of Ctrl to finish.")
                : PlacingType is not null
                ? paletteOver ? Loc.F("Release to drop {0}.", PlacingType) : Loc.F("Click to place {0}. Hold Shift to place several. Right-click or Esc cancels.", PlacingType)
                : Loc.T("Drag pin to pin to wire (hold Ctrl to keep wiring). Drag empty space to select. Right-click removes, right-drag pans. C over a wire or part colors it. Ctrl+Z undo, Ctrl+C / Ctrl+V copy and paste. Double-click a part to look inside, or a note to edit it.");
            var ht = Text(hint, UiFace, 11.5, Tokens.TextMuted);
            ctx.DrawText(ht, new Point(16, bounds.Height - ht.Height - 12));
        }

        if (HasCycle)
        {
            var warn = Text(loopsAllowed
                ? Loc.T("A loop keeps flipping and never settles. Check how the gates in it are wired.")
                : Loc.T("A trace loops back into its own chain. Remove it to get a stable signal."), UiFace, 12.5, Tokens.Danger);
            var box = new Rect(16, 14, warn.Width + 24, warn.Height + 12);
            ctx.DrawGeometry(Tokens.DangerMuted, new Pen(Tokens.Danger, 1), Tokens.Chamfer(box, 6));
            ctx.DrawText(warn, new Point(28, 20));
        }
    }

    void DrawGrid(DrawingContext ctx, Rect screen)
    {
        var tl = ToWorld(screen.TopLeft);
        var br = ToWorld(screen.BottomRight);
        if (zoom >= 0.5)
        {
            for (double x = Math.Floor(tl.X / GridMinor) * GridMinor; x <= br.X; x += GridMinor)
                ctx.DrawLine(GridMinorPen, new Point(x, tl.Y), new Point(x, br.Y));
            for (double y = Math.Floor(tl.Y / GridMinor) * GridMinor; y <= br.Y; y += GridMinor)
                ctx.DrawLine(GridMinorPen, new Point(tl.X, y), new Point(br.X, y));
        }
        // Crosshair marks at major intersections
        for (double x = Math.Floor(tl.X / GridMajor) * GridMajor; x <= br.X; x += GridMajor)
            for (double y = Math.Floor(tl.Y / GridMajor) * GridMajor; y <= br.Y; y += GridMajor)
            {
                ctx.DrawLine(GridMajorPen, new Point(x - 6, y), new Point(x + 6, y));
                ctx.DrawLine(GridMajorPen, new Point(x, y - 6), new Point(x, y + 6));
            }
    }

    /// <summary>Evenly spaced dots moving along the trace, phase-locked to the clock so all wires flow together.</summary>
    void DrawFlow(DrawingContext ctx, List<Point> pts)
    {
        double offset = flowTime * FlowSpeed % FlowSpacing;
        double walked = 0, next = offset;
        for (int i = 1; i < pts.Count; i++)
        {
            double len = Dist(pts[i - 1], pts[i]);
            while (next <= walked + len)
            {
                double t = (next - walked) / len;
                var p = new Point(pts[i - 1].X + (pts[i].X - pts[i - 1].X) * t, pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * t);
                ctx.FillRectangle(FlowBrush, new Rect(p.X - 1.5, p.Y - 1.5, 3, 3));
                next += FlowSpacing;
            }
            walked += len;
        }
    }

    static StreamGeometry Polyline(List<Point> pts)
    {
        var geo = new StreamGeometry();
        using var g = geo.Open();
        g.BeginFigure(pts[0], false);
        for (int i = 1; i < pts.Count; i++) g.LineTo(pts[i]);
        g.EndFigure(false);
        return geo;
    }

    void DrawNode(DrawingContext ctx, Node n, bool ghost = false)
    {
        if (!ghost && debugStep is { } d && depth.TryGetValue(n.Id, out var nd))
        {
            if (nd > d)
            {
                using (ctx.PushOpacity(0.35)) DrawNodeBody(ctx, n, ghost);
                return;
            }
            // Just reached on this step: outline it so the eye follows the signal.
            if (nd == d && d > 0) ctx.DrawGeometry(null, DebugActivePen, Tokens.Chamfer(NodeRect(n).Inflate(5), 12));
        }
        DrawNodeBody(ctx, n, ghost);
    }

    void DrawNodeBody(DrawingContext ctx, Node n, bool ghost)
    {
        var r = NodeRect(n);
        bool hover = !ghost && n == hoverNode;

        if (!ghost && selected.Contains(n.Id))
            ctx.DrawGeometry(Tokens.AccentMuted, new Pen(Tokens.Accent, 1.5), Tokens.Chamfer(r.Inflate(4), 11));

        if (n.IsIO) DrawTerminal(ctx, n, r, hover, ghost);
        else DrawDie(ctx, n, r, hover, ghost);

        for (int i = 0; i < Library.InCount(n); i++)
            DrawPad(ctx, PinPos(n, i, false), !ghost && InValue(n, i) != 0, IsHoverPin(n, i, false), PinWidth(n, i, false) > 1);
        for (int i = 0; i < Library.OutCount(n); i++)
            DrawPad(ctx, PinPos(n, i, true), !ghost && OutValue(n, i) != 0, IsHoverPin(n, i, true), PinWidth(n, i, true) > 1);
    }

    bool IsHoverPin(Node n, int pin, bool output) =>
        hoverPin is { } hp && hp.Node == n && hp.Output == output && hp.Pin == pin;

    void DrawDie(DrawingContext ctx, Node n, Rect r, bool hover, bool ghost)
    {
        var spec = Library.Chips[n.Type];
        var cat = Tokens.Category(spec.Category);
        var tag = PartTag(n.Color);
        var body = Tokens.Chamfer(r, 8);
        var fill = tag?.Fill ?? Tokens.BgPanel;
        ctx.DrawGeometry(fill, hover ? tag?.Hover ?? DieHover : tag?.Border ?? DieBorder, body);

        // Header: category bar, name, and the live output bits.
        ctx.FillRectangle(cat, new Rect(r.X + 10, r.Y + 6, 2, HeaderH - 8));
        var title = Text(spec.Name, DisplayBold, 15, Tokens.TextPrimary);
        ctx.DrawText(title, new Point(r.X + 18, r.Y + 4));
        if (!ghost)
        {
            // Single-bit outputs read as a row of bits; with a bus among them, each pin's value is spaced apart.
            bool anyBus = spec.OutWidths is not null;
            var values = Enumerable.Range(0, spec.Outputs.Length).Select(i => OutValue(n, i)).ToList();
            var bits = !Reached(n) ? new string('?', spec.Outputs.Length)
                : anyBus ? string.Join(" ", values.Select(Show)) : string.Concat(values.Select(Show));
            var bt = Text(bits, MonoMedium, 11, Reached(n) && values.Any(v => v != 0) ? Tokens.Accent : Tokens.TextMuted);
            ctx.DrawText(bt, new Point(r.Right - 12 - bt.Width, r.Y + 7));
        }

        var sym = SymbolRect(n);
        var symPen = new Pen(Tokens.TextPrimary, 1.5, lineJoin: PenLineJoin.Round);

        if (Symbols.IsGateShape(n.Type))
        {
            // Leads from each pad to the symbol, lit by their signal.
            for (int i = 0; i < spec.Inputs.Length; i++)
            {
                var p = PinPos(n, i, false);
                bool on = !ghost && InValue(n, i) != 0;
                double x = Symbols.InputX(n.Type, sym, p.Y);
                ctx.DrawLine(on ? LeadHigh : LeadLow, new Point(p.X + 5, p.Y), new Point(x, p.Y));
            }
            var o = PinPos(n, 0, true);
            var so = Symbols.Output(sym);
            var outPen = !ghost && OutValue(n, 0) != 0 ? LeadHigh : LeadLow;
            ctx.DrawLine(outPen, so, new Point(o.X - 5, so.Y));
            if (Math.Abs(so.Y - o.Y) > 0.5) ctx.DrawLine(outPen, new Point(o.X - 5, so.Y), new Point(o.X - 5, o.Y));
        }
        Symbols.Draw(ctx, n.Type, sym, symPen, fill);

        // Pin names: above the lead for gates (schematic style), beside the pad for blocks.
        for (int i = 0; i < spec.Inputs.Length; i++)
        {
            var p = PinPos(n, i, false);
            var t = Text(spec.Inputs[i].ToLowerInvariant(), MonoMedium, 9.5, Tokens.TextMuted);
            ctx.DrawText(t, spec.IsGate ? new Point(p.X + 9, p.Y - t.Height - 1) : new Point(p.X + 9, p.Y - t.Height / 2));
        }
        for (int i = 0; i < spec.Outputs.Length; i++)
        {
            var p = PinPos(n, i, true);
            var t = Text(spec.Outputs[i].ToLowerInvariant(), MonoMedium, 9.5, Tokens.TextMuted);
            ctx.DrawText(t, spec.IsGate ? new Point(p.X - 9 - t.Width, p.Y - t.Height - 1) : new Point(p.X - 9 - t.Width, p.Y - t.Height / 2));
        }
    }

    void DrawTerminal(DrawingContext ctx, Node n, Rect r, bool hover, bool ghost)
    {
        bool isIn = n.Type == "IN";
        var names = isIn ? Level.Inputs : Level.Outputs;
        if (n.Index >= names.Length) return;
        int width = isIn ? Level.InWidth(n.Index) : Level.OutWidth(n.Index);
        int offset = isIn ? Level.InOffset(n.Index) : Level.OutOffset(n.Index);
        ulong value = ghost ? 0 : isIn ? InputTerminal(n.Index) : Reached(n) ? Bits.Get(liveOutputs, offset, width) : 0;
        bool v = value != 0;
        bool hasWant = showWanted && !isIn && !ghost && offset + width <= liveWanted.Length;
        ulong wanted = hasWant ? Bits.Get(liveWanted, offset, width) : 0;
        bool mismatch = hasWant && wanted != value;

        IPen border = mismatch ? new Pen(Tokens.Danger, 1) : v ? new Pen(Tokens.Accent, 1) : hover ? DieHover : DieBorder;
        ctx.DrawGeometry(v ? TerminalOn : Tokens.BgInput, border, Tokens.Chamfer(r, 8));

        string label = names[n.Index];
        var lt = Text(label, DisplaySemi, 15, Tokens.TextPrimary);
        var bit = Text(!ghost && !Reached(n) ? "?" : Show(value), MonoBold, 16, v ? Tokens.Accent : Tokens.TextMuted);

        // The value sits in a well on the outer edge of the terminal; a bus gets a wider well for its number.
        double ww = width == 1 ? 24 : 34;
        var well = isIn ? new Rect(r.X + 6, r.Y + 6, ww, r.Height - 12) : new Rect(r.Right - 6 - ww, r.Y + 6, ww, r.Height - 12);
        ctx.FillRectangle(v ? Tokens.AccentMuted : Tokens.BgBase, well);
        ctx.DrawText(bit, new Point(well.Center.X - bit.Width / 2, well.Center.Y - bit.Height / 2));
        double lx = isIn ? well.Right + 10 : r.X + 12;
        ctx.DrawText(lt, new Point(lx, r.Center.Y - lt.Height / 2));

        if (hasWant)
        {
            var wt = Text(Loc.F("want {0}", Show(wanted)), MonoMedium, 10, mismatch ? Tokens.Danger : Tokens.TextMuted);
            ctx.DrawText(wt, new Point(r.Right - wt.Width, r.Bottom + 4));
        }
    }

    static void DrawPad(DrawingContext ctx, Point p, bool on, bool hover, bool bus = false)
    {
        // Bus pads are tall bars, so a bus pin reads differently from a single wire at a glance.
        double s = hover ? 6 : 4;
        var rect = bus ? new Rect(p.X - s, p.Y - s * 2, s * 2, s * 4) : new Rect(p.X - s, p.Y - s, s * 2, s * 2);
        if (hover) ctx.DrawRectangle(Tokens.AccentMuted, new Pen(Tokens.AccentHover, 1.5), rect);
        else ctx.DrawRectangle(on ? Tokens.Accent : Tokens.BgRaised, on ? null : PadBorder, rect);
    }
}
