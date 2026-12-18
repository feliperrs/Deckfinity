using Godot;

public partial class Game
{
    private Control _packScreen;
    private readonly Button[] _wrappers = new Button[Shop.PackCount + 1];
    private readonly Button[] _choices = new Button[5];
    private Button _claim, _skip;
    private Label _packHeading, _packHint, _packStatus;

    private static string PackColor(PackKind kind) => kind switch
    {
        PackKind.Artifact => "813b47",
        PackKind.Spell => "136166",
        PackKind.ForbiddenMagic => "702342",
        PackKind.PlayingCard => "205179",
        _ => "503887"
    };

    private static string PackSymbol(PackKind kind) => kind switch
    {
        PackKind.Artifact => "♛",
        PackKind.Spell => "☽",
        PackKind.ForbiddenMagic => "✷",
        PackKind.PlayingCard => "A",
        _ => "✦"
    };

    private void SetupPacks(Control shelf)
    {
        ShopText(shelf, "Title", "PACKS", 0, 5, 431, 14, "93e9dc");
        for (int i = 0; i < _wrappers.Length; i++)
        {
            int index = i;
            int x = 20 + i * 201;
            ShopText(shelf, $"Price{i}", "", x, 26, 190, 15, "ffda85");
            var button = ActionButton($"Pack{i}", "", x, 50, 190, 121, "194764", shelf);
            _wrappers[i] = button;
            var foil = Place(new Control { MouseFilter = MouseFilterEnum.Ignore }, "Foil", 0, 0, 190, 121, button);
            foil.Draw += () => DrawWrapper(foil, index);
            ShopText(button, "Symbol", "", 0, 12, 190, 27, "ffdf8c");
            ShopText(button, "Name", "", 0, 51, 190, 14);
            ShopText(button, "Details", "", 0, 79, 190, 13, "ffffff");
            button.Pressed += () =>
            {
                if (_state == ChallengeState.Shopping && _challenge.TryOpenPack(index)) ShowPack();
            };
        }

        _packScreen = new Control { Name = "PackOpening", Visible = false, CustomMinimumSize = new Vector2(960, 540) };
        GetNode<Control>("Layout").AddChild(_packScreen);
        Place(new TextureRect { Texture = _battle.GetNode<TextureRect>("Arena").Texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Modulate = new Color("839bb3") },
            "Arena", 0, 0, 960, 540, _packScreen);
        var panel = Place(new Panel(), "Panel", 12, 21, 936, 498, _packScreen);
        var frame = CardStyle("091729f4");
        frame.SetBorderWidthAll(2);
        frame.BorderColor = new Color("e9b658");
        panel.AddThemeStyleboxOverride("panel", frame);
        _packHeading = ShopText(panel, "Title", "", 0, 19, 936, 29, "ffda85");
        _packHint = ShopText(panel, "Hint", "", 0, 66, 936, 16, "97ebdd");
        for (int i = 0; i < _choices.Length; i++)
        {
            int index = i;
            var card = ActionButton($"Choice{i}", "", 0, 130, 166, 219, "194764", panel);
            _choices[i] = card;
            ShopText(card, "Symbol", "", 0, 18, 166, 42, "ffda85");
            ShopText(card, "Name", "", 0, 83, 166, 20);
            var effect = Place(new Label { HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = MouseFilterEnum.Ignore }, "Effect", 10, 121, 146, 80, card);
            effect.AddThemeFontSizeOverride("font_size", 14);
            card.Pressed += () =>
            {
                _challenge.TogglePick(index);
                RefreshPicks();
            };
        }
        _packStatus = ShopText(panel, "Status", "", 0, 362, 936, 16);
        _skip = ActionButton("Skip", "Skip", 206, 400, 186, 48, "793444", panel);
        _claim = ActionButton("Claim", "Take cards", 410, 400, 320, 48, "087759", panel);
        ShopText(panel, "Warning", "Skip discards remaining choices without a refund. Confirmed picks are kept.", 0, 462, 936, 13, "c8d9e4");
        _skip.Pressed += () => FinishPack(true);
        _claim.Pressed += () => FinishPack(false);
    }

    // Only the foil pattern changes between the three illustrations.
    private void DrawWrapper(Control foil, int index)
    {
        if (_challenge.CurrentShop == null || index >= _challenge.CurrentShop.Packs.Length) return;
        var pack = _challenge.CurrentShop.Packs[index];
        var gold = new Color("ffe4a6");
        foreach (int y in new[] { 5, 108 })
            for (int x = 7; x < foil.Size.X - 5; x += 4)
                foil.DrawRect(new Rect2(x, y, 2, 8), gold);
        for (int side = -1; side <= 1; side += 2)
        {
            var center = new Vector2(foil.Size.X / 2 + side * foil.Size.X * 0.27f, 32);
            for (int j = -1; j <= 1; j++)
            {
                var point = center + new Vector2(j * 13, 0);
                if (pack.Artwork == 0) foil.DrawCircle(point, j == 0 ? 4 : 2, gold);
                else if (pack.Artwork == 1) foil.DrawArc(point, 5, 0, Mathf.Tau, 4, gold, 1.5f);
                else foil.DrawLine(point + new Vector2(-4, 5), point + new Vector2(4, -5), gold, 2);
            }
        }
    }

    private void RefreshPacks()
    {
        for (int i = 0; i < _wrappers.Length; i++)
        {
            var button = _wrappers[i];
            var price = button.GetParent().GetNode<Label>($"Price{i}");
            price.Visible = button.Visible = i < _challenge.PackSlots;
            if (!button.Visible) continue;
            var pack = _challenge.CurrentShop.Packs[i];
            bool compact = _challenge.PackSlots == 3;
            int width = compact ? 132 : 190;
            int x = compact ? 10 + 140 * i : 20 + i * 201;
            price.Position = new Vector2(x, 26);
            price.Size = new Vector2(width, 0);
            button.Position = new Vector2(x, 50);
            button.Size = button.GetNode<Control>("Foil").Size = new Vector2(width, 121);
            var name = button.GetNode<Label>("Name");
            name.AddThemeFontSizeOverride("font_size", compact || pack.Kind == PackKind.ForbiddenMagic ? 13 : 14);
            name.Position = new Vector2(0, compact ? 43 : 51);
            name.Text = compact ? $"{pack.Tier}\n{pack.Category}" : $"{pack.Tier} {pack.Category}";
            var details = button.GetNode<Label>("Details");
            details.Position = new Vector2(0, compact ? 84 : 79);
            name.Size = details.Size = button.GetNode<Label>("Symbol").Size = new Vector2(width, 0);
            string reason = _challenge.PackBlock(i);
            button.Disabled = reason != null;
            button.TooltipText = reason ?? (pack.Kind == PackKind.ForbiddenMagic
                ? "Chosen effects apply on confirmation. No inventory slots required." : $"Open for {pack.Price} coins");
            price.Text = pack.Sold ? "Purchased" : $"{pack.Price} coins";
            button.GetNode<Label>("Symbol").Text = PackSymbol(pack.Kind);
            details.Text = $"{pack.Size} cards   ·   Take {pack.Picks}";
            button.GetNode<Control>("Foil").QueueRedraw();
            TintCard(button, PackColor(pack.Kind), false);
        }
    }

    private static void TintCard(Button button, string color, bool selected)
    {
        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            var style = (StyleBoxFlat)button.GetThemeStylebox(state);
            style.BgColor = new Color(color).Lightened(state == "hover" ? 0.18f : 0);
            style.SetBorderWidthAll(selected ? 4 : 2);
            style.BorderColor = new Color(selected ? "80ffcf" : "e7b75f");
        }
    }

    private void ShowPack()
    {
        _shopScreen.Hide();
        _packScreen.Show();
        var opening = _challenge.CurrentShop.Opening;
        var pack = _challenge.CurrentShop.Packs[opening.Slot];
        _packHeading.Text = $"{pack.Tier} {pack.Category} Pack";
        _packHint.Text = pack.Kind switch
        {
            PackKind.ForbiddenMagic => "Choose one card   ·   Confirm to cast it immediately",
            PackKind.PlayingCard => $"Choose one card to add to your deck   ·   {_challenge.DeckSize} cards in this run",
            _ => "Choose one card   ·   Confirm to add it to your inventory"
        };
        for (int i = 0; i < _choices.Length; i++)
        {
            var button = _choices[i];
            button.Visible = i < opening.Cards.Length;
            if (!button.Visible) continue;
            var card = opening.Cards[i];
            SetPlayingCardPreview(button, card.Playing, new Vector2(14, 15), 1.5f);
            foreach (var label in new[] { "Symbol", "Name", "Effect" })
                button.GetNode<Label>(label).Visible = card.Playing == null;
            if (card.Playing != null) continue;
            var artifact = card.Artifact?.Info();
            var magic = card.Magic?.Info();
            button.GetNode<Label>("Symbol").Text = artifact?.Symbol ?? magic?.Symbol ?? PackSymbol(pack.Kind);
            button.GetNode<Label>("Name").Text = artifact?.Name ?? card.Magic?.ToString() ?? card.Consumable?.DisplayName();
            button.GetNode<Label>("Effect").Text = artifact?.Effect ?? magic?.Effect ??
                card.Consumable.Value.Info().Description.Replace("\n", " ");
        }
        RefreshPicks();
        _choices[0].GrabFocus(hideFocus: true);
    }

    private void RefreshPicks()
    {
        var opening = _challenge.CurrentShop.Opening;
        var pack = _challenge.CurrentShop.Packs[opening.Slot];
        int count = opening.Cards.Length;
        for (int i = 0; i < count; i++)
        {
            bool picked = opening.Selected.Contains(i);
            var button = _choices[i];
            button.Position = new Vector2(385 + (i - (count - 1) / 2f) * 181, picked ? 106 : 126);
            TintCard(button, opening.Cards[i].Artifact?.Info().Color ?? PackColor(pack.Kind), picked);
        }
        _claim.Disabled = opening.Selected.Count != 1;
        _claim.Text = pack.Kind switch
        {
            PackKind.ForbiddenMagic => "Cast magic",
            PackKind.PlayingCard => "Add to deck",
            _ => "Take card"
        };
        var currency = _challenge.Coins == 1 ? "coin" : "coins";
        _packStatus.Text = $"Pick {opening.Claimed + 1} of {pack.Picks}     ·     {_challenge.Coins} {currency} left";
    }

    private void FinishPack(bool skip)
    {
        if (_challenge.TryFinishPack(skip)) ShowShop();
    }
}
