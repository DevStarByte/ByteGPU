using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>
/// A card shown above the current screen, plus what should get keyboard focus when it opens.
/// <paramref name="Escape"/> replaces the usual "Esc closes the card".
/// </summary>
public sealed record Overlay(Control Card, Action Focus, Action? Escape = null);

/// <summary>Builders for the pause menu, settings, controls, how-to-play and level-complete cards.</summary>
public static class Overlays
{
    static CyberPanel Card(double width, params Control[] children)
    {
        var stack = new StackPanel { Margin = new Thickness(28, 24, 28, 26), Spacing = 14 };
        foreach (var c in children) stack.Children.Add(c);
        var card = new CyberPanel
        {
            Cut = 14,
            Width = width,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = stack,
        };
        card.Classes.Add("key");
        return card;
    }

    static TextBlock Title(string text)
    {
        var t = new TextBlock { Text = text };
        t.Classes.Add("title");
        return t;
    }

    static TextBlock Body(string text)
    {
        var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, LineHeight = 20 };
        t.Classes.Add("subtitle");
        return t;
    }

    // ---------- pause ----------

    public static Overlay Pause(Level level, Action resume, Action restart, Action howTo, Action controls, Action settings, Action mainMenu, Action quit)
    {
        var menu = new MenuList(compact: true);
        menu.Add(Loc.T("Resume"), resume, "Esc");
        menu.Add(Loc.T("Restart level"), restart);
        menu.Add(Loc.T("How to play"), howTo);
        menu.Add(Loc.T("Controls"), controls, "F1");
        menu.Add(Loc.T("Settings"), settings);
        menu.Add(Loc.T("Main menu"), mainMenu);
        menu.Add(Loc.T("Quit game"), quit);
        var card = Card(380,
            new StackPanel { Spacing = 2, Children = { GameScreen.Meta(level.IsSandbox ? Loc.T("Free build") : Loc.T(level.Title)), Title(Loc.T("Paused")) } },
            menu);
        return new Overlay(card, menu.FocusFirst);
    }

    // ---------- settings ----------

    public static Overlay Settings(GameSettings s, Action changed, Action<string> languageChanged, Action done, string? company = null, Action? renameCompany = null)
    {
        Control Row(string label, string? hint, Control control)
        {
            var text = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock { Text = label, FontSize = 14, FontWeight = FontWeight.Medium });
            if (hint is not null)
            {
                var h = new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap };
                h.Classes.Add("muted");
                h.Classes.Add("small");
                text.Children.Add(h);
            }
            control.VerticalAlignment = VerticalAlignment.Center;
            var row = GameScreen.Row(text, control);
            row.MinHeight = 44;
            return row;
        }

        ToggleSwitch Toggle(bool value, Action<bool> set)
        {
            var t = new ToggleSwitch { IsChecked = value, OnContent = "", OffContent = "", MinWidth = 0 };
            t.IsCheckedChanged += (_, _) =>
            {
                set(t.IsChecked == true);
                Sound.Play(Sfx.UiMove);
                changed();
            };
            return t;
        }

        var sound = Toggle(s.SoundOn, v => s.SoundOn = v);

        var volumeValue = GameScreen.Mono($"{s.Volume:0}");
        volumeValue.Width = 28;
        volumeValue.TextAlignment = TextAlignment.Right;
        var volume = new Slider { Minimum = 0, Maximum = 100, Value = s.Volume, Width = 170 };
        volume.ValueChanged += (_, e) =>
        {
            s.Volume = Math.Round(e.NewValue);
            volumeValue.Text = $"{s.Volume:0}";
            changed();
            Sound.Play(Sfx.UiMove, 60); // preview at the new level
        };
        var volumeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { volume, volumeValue } };

        var flow = Toggle(s.SignalFlow, v => s.SignalFlow = v);
        var straight = Toggle(s.StraightWires, v => s.StraightWires = v);

        var speed = new ListBox
        {
            ItemsSource = new[] { Loc.T("Slow"), Loc.T("Normal"), Loc.T("Fast"), Loc.T("Instant") },
            SelectedIndex = Math.Max(0, Array.IndexOf(GameSettings.RunSpeedOrder, s.RunSpeed)),
        };
        speed.Classes.Add("segmented");
        speed.SelectionChanged += (_, _) =>
        {
            if (speed.SelectedIndex < 0) return;
            s.RunSpeed = GameSettings.RunSpeedOrder[speed.SelectedIndex];
            Sound.Play(Sfx.UiMove);
            changed();
        };

        var language = new ListBox
        {
            ItemsSource = Loc.Languages.Select(l => l.Name).ToArray(),
            SelectedIndex = Math.Max(0, Array.FindIndex(Loc.Languages, l => l.Code == Loc.Language)),
        };
        language.Classes.Add("segmented");
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedIndex < 0) return;
            Sound.Play(Sfx.UiMove);
            // Posted so the list finishes its own selection change before the screens are rebuilt.
            var code = Loc.Languages[language.SelectedIndex].Code;
            Dispatcher.UIThread.Post(() => languageChanged(code));
        };

        var fullscreen = Toggle(s.Fullscreen, v => s.Fullscreen = v);
        var autoUpdate = Toggle(s.AutoUpdate, v => s.AutoUpdate = v);

        var updateStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = Updater.Status.Length > 0 ? Updater.Status : Loc.F("You're on version {0}.", Updater.CurrentVersion) };
        updateStatus.Classes.Add("muted");
        updateStatus.Classes.Add("small");
        var checkNow = new Button { Content = Loc.T("Check now") };
        checkNow.Click += async (_, _) =>
        {
            checkNow.IsEnabled = false;
            await Updater.CheckAsync();
            checkNow.IsEnabled = true;
        };
        void OnUpdate() => Dispatcher.UIThread.Post(() => updateStatus.Text = Updater.Status);
        Updater.Changed += OnUpdate;
        updateStatus.DetachedFromVisualTree += (_, _) => Updater.Changed -= OnUpdate;

        var doneButton = new Button { Content = Loc.T("Done"), HorizontalAlignment = HorizontalAlignment.Right };
        doneButton.Classes.Add("primary");
        doneButton.Click += (_, _) => done();

        Control CompanyRow()
        {
            if (string.IsNullOrWhiteSpace(company) || renameCompany is null) return new Panel { IsVisible = false };
            var b = new Button { Content = Loc.T("Rename") };
            b.Click += (_, _) => renameCompany();
            return Row(Loc.T("Company"), company, b);
        }

        var card = Card(480,
            Title(Loc.T("Settings")),
            Row(Loc.T("Language"), Loc.T("Text in menus, lessons and contracts"), language),
            Row(Loc.T("Sound effects"), null, sound),
            Row(Loc.T("Volume"), null, volumeRow),
            Row(Loc.T("Signal animation"), Loc.T("Dots flowing along live wires"), flow),
            Row(Loc.T("Straight wires"), Loc.T("Pin to pin in a straight line instead of routed traces"), straight),
            Row(Loc.T("Test playback"), Loc.T("How fast a test run steps through cases"), speed),
            Row(Loc.T("Fullscreen"), Loc.T("F11 also toggles it"), fullscreen),
            CompanyRow(),
            Row(Loc.T("Updates"), Loc.T("Download new versions in the background"), autoUpdate),
            Row(Loc.F("Version {0}", Updater.CurrentVersion), null, checkNow),
            updateStatus,
            doneButton);
        return new Overlay(card, () => sound.Focus());
    }

    // ---------- controls ----------

    /// <summary>Every mouse and keyboard control, shown in the Controls card and in How to play.</summary>
    static readonly (string Keys, string Action)[] ControlList =
    [
        ("Pin to pin", "Drag to connect a wire"),
        ("Ctrl + drop on a pin", "Connect and keep the wire for more pins"),
        ("Click input", "Flip it between 0 and 1, or count a bus up"),
        ("Ctrl + click input", "Count a bus down"),
        ("Right-click", "Remove a part or wire"),
        ("Drag empty space", "Select parts (Shift adds to the selection)"),
        ("Right-drag", "Pan the board"),
        ("Ctrl + Z / Shift + Z", "Undo / redo"),
        ("Ctrl + C / X / V", "Copy, cut and paste parts"),
        ("Ctrl + D", "Duplicate the selection"),
        ("Delete", "Remove the selected parts"),
        ("C over a wire / part", "Cycle its color (over a selected part: all selected)"),
        ("Share buttons", "Copy a board as a code, or import one"),
        ("Double-click a part", "Look inside it: see how it's built"),
        ("Pencil button", "Add a note; double-click a note to edit it"),
        ("Shift + click", "Place several of the same part"),
        ("Scroll / Home", "Zoom the board / fit it to the view"),
        ("Esc", "Pause menu"),
        ("F1", "Show these controls"),
        ("F11", "Fullscreen"),
    ];

    static Control KeyList()
    {
        // One grid for all rows so the action column lines up behind the widest key.
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowSpacing = 6 };
        for (var i = 0; i < ControlList.Length; i++)
        {
            var (keys, action) = ControlList[i];
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var kbd = new Border { Child = new TextBlock { Text = Loc.T(keys) } };
            kbd.Classes.Add("kbd");
            var t = new TextBlock { Text = Loc.T(action), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 0, 0, 0) };
            t.Classes.Add("subtitle");
            Grid.SetRow(kbd, i);
            Grid.SetRow(t, i);
            Grid.SetColumn(t, 1);
            grid.Children.Add(kbd);
            grid.Children.Add(t);
        }
        return grid;
    }

    public static Overlay Controls(Action close)
    {
        var done = new Button { Content = Loc.T("Got it"), HorizontalAlignment = HorizontalAlignment.Right };
        done.Classes.Add("primary");
        done.Click += (_, _) => close();

        var content = new StackPanel { Spacing = 16, Children = { Title(Loc.T("Controls")), KeyList(), done } };
        var scroll = new ScrollViewer { Content = new Border { Padding = new Thickness(28, 24, 28, 26), Child = content } };
        var card = new CyberPanel
        {
            Cut = 14,
            Width = 520,
            MaxHeight = 760,
            Margin = new Thickness(0, 32),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = scroll,
        };
        card.Classes.Add("key");
        return new Overlay(card, () => done.Focus());
    }

    // ---------- how to play ----------

    public static Overlay HowTo(Action close)
    {
        Control Section(string icon, string heading, string text)
        {
            var h = new TextBlock { Text = Loc.T(heading) };
            h.Classes.Add("heading");
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            g.Children.Add(new Icon { Kind = icon, Size = 16, Foreground = Tokens.Accent, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 3, 14, 0) });
            var col = new StackPanel { Spacing = 3, Children = { h, Body(Loc.T(text)) } };
            Grid.SetColumn(col, 1);
            g.Children.Add(col);
            return g;
        }

        var close1 = new Button { Content = Loc.T("Got it"), HorizontalAlignment = HorizontalAlignment.Right };
        close1.Classes.Add("primary");
        close1.Click += (_, _) => close();

        var content = new StackPanel
        {
            Spacing = 16,
            Children =
            {
                Title(Loc.T("How to play")),
                Section("target", "The goal", "Each level asks for a circuit. Wire parts between the inputs on the left and the outputs on the right so every input combination gives the wanted output."),
                Section("boxes", "Building", "Pick a part from the bar above the board and click to drop it. Drag from one pin to another to wire them. An input pin takes one wire; an output can feed as many as you like."),
                Section("play", "Testing", "Run tests plays every input combination through your circuit. Results only show once the run has finished."),
                Section("layers", "Unlocking", "Each tutorial lesson turns the circuit you built into a chip in your parts bar, so you build on your own earlier work."),
                Section("clock", "Memory and the clock", "After the basics, the Memory chapter adds REG, a part that remembers. Clocked boards run in ticks: each tick the logic settles, then every memory part stores its input. Use Step and Play on the board to run the clock, and the timing diagram to check every tick. For the brave: CLK gives you the bare clock signal, so you can build memory yourself from NAND gates wired in loops."),
                Section("boxes", "Chip workshop", "After the tutorial you can design your own parts: name a chip, pick its pins, build what's inside and save it. Your chips show up in the parts bar for contracts and the sandbox, priced at what their insides cost. Chips can hold memory too, up to 6 bits."),
                Section("bug", "Debugging", "In the sandbox and the chip workshop, press Debug on the board (or F10) to step through your circuit. Each step moves the signal one part further: parts it hasn't reached are greyed out, and the ones it just reached are outlined. With memory on the board, stepping past the end ticks the clock."),
                Section("crown", "Achievements", "Milestones for your progress and for clever or frugal builds, a few of them secret. See them all from the main menu."),
                Section("image", "Shaders", "In the Graphics chapter and on shader jobs your circuit runs once for every pixel of an 8×8 screen, given that pixel's X and Y. That is exactly what a GPU does, millions of times per frame."),
                Section("briefcase", "Contracts", "Once the tutorial is done, clients post jobs on the contract board: fridges, coffee machines, lifts, game consoles. Delivered contracts pay credits, and credits raise your rank so bigger clients will hire you."),
                Section("command", "Controls", "Press F1 at any time to see every mouse and keyboard control."),
                KeyList(),
                close1,
            },
        };

        var scroll = new ScrollViewer { Content = new Border { Padding = new Thickness(28, 24, 28, 26), Child = content } };
        var card = new CyberPanel
        {
            Cut = 14,
            Width = 600,
            MaxHeight = 760,
            Margin = new Thickness(0, 32),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = scroll,
        };
        card.Classes.Add("key");
        // Focus the button for Enter/Esc, but keep the card scrolled to its title.
        return new Overlay(card, () =>
        {
            close1.Focus();
            Dispatcher.UIThread.Post(scroll.ScrollToHome, DispatcherPriority.Background);
        });
    }

    // ---------- chip workshop ----------

    public static Overlay NewChip(SaveGame save, Action<string, string[], string[]> create, Action cancel)
    {
        TextBox Field(string watermark, string text = "")
        {
            var t = new TextBox { PlaceholderText = Loc.T(watermark), Text = text };
            t.Classes.Add("mono");
            return t;
        }
        Control Labeled(string label, string? hint, Control field)
        {
            var l = new TextBlock { Text = Loc.T(label) };
            l.Classes.Add("label");
            var stack = new StackPanel { Spacing = 0, Children = { l, field } };
            if (hint is not null)
            {
                var h = new TextBlock { Text = hint, Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap };
                h.Classes.Add("muted");
                h.Classes.Add("small");
                stack.Children.Add(h);
            }
            return stack;
        }

        var name = Field("e.g. MAJORITY");
        name.MaxLength = Workshop.MaxNameLength;
        var inputs = Field("e.g. A, B, C", "A, B");
        var outputs = Field("e.g. OUT", "OUT");
        var error = new TextBlock { IsVisible = false };
        error.Classes.Add("error");

        void Submit()
        {
            string n = (name.Text ?? "").Trim().ToUpperInvariant();
            var ins = Workshop.ParsePins(inputs.Text ?? "");
            var outs = Workshop.ParsePins(outputs.Text ?? "");
            if (Workshop.Validate(save, n, ins, outs) is { } problem)
            {
                error.Text = Loc.T(problem);
                error.IsVisible = true;
                Sound.Play(Sfx.CaseFail);
                return;
            }
            Sound.Play(Sfx.UiSelect);
            create(n, ins, outs);
        }
        foreach (var t in new[] { name, inputs, outputs })
            t.KeyDown += (_, e) =>
            {
                if (e.Key == Avalonia.Input.Key.Enter)
                {
                    Submit();
                    e.Handled = true;
                }
            };

        var createButton = new Button { Content = Loc.T("Create chip") };
        createButton.Classes.Add("primary");
        createButton.Click += (_, _) => Submit();
        var cancelButton = new Button { Content = Loc.T("Cancel") };
        cancelButton.Classes.Add("ghost");
        cancelButton.Click += (_, _) => cancel();

        var card = Card(480,
            Title(Loc.T("New chip")),
            Body(Loc.T("Name your part and list its pins. You'll build what's inside on the next screen.")),
            Labeled("Name", Loc.F("Up to {0} characters. It's shown on the part.", Workshop.MaxNameLength), name),
            Labeled("Inputs", Loc.F("Pin names separated by commas, up to {0}. Write A:4 for a 4-bit bus.", Workshop.MaxPins), inputs),
            Labeled("Outputs", null, outputs),
            error,
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancelButton, createButton } });
        return new Overlay(card, () => name.Focus());
    }

    /// <summary>
    /// Name your company: asked once when the contract board opens (it can't be skipped, only put off),
    /// and from Settings to rename it.
    /// </summary>
    public static Overlay CompanyName(string? current, Action<string> done, Action cancel)
    {
        bool rename = !string.IsNullOrWhiteSpace(current);
        var label = new TextBlock { Text = Loc.T("Company name") };
        label.Classes.Add("label");
        var name = new TextBox { Text = current ?? "", PlaceholderText = Loc.T("e.g. Northwind Silicon"), MaxLength = Career.MaxCompanyName };
        var hint = new TextBlock { Text = Loc.F("Up to {0} characters. Clients see it on every contract.", Career.MaxCompanyName), Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap };
        hint.Classes.Add("muted");
        hint.Classes.Add("small");
        var error = new TextBlock { IsVisible = false, TextWrapping = TextWrapping.Wrap };
        error.Classes.Add("error");

        void Submit()
        {
            string n = Career.CleanCompanyName(name.Text ?? "");
            if (Career.CompanyNameProblem(n) is { } problem)
            {
                error.Text = problem;
                error.IsVisible = true;
                Sound.Play(Sfx.CaseFail);
                return;
            }
            Sound.Play(Sfx.UiSelect);
            done(n);
        }
        name.KeyDown += (_, e) =>
        {
            if (e.Key != Avalonia.Input.Key.Enter) return;
            Submit();
            e.Handled = true;
        };

        var confirm = new Button { Content = Loc.T(rename ? "Rename company" : "Found company") };
        confirm.Classes.Add("primary");
        confirm.Click += (_, _) => Submit();
        var back = new Button { Content = Loc.T(rename ? "Cancel" : "Not now") };
        back.Classes.Add("ghost");
        back.Click += (_, _) => cancel();

        var card = Card(480,
            Title(Loc.T(rename ? "Rename your company" : "Found your company")),
            Body(Loc.T(rename
                ? "Pick a new name. Your contracts, credits and rank stay as they are."
                : "Clients don't hire people, they hire companies. Name yours before you take your first contract.")),
            new StackPanel { Children = { label, name, hint } },
            error,
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { back, confirm } });
        return new Overlay(card, () =>
        {
            name.Focus();
            name.SelectAll();
        });
    }

    public static Overlay ChipActions(SaveGame save, CustomChip chip, Action edit, Action delete, Action back)
    {
        var usedBy = save.CustomChips.Where(c => c.Uses.Contains(chip.Name)).Select(c => c.Name).ToList();
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        header.Children.Add(new Border
        {
            Background = Tokens.BgInput, BorderBrush = Tokens.BorderDefault, BorderThickness = new Thickness(1),
            Padding = new Thickness(10), Margin = new Thickness(0, 0, 14, 0),
            Child = new SymbolGlyph(chip.Name) { Width = 54, Height = 40 },
        });
        var info = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2,
            Children =
            {
                Title(chip.Name),
                GameScreen.Meta(Loc.F("{0} cr per part", chip.Cost)),
            },
        };
        Grid.SetColumn(info, 1);
        header.Children.Add(info);

        var pins = new StackPanel
        {
            Spacing = 4,
            Children =
            {
                Body(Loc.F("Inputs: {0}", string.Join(", ", Workshop.PinLabels(chip.Inputs, chip.InputWidths)))),
                Body(Loc.F("Outputs: {0}", string.Join(", ", Workshop.PinLabels(chip.Outputs, chip.OutputWidths)))),
            },
        };
        if (chip.Uses.Count > 0) pins.Children.Add(Body(Loc.F("Built from: {0}", string.Join(", ", chip.Uses))));
        if (usedBy.Count > 0) pins.Children.Add(Body(Loc.F("Used inside: {0}", string.Join(", ", usedBy))));

        var menu = new MenuList(compact: true) { Margin = new Thickness(-18, 2, -18, 0) };
        menu.Add(Loc.T("Edit chip"), edit, "Enter");
        var del = menu.Add(Loc.T("Delete chip"), delete, enabled: usedBy.Count == 0);
        if (usedBy.Count > 0)
        {
            ToolTip.SetTip(del, Loc.F("{0} uses this chip. Delete that first.", string.Join(", ", usedBy)));
            ToolTip.SetShowOnDisabled(del, true);
        }
        menu.Add(Loc.T("Back"), back, "Esc");

        var card = Card(460, header, pins, menu);
        return new Overlay(card, menu.FocusFirst);
    }

    // ---------- inside a part ----------

    /// <summary>
    /// The board a part was built on, read-only but live: inputs flip, clocked boards step, and double-clicking
    /// a part inside opens that one too. <paramref name="trail"/> is the path of parts opened so far.
    /// </summary>
    /// <summary>
    /// Beside the board when looking inside a part: how that build does on its level's tests (truth table,
    /// timing diagram or rendered picture), and the player's numbers for it from the tutorial or contract.
    /// </summary>
    static Control Results(SaveGame save, Level level, CircuitData board)
    {
        var stack = new StackPanel { Spacing = 10 };
        bool yours = save.Completed.Contains(level.Id) || level.Kind == LevelKind.Workshop;
        var heading = new TextBlock { Text = Loc.T(yours ? "Your results" : "How it behaves"), FontFamily = Tokens.Display, FontSize = 16, FontWeight = FontWeight.SemiBold };
        stack.Children.Add(heading);

        var lines = new List<string>();
        Control? view = null;
        if (level.Sequence is { } seq)
        {
            IReadOnlyDictionary<int, int>? state = null;
            var got = new bool[seq.Ticks][];
            for (int t = 0; t < seq.Ticks; t++)
            {
                var ev = new Evaluator(board, level, state);
                got[t] = ev.Run(seq.Inputs[t]);
                state = ev.NextState();
            }
            int pass = Enumerable.Range(0, seq.Ticks).Count(t => got[t].AsSpan().SequenceEqual(seq.Expected[t]));
            lines.Add(pass == seq.Ticks ? Loc.F("All {0} ticks pass", seq.Ticks) : Loc.F("{0} of {1} ticks pass", pass, seq.Ticks));
            var wave = new WaveformView();
            wave.Set(level, seq.Inputs, seq.Expected, got);
            wave.Revealed = seq.Ticks;
            view = wave;
        }
        else
        {
            var ev = new Evaluator(board, level);
            var rows = level.Spec is not null ? level.TestRows() : Evaluator.ShownRows(level.InputBits);
            int total = rows.Length;
            var got = rows.Select(r => ev.Run(r)).ToArray();
            if (level.Spec is { } spec)
            {
                var want = rows.Select(r => spec(r)).ToArray();
                int pass = Enumerable.Range(0, total).Count(r => got[r].AsSpan().SequenceEqual(want[r]));
                lines.Add(pass == total ? Loc.F("All {0} cases pass", total) : Loc.F("{0} of {1} cases pass", pass, total));
                if (level.Screen)
                    view = new ScreenView { Target = want, Got = got, Reveal = total, Frames = level.Frames };
                else
                {
                    var table = new TruthTable();
                    table.Set(level, rows, want, got);
                    table.Revealed = total;
                    view = table;
                }
            }
            else
            {
                var table = new TruthTable();
                table.Set(level, rows, null, got);
                view = table;
            }
        }

        lines.Add(Loc.F("Built with {0} parts", board.PartCount));
        if (save.Best.TryGetValue(level.Id, out var best) && best < board.PartCount) lines.Add(Loc.F("Your best: {0} parts", best));
        if (save.NandOnly.Contains(level.Id)) lines.Add(Loc.T("Solved with nothing but NAND gates"));
        if (level.Kind == LevelKind.Contract && save.Earnings.TryGetValue(level.Id, out var profit)) lines.Add(Loc.F("Best profit {0} cr", profit));
        if (level.Kind is LevelKind.Contract or LevelKind.Workshop) lines.Add(Loc.F("Parts cost {0} cr", Career.Cost(board)));
        foreach (var line in lines)
        {
            var t = new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap, FontSize = 13 };
            t.Classes.Add("subtitle");
            stack.Children.Add(t);
        }

        var box = new DockPanel();
        DockPanel.SetDock(stack, Dock.Top);
        box.Children.Add(stack);
        if (view is not null)
            box.Children.Add(new ScrollViewer
            {
                Margin = new Thickness(0, 12, 0, 0),
                Content = view,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            });
        return new Border
        {
            Background = Tokens.BgSidebar, BorderBrush = Tokens.BorderDefault, BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 12), Child = box,
        };
    }

    public static Overlay Inside(SaveGame save, IReadOnlyList<string> trail, Action<string> open, Action back)
    {
        string type = trail[^1];
        var bp = Blueprints.For(save, type);

        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        header.Children.Add(new Border
        {
            Background = Tokens.BgInput, BorderBrush = Tokens.BorderDefault, BorderThickness = new Thickness(1),
            Padding = new Thickness(10), Margin = new Thickness(0, 0, 14, 0),
            Child = new SymbolGlyph(type) { Width = 54, Height = 40 },
        });
        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2, Children = { Title(Loc.F("Inside {0}", type)) } };
        if (trail.Count > 1) info.Children.Add(GameScreen.Meta(string.Join("  >  ", trail)));
        Grid.SetColumn(info, 1);
        header.Children.Add(info);

        var done = new Button { Content = trail.Count > 1 ? Loc.T("Back") : Loc.T("Close"), HorizontalAlignment = HorizontalAlignment.Right };
        done.Classes.Add("primary");
        done.Click += (_, _) => back();

        var top = new StackPanel { Spacing = 14, Margin = new Thickness(0, 0, 0, 14), Children = { header, Body(Loc.T(bp.Note)) } };
        // Header on top, buttons at the bottom; the board takes whatever height is left.
        var layout = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        layout.Children.Add(top);
        double width = 460;
        bool hasBoard = false;
        if (bp is { Level: { } level, Board: { } board })
        {
            width = 1000;
            hasBoard = true;
            var canvas = new CircuitCanvas { Locked = true, ViewOnly = true, ShowHints = false, MinHeight = 200 };
            canvas.Load(level, board);
            canvas.PartOpened += t => open(t);
            var boardBox = new Border
            {
                BorderBrush = Tokens.BorderDefault, BorderThickness = new Thickness(1), ClipToBounds = true, Child = canvas,
            };

            var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
            if (level.IsSequential || canvas.HasMemory)
            {
                var step = new Button { Content = Loc.T("Step clock") };
                step.Classes.Add("ghost");
                ToolTip.SetTip(step, Loc.T("Advance the clock by one tick"));
                step.Click += (_, _) =>
                {
                    canvas.Tick();
                    Sound.Play(Sfx.Clock);
                };
                var reset = new Button { Content = Loc.T("Reset") };
                reset.Classes.Add("ghost");
                ToolTip.SetTip(reset, Loc.T("Clear all memory"));
                reset.Click += (_, _) => canvas.ResetState();
                actions.Children.Add(reset);
                actions.Children.Add(step);
            }
            actions.Children.Add(done);
            DockPanel.SetDock(actions, Dock.Right);
            footer.Children.Add(actions);
            footer.Children.Add(new TextBlock
            {
                Text = Loc.T("Click an input to flip it. Double-click a part to look inside that one too. Scroll to zoom, right-drag to pan."),
                TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Foreground = Tokens.TextMuted,
                Margin = new Thickness(0, 0, 14, 0),
            });
            DockPanel.SetDock(footer, Dock.Bottom);
            layout.Children.Add(footer);
            var results = Results(save, level, board);
            results.Width = 330;
            results.Margin = new Thickness(14, 0, 0, 0);
            DockPanel.SetDock(results, Dock.Right);
            layout.Children.Add(results);
            layout.Children.Add(boardBox);
            width = 1180;
        }
        else
        {
            DockPanel.SetDock(done, Dock.Bottom);
            layout.Children.Add(done);
        }

        var card = new CyberPanel
        {
            Cut = 14,
            Width = width,
            MaxHeight = hasBoard ? 780 : double.PositiveInfinity,
            Margin = new Thickness(24),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = hasBoard ? VerticalAlignment.Stretch : VerticalAlignment.Center,
            Child = new Border { Padding = new Thickness(28, 24, 28, 26), Child = layout },
        };
        card.Classes.Add("key");
        return new Overlay(card, () => done.Focus());
    }

    public static Overlay ConfirmDelete(string chip, Action delete, Action keep)
    {
        var menu = new MenuList(compact: true) { Margin = new Thickness(-18, 2, -18, 0) };
        menu.Add(Loc.T("Keep it"), keep, "Esc");
        menu.Add(Loc.F("Delete {0}", chip), delete);
        var card = Card(420,
            Title(Loc.F("Delete {0}?", chip)),
            Body(Loc.T("Boards that use this chip lose those parts the next time you open them. This can't be undone.")),
            menu);
        return new Overlay(card, menu.FocusFirst);
    }

    // ---------- contract brief ----------

    public static Overlay Brief(Level c, SaveGame save, Action accept, Action? giveBack, Action? decline, Action back)
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        header.Children.Add(new Border { Margin = new Thickness(0, 0, 14, 0), Child = CareerScreen.Monogram(c.Client!, 44) });
        var who = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2,
            Children = { new TextBlock { Text = c.Client, FontSize = 14, FontWeight = FontWeight.Medium }, GameScreen.Meta(Loc.F("From {0}", Loc.T(c.Contact ?? ""))) },
        };
        Grid.SetColumn(who, 1);
        header.Children.Add(who);

        Control Pins(string label, string[] names)
        {
            var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var n in names)
            {
                var chip = new Border { Child = new TextBlock { Text = n }, Margin = new Thickness(0, 0, 6, 6) };
                chip.Classes.Add("kbd");
                wrap.Children.Add(chip);
            }
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("72,*") };
            g.Children.Add(GameScreen.Meta(Loc.T(label)));
            Grid.SetColumn(wrap, 1);
            g.Children.Add(wrap);
            return g;
        }

        Control Money(string label, string value, IBrush brush) => new StackPanel
        {
            Spacing = 0,
            Children =
            {
                GameScreen.Meta(Loc.T(label)),
                new TextBlock { Text = value, FontFamily = Tokens.Mono, FontSize = 22, FontWeight = FontWeight.Bold, Foreground = brush },
            },
        };
        var pay = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 36,
            Children = { Money("Fee", $"{c.Payout} cr", Tokens.Accent), Money("Your money", $"{Career.Cash(save)} cr", Career.Cash(save) < 0 ? Tokens.Danger : Tokens.TextPrimary) },
        };
        if (save.Earnings.TryGetValue(c.Id, out var best)) pay.Children.Add(Money("Your best profit", $"{best} cr", Tokens.TextSecondary));

        bool delivered = save.Completed.Contains(c.Id);
        bool accepted = save.Accepted.Contains(c.Id);
        var menu = new MenuList(compact: true) { Margin = new Thickness(-18, 2, -18, 0) };
        menu.Add(delivered ? Loc.T("Rebuild it cheaper") : accepted ? Loc.T("Continue the job") : Loc.F("Accept contract (+{0} cr now)", c.Payout), accept, "Enter");
        if (giveBack is not null) menu.Add(Loc.F("Give the job back (repay {0} cr)", c.Payout), giveBack);
        if (decline is not null) menu.Add(Loc.T("Decline offer"), decline);
        menu.Add(Loc.T("Back to the board"), back, "Esc");

        var title = Title(Loc.T(c.Title));
        var card = Card(540,
            header,
            title,
            Body(Loc.T(c.Description)),
            new StackPanel { Spacing = 4, Children = { Pins("Inputs", c.Inputs), Pins("Outputs", c.Outputs) } },
            pay,
            Body(Loc.T(delivered
                ? "You've delivered this one. A cheaper build raises your best profit, which counts toward your rank. It costs nothing to try."
                : accepted
                    ? "The client has paid the fee. Your parts are paid from your company's money when you deliver. Give the job back and you repay the fee."
                    : "The client pays the fee as soon as you accept. Your parts are paid from your company's money when you deliver, so cheaper builds keep more. Prices are on the part buttons.")),
            menu);
        return new Overlay(card, menu.FocusFirst);
    }

    // ---------- lesson complete ----------

    public static Overlay LessonComplete(LevelPassed r, bool tutorialJustFinished, Action next, Action stay, Action contracts)
    {
        var content = new List<Control>
        {
            new StackPanel { Spacing = 2, Children = { GameScreen.Meta(Loc.T(r.Level.Title)), Title(tutorialJustFinished ? Loc.T("Tutorial complete") : Loc.T("Lesson complete")) } },
        };

        if (r.Level.Unlocks is { } unlock && r.FirstClear)
            content.Add(NewPart(unlock));

        content.Add(Body(tutorialJustFinished
            ? Loc.T("You've built every basic chip from a single NAND gate. Clients have noticed: the contract board is open.")
            : Loc.F("Built with {0} parts.", r.Parts)));

        var menu = new MenuList(compact: true) { Margin = new Thickness(-18, 4, -18, 0) };
        if (tutorialJustFinished) menu.Add(Loc.T("Open the contract board"), contracts, "Enter");
        else menu.Add(Loc.T("Next lesson"), next, "Enter");
        menu.Add(Loc.T("Keep building"), stay);
        content.Add(menu);

        var card = Card(480, content.ToArray());
        return new Overlay(card, menu.FocusFirst);
    }

    static Control NewPart(string unlock)
    {
        var glyph = new SymbolGlyph(unlock) { Width = 54, Height = 40 };
        var heading = new TextBlock { Text = Loc.F("New part: {0}", unlock) };
        heading.Classes.Add("heading");
        var hint = new TextBlock { Text = Loc.T("It's in your parts bar from now on."), TextWrapping = TextWrapping.Wrap };
        hint.Classes.Add("muted");
        hint.Classes.Add("small");
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        row.Children.Add(new Border
        {
            Background = Tokens.BgInput, BorderBrush = Tokens.BorderDefault, BorderThickness = new Thickness(1),
            Padding = new Thickness(10), Margin = new Thickness(0, 0, 14, 0), Child = glyph,
        });
        var txt = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { heading, hint } };
        Grid.SetColumn(txt, 1);
        row.Children.Add(txt);
        return row;
    }

    /// <summary>Fee, parts and profit as a small receipt.</summary>
    static Control Breakdown(LevelPassed r)
    {
        Control Line(string label, string value, IBrush brush, bool bold = false)
        {
            var v = new TextBlock { Text = value, FontFamily = Tokens.Mono, FontSize = 13, Foreground = brush, FontWeight = bold ? FontWeight.Bold : FontWeight.Normal };
            var l = new TextBlock { Text = Loc.T(label), FontSize = 13 };
            l.Classes.Add("subtitle");
            return GameScreen.Row(l, v);
        }
        var rule = new Border { Margin = new Thickness(0, 2) };
        rule.Classes.Add("hairline");
        return new Border
        {
            Background = Tokens.BgInput, BorderBrush = Tokens.BorderDefault, BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 10),
            Child = new StackPanel
            {
                Spacing = 4,
                Children =
                {
                    Line("Fee (paid up front)", $"{r.Level.Payout} cr", Tokens.TextPrimary),
                    Line(Loc.F("Parts ({0})", r.Parts), $"-{r.Cost} cr", Tokens.TextSecondary),
                    rule,
                    Line("Profit", $"{r.Profit} cr", r.Profit < 0 ? Tokens.Danger : Tokens.Accent, bold: true),
                },
            },
        };
    }

    // ---------- contract complete ----------

    public static Overlay ContractComplete(LevelPassed r, Action board, Action stay)
    {
        bool finale = r.Level.Id == "final";
        int earned = r.CreditsAfter - r.CreditsBefore;

        // The credits you actually gain count up with coin ticks, then the new balance settles.
        var payout = new TextBlock
        {
            Text = earned > 0 ? "+0 cr" : Loc.T("No change"),
            FontFamily = Tokens.Mono, FontSize = 34, FontWeight = FontWeight.Bold,
            Foreground = earned > 0 ? Tokens.Accent : Tokens.TextMuted,
        };
        var balance = GameScreen.Meta(earned > 0 ? "" : Loc.F("Balance {0} cr", r.Cash));
        if (earned > 0)
        {
            var started = DateTime.UtcNow;
            const double duration = 900;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            timer.Tick += (_, _) =>
            {
                double t = Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / duration);
                double eased = 1 - Math.Pow(1 - t, 3);
                payout.Text = $"+{(int)Math.Round(earned * eased)} cr";
                Sound.Play(Sfx.Coin, 1f + (float)eased * 0.5f, 70);
                if (t >= 1)
                {
                    timer.Stop();
                    balance.Text = Loc.F("Balance {0} cr", r.Cash);
                }
            };
            DispatcherTimer.RunOnce(timer.Start, TimeSpan.FromMilliseconds(500));
        }

        var content = new List<Control>
        {
            new StackPanel
            {
                Spacing = 2,
                Children = { GameScreen.Meta(r.Level.Client ?? ""), Title(finale ? Loc.T("Your GPU is complete") : Loc.T("Contract delivered")) },
            },
            Breakdown(r),
            new StackPanel
            {
                Spacing = 0,
                Children = { GameScreen.Meta(r.PreviousProfit is null ? Loc.T("Credits earned") : Loc.T("Credits gained over your last build")), payout, balance },
            },
        };
        if (r.PreviousProfit is { } prev && r.Profit <= prev)
            content.Add(Body(Loc.F("Your best build for this job made {0} cr. Beat that with cheaper parts to earn more.", prev)));

        var before = Career.RankFor(r.CreditsBefore);
        var after = Career.RankFor(r.CreditsAfter);
        if (after != before)
        {
            var heading = new TextBlock { Text = Loc.F("Promoted to {0}", Loc.T(after.Title)), Foreground = Tokens.Accent };
            heading.Classes.Add("heading");
            var hint = new TextBlock { Text = Loc.T("New clients will hire you now. Check the contract board."), TextWrapping = TextWrapping.Wrap };
            hint.Classes.Add("muted");
            hint.Classes.Add("small");
            var promo = new Border
            {
                Background = Tokens.AccentMuted, BorderBrush = Tokens.AccentDim, BorderThickness = new Thickness(1),
                Padding = new Thickness(14, 10),
                Child = new StackPanel { Spacing = 2, Children = { heading, hint } },
            };
            content.Add(promo);
            DispatcherTimer.RunOnce(() => Sound.Play(Sfx.Pass, 1.19f), TimeSpan.FromMilliseconds(1500));
        }

        if (r.Level.Unlocks is { } unlock && r.FirstClear) content.Add(NewPart(unlock));

        content.Add(Body(finale
            ? Loc.F("{0} writes: \"It works. Our own chip, rendering our own frame. Welcome to the team.\"", r.Level.Contact?.Split(',')[0])
            : Loc.F("{0} signed off on it.", r.Level.Contact?.Split(',')[0])));

        var menu = new MenuList(compact: true) { Margin = new Thickness(-18, 4, -18, 0) };
        menu.Add(Loc.T("Back to the contract board"), board, "Enter");
        menu.Add(Loc.T("Keep building"), stay);
        content.Add(menu);

        var card = Card(480, content.ToArray());
        return new Overlay(card, menu.FocusFirst);
    }
}
