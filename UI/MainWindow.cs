using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using ByteGPU.Sim;

namespace ByteGPU.UI;

/// <summary>
/// Game shell: switches between the title, level select and play screens, and stacks overlays
/// (pause, settings, how to play, level complete) on top. Esc steps back one layer.
/// </summary>
public sealed class MainWindow : Window
{
    readonly SaveGame save = SaveGame.Load();
    TitleScreen title = null!;
    CareerScreen career = null!;
    GameScreen game = null!;
    CareerScreen.Mode careerMode;
    readonly Panel screens = new();
    readonly Panel overlayLayer = new();
    readonly StackPanel toasts = new()
    {
        Spacing = 10,
        Margin = new Thickness(20),
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
        IsHitTestVisible = false,
    };
    readonly Stack<Control> overlays = new();
    Control? controlsCard; // the open Controls card, so F1 toggles it instead of stacking copies
    Control? currentScreen;

    public MainWindow(string? startLevel = null)
    {
        Title = "ByteGPU";
        Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://ByteGPU/Assets/Icons/bytegpu.png")));
        Width = 1440;
        Height = 900;
        MinWidth = 1100;
        MinHeight = 640;
        Background = Tokens.BgBase;

        save.Settings.Language ??= Loc.SystemDefault();
        Loc.Language = save.Settings.Language;
        ApplySettings();
        Workshop.RegisterAll(save);
        Career.Migrate(save);
        Achievements.BackfillNandOnly(save);
        Achievements.Evaluate(save, notify: false); // grant what older saves already earned, without pop-ups
        save.Save();
        Achievements.Unlocked += ShowToast;
        Updater.Changed += () => Dispatcher.UIThread.Post(() =>
        {
            if (Updater.ReadyVersion is not { } v || announcedUpdate) return;
            announcedUpdate = true;
            ShowNotice("download", Loc.T("Update ready"), Loc.F("Version {0} is downloaded. Choose Restart to update on the main menu.", v), Loc.T("Update"));
            if (currentScreen == title) title.Show();
        });
        if (save.Settings.AutoUpdate)
            DispatcherTimer.RunOnce(() => _ = Updater.CheckAsync(), TimeSpan.FromSeconds(3));

        BuildScreens();
        Content = new Panel { Children = { screens, overlayLayer, toasts } };

        var direct = startLevel is null ? null : Library.Levels.FirstOrDefault(l => l.Id == startLevel);
        if (direct is not null) Play(direct);
        else ShowTitle();
    }

    /// <summary>Creates the title, career and play screens (again after the language changes).</summary>
    void BuildScreens()
    {
        title = new TitleScreen(save);
        career = new CareerScreen(save);
        game = new GameScreen(save);

        title.ContinueChosen += () => Play(Career.NextUp(save));
        title.UpdateChosen += () =>
        {
            save.Save();
            Updater.RestartToUpdate();
        };
        title.TutorialChosen += () => ShowCareer(CareerScreen.Mode.Tutorial);
        title.ContractsChosen += () => ShowCareer(CareerScreen.Mode.Contracts);
        title.WorkshopChosen += () => ShowCareer(CareerScreen.Mode.Workshop);
        title.AchievementsChosen += () => ShowCareer(CareerScreen.Mode.Achievements);
        career.NewChipChosen += ShowNewChip;
        career.ChipChosen += ShowChipActions;
        title.SandboxChosen += () => Play(Library.Levels.First(l => l.IsSandbox));
        title.HowToChosen += ShowHowTo;
        title.ControlsChosen += ShowControls;
        title.SettingsChosen += ShowSettings;
        title.QuitChosen += Quit;

        career.LevelChosen += level =>
        {
            if (level.Kind == LevelKind.Contract) ShowBrief(level);
            else Play(level);
        };
        career.BackChosen += ShowTitle;

        game.PauseRequested += ShowPause;
        game.PartOpened += type => ShowInside([type]);
        // A lesson opened for the first time starts with its guide; the board button opens it again.
        game.LessonOpened += level =>
        {
            if (!save.GuidesDone.Contains(level.Id) && !save.Completed.Contains(level.Id)) ShowGuide(level, required: true);
        };
        game.GuideRequested += () => ShowGuide(game.Current, required: false);
        game.ControlsRequested += ShowControls;
        game.WorkshopRequested += () => ShowCareer(CareerScreen.Mode.Workshop);
        game.Passed += r => DispatcherTimer.RunOnce(() => ShowLevelComplete(r), TimeSpan.FromMilliseconds(650));

        screens.Children.Clear();
        screens.Children.AddRange([title, career, game]);
        foreach (Control s in screens.Children)
        {
            s.IsVisible = false;
            s.Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(220) }];
        }
    }

    /// <summary>Starts a test run on the play screen (used by the --autorun developer flag).</summary>
    public void StartTests() => game.StartTests();

    /// <summary>Developer aid for screenshots: open a named screen or overlay.</summary>
    public void DevShow(string what)
    {
        switch (what)
        {
            case "tutorial": ShowCareer(CareerScreen.Mode.Tutorial); break;
            case "contracts": ShowCareer(CareerScreen.Mode.Contracts); break;
            case "workshop": ShowCareer(CareerScreen.Mode.Workshop); break;
            case "achievements": ShowCareer(CareerScreen.Mode.Achievements); break;
            case "toast": ShowToast(Achievements.All[0]); break;
            case "newchip": ShowCareer(CareerScreen.Mode.Workshop); ShowNewChip(); break;
            case var w when w.StartsWith("chip:"):
                Play(Workshop.LevelFor(save.CustomChips.First(c => c.Name == w[5..])));
                break;
            case var b when b.StartsWith("brief:"):
                ShowCareer(CareerScreen.Mode.Contracts);
                ShowBrief(Library.Levels.First(l => l.Id == b[6..]));
                break;
            case "pause": ShowPause(); break;
            case "settings": ShowSettings(); break;
            case var lang when lang.StartsWith("lang:"): ShowSettings(); ChangeLanguage(lang[5..]); break;
            case "howto": ShowHowTo(); break;
            case "controls": ShowControls(); break;
            case var g when g.StartsWith("guide:"):
                // guide:<lesson>[:<page>]
                var parts = g[6..].Split(':');
                var lesson = Library.Levels.First(l => l.Id == parts[0]);
                if (parts.Length > 1 && int.TryParse(parts[1], out var pg))
                {
                    Play(lesson);
                    CloseAllOverlays();
                    ShowGuide(lesson, required: true, pg);
                }
                else Play(lesson);
                break;
            case var i when i.StartsWith("inside:"): ShowInside(i[7..].Split('>')); break;
        }
    }

    // ---------- screens ----------

    void SwitchTo(Control screen)
    {
        CloseAllOverlays();
        if (currentScreen == screen) return;
        if (currentScreen == title) title.Hide();
        if (currentScreen is not null) currentScreen.IsVisible = false;
        currentScreen = screen;
        screen.Opacity = 0;
        screen.IsVisible = true;
        Dispatcher.UIThread.Post(() => screen.Opacity = 1, DispatcherPriority.Render);
    }

    void ShowTitle()
    {
        SwitchTo(title);
        title.Show();
        DiscordPresence.Set("In the menus");
    }

    void ShowNewChip() => PushOverlay(Overlays.NewChip(save,
        create: (name, ins, outs) => Play(Workshop.LevelFor(name, ins, outs)),
        cancel: CloseOverlay));

    void ShowChipActions(CustomChip chip) => PushOverlay(Overlays.ChipActions(save, chip,
        edit: () => Play(Workshop.LevelFor(chip)),
        delete: () => PushOverlay(Overlays.ConfirmDelete(chip.Name,
            delete: () =>
            {
                Workshop.Delete(save, chip.Name);
                save.Save();
                Sound.Play(Sfx.Remove);
                ShowCareer(CareerScreen.Mode.Workshop);
            },
            keep: CloseOverlay)),
        back: CloseOverlay));

    /// <summary>
    /// Runs <paramref name="then"/> once the player has a company: the first time contracts open, the
    /// naming card comes first.
    /// </summary>
    bool AskCompanyFirst(Action then)
    {
        if (!Career.NeedsCompanyName(save)) return false;
        PushOverlay(Overlays.CompanyName(null,
            done: name =>
            {
                save.CompanyName = name;
                save.Save();
                CloseOverlay();
                then();
            },
            cancel: CloseOverlay));
        return true;
    }

    void ShowRenameCompany() => PushOverlay(Overlays.CompanyName(save.CompanyName,
        done: name =>
        {
            save.CompanyName = name;
            save.Save();
            Sound.Play(Sfx.UiSelect);
            CloseOverlay();
            // Settings sits underneath: build it again so it shows the new name, and refresh the screens.
            CloseOverlay();
            if (currentScreen == career) career.Show(careerMode);
            if (currentScreen == game) game.Refresh();
            ShowSettings();
        },
        cancel: CloseOverlay));

    void ShowCareer(CareerScreen.Mode mode)
    {
        if (mode == CareerScreen.Mode.Contracts && AskCompanyFirst(() => ShowCareer(mode))) return;
        careerMode = mode;
        SwitchTo(career);
        career.Show(mode);
        DiscordPresence.Set("In the menus");
    }

    void ShowBrief(Level contract)
    {
        if (AskCompanyFirst(() => ShowBrief(contract))) return;
        bool accepted = save.Accepted.Contains(contract.Id);
        bool declinable = save.Board.Contains(contract.Id) && !accepted;
        PushOverlay(Overlays.Brief(contract, save,
            accept: () =>
            {
                if (!accepted && !save.Completed.Contains(contract.Id))
                {
                    Career.Accept(save, contract);
                    save.Save();
                    Sound.Play(Sfx.Coin);
                }
                Play(contract);
            },
            giveBack: accepted
                ? () =>
                {
                    Career.GiveBack(save, contract);
                    save.Save();
                    CloseAllOverlays();
                    Sound.Play(Sfx.Remove);
                    career.Show(CareerScreen.Mode.Contracts);
                }
                : null,
            decline: declinable
                ? () =>
                {
                    Career.Decline(save, contract);
                    save.Save();
                    CloseAllOverlays();
                    Sound.Play(Sfx.Remove);
                    career.Show(CareerScreen.Mode.Contracts);
                }
                : null,
            back: CloseOverlay));
    }

    void Play(Level level)
    {
        if (level.Kind == LevelKind.Contract && AskCompanyFirst(() => Play(level))) return;
        SwitchTo(game);
        game.Open(level);
        DiscordPresence.Set($"Building {level.Title}");
    }

    // ---------- overlays ----------

    void PushOverlay(Overlay o)
    {
        var scrim = new Border();
        scrim.Classes.Add("scrim");
        var host = new Panel
        {
            Opacity = 0,
            Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(160) }],
            Children = { scrim, o.Card },
            Tag = o,
        };
        if (overlays.TryPeek(out var below)) below.IsVisible = false;
        overlays.Push(host);
        overlayLayer.Children.Add(host);
        Dispatcher.UIThread.Post(() =>
        {
            host.Opacity = 1;
            o.Focus();
        }, DispatcherPriority.Background);
    }

    void CloseOverlay()
    {
        if (!overlays.TryPop(out var top)) return;
        overlayLayer.Children.Remove(top);
        Sound.Play(Sfx.UiBack);
        if (overlays.TryPeek(out var below))
        {
            below.IsVisible = true;
            // Re-focus the first menu entry of the card underneath.
            Dispatcher.UIThread.Post(() =>
            {
                below.GetLogicalDescendants().OfType<MenuList>().FirstOrDefault()?.FocusFirst();
            }, DispatcherPriority.Background);
        }
        else if (currentScreen == game) game.FocusBoard();
        else if (currentScreen == title) title.Show();
    }

    void CloseAllOverlays()
    {
        overlays.Clear();
        overlayLayer.Children.Clear();
    }

    /// <summary>Shows what's inside a part; double-clicking a part in there opens it on top, one level deeper.</summary>
    void ShowInside(IReadOnlyList<string> trail) =>
        PushOverlay(Overlays.Inside(save, trail, open: t => ShowInside([.. trail, t]), back: CloseOverlay));

    /// <summary>
    /// The lesson guide. The first time it must be finished to reach the board; backing out of it then
    /// returns to the lesson list.
    /// </summary>
    void ShowGuide(Level level, bool required, int startPage = 0)
    {
        if (LessonGuides.For(level.Id) is not { } guide) return;
        var lessons = Career.Lessons.ToList();
        PushOverlay(GuideCard.Build(level, guide, Loc.F("Lesson {0} of {1}", lessons.IndexOf(level) + 1, lessons.Count), required,
            start: () =>
            {
                if (save.GuidesDone.Add(level.Id)) save.Save();
                CloseOverlay();
            },
            leave: required ? () => ShowCareer(CareerScreen.Mode.Tutorial) : CloseOverlay, startPage));
    }

    void ShowPause() => PushOverlay(Overlays.Pause(game.Current,
        resume: CloseOverlay,
        restart: () =>
        {
            CloseAllOverlays();
            game.Restart();
            game.FocusBoard();
        },
        howTo: ShowHowTo,
        controls: ShowControls,
        settings: ShowSettings,
        mainMenu: ShowTitle,
        quit: Quit));

    void ShowHowTo() => PushOverlay(Overlays.HowTo(CloseOverlay));

    void ShowControls()
    {
        if (controlsCard is not null && overlays.Contains(controlsCard)) return;
        PushOverlay(Overlays.Controls(CloseOverlay));
        controlsCard = overlays.Peek();
    }

    void ShowSettings() => PushOverlay(Overlays.Settings(save.Settings,
        changed: () =>
        {
            ApplySettings();
            save.Save();
            game.SyncSettings();
        },
        languageChanged: ChangeLanguage,
        done: CloseOverlay,
        company: save.CompanyName,
        renameCompany: ShowRenameCompany));

    /// <summary>
    /// Switches the language: every screen is built again in the new language, the player stays where
    /// they were (same screen, same board), and the settings card opens again on top.
    /// </summary>
    void ChangeLanguage(string code)
    {
        if (code == Loc.Language) return;
        save.Settings.Language = code;
        Loc.Language = code;
        save.Save();
        // Remember where the player is before the screens are replaced.
        bool inGame = currentScreen == game, inCareer = currentScreen == career;
        var level = game.Current;
        CloseAllOverlays();
        title.Hide();
        currentScreen = null;
        BuildScreens();
        if (inGame) Play(level);
        else if (inCareer) ShowCareer(careerMode);
        else ShowTitle();
        ShowSettings();
    }

    void ShowLevelComplete(LevelPassed r)
    {
        if (currentScreen != game || game.Current != r.Level) return;
        if (r.Level.Kind == LevelKind.Lesson)
        {
            // Lessons are cleared in order, so the first clear that completes the set ends the tutorial.
            bool finished = r.FirstClear && r.Level.Chapter == "Basics" && Career.TutorialDone(save.Completed);
            PushOverlay(Overlays.LessonComplete(r, finished,
                next: () =>
                {
                    CloseAllOverlays();
                    game.NextLevel();
                    game.FocusBoard();
                },
                stay: CloseOverlay,
                contracts: () => ShowCareer(CareerScreen.Mode.Contracts)));
        }
        else if (r.Level.Kind == LevelKind.Contract)
        {
            PushOverlay(Overlays.ContractComplete(r,
                board: () => ShowCareer(CareerScreen.Mode.Contracts),
                stay: CloseOverlay));
        }
    }

    bool announcedUpdate;

    void ShowToast(Achievement a) => ShowNotice(a.Icon, Loc.T(a.Title), Loc.T(a.Description), Loc.T("Achievement unlocked"), Sfx.Achievement);

    /// <summary>A pop-up card in the top-right corner; it fades away after a few seconds.</summary>
    void ShowNotice(string iconKind, string heading, string body, string kicker, Sfx? sound = null)
    {
        var icon = new Icon { Kind = iconKind, Size = 22, Foreground = Tokens.Accent, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
                              Margin = new Thickness(0, 2, 14, 0), Effect = (Avalonia.Media.IEffect?)Application.Current!.FindResource("GlowAccent") };
        var title = new TextBlock { Text = heading };
        title.Classes.Add("heading");
        var desc = new TextBlock { Text = body, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        desc.Classes.Add("muted");
        desc.Classes.Add("small");
        var text = new StackPanel { Spacing = 2, Children = { GameScreen.Meta(kicker), title, desc } };
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        row.Children.Add(icon);
        Grid.SetColumn(text, 1);
        row.Children.Add(text);

        var card = new CyberPanel
        {
            Cut = 10,
            Width = 340,
            Opacity = 0,
            Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(250) }],
            Child = new Border { Padding = new Thickness(16, 12, 16, 14), Child = row },
        };
        card.Classes.Add("key");
        toasts.Children.Add(card);
        if (sound is { } sfx) Sound.Play(sfx);
        Dispatcher.UIThread.Post(() => card.Opacity = 1, DispatcherPriority.Render);
        DispatcherTimer.RunOnce(() => card.Opacity = 0, TimeSpan.FromSeconds(4.5));
        DispatcherTimer.RunOnce(() => toasts.Children.Remove(card), TimeSpan.FromSeconds(5));
    }

    // ---------- settings & input ----------

    void ApplySettings()
    {
        var s = save.Settings;
        Sound.Muted = !s.SoundOn;
        Sound.Volume = s.Volume / 100;
        CircuitCanvas.FlowEnabled = s.SignalFlow;
        CircuitCanvas.StraightWires = s.StraightWires;
        WindowState = s.Fullscreen ? WindowState.FullScreen : WindowState.Normal;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        switch (e.Key)
        {
            case Key.Escape when overlays.Count > 0:
                if (overlays.Peek().Tag is Overlay { Escape: { } escape }) escape();
                else CloseOverlay();
                e.Handled = true;
                break;
            case Key.Escape when currentScreen == game && !game.IsRunning:
                Sound.Play(Sfx.UiSelect);
                ShowPause();
                e.Handled = true;
                break;
            case Key.Escape when currentScreen == career:
                Sound.Play(Sfx.UiBack);
                ShowTitle();
                e.Handled = true;
                break;
            case Key.F1 when overlays.TryPeek(out var top) && top == controlsCard:
                CloseOverlay();
                e.Handled = true;
                break;
            case Key.F1:
                Sound.Play(Sfx.UiSelect);
                ShowControls();
                e.Handled = true;
                break;
            case Key.F11:
                save.Settings.Fullscreen = !save.Settings.Fullscreen;
                save.Save();
                ApplySettings();
                e.Handled = true;
                break;
        }
    }

    static void Quit()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.Shutdown();
    }
}
