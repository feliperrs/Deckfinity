using Godot;

public partial class MainMenu
{
    private Control _modeSelection;

    private void SetupFrontMenu()
    {
        var layout = GetNode<Control>("Layout");
        var backdrop = new TextureRect
        {
            Texture = BattleScenery.Find("Fallen Kingdom"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
            Size = layout.CustomMinimumSize
        };
        layout.AddChild(backdrop);
        layout.MoveChild(backdrop, 0);
        var panel = new Panel { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(390, 500) };
        panel.AddThemeStyleboxOverride("panel", FrontStyle("111724f5", "6d5b50"));
        layout.AddChild(panel);
        layout.MoveChild(panel, 1);

        var title = GetNode<Label>("Layout/Title");
        PlaceFront(title, 24, 44, 342, 72);
        title.AddThemeFontSizeOverride("font_size", 56);
        title.AddThemeFontOverride("font", UiTypography.Display);
        title.AddThemeColorOverride("font_color", new Color("f4d4a0"));
        title.HorizontalAlignment = HorizontalAlignment.Left;
        var resume = GetNode<Button>("Layout/ContinueButton");
        PlaceFront(resume, 24, 143, 342, 82);
        StyleFrontButton(resume, primary: true);
        var play = GetNode<Button>("Layout/PlayButton");
        play.Text = "New Run";
        PlaceFront(play, 24, 243, 342, 48);
        StyleFrontButton(play, primary: false);

        var links = new[] { "PlayerProgression", "Collection", "Bestiary", "Statistics", "EquipmentDemo", "Quit" };
        for (int i = 0; i < links.Length; i++)
        {
            var button = GetNode<Button>($"Layout/{links[i]}Button");
            if (links[i] == "EquipmentDemo")
                button.Text = "Equipment Demo";
            button.CustomMinimumSize = Vector2.Zero;
            button.ClipText = true;
            PlaceFront(button, 24 + i % 2 * 175, 313 + i / 2 * 49, 167, 40);
            StyleFrontButton(button, primary: false);
        }
        PlaceFront(_message, 24, 148, 342, 60);
        _message.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        PlaceFront(_confirmation, 24, 218, 342, 100);
    }

    private void ShowResumeSummary(Button resume)
    {
        resume.Visible = RunSave.Exists;
        resume.Text = "Continue";
        if (resume.Visible)
        {
            try
            {
                var model = RunSave.Load().Challenge;
                resume.Text = $"Continue · {model.Mode}\n{DeckCatalog.Info(model.ActiveDeck.Kind).Name}\n{model.WorldName(model.WorldNumber)} · Battle {model.BattleDisplay}";
            }
            catch (System.Exception error) when (error is System.IO.IOException or System.IO.InvalidDataException or System.Text.Json.JsonException)
            {
                resume.Text = "Continue";
            }
        }
        var play = GetNode<Button>("Layout/PlayButton");
        play.Position = new Vector2(24, resume.Visible ? 243 : 143);
        StyleFrontButton(play, primary: !resume.Visible);
        foreach (string link in new[] { "PlayerProgression", "Collection", "Bestiary", "Statistics", "EquipmentDemo", "Quit" })
        {
            var button = GetNode<Button>($"Layout/{link}Button");
            float defaultY = link is "PlayerProgression" or "Collection" ? 313 : link is "Bestiary" or "Statistics" ? 362 : 411;
            button.Position = new Vector2(button.Position.X, defaultY - (resume.Visible ? 0 : 100));
        }
    }

    private void ShowModeSelection()
    {
        _deckSelection?.Hide();
        GetNode<Control>("Layout").Hide();
        if (_modeSelection == null)
        {
            _modeSelection = new Control { Name = "ModeSelection", CustomMinimumSize = new Vector2(920, 500) };
            AddChild(_modeSelection);
            BuildModeSelection();
        }
        _modeSelection.Show();
        var endless = _modeSelection.GetNode<Button>("EndlessMode");
        try { endless.Disabled = !EquipmentStore.Load().IsEndlessUnlocked(); }
        catch (System.Exception error) { GD.PushError(error.Message); endless.Disabled = true; }
        endless.Text = endless.Disabled ? "Locked · Complete a campaign" : "Select Endless";
        _modeSelection.GetNode<Button>("ClassicMode").GrabFocus();
    }

    private void BuildModeSelection()
    {
        var surface = new Panel { Size = _modeSelection.CustomMinimumSize, MouseFilter = MouseFilterEnum.Ignore };
        surface.AddThemeStyleboxOverride("panel", FrontStyle("111724", "6d5b50"));
        _modeSelection.AddChild(surface);
        ModeLabel("Choose Campaign Mode", 30, 18, 860, 55, 34, "f4d4a0")
            .AddThemeFontOverride("font", UiTypography.Display);
        var modes = new[]
        {
            (CampaignMode.Classic, "Fallen Kingdom", "Twelve battles across three fixed worlds with branching routes."),
            (CampaignMode.Procedural, "Crystal Caverns", "Three seeded worlds with changing biomes and encounters."),
            (CampaignMode.Endless, "Celestial Void", "Generated worlds continue as enemies grow stronger.")
        };
        for (int i = 0; i < modes.Length; i++)
        {
            var (mode, biome, description) = modes[i];
            int x = 26 + i * 294;
            var card = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            card.AddThemeStyleboxOverride("panel", FrontStyle("1b2434", "626481"));
            PlaceFront(card, x, 87, 280, 331);
            _modeSelection.AddChild(card);
            var art = new TextureRect { Texture = BattleScenery.Find(biome), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
            PlaceFront(art, x + 10, 97, 260, 146);
            _modeSelection.AddChild(art);
            ModeLabel(mode.ToString(), x + 18, 253, 244, 27, 21, "f4d4a0");
            ModeLabel(description, x + 18, 285, 244, 56, 15, "c6d4e7");
            var button = new Button { Name = $"{mode}Mode", Text = $"Select {mode}" };
            StyleFrontButton(button, primary: false);
            PlaceFront(button, x + 10, 365, 260, 42);
            button.Pressed += () => { _selectedMode = mode; ShowDeckSelection(); };
            _modeSelection.AddChild(button);
        }
        var back = new Button { Text = "Back" };
        StyleFrontButton(back, primary: false);
        PlaceFront(back, 26, 435, 130, 38);
        back.Pressed += ShowMainMenu;
        _modeSelection.AddChild(back);
    }

    private Label ModeLabel(string text, int x, int y, int width, int height, int fontSize, string color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", new Color(color));
        PlaceFront(label, x, y, width, height);
        _modeSelection.AddChild(label);
        return label;
    }

    private static void PlaceFront(Control control, int x, int y, int width, int height)
    {
        control.Position = new Vector2(x, y);
        control.Size = new Vector2(width, height);
    }

    private static StyleBoxFlat FrontStyle(string fill, string border)
    {
        var style = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(border) };
        style.SetCornerRadiusAll(8);
        style.SetBorderWidthAll(1);
        return style;
    }

    private static void StyleFrontButton(Button button, bool primary)
    {
        button.AddThemeStyleboxOverride("normal", FrontStyle(primary ? "725537" : "252d40", primary ? "e9bd82" : "555e76"));
        button.AddThemeStyleboxOverride("hover", FrontStyle(primary ? "896745" : "35435b", "f0cc9b"));
        button.AddThemeStyleboxOverride("pressed", FrontStyle("40384d", "f0cc9b"));
        button.AddThemeStyleboxOverride("disabled", FrontStyle("202736", "44495c"));
    }
}
