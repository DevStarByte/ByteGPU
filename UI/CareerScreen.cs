using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>
/// The lesson list (tutorial) or the contract board, as cards. Contracts show the client,
/// what the job pays, and why it is still locked.
/// </summary>
public sealed class CareerScreen : UserControl
{
    public enum Mode { Tutorial, Contracts, Workshop, Achievements }

    readonly SaveGame save;
    readonly TextBlock heading = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    readonly TextBlock intro = new() { TextWrapping = TextWrapping.Wrap, MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left, LineHeight = 20 };
    readonly TextBlock statusLabel = GameScreen.Meta("");
    readonly TextBlock statusValue = GameScreen.Mono("");
    readonly Icon statusIcon = new() { Size = 13, Foreground = Tokens.Accent, Margin = new Thickness(0, 0, 8, 0) };
    readonly StackPanel body = new() { Spacing = 22 };

    public event Action<Level>? LevelChosen;
    public event Action? NewChipChosen;
    public event Action<CustomChip>? ChipChosen;
    public event Action? BackChosen;

    public CareerScreen(SaveGame save)
    {
        this.save = save;
        Background = Tokens.BgBase;
        heading.Classes.Add("title");
        intro.Classes.Add("subtitle");

        var back = GameScreen.IconButton("chevron-left", Loc.T("Back"), "ghost");
        back.Click += (_, _) =>
        {
            Sound.Play(Sfx.UiBack);
            BackChosen?.Invoke();
        };

        var status = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { statusIcon, GameScreen.WithMargin(statusLabel, new Thickness(0, 0, 8, 0)), statusValue },
        };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 10) };
        header.Children.Add(back);
        Grid.SetColumn(heading, 1);
        header.Children.Add(heading);
        Grid.SetColumn(status, 2);
        header.Children.Add(status);

        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(56, 32, 56, 40),
                MaxWidth = 1440,
                HorizontalAlignment = HorizontalAlignment.Stretch, // fills up to MaxWidth, then centres
                Spacing = 18,
                Children = { header, intro, body },
            },
        };
    }

    public void Show(Mode mode)
    {
        body.Children.Clear();
        statusValue.ClearValue(TextBlock.ForegroundProperty);
        ToolTip.SetTip(statusValue, null);
        Button? focus = null, fallback = null;

        if (mode == Mode.Achievements)
        {
            heading.Text = Loc.T("Achievements");
            intro.Text = Loc.T("Milestones from your career as a chip designer. Some are for progress, some reward clever or frugal builds, and a few are secret until you find them.");
            statusIcon.Kind = "crown";
            statusLabel.Text = Loc.T("Unlocked");
            statusValue.Text = $"{save.Achievements.Count}/{Achievements.All.Length}";
            var unlocked = Section(Loc.T("Unlocked"));
            var locked = Section(Loc.T("Still to earn"));
            foreach (var a in Achievements.All)
                (Achievements.Has(save, a.Id) ? unlocked : locked).Children.Add(AchievementCard(a));
            if (unlocked.Children.Count == 0)
            {
                var none = new TextBlock { Text = Loc.T("Nothing yet. Start the tutorial and the first one comes quickly.") };
                none.Classes.Add("muted");
                unlocked.Children.Add(none);
            }
        }
        else if (mode == Mode.Workshop)
        {
            heading.Text = Loc.T("Chip workshop");
            intro.Text = Loc.T("Design your own parts. Name a chip, choose its pins and build what's inside from the parts you have. Saved chips appear in your parts bar for contracts and the sandbox, priced at what their insides cost.");
            statusIcon.Kind = "boxes";
            statusLabel.Text = Loc.T("Chips");
            statusValue.Text = save.CustomChips.Count.ToString();
            var cards = Section(null);
            var add = NewChipCard();
            focus = add;
            cards.Children.Add(add);
            foreach (var chip in save.CustomChips) cards.Children.Add(ChipCard(chip));
        }
        else if (mode == Mode.Tutorial)
        {
            var lessons = Career.Lessons.ToList();
            int done = lessons.Count(l => save.Completed.Contains(l.Id));
            heading.Text = Loc.T("Tutorial");
            intro.Text = Loc.T("Learn the trade by building the basic chips yourself. Each lesson adds its chip to your parts. Finish all of them and clients start sending you contracts.");
            statusIcon.Kind = "layers";
            statusLabel.Text = Loc.T("Lessons");
            statusValue.Text = $"{done}/{lessons.Count}";
            WrapPanel? cards = null;
            string? chapter = null;
            for (int i = 0; i < lessons.Count; i++)
            {
                if (lessons[i].Chapter != chapter)
                {
                    chapter = lessons[i].Chapter;
                    cards = Section(chapter == "Basics" ? Loc.T("Basics") : Loc.F("{0} (after the basics)", Loc.T(chapter!)));
                }
                var card = LessonCard(lessons[i], i);
                if (card.IsEnabled) fallback ??= card;
                if (card.IsEnabled && !save.Completed.Contains(lessons[i].Id)) focus ??= card;
                cards!.Children.Add(card);
            }
        }
        else
        {
            int credits = Career.Credits(save);
            heading.Text = Loc.T("Contract board");
            intro.Text = Loc.T("Clients post jobs here and new offers turn up as you deliver. Take a job and the client pays the fee up front; the parts you build with are paid from your company's money when you deliver. Give a job back unfinished and you repay the fee. Higher ranks bring bigger clients.");
            statusIcon.Kind = "briefcase";
            statusLabel.Text = save.CompanyName is { Length: > 0 } company
                ? Loc.F("{0}, {1}", company, Loc.T(Career.RankFor(credits).Title))
                : Loc.T(Career.RankFor(credits).Title);
            statusValue.Text = $"{Career.Cash(save)} cr";
            statusValue.Foreground = Career.Cash(save) < 0 ? Tokens.Danger : Tokens.TextPrimary;
            ToolTip.SetTip(statusValue, Loc.T("Your company's money"));

            void Add(WrapPanel panel, Level c)
            {
                var card = ContractCard(c);
                if (card.IsEnabled) fallback ??= card;
                if (card.IsEnabled && !save.Completed.Contains(c.Id)) focus ??= card;
                panel.Children.Add(card);
            }

            var stories = Career.FeaturedStories(save).ToList();
            if (stories.Count > 0)
            {
                var featured = Section(Loc.T("Featured"));
                foreach (var story in stories) Add(featured, story);
            }

            var offers = Career.Offers(save).ToList();
            var offerPanel = Section(Loc.T("Offers"));
            foreach (var c in offers) Add(offerPanel, c);
            if (offers.Count == 0)
            {
                var none = new TextBlock { Text = Loc.T("No new offers right now. Deliver more jobs or rank up and clients will get in touch."), TextWrapping = TextWrapping.Wrap };
                none.Classes.Add("muted");
                offerPanel.Children.Add(none);
            }

            var delivered = Career.Contracts.Where(c => save.Completed.Contains(c.Id)).ToList();
            if (delivered.Count > 0)
            {
                var panel = Section(Loc.T("Delivered"));
                foreach (var c in delivered) Add(panel, c);
            }
        }
        Dispatcher.UIThread.Post(() => (focus ?? fallback)?.Focus(), DispatcherPriority.Background);
    }

    /// <summary>Adds a titled group of cards to the page.</summary>
    WrapPanel Section(string? title)
    {
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, title is null ? 0 : 10, 0, 0) };
        var group = new StackPanel();
        if (title is not null) group.Children.Add(GameScreen.SectionHeader(title, new Thickness(0)));
        group.Children.Add(wrap);
        body.Children.Add(group);
        return wrap;
    }

    Button LessonCard(Level level, int index)
    {
        bool unlocked = Career.IsUnlocked(level, save);
        bool done = save.Completed.Contains(level.Id);

        var top = GameScreen.Row(
            new TextBlock { Text = Loc.F("Lesson {0:00}", index + 1), FontFamily = Tokens.Mono, FontSize = 11, Foreground = Tokens.TextMuted },
            StatusIcon(done, unlocked));
        var name = CardTitle(Loc.T(level.Title), unlocked);
        Control bottom = level.Unlocks is { } u
            ? new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children = { new SymbolGlyph(u) { Width = 22, Height = 16, VerticalAlignment = VerticalAlignment.Center }, GameScreen.Meta(Loc.F("Builds {0}", u)) },
            }
            : new Panel();
        return MakeCard(level, unlocked, top, name, bottom, 196);
    }

    Button ContractCard(Level level)
    {
        bool unlocked = Career.IsUnlocked(level, save);
        bool done = save.Completed.Contains(level.Id);

        var client = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { Monogram(level.Client!), new TextBlock { Text = level.Client, FontSize = 12, Foreground = Tokens.TextSecondary, VerticalAlignment = VerticalAlignment.Center } },
        };
        var top = GameScreen.Row(client, StatusIcon(done, unlocked));
        var name = CardTitle(Loc.T(level.Title), unlocked);

        var pay = GameScreen.Mono(done && save.Earnings.TryGetValue(level.Id, out var profit) ? Loc.F("{0} cr profit", profit) : $"{level.Payout} cr");
        pay.FontSize = 13;
        pay.Foreground = done ? Tokens.TextMuted : unlocked ? Tokens.Accent : Tokens.TextFaint;
        string note = done ? Loc.T("Improve it") : save.Accepted.Contains(level.Id) ? Loc.T("In progress") : unlocked ? Loc.T("paid up front") : ShortLock(level);
        var bottom = GameScreen.Row(pay, GameScreen.Meta(note));
        return MakeCard(level, unlocked, top, name, bottom, 262);
    }

    string ShortLock(Level level)
    {
        if (Career.Credits(save) < level.MinCredits) return Loc.T(Career.RankFor(level.MinCredits).Title);
        return level.Requires.Length > 0 ? Loc.T("Needs earlier jobs") : Loc.T("Locked");
    }

    Control AchievementCard(Achievement a)
    {
        bool has = save.Achievements.TryGetValue(a.Id, out var when);
        bool secret = a.Hidden && !has;

        var icon = new Icon { Kind = secret ? "lock" : a.Icon, Size = 18, Foreground = has ? Tokens.Accent : Tokens.TextFaint, HorizontalAlignment = HorizontalAlignment.Left };
        Control corner = has
            ? GameScreen.Meta(when.ToLocalTime().ToString(Loc.German ? "d.M.yyyy" : "d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture))
            : new Panel();
        var title = new TextBlock
        {
            Text = secret ? Loc.T("Secret") : Loc.T(a.Title), FontFamily = Tokens.Display, FontSize = 17, FontWeight = FontWeight.SemiBold,
            Foreground = has ? Tokens.TextPrimary : Tokens.TextSecondary, Margin = new Thickness(0, 8, 0, 2),
        };
        // A secret with a counter shows its bar (without numbers) once the player has started on it, but not what it's for.
        var secretProgress = secret && a.Progress is { } p && p(save).Current > 0;
        var desc = new TextBlock
        {
            Text = secretProgress ? Loc.T("You're on your way to something…") : secret ? Loc.T("Keep playing to discover this one.") : Loc.T(a.Description),
            TextWrapping = TextWrapping.Wrap,
        };
        desc.Classes.Add("small");
        desc.Classes.Add(has ? "subtitle" : "muted");

        var stack = new StackPanel { Children = { GameScreen.Row(icon, corner), title, desc } };
        if (!has && (!secret || secretProgress) && a.Progress is { } progress)
        {
            var (cur, target) = progress(save);
            var bar = new ProgressBar { Minimum = 0, Maximum = target, Value = cur, Margin = new Thickness(0, 8, 0, 0) };
            bar.Classes.Add("scan");
            // Numbers would give a secret away ("12/25" undos), so secrets get the bar alone.
            stack.Children.Add(secret ? bar : GameScreen.Row(bar, GameScreen.WithMargin(GameScreen.Meta($"{cur}/{target}"), new Thickness(10, 8, 0, 0))));
        }

        return new Border
        {
            Width = 262,
            MinHeight = 124,
            Margin = new Thickness(0, 0, 12, 12),
            Padding = new Thickness(14, 12),
            Background = has ? Tokens.BgPanel : Tokens.BgSidebar,
            BorderBrush = has ? Tokens.AccentDim : Tokens.BorderSubtle,
            BorderThickness = new Thickness(1),
            Child = stack,
        };
    }

    Button NewChipCard()
    {
        var layout = new StackPanel
        {
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new Icon { Kind = "plus", Size = 22, Foreground = Tokens.Accent, HorizontalAlignment = HorizontalAlignment.Left },
                CardTitle(Loc.T("New chip"), true),
                GameScreen.Meta(Loc.T("Design a new part")),
            },
        };
        return Clickable(layout, 196, () => NewChipChosen?.Invoke());
    }

    Button ChipCard(CustomChip chip)
    {
        var top = GameScreen.Row(
            new SymbolGlyph(chip.Name) { Width = 30, Height = 22, HorizontalAlignment = HorizontalAlignment.Left },
            GameScreen.Meta(Loc.F("{0} in, {1} out", chip.Inputs.Length, chip.Outputs.Length)));
        var name = CardTitle(chip.Name, true);
        var cost = GameScreen.Mono($"{chip.Cost} cr");
        cost.FontSize = 13;
        cost.Foreground = Tokens.CustomPart;
        var bottom = GameScreen.Row(cost, GameScreen.Meta(string.Join(" ", Workshop.PinLabels(chip.Inputs, chip.InputWidths).Take(4)) + (chip.Inputs.Length > 4 ? " …" : "")));
        bottom.VerticalAlignment = VerticalAlignment.Bottom;
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        layout.Children.Add(top);
        Grid.SetRow(name, 1);
        layout.Children.Add(name);
        Grid.SetRow(bottom, 2);
        layout.Children.Add(bottom);
        return Clickable(layout, 196, () => ChipChosen?.Invoke(chip));
    }

    static Button Clickable(Control content, double width, Action click)
    {
        var b = new Button { Content = content, Width = width, Height = 136 };
        b.Classes.Add("card");
        b.GotFocus += (_, _) => Sound.Play(Sfx.UiMove, 30);
        b.Click += (_, _) =>
        {
            Sound.Play(Sfx.UiSelect);
            click();
        };
        return b;
    }

    static Control StatusIcon(bool done, bool unlocked) => done
        ? new Icon { Kind = "check", Size = 14, Foreground = Tokens.Accent }
        : !unlocked ? new Icon { Kind = "lock", Size = 13, Foreground = Tokens.TextFaint } : new Panel();

    static TextBlock CardTitle(string title, bool unlocked)
    {
        var name = new TextBlock
        {
            Text = title, FontFamily = Tokens.Display, FontSize = 18, FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
        };
        if (unlocked) GameScreen.Follow(name, typeof(ContentPresenter));
        else name.Foreground = Tokens.TextFaint;
        return name;
    }

    /// <summary>Client initials in a chamfer-cut tile, tinted per client.</summary>
    public static Control Monogram(string client, double size = 22)
    {
        string initials = string.Concat(client.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0]));
        IBrush[] tints = [Tokens.Accent, Tokens.AccentBlue, Tokens.Warning, Tokens.Pulse];
        var tint = tints[Math.Abs(client.Sum(ch => ch)) % tints.Length];
        return new CyberPanel
        {
            Cut = size / 4, Width = size, Height = size,
            Background = Tokens.BgInput, BorderBrush = tint,
            Child = new TextBlock
            {
                Text = initials, FontFamily = Tokens.Display, FontWeight = FontWeight.Bold, FontSize = size * 0.48,
                Foreground = tint, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        };
    }

    Button MakeCard(Level level, bool unlocked, Control top, Control name, Control bottom, double width)
    {
        bottom.VerticalAlignment = VerticalAlignment.Bottom;
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        layout.Children.Add(top);
        Grid.SetRow(name, 1);
        layout.Children.Add(name);
        Grid.SetRow(bottom, 2);
        layout.Children.Add(bottom);

        var b = new Button { Content = layout, IsEnabled = unlocked, Width = width, Height = 136 };
        b.Classes.Add("card");
        if (!unlocked)
        {
            ToolTip.SetTip(b, Loc.T(Career.LockReason(level, save)));
            ToolTip.SetShowOnDisabled(b, true);
        }
        b.GotFocus += (_, _) => Sound.Play(Sfx.UiMove, 30);
        b.Click += (_, _) =>
        {
            Sound.Play(Sfx.UiSelect);
            LevelChosen?.Invoke(level);
        };
        return b;
    }
}
