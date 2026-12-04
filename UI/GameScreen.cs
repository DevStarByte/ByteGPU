using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>Result of a passed level, for the level-complete screen.</summary>
/// <param name="PreviousProfit">Best profit before this delivery, if the contract was delivered before.</param>
public sealed record LevelPassed(Level Level, int Parts, bool FirstClear, int CreditsBefore, int CreditsAfter,
    int Cost = 0, int Profit = 0, int? PreviousProfit = null, int Cash = 0);

/// <summary>
/// The play screen in the ByteOracle layout: sidebar (wordmark, levels, campaign card), centre (breadcrumb bar,
/// parts strip, board) and an inspector (brief, results, frame, truth table).
/// </summary>
public sealed class GameScreen : UserControl
{
    readonly SaveGame save;
    readonly CircuitCanvas canvas = new();
    Level current = Library.Levels[0];

    // Sidebar
    readonly StackPanel sections = new();
    readonly List<ListBox> navLists = [];
    readonly TextBlock solvedMeta = Meta("");
    readonly TextBlock rankTitle = new() { FontFamily = Tokens.Display, FontWeight = FontWeight.SemiBold, FontSize = 16 };
    readonly TextBlock creditsText = Mono("");
    readonly TextBlock nextRankText = Meta("");
    readonly ProgressBar campaignBar = new() { Minimum = 0, Maximum = 1 };
    bool syncingNav;

    // Header + parts
    readonly TextBlock crumbSection = new() { FontFamily = Tokens.Display, FontSize = 16, FontWeight = FontWeight.SemiBold, Foreground = Tokens.TextMuted };
    readonly TextBlock crumbLevel = new() { FontFamily = Tokens.Display, FontSize = 16, FontWeight = FontWeight.SemiBold };
    readonly TextBlock readParts = Mono("");
    readonly TextBlock readCost = Mono("");
    Control costReadout = new Panel();
    readonly TextBlock readPass = Mono("");
    readonly TextBlock readBest = Mono("");
    readonly WrapPanel parts = new() { Orientation = Orientation.Horizontal };
    readonly Button muteButton = new() { Width = 28, Height = 28, Padding = new Thickness(0), MinHeight = 0, Margin = new Thickness(14, 0, 0, 0) };
    readonly Icon muteIcon = new() { Size = 14 };
    readonly Button pauseButton = new() { Width = 28, Height = 28, Padding = new Thickness(0), MinHeight = 0, Margin = new Thickness(0, 0, 4, 0) };
    readonly Button controlsButton = new() { Width = 28, Height = 28, Padding = new Thickness(0), MinHeight = 0, Margin = new Thickness(0, 0, 14, 0) };
    readonly Button guideButton = new() { Width = 28, Height = 28, Padding = new Thickness(0), MinHeight = 0, Margin = new Thickness(-10, 0, 14, 0) };

    public Level Current => current;
    public bool IsRunning => running;
    /// <summary>The player asked for the pause menu (header button).</summary>
    public event Action? PauseRequested;
    public event Action? ControlsRequested;
    /// <summary>A part on the board was double-clicked: show what's inside it.</summary>
    public event Action<string>? PartOpened;
    /// <summary>A level was loaded onto the board (for the lesson guide).</summary>
    public event Action<Level>? LessonOpened;
    /// <summary>The guide button on the board was pressed.</summary>
    public event Action? GuideRequested;
    public event Action<LevelPassed>? Passed;
    /// <summary>The player wants the chip workshop list (from a workshop session).</summary>
    public event Action? WorkshopRequested;

    readonly Button saveChipButton = IconButton("save", Loc.T("Save chip"), "primary");

    // Clocked levels: timing diagram, clock controls on the board, and the outputs seen on each tick of a run.
    readonly CyberPanel wavePanel = new() { Cut = 10 };
    readonly TextBlock waveMeta = Meta("");
    readonly WaveformView wave = new();
    bool[][]? seqGot;
    readonly Border clockBar = new();
    readonly Border debugBar = new();
    readonly TextBlock debugCount = Mono("");
    readonly TextBlock debugNote = new();
    Button debugStepButton = null!;
    readonly TextBlock tickText = Mono("");
    readonly Icon playIcon = new() { Kind = "play", Size = 14 };
    readonly Button playButton = new();
    readonly DispatcherTimer clockTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    readonly Button chipsButton = IconButton("chevron-left", Loc.T("All chips"), "ghost");

    // Inspector
    readonly TextBlock levelMeta = Meta("");
    readonly TextBlock title = new() { TextWrapping = TextWrapping.Wrap };
    readonly TextBlock desc = new() { TextWrapping = TextWrapping.Wrap, LineHeight = 20 };
    ColumnDefinition inspectorColumn = new();
    readonly TextBlock fromText = new() { TextWrapping = TextWrapping.Wrap };
    readonly WrapPanel chips = new() { Orientation = Orientation.Horizontal };

    // Coach: step-by-step guidance on the board for the first lessons.
    readonly CyberPanel coachCard = new() { Cut = 10, Width = 330, IsVisible = false };
    readonly TextBlock coachStep = Mono("");
    readonly TextBlock coachText = new() { TextWrapping = TextWrapping.Wrap, LineHeight = 20, FontSize = 14 };
    readonly StackPanel coachDots = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    CoachStep[]? coach;
    int coachIndex, userToggles;
    bool testsStarted;
    /// <summary>A test run on this level has failed since it was opened (for "Measure twice").</summary>
    bool failedRun;
    readonly Button runButton = IconButton("play", Loc.T("Run tests"), "primary");
    /// <summary>Sandbox and workshop: play every input combination through the board, without pass or fail.</summary>
    readonly Button sweepButton = IconButton("play", Loc.T("Run all inputs"), "primary");
    readonly Button clearButton = IconButton("trash-2", Loc.T("Clear board"), "danger");
    /// <summary>Cycles test playback speed; also works mid-run (Skip jumps to the result).</summary>
    readonly Button speedButton = new() { Padding = new Thickness(10, 0), MinWidth = 52 };
    readonly TextBlock speedText = new() { FontFamily = Tokens.Mono, FontSize = 12, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    readonly CyberPanel resultPanel = new() { Cut = 10 };
    readonly TextBlock resultTitle = new() { TextWrapping = TextWrapping.Wrap };
    readonly TextBlock resultBody = new() { TextWrapping = TextWrapping.Wrap, LineHeight = 19 };
    readonly TextBlock resultDetail = new() { TextWrapping = TextWrapping.Wrap, LineHeight = 17 };
    readonly Button nextButton = new() { Content = Loc.T("Next lesson"), HorizontalAlignment = HorizontalAlignment.Left };
    readonly CyberPanel screenPanel = new() { Cut = 10 };
    readonly TextBlock screenMeta = Meta("");
    readonly ScreenView screen = new();
    readonly CyberPanel tablePanel = new() { Cut = 10 };
    readonly TextBlock tableMeta = Meta("");
    readonly TruthTable table = new();

    // Test results stay hidden until a run reveals them, row by row.
    int revealed;
    bool running;
    int runId;

    public GameScreen(SaveGame save)
    {
        this.save = save;
        Background = Tokens.BgBase;
        // F10 steps the debugger (starting it first), like in a code debugger.
        KeyDown += (_, e) =>
        {
            if (e.Key != Avalonia.Input.Key.F10 || !debugBar.IsVisible) return;
            if (canvas.DebugStep is null)
            {
                StopClock();
                canvas.DebugStep = 0;
                Sound.Play(Sfx.UiSelect);
            }
            else DebugStep();
            e.Handled = true;
        };

        title.Classes.Add("title");
        desc.Classes.Add("subtitle");
        resultTitle.Classes.Add("heading");
        resultBody.Classes.Add("subtitle");
        resultDetail.Classes.Add("mono");
        fromText.Classes.Add("muted");
        fromText.Classes.Add("small");
        nextButton.Classes.Add("primary");
        campaignBar.Classes.Add("scan");

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("240,*,360") };
        inspectorColumn = grid.ColumnDefinitions[2];
        grid.Children.Add(BuildSidebar());
        var center = BuildCenter();
        Grid.SetColumn(center, 1);
        grid.Children.Add(center);
        var inspector = BuildInspector();
        Grid.SetColumn(inspector, 2);
        grid.Children.Add(inspector);
        Content = grid;

        canvas.CircuitChanged += () =>
        {
            save.Save();
            resultPanel.IsVisible = false; // results describe the old circuit
            RefreshLive();
        };
        canvas.LayoutChanged += save.Save;
        canvas.Undone += () => Achievements.Count(save, "undos");
        canvas.Ticked += () =>
        {
            if (canvas.TickCount > 0) Achievements.Count(save, "ticks");
        };

        pauseButton.Classes.Add("icon");
        pauseButton.Classes.Add("ghost");
        pauseButton.Content = new Icon { Kind = "pause", Size = 14, Foreground = Tokens.TextSecondary };
        ToolTip.SetTip(pauseButton, Loc.T("Menu (Esc)"));
        pauseButton.Click += (_, _) => PauseRequested?.Invoke();

        controlsButton.Classes.Add("icon");
        controlsButton.Classes.Add("ghost");
        controlsButton.Content = new Icon { Kind = "command", Size = 14, Foreground = Tokens.TextSecondary };
        ToolTip.SetTip(controlsButton, Loc.T("Controls (F1)"));
        controlsButton.Click += (_, _) => ControlsRequested?.Invoke();

        guideButton.Classes.Add("icon");
        guideButton.Classes.Add("ghost");
        guideButton.Content = new Icon { Kind = "info", Size = 14, Foreground = Tokens.TextSecondary };
        ToolTip.SetTip(guideButton, Loc.T("Lesson guide: how it works, tips and the quiz"));
        guideButton.Click += (_, _) => GuideRequested?.Invoke();

        muteButton.Classes.Add("icon");
        muteButton.Classes.Add("ghost");
        muteButton.Content = muteIcon;
        muteButton.IsVisible = Sound.Available;
        UpdateMuteButton();
        muteButton.Click += (_, _) =>
        {
            save.Settings.SoundOn = !save.Settings.SoundOn;
            Sound.Muted = !save.Settings.SoundOn;
            save.Save();
            UpdateMuteButton();
        };
        canvas.InputsChanged += UpdateLiveMarkers;
        canvas.WidthMismatch += (from, to) => ShowResult(false, Loc.T("Different widths"),
            Loc.F("That output carries {0} bits and the input takes {1}. A bus only connects to a bus of the same width: use SPLIT4 to get at its wires, or JOIN4 to make wires into a bus.", from, to));
        canvas.InputsChanged += () =>
        {
            if (!running) userToggles++;
            AdvanceCoach();
        };
        canvas.PlacingChanged += AdvanceCoach;
        canvas.CircuitChanged += AdvanceCoach;
        runButton.Click += (_, _) => RunTests();
        sweepButton.Click += (_, _) => RunAllInputs();
        ToolTip.SetTip(sweepButton, Loc.T("Feed every input combination through your circuit and fill in its truth table"));
        clearButton.Click += (_, _) => Restart();
        nextButton.Click += (_, _) => NextLevel();
        LoadLevel(Library.Levels[0]);
    }

    /// <summary>Open a level (from the menus).</summary>
    public void Open(Level level)
    {
        LoadLevel(level);
        canvas.Focus();
    }

    /// <summary>Clear the board back to the level's empty layout.</summary>
    /// <summary>Clear the board back to the level's empty layout. Undo brings it back.</summary>
    public void Restart()
    {
        CancelRun();
        canvas.ResetBoard(Library.NewCircuit(current));
    }

    /// <summary>The lesson after the current one, if any.</summary>
    public Level? NextLesson()
    {
        var lessons = Career.Lessons.ToList();
        int i = lessons.IndexOf(current);
        return i >= 0 && i + 1 < lessons.Count ? lessons[i + 1] : null;
    }

    public void NextLevel()
    {
        if (NextLesson() is { } next) LoadLevel(next);
    }

    /// <summary>Re-reads settings that affect this screen (after the settings panel changes them).</summary>
    public void SyncSettings()
    {
        UpdateMuteButton();
        UpdateSpeedButton();
        canvas.InvalidateVisual();
    }

    public void FocusBoard() => canvas.Focus();


    readonly Button undoButton = new() { Width = 30, Height = 30, Padding = new Thickness(0), MinHeight = 0 };
    readonly Button redoButton = new() { Width = 30, Height = 30, Padding = new Thickness(0), MinHeight = 0 };

    /// <summary>Parts on the left, undo / redo on the right.</summary>
    Control PartsRow()
    {
        void Setup(Button b, string icon, string tip, Action act)
        {
            b.Classes.Add("icon");
            b.Classes.Add("ghost");
            b.Content = Follow(new Icon { Kind = icon, Size = 15 }, typeof(ContentPresenter));
            b.IsEnabled = false;
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) =>
            {
                act();
                canvas.Focus();
            };
        }
        Setup(undoButton, "undo-2", Loc.T("Undo (Ctrl+Z)"), canvas.Undo);
        Setup(redoButton, "redo-2", Loc.T("Redo (Ctrl+Shift+Z)"), canvas.Redo);
        canvas.HistoryChanged += () =>
        {
            undoButton.IsEnabled = canvas.CanUndo;
            redoButton.IsEnabled = canvas.CanRedo;
        };

        var addNote = new Button { Width = 30, Height = 30, Padding = new Thickness(0), MinHeight = 0 };
        Setup(addNote, "pencil", Loc.T("Add a note to the board"), canvas.AddNote);
        addNote.IsEnabled = true;
        var copyCode = new Button { Width = 30, Height = 30, Padding = new Thickness(0), MinHeight = 0 };
        var pasteCode = new Button { Width = 30, Height = 30, Padding = new Thickness(0), MinHeight = 0 };
        Setup(copyCode, "share-2", Loc.T("Copy this board as a code to share"), CopyCode);
        Setup(pasteCode, "download", Loc.T("Import a board from a code on your clipboard"), PasteCode);
        copyCode.IsEnabled = pasteCode.IsEnabled = true;

        var history = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(12, 0, 0, 0),
            Children = { undoButton, redoButton, addNote, new Border { Width = 1, Height = 18, Margin = new Thickness(6, 0), Background = Tokens.BorderStrong, VerticalAlignment = VerticalAlignment.Center }, copyCode, pasteCode },
        };
        DockPanel.SetDock(history, Dock.Right);
        return new DockPanel { Children = { history, parts } };
    }

    /// <summary>Workshop: compile the board into a chip and add it to the parts.</summary>
    void SaveChip()
    {
        if (current.Kind != LevelKind.Workshop) return;
        bool existed = save.CustomChips.Any(c => c.Name == current.Title);
        if (Workshop.Save(save, current, canvas.Circuit) is { } problem)
        {
            Sound.Play(Sfx.Fail);
            ShowResult(false, Loc.T("Can't save yet"), Loc.T(problem));
            return;
        }
        save.Save();
        Sound.Play(Sfx.Pass);
        int cost = Library.Chips[current.Title].Cost;
        var saved = save.CustomChips.First(c => c.Name == current.Title);
        Achievements.Evaluate(save);
        if (saved.Uses.Count > 0) Achievements.Unlock(save, "chipception");
        if (saved.StateBits > 0) Achievements.Unlock(save, "total-recall");
        ShowResult(true, existed ? Loc.F("{0} updated", current.Title) : Loc.F("{0} saved", current.Title),
            existed
                ? Loc.F("Every board and chip that uses it now runs the new version. It costs {0} cr per part.", cost)
                : Loc.F("It's in your parts bar for contracts and the sandbox, at {0} cr per part.", cost));
        resultDetail.IsVisible = false;
    }

    /// <summary>
    /// Debug controls (sandbox and workshop): step the signal from the inputs through the board one layer
    /// of parts at a time. Past the last layer, a board with memory ticks the clock and starts again.
    /// </summary>
    Control BuildDebugBar()
    {
        Button Small(Control content, string tip, Action click)
        {
            var b = new Button { Content = content, Height = 30, MinHeight = 0, Padding = new Thickness(10, 0) };
            b.Classes.Add("ghost");
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) =>
            {
                click();
                canvas.Focus();
            };
            return b;
        }
        Control Label(string icon, string? text)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            row.Children.Add(Follow(new Icon { Kind = icon, Size = 14 }, typeof(ContentPresenter)));
            if (text is not null) row.Children.Add(Follow(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center }, typeof(ContentPresenter)));
            return row;
        }

        var start = Small(Label("bug", Loc.T("Debug")), Loc.T("Step through your circuit and watch the signal reach one part at a time (F10)"), () =>
        {
            StopClock();
            canvas.DebugStep = 0;
            Sound.Play(Sfx.UiSelect);
        });
        var restart = Small(Label("rotate-ccw", null), Loc.T("Back to the inputs"), () =>
        {
            canvas.DebugStep = 0;
            Sound.Play(Sfx.UiBack);
        });
        debugStepButton = Small(Label("step-forward", Loc.T("Step")), Loc.T("Move the signal one part further (F10)"), DebugStep);
        var toEnd = Small(Label("skip-forward", null), Loc.T("Show the settled board"), () =>
        {
            canvas.DebugStep = canvas.DebugSteps;
            Sound.Play(Sfx.UiMove);
        });
        var stop = Small(Label("x", null), Loc.T("Stop debugging"), () =>
        {
            canvas.DebugStep = null;
            Sound.Play(Sfx.UiBack);
        });

        debugCount.Margin = new Thickness(8, 0, 4, 0);
        debugCount.VerticalAlignment = VerticalAlignment.Center;
        debugNote.FontSize = 12;
        debugNote.TextWrapping = TextWrapping.Wrap;
        debugNote.MaxWidth = 300;
        debugNote.Margin = new Thickness(8, 2, 8, 4);
        debugNote.HorizontalAlignment = HorizontalAlignment.Left;
        debugNote.Classes.Add("muted");

        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            Children =
            {
                new Icon { Kind = "bug", Size = 13, Foreground = Tokens.Warning, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center },
                debugCount, restart, debugStepButton, toEnd, stop,
            },
        };
        var active = new StackPanel { Children = { controls, debugNote } };

        debugBar.HorizontalAlignment = HorizontalAlignment.Right;
        debugBar.Background = Tokens.BgPanel;
        debugBar.BorderBrush = Tokens.BorderDefault;
        debugBar.BorderThickness = new Thickness(1);
        debugBar.Padding = new Thickness(4);
        debugBar.Child = new Panel { Children = { start, active } };
        debugBar.IsVisible = false;

        void Sync()
        {
            bool on = canvas.DebugStep is not null;
            start.IsVisible = !on;
            active.IsVisible = on;
            debugBar.BorderBrush = on ? Tokens.Warning : Tokens.BorderDefault;
            if (canvas.DebugStep is not { } d) return;
            int last = canvas.DebugSteps;
            debugCount.Text = Loc.F("step {0}/{1}", d, last);
            int parts = canvas.DebugActiveCount;
            debugNote.Text = d == 0
                ? Loc.T("The inputs are set. Step to see which parts they reach first.")
                : d < last
                    ? parts == 1 ? Loc.T("1 part settles on this step (outlined).") : Loc.F("{0} parts settle on this step (outlined).", parts)
                    : canvas.HasMemory
                        ? Loc.T("Every part has settled. Step again to tick the clock.")
                        : Loc.T("Every part has settled: this is what the board shows.");
            debugStepButton.IsEnabled = d < last || canvas.HasMemory;
        }
        canvas.DebugChanged += Sync;
        Sync();
        return debugBar;
    }

    void DebugStep()
    {
        if (canvas.DebugStep is not { } d) return;
        if (d < canvas.DebugSteps)
        {
            canvas.DebugStep = d + 1;
            Sound.Play(Sfx.UiMove);
        }
        else if (canvas.HasMemory)
        {
            canvas.Tick(); // starts the walk again from the inputs, with the new memory
            Sound.Play(Sfx.Clock);
        }
    }

    /// <summary>Reset / Step / Play controls for the clock, top-right of the board.</summary>
    Control BuildClockBar()
    {
        Button Small(Control content, string tip, Action click)
        {
            var b = new Button { Content = content, Height = 30, MinHeight = 0, Padding = new Thickness(10, 0) };
            b.Classes.Add("ghost");
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) =>
            {
                click();
                canvas.Focus();
            };
            return b;
        }
        var reset = Small(Follow(new Icon { Kind = "history", Size = 14 }, typeof(ContentPresenter)), Loc.T("Reset the clock: clear all memory"), () =>
        {
            StopClock();
            canvas.ResetState();
            Sound.Play(Sfx.UiBack);
        });
        var step = Small(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { Follow(new Icon { Kind = "chevron-right", Size = 14 }, typeof(ContentPresenter)), Follow(new TextBlock { Text = Loc.T("Step"), VerticalAlignment = VerticalAlignment.Center }, typeof(ContentPresenter)) },
        }, Loc.T("Advance the clock by one tick"), () =>
        {
            StopClock();
            canvas.Tick();
            Sound.Play(Sfx.Clock);
        });
        playButton.Classes.Add("ghost");
        playButton.Height = 30;
        playButton.MinHeight = 0;
        playButton.Padding = new Thickness(10, 0);
        playButton.Content = Follow(playIcon, typeof(ContentPresenter));
        ToolTip.SetTip(playButton, Loc.T("Run the clock (two ticks a second)"));
        playButton.Click += (_, _) =>
        {
            if (clockTimer.IsEnabled) StopClock();
            else
            {
                clockTimer.Start();
                playIcon.Kind = "pause";
            }
            canvas.Focus();
        };
        clockTimer.Tick += (_, _) =>
        {
            canvas.Tick();
            Sound.Play(Sfx.Clock);
        };
        canvas.Ticked += () =>
        {
            tickText.Text = Loc.F("tick {0}", canvas.TickCount);
            AdvanceCoach();
            if (current.Kind == LevelKind.Workshop && !running) RefreshLive();
        };
        tickText.Margin = new Thickness(8, 0, 4, 0);
        tickText.Text = Loc.F("tick {0}", 0);

        clockBar.HorizontalAlignment = HorizontalAlignment.Right;
        clockBar.Background = Tokens.BgPanel;
        clockBar.BorderBrush = Tokens.BorderDefault;
        clockBar.BorderThickness = new Thickness(1);
        clockBar.Padding = new Thickness(4);
        clockBar.Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            Children =
            {
                new Icon { Kind = "clock", Size = 13, Foreground = Tokens.MemoryPart, Margin = new Thickness(8, 0, 0, 0) },
                tickText, reset, step, playButton,
            },
        };
        clockBar.IsVisible = false;
        return clockBar;
    }

    // ---------- note editor ----------

    readonly TextBox noteBox = new() { Width = 280, MaxLength = 200, PlaceholderText = Loc.T("Type a note, Enter to finish") };
    readonly Border noteEditor = new();
    Note? editingNote;

    /// <summary>A text box that floats over the note being edited.</summary>
    Control BuildNoteEditor()
    {
        noteEditor.HorizontalAlignment = HorizontalAlignment.Left;
        noteEditor.VerticalAlignment = VerticalAlignment.Top;
        noteEditor.IsVisible = false;
        noteEditor.Child = noteBox;
        noteBox.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) { FinishNote(true); e.Handled = true; }
            else if (e.Key == Avalonia.Input.Key.Escape) { FinishNote(false); e.Handled = true; }
        };
        noteBox.LostFocus += (_, _) => FinishNote(true);
        canvas.PartOpened += type => PartOpened?.Invoke(type);
        canvas.NoteEditRequested += note =>
        {
            editingNote = note;
            var p = canvas.ToScreen(note.X, note.Y);
            noteEditor.Margin = new Thickness(Math.Max(8, p.X), Math.Max(8, p.Y), 0, 0);
            noteBox.Text = note.Text;
            noteEditor.IsVisible = true;
            Dispatcher.UIThread.Post(() =>
            {
                noteBox.Focus();
                noteBox.SelectAll();
            }, DispatcherPriority.Background);
        };
        return noteEditor;
    }

    void FinishNote(bool keep)
    {
        if (editingNote is not { } note) return;
        editingNote = null;
        noteEditor.IsVisible = false;
        if (keep) canvas.SetNoteText(note, noteBox.Text ?? "");
        if (keep && !string.IsNullOrWhiteSpace(noteBox.Text)) Achievements.Unlock(save, "margin-notes");
        canvas.DiscardEmptyNote(note);
        canvas.Focus();
    }

    void StopClock()
    {
        clockTimer.Stop();
        playIcon.Kind = "play";
    }

    IClipboard? Clipboard => TopLevel.GetTopLevel(this)?.Clipboard;

    /// <summary>Puts the board on the clipboard as a share code.</summary>
    async void CopyCode()
    {
        if (Clipboard is not { } clipboard) return;
        string code = ShareCode.Encode(current, canvas.Circuit, save);
        await clipboard.SetTextAsync(code);
        Achievements.Unlock(save, "pass-it-on");
        Sound.Play(Sfx.UiSelect);
        ShowResult(true, Loc.T("Code copied"), Loc.F("Paste it anywhere to share this board. Anyone with the level open can import it with the import button. It's {0} characters long.", code.Length));
        resultDetail.IsVisible = false;
    }

    /// <summary>Replaces the board with one from a share code on the clipboard (undo brings yours back).</summary>
    async void PasteCode()
    {
        if (running || Clipboard is not { } clipboard) return;
        var text = await clipboard.TryGetTextAsync();
        var payload = ShareCode.Decode(text, out var error);
        if (payload is null)
        {
            Sound.Play(Sfx.Fail);
            ShowResult(false, Loc.T("Can't import"), Loc.T(error!));
            return;
        }
        if (payload.Level != current.Id)
        {
            string? levelTitle = Library.Levels.FirstOrDefault(l => l.Id == payload.Level)?.Title;
            string where = levelTitle is not null
                ? Loc.T(levelTitle)
                : payload.Level.StartsWith("workshop:") ? Loc.F("the {0} chip in the workshop", payload.Level[9..]) : Loc.T("another level");
            Sound.Play(Sfx.Fail);
            ShowResult(false, Loc.T("Code is for another level"), Loc.F("This code is for {0}. Open that first, then import it.", where));
            return;
        }

        var skipped = ShareCode.AddChips(payload, save);
        var board = new CircuitData
        {
            Nodes = payload.Nodes,
            Wires = payload.Wires,
            Notes = payload.Notes,
            NextId = payload.Nodes.Select(n => n.Id).Concat(payload.Notes.Select(n => n.Id)).DefaultIfEmpty(0).Max() + 1,
        };
        if (!Library.IsValid(board, current))
        {
            Sound.Play(Sfx.Fail);
            ShowResult(false, Loc.T("Can't import"), Loc.T("The code's inputs and outputs don't match this level."));
            return;
        }

        // Parts this player can't use here are left out (with their wires).
        var available = Library.Available(current, save.Completed);
        available.AddRange(Workshop.AvailableFor(save, current));
        var dropped = board.Nodes.Where(n => !n.IsIO && !available.Contains(n.Type)).ToList();
        foreach (var n in dropped) board.Remove(n);

        canvas.AvailableParts = available;
        BuildParts(available);
        canvas.ReplaceBoard(board, Sfx.Place);
        save.Save();

        var notes = new List<string>();
        if (dropped.Count > 0)
        {
            string names = string.Join(", ", dropped.Select(n => n.Type).Distinct());
            notes.Add(dropped.Count == 1
                ? Loc.F("1 part you haven't unlocked here ({0}) was left out.", names)
                : Loc.F("{0} parts you haven't unlocked here ({1}) were left out.", dropped.Count, names));
        }
        if (skipped.Count > 0)
            notes.Add(Loc.F("You already have a different chip called {0}, so yours was kept.", string.Join(", ", skipped)));
        int added = payload.Chips.Count(c => !skipped.Contains(c.Name));
        if (added > 0) notes.Add(Loc.T("Custom chips in the code were added to your workshop."));
        Achievements.Unlock(save, "borrowed");
        ShowResult(dropped.Count == 0, Loc.T("Board imported"),
            (notes.Count > 0 ? string.Join(" ", notes) + " " : "") + Loc.T("Undo puts your previous board back."));
        resultDetail.IsVisible = false;
    }

    static Border Chip(string text)
    {
        var b = new Border { Child = new TextBlock { Text = text }, Margin = new Thickness(0, 0, 6, 0) };
        b.Classes.Add("chip");
        return b;
    }

    /// <summary>Ticks off every coach step the board already satisfies and shows the next one.</summary>
    void AdvanceCoach() => AdvanceCoach(silent: false);

    void AdvanceCoach(bool silent)
    {
        if (coach is null)
        {
            coachCard.IsVisible = false;
            return;
        }
        var state = new CoachState(canvas.Circuit, canvas.PlacingType, userToggles, testsStarted, canvas.TickCount);
        int before = coachIndex;
        while (coachIndex < coach.Length && coach[coachIndex].Done(state)) coachIndex++;
        if (coachIndex > before && !silent) Sound.Play(Sfx.UiSelect, 120);

        coachCard.IsVisible = coachIndex < coach.Length;
        if (!coachCard.IsVisible) return;
        coachStep.Text = $"{coachIndex + 1}/{coach.Length}";
        coachText.Text = Loc.T(coach[coachIndex].Text);
        coachDots.Children.Clear();
        for (int i = 0; i < coach.Length; i++)
            coachDots.Children.Add(new Border { Width = 14, Height = 3, Background = i <= coachIndex ? Tokens.Accent : Tokens.BorderStrong });
    }

    void UpdateSpeedButton()
    {
        (string label, string name) = save.Settings.RunSpeed switch
        {
            1 => ("3×", "Fast"),
            2 => ("Skip", "Skip playback"),
            3 => ("0.5×", "Slow"),
            _ => ("1×", "Normal"),
        };
        speedText.Text = Loc.T(label);
        speedText.Foreground = save.Settings.RunSpeed == 0 ? Tokens.TextSecondary : Tokens.Accent;
        // Built once: speedText can only live in one panel, so rebuilding the content would re-parent it and crash.
        speedButton.Content ??= new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { new Icon { Kind = "timer", Size = 13, Foreground = Tokens.TextMuted }, speedText },
        };
        ToolTip.SetTip(speedButton, Loc.F("Test playback: {0}. Click to change, even during a run.", Loc.T(name)));
    }

    void UpdateMuteButton()
    {
        muteIcon.Kind = Sound.Muted ? "volume-x" : "volume-2";
        muteIcon.Foreground = Sound.Muted ? Tokens.TextMuted : Tokens.TextSecondary;
        ToolTip.SetTip(muteButton, Sound.Muted ? Loc.T("Turn sound on") : Loc.T("Mute sound"));
    }

    // ---------- building blocks ----------

    internal static TextBlock Meta(string text)
    {
        var t = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        t.Classes.Add("meta");
        return t;
    }

    internal static TextBlock Mono(string text)
    {
        var t = new TextBlock { Text = text, FontSize = 11, Foreground = Tokens.TextSecondary, VerticalAlignment = VerticalAlignment.Center };
        t.Classes.Add("mono");
        return t;
    }

    internal static Button IconButton(string icon, string label, string cls)
    {
        var b = new Button
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    Follow(new Icon { Kind = icon, Size = 14 }, typeof(ContentPresenter)),
                    Follow(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center }, typeof(ContentPresenter)),
                },
            },
        };
        b.Classes.Add(cls);
        return b;
    }

    /// <summary>Makes a text element follow its host's foreground (hover/selected states), as ByteOracle does with $parent bindings.</summary>
    internal static T Follow<T>(T tb, Type host) where T : TextBlock
    {
        tb[!TextBlock.ForegroundProperty] = new Binding("Foreground")
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor) { AncestorType = host },
        };
        return tb;
    }

    internal static Control SectionHeader(string text, Thickness margin)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = margin };
        g.Children.Add(new TextBlock
        {
            Text = text, FontFamily = Tokens.Display, FontSize = 12.5, FontWeight = FontWeight.SemiBold,
            Foreground = Tokens.TextMuted, LetterSpacing = 0.6,
        });
        var line = new Border { Margin = new Thickness(10, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        line.Classes.Add("hairline");
        Grid.SetColumn(line, 1);
        g.Children.Add(line);
        return g;
    }

    static Control PanelHeader(string text, TextBlock meta)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var h = new TextBlock { Text = text };
        h.Classes.Add("heading");
        g.Children.Add(h);
        Grid.SetColumn(meta, 1);
        g.Children.Add(meta);
        var b = new Border { Child = g };
        b.Classes.Add("panelHeader");
        return b;
    }

    static Control Readout(string icon, string label, TextBlock value) => new StackPanel
    {
        Orientation = Orientation.Horizontal,
        VerticalAlignment = VerticalAlignment.Center,
        Children =
        {
            new Icon { Kind = icon, Size = 12, Foreground = Tokens.TextMuted, Margin = new Thickness(0, 0, 6, 0) },
            WithMargin(Meta(label), new Thickness(0, 0, 6, 0)),
            value,
        },
    };

    static Control VSep()
    {
        var b = new Border { Width = 1, Height = 12, Margin = new Thickness(14, 0), Background = Tokens.BorderStrong, VerticalAlignment = VerticalAlignment.Center };
        return b;
    }

    internal static T WithMargin<T>(T c, Thickness m) where T : Control
    {
        c.Margin = m;
        return c;
    }

    Control BuildSidebar()
    {
        var wordmark = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20, 0),
            Children =
            {
                new LogoMark { Effect = (IEffect?)Application.Current!.FindResource("GlowAccent") },
                new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = "BYTEGPU", FontFamily = Tokens.Display, FontWeight = FontWeight.Bold, FontSize = 17, LetterSpacing = 3.4 },
                        WithMargin(solvedMeta, default),
                    },
                },
            },
        };
        solvedMeta.FontSize = 9.5;

        var campaign = new CyberPanel
        {
            Cut = 8,
            Margin = new Thickness(14, 0, 14, 14),
            Child = new StackPanel
            {
                Margin = new Thickness(12, 10, 12, 12),
                Spacing = 8,
                Children =
                {
                    Row(rankTitle, creditsText),
                    campaignBar,
                    nextRankText,
                },
            },
        };

        var layout = new Grid { RowDefinitions = new RowDefinitions("64,*,Auto") };
        layout.Children.Add(wordmark);
        var scroll = new ScrollViewer { Content = sections, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        Grid.SetRow(scroll, 1);
        layout.Children.Add(scroll);
        Grid.SetRow(campaign, 2);
        layout.Children.Add(campaign);

        return new Border
        {
            Background = Tokens.BgSidebar,
            BorderBrush = Tokens.BorderDefault,
            BorderThickness = new Thickness(0, 0, 1, 0),
            Child = layout,
        };
    }

    internal static Grid Row(Control left, Control right)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        g.Children.Add(left);
        Grid.SetColumn(right, 1);
        g.Children.Add(right);
        return g;
    }

    Control BuildCenter()
    {
        // A grid (not a stack) so a long level title gets an ellipsis instead of running into the readouts.
        var slash = new TextBlock { Text = "/", FontFamily = Tokens.Display, FontSize = 16, Foreground = Tokens.TextFaint, Margin = new Thickness(10, 0), VerticalAlignment = VerticalAlignment.Center };
        crumbLevel.TextTrimming = TextTrimming.CharacterEllipsis;
        crumbLevel.VerticalAlignment = VerticalAlignment.Center;
        crumbSection.VerticalAlignment = VerticalAlignment.Center;
        var crumbs = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto,Auto,*"), Margin = new Thickness(0, 0, 16, 0), ClipToBounds = true };
        crumbs.Children.Add(pauseButton);
        Grid.SetColumn(controlsButton, 1);
        crumbs.Children.Add(controlsButton);
        Grid.SetColumn(guideButton, 2);
        crumbs.Children.Add(guideButton);
        Grid.SetColumn(crumbSection, 3);
        crumbs.Children.Add(crumbSection);
        Grid.SetColumn(slash, 4);
        crumbs.Children.Add(slash);
        Grid.SetColumn(crumbLevel, 5);
        crumbs.Children.Add(crumbLevel);
        var readouts = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Readout("boxes", Loc.T("Parts"), readParts),
                (costReadout = new StackPanel { Orientation = Orientation.Horizontal, Children = { VSep(), Readout("banknote", Loc.T("Cost"), readCost) } }),
                VSep(),
                Readout("activity", Loc.T("Passing"), readPass),
                VSep(),
                Readout("history", Loc.T("Best"), readBest),
                muteButton,
            },
        };
        var header = new Border
        {
            BorderBrush = Tokens.BorderSubtle,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(24, 0),
            Child = Row(crumbs, readouts),
        };

        var strip = new Border
        {
            BorderBrush = Tokens.BorderSubtle,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(20, 10, 20, 6),
            Background = Tokens.BgSidebar,
            Child = PartsRow(),
        };

        var g = new Grid { RowDefinitions = new RowDefinitions("56,Auto,*") };
        g.Children.Add(header);
        Grid.SetRow(strip, 1);
        g.Children.Add(strip);
        coachCard.HorizontalAlignment = HorizontalAlignment.Left;
        coachCard.VerticalAlignment = VerticalAlignment.Top;
        coachCard.Margin = new Thickness(16);
        coachCard.Classes.Add("key");
        coachCard.Child = new StackPanel
        {
            Margin = new Thickness(16, 12, 16, 14),
            Spacing = 8,
            Children =
            {
                Row(new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Children =
                    {
                        new Icon { Kind = "info", Size = 14, Foreground = Tokens.Accent },
                        new TextBlock { Text = Loc.T("Coach"), FontFamily = Tokens.Display, FontWeight = FontWeight.SemiBold, FontSize = 15, VerticalAlignment = VerticalAlignment.Center },
                    },
                }, coachStep),
                coachText,
                coachDots,
            },
        };
        var tools = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(16),
            Spacing = 8,
            Children = { BuildClockBar(), BuildDebugBar() },
        };
        var board = new Panel { Children = { canvas, coachCard, tools, BuildNoteEditor() } };
        Grid.SetRow(board, 2);
        g.Children.Add(board);
        return g;
    }

    Control BuildInspector()
    {
        resultPanel.Classes.Add("key");
        resultPanel.IsVisible = false;
        resultPanel.Child = new StackPanel
        {
            Margin = new Thickness(16, 14, 16, 16),
            Spacing = 8,
            Children = { resultTitle, resultBody, resultDetail, WithMargin(nextButton, new Thickness(0, 6, 0, 0)) },
        };

        screenPanel.Child = new StackPanel
        {
            Children = { PanelHeader(Loc.T("Frame"), screenMeta), WithMargin(screen, new Thickness(16, 12, 16, 16)) },
        };
        tablePanel.Child = new StackPanel
        {
            Children = { PanelHeader(Loc.T("Truth table"), tableMeta), WithMargin(table, new Thickness(6, 10, 10, 10)) },
        };
        wavePanel.Child = new StackPanel
        {
            Children = { PanelHeader(Loc.T("Timing"), waveMeta), WithMargin(wave, new Thickness(6, 10, 10, 12)) },
        };

        speedButton.Classes.Add("ghost");
        speedButton.Click += (_, _) =>
        {
            var order = GameSettings.RunSpeedOrder;
            save.Settings.RunSpeed = order[(Array.IndexOf(order, save.Settings.RunSpeed) + 1) % order.Length];
            save.Save();
            Sound.Play(Sfx.UiMove);
            UpdateSpeedButton();
        };
        UpdateSpeedButton();
        saveChipButton.Click += (_, _) => SaveChip();
        chipsButton.Click += (_, _) =>
        {
            Sound.Play(Sfx.UiBack);
            WorkshopRequested?.Invoke();
        };
        var buttons = new WrapPanel { Orientation = Orientation.Horizontal, Children = { runButton, sweepButton, saveChipButton, speedButton, clearButton, chipsButton } };
        foreach (var b in buttons.Children) b.Margin = new Thickness(0, 0, 8, 8);

        return new Border
        {
            Background = Tokens.BgSidebar,
            BorderBrush = Tokens.BorderDefault,
            BorderThickness = new Thickness(1, 0, 0, 0),
            Child = new ScrollViewer
            {
                Content = new StackPanel
                {
                    Margin = new Thickness(20, 18, 20, 20),
                    Spacing = 14,
                    Children =
                    {
                        new StackPanel { Spacing = 2, Children = { levelMeta, title } },
                        fromText,
                        desc,
                        chips,
                        buttons,
                        resultPanel,
                        screenPanel,
                        tablePanel,
                        wavePanel,
                    },
                },
            },
        };
    }

    // ---------- state ----------

    void LoadLevel(Level level)
    {
        CancelRun();
        current = level;
        failedRun = false;
        if (!save.Circuits.TryGetValue(level.Id, out var circuit) || !Library.IsValid(circuit, level))
        {
            // Editing a saved chip with no draft yet: start from the board it was saved from.
            var chip = save.CustomChips.FirstOrDefault(c => level.Kind == LevelKind.Workshop && c.Name == level.Title);
            circuit = chip is not null && Library.IsValid(chip.Source, level)
                ? System.Text.Json.JsonSerializer.Deserialize<CircuitData>(System.Text.Json.JsonSerializer.Serialize(chip.Source))!
                : Library.NewCircuit(level);
            save.Circuits[level.Id] = circuit;
        }

        // Drop parts that are not available here (e.g. after a save from an older version, or a deleted chip).
        var available = Library.Available(level, save.Completed);
        available.AddRange(Workshop.AvailableFor(save, level));
        foreach (var n in circuit.Nodes.Where(n => !n.IsIO && !available.Contains(n.Type)).ToList())
            circuit.Remove(n);

        canvas.AvailableParts = available;
        canvas.Load(level, circuit);

        var lessons = Career.Lessons.ToList();
        levelMeta.Text = level.Kind switch
        {
            LevelKind.Lesson => Loc.F("Lesson {0} of {1}", lessons.IndexOf(level) + 1, lessons.Count),
            LevelKind.Contract => Loc.F("Contract for {0}", level.Client),
            LevelKind.Workshop => Loc.T("Chip workshop"),
            _ => Loc.T("Free build"),
        };
        title.Text = Loc.T(level.Title);
        fromText.IsVisible = level.Contact is not null;
        fromText.Text = Loc.F("From {0}", Loc.T(level.Contact ?? ""));
        desc.Text = Loc.T(level.Description);
        chips.Children.Clear();
        if (level.Kind == LevelKind.Contract)
        {
            chips.Children.Add(Chip(Loc.F("Pays {0} cr", level.Payout)));
            chips.Children.Add(Chip(save.Accepted.Contains(level.Id) ? Loc.T("Fee paid up front") : Loc.T("Paid when you take it")));
            if (save.Earnings.TryGetValue(level.Id, out var earned)) chips.Children.Add(Chip(Loc.F("Best profit {0} cr", earned)));
        }
        if (level.Unlocks is not null) chips.Children.Add(Chip(Loc.F("Unlocks {0}", level.Unlocks)));
        chips.IsVisible = chips.Children.Count > 0;

        // Widen the inspector so wide truth tables (long pin names) fit.
        bool workshop = level.Kind == LevelKind.Workshop;
        double tableWidth = level.Screen ? 0 : TruthTable.NaturalWidth(level, workshop || level.IsSandbox) + 58;
        inspectorColumn.Width = new GridLength(Math.Clamp(tableWidth, 360, 540));

        coach = save.Completed.Contains(level.Id) ? null : Coaching.For(level.Id);
        coachIndex = 0;
        userToggles = 0;
        testsStarted = false;
        AdvanceCoach(silent: true);
        crumbSection.Text = Loc.T(level.Section);
        crumbLevel.Text = Loc.T(level.Title);
        resultPanel.IsVisible = false;
        StopClock();
        runButton.IsVisible = level.HasTests;
        sweepButton.IsVisible = workshop || level.IsSandbox;
        speedButton.IsVisible = level.HasTests || workshop || level.IsSandbox;
        wavePanel.IsVisible = level.IsSequential;
        screen.Frames = level.Frames;
        screen.Frame = 0;
        screen.Playing = true;
        seqGot = null;
        saveChipButton.IsVisible = workshop;
        canvas.DebugStep = null;
        debugBar.IsVisible = workshop || level.IsSandbox;
        guideButton.IsVisible = LessonGuides.For(level.Id) is not null;
        chipsButton.IsVisible = workshop;
        screenPanel.IsVisible = level.Screen;
        tablePanel.IsVisible = !level.Screen && (level.Spec is not null || workshop || level.IsSandbox);

        BuildNav();
        BuildParts(available);
        RefreshLive();
        LessonOpened?.Invoke(level);
    }

    /// <summary>Rebuilds the sidebar (after something it shows changed, like the company name).</summary>
    public void Refresh() => BuildNav();

    void BuildNav()
    {
        syncingNav = true;
        var lessonList = Career.Lessons.ToList();

        // The sidebar only lists the mode being played: lessons in the tutorial, offers and deliveries on
        // contracts, the free builds in the sandbox. Switching modes goes through the main menu.
        var groups = new List<(string Title, List<Level> Items)>();
        switch (current.Kind)
        {
            case LevelKind.Lesson:
                groups.Add(("Tutorial", lessonList));
                break;
            case LevelKind.Contract:
                var offers = new List<Level>();
                offers.AddRange(Career.FeaturedStories(save));
                offers.AddRange(Career.Offers(save));
                if (!save.Completed.Contains(current.Id) && !offers.Contains(current)) offers.Add(current);
                groups.Add(("Contracts", offers));
                var delivered = Career.Contracts.Where(c => save.Completed.Contains(c.Id)).ToList();
                if (delivered.Count > 0) groups.Add(("Delivered", delivered));
                break;
            case LevelKind.Workshop:
                var chips = save.CustomChips.Select(c => c.Name == current.Title ? current : Workshop.LevelFor(c)).ToList();
                if (!chips.Contains(current)) chips.Insert(0, current); // a new chip that isn't saved yet
                groups.Add(("Workshop", chips));
                break;
            default:
                groups.Add(("Free build", Library.Levels.Where(l => l.IsSandbox).ToList()));
                break;
        }

        sections.Children.Clear();
        navLists.Clear();
        foreach (var (groupTitle, levels) in groups)
        {
            var list = new ListBox();
            list.Classes.Add("nav");
            list.SelectionChanged += (_, _) =>
            {
                if (!syncingNav && list.SelectedItem is ListBoxItem { Tag: Level l } && l.Id != current.Id) LoadLevel(l);
            };
            navLists.Add(list);
            sections.Children.Add(new StackPanel
            {
                Margin = new Thickness(0, 4, 0, 14),
                Children = { SectionHeader(Loc.T(groupTitle), new Thickness(20, 0, 14, 4)), list },
            });

            var items = new List<ListBoxItem>();
            ListBoxItem? selected = null;
            foreach (var level in levels)
            {
                bool unlocked = Career.IsUnlocked(level, save);
                bool done = save.Completed.Contains(level.Id);

                Control status = done
                    ? new Icon { Kind = "check", Size = 14, Foreground = Tokens.Accent }
                    : !unlocked
                        ? new Icon { Kind = "lock", Size = 13, Foreground = Tokens.TextFaint }
                        : level.Kind switch
                        {
                            LevelKind.Sandbox => new Icon { Kind = "layers", Size = 14, Foreground = Tokens.TextMuted },
                            LevelKind.Workshop => new Icon { Kind = "boxes", Size = 14, Foreground = Tokens.TextMuted },
                            LevelKind.Contract => new Icon { Kind = level.Story ? "star" : "briefcase", Size = 13, Foreground = level.Story ? Tokens.Pulse : Tokens.TextMuted },
                            _ => new TextBlock { Text = $"{lessonList.IndexOf(level) + 1:00}", FontFamily = Tokens.Mono, FontSize = 11, Foreground = Tokens.TextMuted, VerticalAlignment = VerticalAlignment.Center },
                        };
                status.Width = 18;
                status.Margin = new Thickness(16, 0, 10, 0);

                var marker = new Border { Background = Tokens.Accent, Effect = (IEffect?)Application.Current!.FindResource("GlowAccent") };
                marker.Classes.Add("marker");
                var name = new TextBlock
                {
                    Text = Loc.T(level.Title),
                    VerticalAlignment = VerticalAlignment.Center,
                    FontFamily = Tokens.Display,
                    FontSize = 15.5,
                    FontWeight = FontWeight.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                };
                if (unlocked) Follow(name, typeof(ListBoxItem));
                else name.Foreground = Tokens.TextFaint;
                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("2,Auto,*"), Height = 34 };
                row.Children.Add(marker);
                Grid.SetColumn(status, 1);
                row.Children.Add(status);
                Grid.SetColumn(name, 2);
                row.Children.Add(name);

                var item = new ListBoxItem { Content = row, Tag = level, IsEnabled = unlocked };
                if (!unlocked)
                {
                    ToolTip.SetTip(item, Loc.T(Career.LockReason(level, save)));
                    ToolTip.SetShowOnDisabled(item, true);
                }
                if (level.Id == current.Id) selected = item;
                items.Add(item);
            }
            list.ItemsSource = items;
            list.SelectedItem = selected;
        }
        syncingNav = false;

        int credits = Career.Credits(save);
        var rank = Career.RankFor(credits);
        var next = Career.NextRank(credits);
        rankTitle.Text = Loc.T(rank.Title);
        creditsText.Text = $"{credits} cr";
        solvedMeta.Text = save.CompanyName is { Length: > 0 } company ? $"{company}, {Career.Cash(save)} cr" : $"{Loc.T(rank.Title)}, {credits} cr";
        campaignBar.Value = next is null ? 1 : (double)(credits - rank.Credits) / (next.Credits - rank.Credits);
        nextRankText.Text = next is null ? Loc.T("Top rank reached") : Loc.F("{0} at {1} cr", Loc.T(next.Title), next.Credits);
        // In the tutorial the card tracks lessons; everywhere else it tracks rank.
        if (current.Kind == LevelKind.Lesson)
        {
            int done = Career.Lessons.Count(l => save.Completed.Contains(l.Id));
            nextRankText.Text = Loc.F("Tutorial {0}/{1} lessons", done, Career.Lessons.Count());
            campaignBar.Value = (double)done / Career.Lessons.Count();
        }
    }

    void BuildParts(List<string> available)
    {
        parts.Children.Clear();
        foreach (var name in available)
        {
            var spec = Library.Chips[name];
            var swatch = new SymbolGlyph(name) { VerticalAlignment = VerticalAlignment.Center };
            var b = new Button
            {
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Children =
                    {
                        swatch,
                        Follow(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center }, typeof(ContentPresenter)),
                        new TextBlock
                        {
                            Text = $"{spec.Cost} cr", FontFamily = Tokens.Mono, FontSize = 10.5, Foreground = Tokens.TextMuted,
                            VerticalAlignment = VerticalAlignment.Center, IsVisible = current.Kind == LevelKind.Contract,
                        },
                    },
                },
                Margin = new Thickness(0, 0, 8, 4),
            };
            ToolTip.SetTip(b, PartTip(spec, current.Kind == LevelKind.Contract));
            b.Click += (_, _) =>
            {
                canvas.PlacingType = name;
                canvas.Focus();
            };
            // Drag a part straight onto the board; a plain click still arms click-to-place.
            Point? press = null;
            bool dragging = false;
            b.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
            {
                if (!e.GetCurrentPoint(b).Properties.IsLeftButtonPressed) return;
                press = e.GetPosition(b);
                dragging = false;
            }, RoutingStrategies.Tunnel, handledEventsToo: true);
            b.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
            {
                if (press is not { } p0) return;
                if (!dragging)
                {
                    var d = e.GetPosition(b) - p0;
                    if (Math.Abs(d.X) + Math.Abs(d.Y) < 6) return;
                    dragging = true;
                }
                canvas.PaletteDragMove(name, e.GetPosition(canvas));
            }, RoutingStrategies.Tunnel, handledEventsToo: true);
            b.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
            {
                if (press is null) return;
                press = null;
                if (!dragging) return;
                dragging = false;
                canvas.PaletteDrop(name, e.GetPosition(canvas));
            }, RoutingStrategies.Tunnel, handledEventsToo: true);
            b.AddHandler(InputElement.PointerCaptureLostEvent, (_, _) =>
            {
                if (dragging) canvas.PlacingType = null;
                press = null;
                dragging = false;
            }, RoutingStrategies.Direct, handledEventsToo: true);
            parts.Children.Add(b);
        }
    }

    /// <summary>Hover card for a part: what it does, its pins and, for small logic parts, its truth table.</summary>
    static Control PartTip(ChipSpec spec, bool showCost)
    {
        var panel = new StackPanel { Spacing = 6, MaxWidth = 300 };
        panel.Children.Add(new TextBlock { Text = spec.Name, FontFamily = Tokens.Mono, FontWeight = FontWeight.Bold, Foreground = Tokens.Accent });
        if (spec.Summary.Length > 0)
            panel.Children.Add(new TextBlock { Text = Loc.T(spec.Summary), TextWrapping = TextWrapping.Wrap, Foreground = Tokens.TextPrimary });

        // Truth table for logic without memory, while it stays small (up to 8 rows).
        int n = spec.Inputs.Length;
        if (!spec.IsStateful && n <= 3 && spec.InWidths is null && spec.OutWidths is null)
        {
            var cols = spec.Inputs.Concat(spec.Outputs).ToArray();
            var grid = new Grid { Margin = new Thickness(0, 2, 0, 0) };
            for (int c = 0; c < cols.Length; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            for (int r = 0; r <= 1 << n; r++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            void Cell(string text, int row, int col, IBrush brush)
            {
                bool firstOut = col == n;
                var t = new TextBlock
                {
                    Text = text, FontFamily = Tokens.Mono, Foreground = brush, TextAlignment = TextAlignment.Center, MinWidth = 22,
                    Margin = new Thickness(firstOut ? 14 : 0, 0, 8, 0),
                };
                Grid.SetRow(t, row);
                Grid.SetColumn(t, col);
                grid.Children.Add(t);
            }

            for (int c = 0; c < cols.Length; c++) Cell(cols[c], 0, c, Tokens.TextMuted);
            for (int row = 0; row < 1 << n; row++)
            {
                // Inputs read left to right as binary, first input as the high bit (00, 01, 10, 11).
                var ins = new bool[n];
                for (int i = 0; i < n; i++) ins[i] = ((row >> (n - 1 - i)) & 1) == 1;
                var outs = spec.Eval(ins);
                for (int i = 0; i < n; i++) Cell(ins[i] ? "1" : "0", row + 1, i, Tokens.TextSecondary);
                for (int o = 0; o < outs.Length; o++)
                    Cell(outs[o] ? "1" : "0", row + 1, n + o, outs[o] ? Tokens.Accent : Tokens.TextMuted);
            }
            panel.Children.Add(grid);
        }

        var pins = new TextBlock
        {
            Text = showCost
                ? Loc.F("{0} in, {1} out. Costs {2} cr per part.", string.Join(", ", Workshop.PinLabels(spec.Inputs, spec.InWidths)), string.Join(", ", Workshop.PinLabels(spec.Outputs, spec.OutWidths)), spec.Cost)
                : Loc.F("{0} in, {1} out", string.Join(", ", Workshop.PinLabels(spec.Inputs, spec.InWidths)), string.Join(", ", Workshop.PinLabels(spec.Outputs, spec.OutWidths))),
            TextWrapping = TextWrapping.Wrap, Foreground = Tokens.TextMuted,
        };
        panel.Children.Add(pins);
        return panel;
    }

    record TestRun(bool[][] Inputs, bool[][] Expected, bool[][] Got, bool Cycle)
    {
        public int Passing => Enumerable.Range(0, Inputs.Length).Count(Pass);
        public bool Pass(int row) => Expected[row].AsSpan().SequenceEqual(Got[row]);
        public bool AllPass => !Cycle && Passing == Inputs.Length;
    }

    TestRun Evaluate()
    {
        var ev = new Evaluator(canvas.Circuit, current);
        var ins = current.TestRows();
        var exp = new bool[ins.Length][];
        var got = new bool[ins.Length][];
        for (int r = 0; r < ins.Length; r++)
        {
            exp[r] = current.Spec!(ins[r]);
            got[r] = ev.Run(ins[r]);
        }
        return new TestRun(ins, exp, got, ev.HasCycle);
    }

    /// <summary>After every edit: readouts update, and any shown test results are hidden again.</summary>
    void RefreshLive()
    {
        readParts.Text = canvas.Circuit.PartCount.ToString();
        costReadout.IsVisible = current.Kind is LevelKind.Contract or LevelKind.Workshop;
        if (current.Kind == LevelKind.Contract)
        {
            int cost = Career.Cost(canvas.Circuit);
            readCost.Text = $"{cost} cr";
            readCost.Foreground = cost > current.Payout ? Tokens.Danger : Tokens.TextSecondary;
        }
        else if (current.Kind == LevelKind.Workshop)
        {
            readCost.Text = $"{Career.Cost(canvas.Circuit)} cr";
            readCost.Foreground = Tokens.TextSecondary;
        }
        readBest.Text = save.Best.TryGetValue(current.Id, out var best) ? best.ToString() : Loc.T("none");

        clockBar.IsVisible = current.IsSequential || canvas.HasMemory;
        if (!current.HasTests)
        {
            readPass.Text = Loc.T("no tests");
            canvas.ShowWanted = false;
            if (current.Kind == LevelKind.Workshop || current.IsSandbox)
            {
                // Workshop and sandbox show what the board does right now, for every input combination.
                // With memory on the board, the table shows what happens for what's stored right now.
                var ev = new Evaluator(canvas.Circuit, current, canvas.State);
                var rows = Evaluator.ShownRows(current.InputBits);
                var outs = rows.Select(r => ev.Run(r)).ToArray();
                table.Set(current, rows, null, outs);
                tableMeta.Text = ev.HasCycle ? Loc.T("loop!") : canvas.HasMemory ? Loc.F("memory at tick {0}", canvas.TickCount) : Loc.F("{0} rows", rows.Length);
                UpdateLiveMarkers();
            }
            return;
        }
        if (!running)
        {
            revealed = 0;
            seqGot = null;
        }
        if (current.IsSequential) ApplySequenceReveal();
        else ApplyReveal(Evaluate());
    }

    /// <summary>Timing diagram with results for the first <see cref="revealed"/> ticks.</summary>
    void ApplySequenceReveal()
    {
        var seq = current.Sequence!;
        int passed = seqGot is null ? 0 : Enumerable.Range(0, revealed).Count(t => seq.Expected[t].AsSpan().SequenceEqual(seqGot[t]));
        readPass.Text = revealed == 0 ? Loc.T("not run") : $"{passed}/{revealed}";
        waveMeta.Text = revealed == 0 ? Loc.F("{0} ticks, not run yet", seq.Ticks) : Loc.F("{0}/{1} ticks", passed, revealed);
        wave.Set(current, seq.Inputs, seq.Expected, seqGot);
        wave.Revealed = revealed;
        canvas.ShowWanted = false;
    }

    /// <summary>Shows results for the first <see cref="revealed"/> cases only.</summary>
    void ApplyReveal(TestRun run)
    {
        int total = run.Inputs.Length;
        int passed = Enumerable.Range(0, revealed).Count(run.Pass);
        readPass.Text = revealed == 0 ? Loc.T("not run") : run.Cycle && revealed == total ? Loc.T("loop") : $"{passed}/{revealed}";
        canvas.ShowWanted = revealed > 0;

        if (current.Screen)
        {
            screen.Target = run.Expected;
            screen.Got = run.Got;
            screen.Reveal = revealed;
            bool anim = current.Frames > 1;
            screenMeta.Text = revealed == 0
                ? anim ? Loc.F("run tests to render, {0} frames", current.Frames) : Loc.T("run tests to render")
                : anim ? Loc.F("{0}/{1} pixels, {2} frames", passed, revealed, current.Frames) : Loc.F("{0}/{1} pixels", passed, revealed);
        }
        else
        {
            table.Set(current, run.Inputs, run.Expected, run.Got);
            table.Revealed = revealed;
            tableMeta.Text = revealed == 0 ? Loc.T("not run yet") : Loc.F("{0}/{1} cases", passed, revealed);
        }
        UpdateLiveMarkers();
    }

    void UpdateLiveMarkers()
    {
        table.LiveInputs = canvas.LiveInputs.ToArray();
        screen.LivePixel = current.Screen ? canvas.LiveRow : -1;
        screen.InvalidateVisual();
    }

    void ShowResult(bool ok, string heading, string body, string detail = "")
    {
        resultPanel.IsVisible = true;
        resultPanel.AccentBrush = ok ? Tokens.Accent : Tokens.Danger;
        resultPanel.BorderBrush = ok ? Tokens.AccentDim : Tokens.Danger;
        resultTitle.Text = heading;
        resultTitle.Foreground = ok ? Tokens.Accent : Tokens.Danger;
        resultBody.Text = body;
        resultDetail.Text = detail;
        resultDetail.IsVisible = detail.Length > 0;
        nextButton.IsVisible = false; // a passed lesson turns it back on
    }

    /// <summary>Starts a test run (used by the --autorun developer flag).</summary>
    public void StartTests() => RunTests();

    void SetRunning(bool on)
    {
        running = on;
        canvas.Locked = on;
        runButton.IsEnabled = !on;
        sweepButton.IsEnabled = !on;
        clearButton.IsEnabled = !on;
        clockBar.IsEnabled = !on;
        debugBar.IsEnabled = !on;
    }

    void CancelRun()
    {
        runId++;
        table.ResultsUpTo = int.MaxValue;
        SetRunning(false);
        revealed = 0;
    }

    /// <summary>
    /// Plays every test case through the board (inputs flip, signals flow) while results fill in
    /// case by case; the verdict appears only when the run is complete.
    /// </summary>
    /// <summary>
    /// Sandbox and workshop: like a test run, but there's nothing to pass. Every input combination plays
    /// through the board while its truth-table row fills in; then a summary of what each output did.
    /// </summary>
    async void RunAllInputs()
    {
        if (running || current.HasTests) return;
        StopClock();
        canvas.DebugStep = null;
        int id = ++runId;
        var before = canvas.LiveInputs.ToArray();
        var ev = new Evaluator(canvas.Circuit, current, canvas.State);
        var rows = Evaluator.ShownRows(current.InputBits);
        int total = rows.Length;
        var outs = rows.Select(r => ev.Run(r)).ToArray();
        bool loop = ev.HasCycle;
        int Step() => save.Settings.RunSpeed switch
        {
            1 => Math.Clamp(800 / total, 12, 110),
            2 => 0,
            3 => Math.Clamp(4800 / total, 60, 640),
            _ => Math.Clamp(2400 / total, 30, 320),
        };

        SetRunning(true);
        canvas.PlacingType = null;
        ShowResult(true, Loc.T("Running all inputs"), Loc.F("Feeding all {0} input combinations through your circuit.", total));
        // Fill the table from this run's results, so the table and the summary always agree.
        table.Set(current, rows, null, outs);
        tableMeta.Text = Loc.F("{0} rows", total);
        table.ResultsUpTo = 0;
        int batch = Math.Max(1, (int)Math.Ceiling(total / 80.0));
        for (int r = 0; r < total; r += batch)
        {
            if (Step() == 0) break; // instant: show everything at once
            int shown = Math.Min(total, r + batch);
            canvas.SetInputs(rows[shown - 1]);
            table.ResultsUpTo = shown;
            Sound.Play(Sfx.CasePass, 25);
            await Task.Delay(Step());
            if (id != runId) return; // level changed or run cancelled
        }
        table.ResultsUpTo = int.MaxValue;
        SetRunning(false);
        canvas.SetInputs(before);
        Sound.Play(Sfx.Pass);

        // What each output did across all the rows, so the result reads without scanning the table.
        var lines = current.Outputs.Select((name, k) =>
        {
            int ones = outs.Count(o => o[k]);
            return ones == 0 ? Loc.F("{0} is always 0", name)
                : ones == total ? Loc.F("{0} is always 1", name)
                : Loc.F("{0} is 1 in {1} of {2} rows", name, ones, total);
        });
        ShowResult(true, Loc.F("All {0} combinations done", total),
            loop
                ? Loc.T("Part of the board loops back on itself without memory, so some outputs never settle. The table shows where they ended up.")
                : Loc.T("The truth table shows what your circuit outputs for each one."),
            string.Join("\n", lines));
    }

    async void RunTests()
    {
        if (!current.HasTests || running) return;
        if (current.IsSequential)
        {
            RunSequence();
            return;
        }
        int id = ++runId;
        var run = Evaluate();
        var before = canvas.LiveInputs.ToArray();
        int total = run.Inputs.Length;
        // Re-read every case so the speed button can change pace (or skip) mid-run.
        int Step() => save.Settings.RunSpeed switch
        {
            1 => Math.Clamp(800 / total, 12, 110),
            2 => 0,
            3 => Math.Clamp(4800 / total, 60, 640),
            _ => Math.Clamp(2400 / total, 30, 320),
        };

        SetRunning(true);
        testsStarted = true;
        AdvanceCoach();
        canvas.PlacingType = null;
        nextButton.IsVisible = false;
        if (current.Screen)
            ShowResult(true, current.Frames > 1 ? Loc.T("Rendering animation") : Loc.T("Rendering frame"),
                current.Frames > 1
                    ? Loc.F("Running your shader for every pixel of all {0} frames, {1} runs in all.", current.Frames, total)
                    : Loc.T("Running your shader once for each of the 64 pixels."));
        else ShowResult(true, Loc.T("Running tests"), current.IsSampled
            ? Loc.F("Feeding {0} test cases through your circuit.", total)
            : Loc.F("Feeding all {0} input combinations through your circuit.", total));

        // Big tests (animated shaders) reveal several cases per step so a run stays a couple of seconds long.
        int batch = Math.Max(1, (int)Math.Ceiling(total / 80.0));
        screen.Playing = false;
        for (int r = 0; r < total; r += batch)
        {
            if (Step() == 0)
            {
                revealed = total; // skip: show every result at once
                break;
            }
            revealed = Math.Min(total, r + batch);
            canvas.SetInputs(run.Inputs[revealed - 1]);
            if (current.Screen) screen.Frame = (revealed - 1) / 64;
            ApplyReveal(run);
            bool ok = Enumerable.Range(r, revealed - r).All(run.Pass);
            Sound.Play(ok ? Sfx.CasePass : Sfx.CaseFail, 25);
            await Task.Delay(Math.Max(Step(), 0));
            if (id != runId) return; // level changed or run cancelled
        }
        screen.Playing = true;
        SetRunning(false);

        Deliver(run.AllPass, run.Cycle, Loc.F("All {0} cases pass", total), () => canvas.SetInputs(before), () =>
        {
            // Leave the board on the first failing case so the player can trace it.
            int r = Enumerable.Range(0, total).First(x => !run.Pass(x));
            canvas.SetInputs(run.Inputs[r]);
            ShowResult(false, Loc.F("{0} of {1} cases pass", run.Passing, total),
                current.Screen
                    ? Loc.T("Mismatched pixels are outlined in red. The board now shows the first one:")
                    : Loc.T("The board now shows the first failing case:"),
                Loc.F("{0}\nwanted  {1}\nyours   {2}", Fmt(current.Inputs, current.InputWidths, run.Inputs[r]), Fmt(current.Outputs, current.OutputWidths, run.Expected[r]), Fmt(current.Outputs, current.OutputWidths, run.Got[r])));
        });
        ApplyReveal(run);
    }

    /// <summary>Terminal values for a failure message: "A=5  CIN=1", one number per terminal.</summary>
    static string Fmt(string[] names, int[]? widths, bool[] v)
    {
        int offset = 0;
        return string.Join("  ", names.Select((nm, k) =>
        {
            int w = widths?[k] ?? 1;
            var value = Bits.Get(v, offset, w);
            offset += w;
            return $"{nm}={value}";
        }));
    }

    /// <summary>
    /// Clocked test: memory starts at zero, then each tick feeds that tick's inputs, reads the outputs
    /// and advances the clock, all on the live board so the player sees the circuit work.
    /// </summary>
    async void RunSequence()
    {
        int id = ++runId;
        var seq = current.Sequence!;
        int total = seq.Ticks;
        var before = canvas.LiveInputs.ToArray();
        int Step() => save.Settings.RunSpeed switch
        {
            1 => 90,
            2 => 0,
            3 => 560,
            _ => 280,
        };

        StopClock();
        SetRunning(true);
        testsStarted = true;
        AdvanceCoach();
        canvas.PlacingType = null;
        nextButton.IsVisible = false;
        ShowResult(true, Loc.T("Running the clock"), Loc.F("Stepping your circuit through {0} ticks, starting with all memory at zero.", total));

        canvas.ResetState();
        seqGot = new bool[total][];
        bool cycle = false;
        for (int t = 0; t < total; t++)
        {
            canvas.SetInputs(seq.Inputs[t]);
            seqGot[t] = canvas.LiveOutputs.ToArray();
            cycle |= canvas.HasCycle;
            revealed = t + 1;
            int delay = Step();
            if (delay > 0)
            {
                wave.LiveTick = t;
                ApplySequenceReveal();
                Sound.Play(seq.Expected[t].AsSpan().SequenceEqual(seqGot[t]) ? Sfx.CasePass : Sfx.CaseFail, 25);
                await Task.Delay(delay);
                if (id != runId) return; // level changed or run cancelled
            }
            canvas.Tick();
        }
        wave.LiveTick = -1;
        SetRunning(false);

        int passed = Enumerable.Range(0, total).Count(t => seq.Expected[t].AsSpan().SequenceEqual(seqGot[t]));
        void Restore()
        {
            canvas.ResetState();
            canvas.SetInputs(before);
        }
        Deliver(passed == total && !cycle, cycle, Loc.F("All {0} ticks match", total), Restore, () =>
        {
            int t = Enumerable.Range(0, total).First(x => !seq.Expected[x].AsSpan().SequenceEqual(seqGot[x]));
            Restore();
            ShowResult(false, Loc.F("{0} of {1} ticks match", passed, total),
                Loc.T("Wrong ticks are marked red in the timing diagram. The first one:"),
                Loc.F("tick {0}: {1}\nwanted  {2}\nyours   {3}", t, Fmt(current.Inputs, current.InputWidths, seq.Inputs[t]), Fmt(current.Outputs, current.OutputWidths, seq.Expected[t]), Fmt(current.Outputs, current.OutputWidths, seqGot[t])));
        });
        ApplySequenceReveal();
    }

    /// <summary>
    /// The end of every test run: pays out and saves on success, or explains what went wrong.
    /// </summary>
    void Deliver(bool allPass, bool cycle, string passHeading, Action restore, Action showFailure)
    {
        int cost = Career.Cost(canvas.Circuit);
        Sound.Play(allPass ? Sfx.Pass : Sfx.Fail);

        if (allPass)
        {
            int creditsBefore = Career.Credits(save);
            bool firstClear = save.Completed.Add(current.Id);
            if (firstClear && current.Kind == LevelKind.Contract) Career.PayDelivery(save, current, cost);
            int profit = current.Payout - cost;
            int? previousProfit = save.Earnings.TryGetValue(current.Id, out var prev) ? prev : null;
            if (current.Kind == LevelKind.Contract && (previousProfit is null || profit > previousProfit))
                save.Earnings[current.Id] = profit;
            // Fill free board slots: after the last lesson this opens the board, after a delivery it replaces the job.
            Career.RefillBoard(save);
            int used = canvas.Circuit.PartCount;
            bool beatOwnBest = save.Best.TryGetValue(current.Id, out var best) && used < best;
            if (!save.Best.ContainsKey(current.Id) || beatOwnBest) save.Best[current.Id] = used;
            var parts = canvas.Circuit.Nodes.Where(n => !n.IsIO).ToList();
            bool nandOnly = parts.All(n => n.Type == "NAND");
            if (Achievements.IsPureNand(canvas.Circuit, current)) save.NandOnly.Add(current.Id);
            save.Save();

            string body = current.Unlocks is { } u
                ? Loc.F("{0} is now in your parts. Built with {1} parts.", u, used)
                : current.Id == "final"
                    ? Loc.F("A full RGB frame, rendered by a GPU you built from a single NAND gate. Built with {0} parts.", used)
                    : Loc.F("Built with {0} parts.", used);
            ShowResult(true, passHeading, body);
            nextButton.IsVisible = NextLesson() is not null;
            restore();
            BuildNav();
            readBest.Text = save.Best[current.Id].ToString();
            Passed?.Invoke(new LevelPassed(current, used, firstClear, creditsBefore, Career.Credits(save), cost, profit, previousProfit, Career.Cash(save)));

            Achievements.Evaluate(save);
            if (beatOwnBest) Achievements.Unlock(save, "refactor");
            if (current.Kind == LevelKind.Contract)
            {
                if (!failedRun) Achievements.Unlock(save, "first-try");
                if (DateTime.Now.Hour < 5) Achievements.Unlock(save, "night-shift");
                if (cost * 10 <= current.Payout) Achievements.Unlock(save, "under-budget");
                if (previousProfit is { } before && profit > before) Achievements.Unlock(save, "back-for-more");
                if (parts.Count > 0 && nandOnly) Achievements.Unlock(save, "pure-nand");
            }
        }
        else if (cycle)
        {
            restore();
            ShowResult(false, Loc.T("Signal loop"),
                Loc.T("A trace feeds back into its own chain without passing through a memory part, so the output never settles. Remove that trace, or put a REG in the loop."));
        }
        else showFailure();
        if (!allPass) failedRun = true;
    }
}
