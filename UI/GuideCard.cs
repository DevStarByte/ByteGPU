using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>
/// The guide before a tutorial lesson: how it works, tips, then a quiz that has to be answered right
/// before the board opens. Pages change in place inside one card.
/// </summary>
public static class GuideCard
{
    /// <param name="required">First visit: the quiz must be passed, and leaving goes back to the lesson list.</param>
    /// <param name="start">Opens the board (after the last question).</param>
    /// <param name="leave">Esc or the Back-out link: without starting.</param>
    /// <param name="startPage">Developer aid: open on a later page.</param>
    public static Overlay Build(Level level, LessonGuide guide, string lessonLabel, bool required, Action start, Action leave, int startPage = 0)
    {
        int pages = 2 + guide.Quiz.Length;
        int page = Math.Clamp(startPage, 0, pages - 1);
        var answered = new bool[guide.Quiz.Length];
        // Answer order per question: shuffled once (plain 0/1 questions stay in order).
        var order = guide.Quiz.Select(q =>
        {
            var idx = Enumerable.Range(0, q.Answers.Length).ToArray();
            if (idx.Length > 2) Random.Shared.Shuffle(idx);
            return idx;
        }).ToArray();

        var meta = GameScreen.Meta("");
        var heading = new TextBlock { TextWrapping = TextWrapping.Wrap };
        heading.Classes.Add("title");
        var dots = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        top.Children.Add(new StackPanel { Spacing = 2, Children = { meta, heading } });
        Grid.SetColumn(dots, 1);
        top.Children.Add(dots);

        var body = new StackPanel { Spacing = 12 };
        var back = new Button { Content = Loc.T("Back") };
        back.Classes.Add("ghost");
        var skip = new Button { Content = Loc.T(required ? "Back to lessons" : "Skip to the board") };
        skip.Classes.Add("ghost");
        var next = new Button { MinWidth = 120 };
        next.Classes.Add("primary");
        var buttons = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { back, next } };
        DockPanel.SetDock(right, Dock.Right);
        buttons.Children.Add(right);
        buttons.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { skip } });

        void Show()
        {
            dots.Children.Clear();
            for (int i = 0; i < pages; i++)
                dots.Children.Add(new Border
                {
                    Width = i == page ? 18 : 7, Height = 7, CornerRadius = new CornerRadius(4),
                    Background = i <= page ? Tokens.Accent : Tokens.BorderDefault,
                });
            body.Children.Clear();
            back.IsVisible = page > 0;
            next.IsEnabled = true;

            if (page == 0)
            {
                meta.Text = lessonLabel + "  ·  " + Loc.T("How it works");
                heading.Text = Loc.T(guide.Heading);
                foreach (var p in guide.Explain) body.Children.Add(Para(Loc.T(p)));
                var tables = new WrapPanel { Orientation = Orientation.Horizontal };
                if (guide.Reference is { } r && Library.Chips.TryGetValue(r, out var spec) && spec.InWidths is null && spec.OutWidths is null)
                    tables.Children.Add(Table(spec.Name, spec.Inputs, spec.Outputs, spec.Eval));
                if (level.Spec is { } goal && level.Inputs.Length <= 3 && !level.HasBuses)
                    tables.Children.Add(Table(Loc.F("{0}: what you'll build", Loc.T(level.Title)), level.Inputs, level.Outputs, goal));
                if (tables.Children.Count > 0) body.Children.Add(tables);
                if (level.Screen && level.Spec is { } picture) body.Children.Add(Picture(level, picture));
                next.Content = Loc.T("Tips");
            }
            else if (page == 1)
            {
                meta.Text = lessonLabel + "  ·  " + Loc.T("Tips");
                heading.Text = Loc.T("Before you start");
                foreach (var t in guide.Tips) body.Children.Add(Tip(Loc.T(t)));
                next.Content = Loc.T("Quiz");
            }
            else
            {
                int q = page - 2;
                var quiz = guide.Quiz[q];
                meta.Text = lessonLabel + "  ·  " + Loc.F("Question {0} of {1}", q + 1, guide.Quiz.Length);
                heading.Text = Loc.T("Check yourself");
                body.Children.Add(new TextBlock { Text = Loc.T(quiz.Question), TextWrapping = TextWrapping.Wrap, FontSize = 15, FontWeight = FontWeight.Medium, Foreground = Tokens.TextPrimary });
                var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 20, IsVisible = false };
                var options = new StackPanel { Spacing = 8 };
                var optionButtons = new List<Button>();
                Button? correctButton = null;
                foreach (int a in order[q])
                {
                    int choice = a;
                    var b = new Button
                    {
                        Content = new TextBlock { Text = Loc.T(quiz.Answers[a]), TextWrapping = TextWrapping.Wrap },
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        HorizontalContentAlignment = HorizontalAlignment.Left,
                        Padding = new Thickness(14, 10),
                        BorderThickness = new Thickness(1),
                        Background = Tokens.BgInput,
                        BorderBrush = Tokens.BorderDefault,
                        Foreground = Tokens.TextPrimary,
                        FontFamily = Tokens.Ui,
                        FontWeight = FontWeight.Normal,
                        FontSize = 14,
                    };
                    b.Click += (_, _) =>
                    {
                        if (answered[q]) return;
                        feedback.IsVisible = true;
                        if (choice == quiz.Correct)
                        {
                            answered[q] = true;
                            b.BorderBrush = Tokens.Accent;
                            b.Foreground = Tokens.Accent;
                            foreach (var other in optionButtons) other.IsEnabled = other == b;
                            feedback.Foreground = Tokens.TextSecondary;
                            feedback.Text = Loc.T("Correct!") + " " + Loc.T(quiz.Why);
                            next.IsEnabled = true;
                            Sound.Play(Sfx.CasePass);
                            next.Focus();
                        }
                        else
                        {
                            b.BorderBrush = Tokens.Danger;
                            b.Foreground = Tokens.Danger;
                            b.IsEnabled = false;
                            feedback.Foreground = Tokens.Danger;
                            feedback.Text = Loc.T("Not quite. Have another look and try again.");
                            Sound.Play(Sfx.CaseFail);
                        }
                    };
                    optionButtons.Add(b);
                    if (a == quiz.Correct) correctButton = b;
                    options.Children.Add(b);
                }
                if (answered[q])
                {
                    var right = correctButton!;
                    right.BorderBrush = Tokens.Accent;
                    right.Foreground = Tokens.Accent;
                    foreach (var other in optionButtons) other.IsEnabled = other == right;
                    feedback.IsVisible = true;
                    feedback.Foreground = Tokens.TextSecondary;
                    feedback.Text = Loc.T("Correct!") + " " + Loc.T(quiz.Why);
                }
                body.Children.Add(options);
                body.Children.Add(feedback);
                next.Content = Loc.T(page == pages - 1 ? "Start building" : "Next question");
                next.IsEnabled = answered[q];
            }
            Sound.Play(Sfx.UiMove);
        }

        back.Click += (_, _) => { page--; Show(); };
        next.Click += (_, _) =>
        {
            if (page == pages - 1) { Sound.Play(Sfx.UiSelect); start(); return; }
            page++;
            Show();
        };
        skip.Click += (_, _) => { if (required) leave(); else start(); };

        var card = new CyberPanel
        {
            Cut = 14,
            Width = 620,
            Margin = new Thickness(24),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new ScrollViewer
            {
                Content = new StackPanel { Margin = new Thickness(28, 24, 28, 26), Spacing = 16, Children = { top, body, buttons } },
            },
        };
        card.Classes.Add("key");
        Show();
        return new Overlay(card, () => next.Focus(), Escape: leave);
    }

    static TextBlock Para(string text) =>
        new() { Text = text, TextWrapping = TextWrapping.Wrap, LineHeight = 21, Foreground = Tokens.TextSecondary };

    static Control Tip(string text)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        g.Children.Add(new Icon { Kind = "chevron-right", Size = 14, Foreground = Tokens.Accent, Margin = new Thickness(0, 3, 10, 0), VerticalAlignment = VerticalAlignment.Top });
        var t = Para(text);
        Grid.SetColumn(t, 1);
        g.Children.Add(t);
        return g;
    }

    /// <summary>A small truth table, first input read as the high bit (00, 01, 10, 11).</summary>
    /// <summary>Shader lessons: the picture the shader has to draw.</summary>
    static Control Picture(Level level, Func<bool[], bool[]> spec)
    {
        var rows = new bool[level.Frames * 64][];
        for (int r = 0; r < rows.Length; r++)
            rows[r] = spec(Enumerable.Range(0, level.Inputs.Length).Select(b => ((r >> b) & 1) == 1).ToArray());
        return new ScreenView { Target = rows, TargetOnly = true, Frames = level.Frames, Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
    }

    static Control Table(string caption, string[] ins, string[] outs, Func<bool[], bool[]> eval)
    {
        int n = ins.Length;
        var cols = ins.Concat(outs).ToArray();
        var grid = new Grid();
        for (int c = 0; c < cols.Length; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        for (int r = 0; r <= 1 << n; r++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        void Cell(string text, int row, int col, IBrush brush)
        {
            var t = new TextBlock
            {
                Text = text, FontFamily = Tokens.Mono, Foreground = brush, TextAlignment = TextAlignment.Center, MinWidth = 26,
                Margin = new Thickness(col == n ? 14 : 0, 1, 8, 1),
            };
            Grid.SetRow(t, row);
            Grid.SetColumn(t, col);
            grid.Children.Add(t);
        }
        for (int c = 0; c < cols.Length; c++) Cell(cols[c], 0, c, Tokens.TextMuted);
        for (int row = 0; row < 1 << n; row++)
        {
            var v = new bool[n];
            for (int i = 0; i < n; i++) v[i] = ((row >> (n - 1 - i)) & 1) == 1;
            var o = eval(v);
            for (int i = 0; i < n; i++) Cell(v[i] ? "1" : "0", row + 1, i, Tokens.TextSecondary);
            for (int k = 0; k < o.Length; k++) Cell(o[k] ? "1" : "0", row + 1, n + k, o[k] ? Tokens.Accent : Tokens.TextMuted);
        }
        return new Border
        {
            Background = Tokens.BgInput, BorderBrush = Tokens.BorderDefault, BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 8), Margin = new Thickness(0, 0, 12, 0),
            Child = new StackPanel { Spacing = 6, Children = { GameScreen.Meta(caption), grid } },
        };
    }
}
