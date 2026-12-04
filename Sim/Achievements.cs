namespace ByteGPU.Sim;

/// <param name="Check">For achievements that follow from the save (progress, ranks, counters). Null when the game unlocks it directly.</param>
/// <param name="Progress">Optional (current, target) for a progress bar.</param>
/// <param name="Hidden">Shown as a mystery until unlocked.</param>
public sealed record Achievement(
    string Id, string Title, string Description, string Icon,
    Func<SaveGame, bool>? Check = null,
    Func<SaveGame, (int Current, int Target)>? Progress = null,
    bool Hidden = false);

/// <summary>Local achievements: definitions, unlocking and the counters some of them track.</summary>
public static class Achievements
{
    static int Delivered(SaveGame s) => Career.Contracts.Count(c => s.Completed.Contains(c.Id));
    static int Stat(SaveGame s, string key) => s.Stats.TryGetValue(key, out var v) ? v : 0;
    static bool Done(SaveGame s, params string[] ids) => ids.All(s.Completed.Contains);
    static int NandLessons(SaveGame s) => Career.Lessons.Count(l => s.NandOnly.Contains(l.Id));
    static Achievement Rank(string id, int index) => new(id, Career.Ranks[index].Title, $"Reach the rank {Career.Ranks[index].Title}.", "crown",
        s => Career.Credits(s) >= Career.Ranks[index].Credits,
        s => (Math.Min(Career.Credits(s), Career.Ranks[index].Credits), Career.Ranks[index].Credits));

    public static readonly Achievement[] All =
    [
        // Progress
        new("first-light", "First light", "Build your first gate: finish the Inverter lesson.", "target", s => Done(s, "not")),
        new("graduate", "Graduate", "Finish the basics tutorial.", "layers", s => Career.TutorialDone(s.Completed),
            s => (Career.Lessons.Count(l => l.Chapter == "Basics" && s.Completed.Contains(l.Id)), Career.Lessons.Count(l => l.Chapter == "Basics"))),
        new("total-memory", "Elephant", "Finish the Memory chapter.", "clock", s => Career.Lessons.Where(l => l.Chapter == "Memory").All(l => s.Completed.Contains(l.Id)),
            s => (Career.Lessons.Count(l => l.Chapter == "Memory" && s.Completed.Contains(l.Id)), Career.Lessons.Count(l => l.Chapter == "Memory"))),
        new("total-graphics", "Painter", "Finish the Graphics chapter.", "image", s => Career.Lessons.Where(l => l.Chapter == "Graphics").All(l => s.Completed.Contains(l.Id)),
            s => (Career.Lessons.Count(l => l.Chapter == "Graphics" && s.Completed.Contains(l.Id)), Career.Lessons.Count(l => l.Chapter == "Graphics"))),
        new("bitsy", "Production run", "Finish every job for Bitsy Robotics.", "star", s => Career.Story.Where(l => l.Client == "Bitsy Robotics").All(l => s.Completed.Contains(l.Id)),
            s => (Career.Story.Count(l => l.Client == "Bitsy Robotics" && s.Completed.Contains(l.Id)), Career.Story.Count(l => l.Client == "Bitsy Robotics"))),
        new("payroll", "On the payroll", "Deliver your first contract.", "briefcase", s => Delivered(s) >= 1),
        new("contractor", "Contractor", "Deliver 10 contracts.", "briefcase", s => Delivered(s) >= 10, s => (Math.Min(Delivered(s), 10), 10)),
        new("completionist", "Completionist", "Deliver every contract.", "check", s => Delivered(s) == Career.Contracts.Count(),
            s => (Delivered(s), Career.Contracts.Count())),
        Rank("rank-technician", 1),
        Rank("rank-engineer", 2),
        Rank("rank-senior", 3),
        Rank("rank-architect", 4),

        // The GPU storyline
        new("pixel-pusher", "Pixel pusher", "Deliver your first shader job.", "image", s => Done(s, "diag")),
        new("first-frame", "First frame", "Render the full-colour frame for Lumen Games.", "image", s => Done(s, "final")),
        new("it-moves", "It moves!", "Deliver the animated title for Lumen Games.", "film", s => Done(s, "anim-final")),

        // Skill
        new("under-budget", "Thrifty", "Deliver a contract with parts costing at most a tenth of its fee.", "banknote"),
        new("back-for-more", "Back for more", "Rebuild a delivered contract more cheaply and earn the difference.", "history"),
        new("pure-nand", "NAND purist", "Deliver a contract built from nothing but NAND gates.", "gem", Hidden: true),
        new("nand-scholar", "Madness", "Finish every tutorial lesson using nothing but NAND gates (plus the clock: a REG or a CLK).", "gem",
            s => NandLessons(s) == Career.Lessons.Count(), s => (NandLessons(s), Career.Lessons.Count())),
        new("first-try", "Measure twice", "Deliver a contract on your first test run.", "target"),
        new("refactor", "Refactor", "Beat your own best part count on a level you've already solved.", "history"),
        new("night-shift", "Night shift", "Deliver a contract between midnight and 5 a.m.", "clock", Hidden: true),

        // The workshop and the tools
        new("inventor", "Inventor", "Save your first custom chip.", "boxes", s => s.CustomChips.Count >= 1),
        new("chip-collector", "Chip collector", "Save 5 custom chips.", "boxes", s => s.CustomChips.Count >= 5,
            s => (Math.Min(s.CustomChips.Count, 5), 5)),
        new("chipception", "Chip off the old block", "Save a custom chip that contains another custom chip.", "boxes"),
        new("total-recall", "Total recall", "Save a custom chip with memory inside.", "clock"),
        new("pass-it-on", "Pass it on", "Copy a board as a share code.", "share-2"),
        new("borrowed", "Borrowed brilliance", "Import a board from a share code.", "download"),
        new("margin-notes", "Margin notes", "Write a note on a board.", "pencil"),
        new("clockwork", "Clockwork", "Run the clock for 100 ticks.", "timer", s => Stat(s, "ticks") >= 100, s => (Math.Min(Stat(s, "ticks"), 100), 100)),
        new("overclocked", "Overclocked", "Run the clock for 1,000 ticks.", "timer", s => Stat(s, "ticks") >= 1000,
            s => (Math.Min(Stat(s, "ticks"), 1000), 1000)),
        new("second-thoughts", "Second thoughts", "Undo 25 times.", "undo-2", s => Stat(s, "undos") >= 25, s => (Math.Min(Stat(s, "undos"), 25), 25), Hidden: true),
    ];

    /// <summary>Raised when an achievement is unlocked during play (for the pop-up).</summary>
    public static event Action<Achievement>? Unlocked;

    public static bool Has(SaveGame save, string id) => save.Achievements.ContainsKey(id);

    /// <summary>Unlocks an achievement the game detects directly (it saves right away).</summary>
    public static void Unlock(SaveGame save, string id, bool notify = true)
    {
        var a = All.FirstOrDefault(x => x.Id == id);
        if (a is null || !save.Achievements.TryAdd(id, DateTime.UtcNow)) return;
        save.Save();
        if (notify) Unlocked?.Invoke(a);
    }

    /// <summary>
    /// A board made of nothing but NAND gates. Clocked levels may also use the clock: either REG, the one
    /// memory part, or the bare CLK signal for latches built from NANDs.
    /// </summary>
    public static bool IsPureNand(CircuitData circuit, Level level)
    {
        var parts = circuit.Nodes.Where(n => !n.IsIO).ToList();
        return parts.Count > 0 && parts.All(n => n.Type == "NAND" || (level.IsSequential && n.Type is "REG" or "CLK"));
    }

    /// <summary>
    /// Older saves solved lessons before NAND-only builds were recorded: credit any solved lesson
    /// whose saved board is pure NAND and still passes its tests.
    /// </summary>
    public static void BackfillNandOnly(SaveGame save)
    {
        bool changed = false;
        foreach (var level in Career.Lessons)
            if (save.Completed.Contains(level.Id) && !save.NandOnly.Contains(level.Id)
                && save.Circuits.TryGetValue(level.Id, out var circuit)
                && IsPureNand(circuit, level) && Solves(circuit, level))
                changed |= save.NandOnly.Add(level.Id);
        if (changed) save.Save();
    }

    /// <summary>Runs a level's tests on a board, the same way the game does.</summary>
    static bool Solves(CircuitData circuit, Level level)
    {
        try
        {
            if (level.Sequence is { } seq)
            {
                IReadOnlyDictionary<int, int> state = new Dictionary<int, int>();
                for (int t = 0; t < seq.Ticks; t++)
                {
                    var ev = new Evaluator(circuit, level, state);
                    var got = ev.Run(seq.Inputs[t], evaluateAll: true);
                    if (ev.HasCycle || !seq.Expected[t].AsSpan().SequenceEqual(got)) return false;
                    state = ev.NextState();
                }
                return true;
            }
            if (level.Spec is not { } spec) return false;
            var e = new Evaluator(circuit, level);
            foreach (var row in level.TestRows())
                if (!spec(row).AsSpan().SequenceEqual(e.Run(row))) return false;
            return !e.HasCycle;
        }
        catch
        {
            return false; // a board from an older version the simulator can't read
        }
    }

    /// <summary>Unlocks every save-based achievement whose condition now holds.</summary>
    public static void Evaluate(SaveGame save, bool notify = true)
    {
        foreach (var a in All)
            if (a.Check is { } check && !Has(save, a.Id) && check(save))
                Unlock(save, a.Id, notify);
    }

    /// <summary>Bumps a counter (clock ticks, undos) and checks the achievements that track it.</summary>
    public static void Count(SaveGame save, string stat, int by = 1)
    {
        save.Stats[stat] = (save.Stats.TryGetValue(stat, out var v) ? v : 0) + by;
        Evaluate(save);
    }
}
