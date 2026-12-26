using Godot;

public partial class Game
{
    private Control _packScreen;
    private readonly Button[] _wrappers = new Button[Shop.PackCount + 1];
    private readonly Button[] _choices = new Button[6];
    private Button _claim, _skip;
    private Label _packHeading, _packHint, _packStatus;

    private static string PackColor(PackKind kind) => kind switch
    {
        PackKind.Artifact => "813b47",
        PackKind.Spell => "136166",
        PackKind.ForbiddenMagic => "39101b",
        PackKind.PlayingCard => "205179",
        _ => "14543e"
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
            var price = ShopText(shelf, $"Price{i}", "", 0, 23, 104, 14, "ffda85");
            var button = ActionButton($"Pack{i}", "", 0, 47, 92, 126, "194764", shelf);
            _wrappers[i] = button;
            var foil = Place(new Control { MouseFilter = MouseFilterEnum.Ignore }, "Foil", 0, 0, 92, 126, button);
            foil.Draw += () => DrawWrapper(foil, index);
            ShopText(button, "Symbol", "", 0, 13, 92, 23, "ffdf8c");
            ShopText(button, "Tier", "", 0, 42, 92, 13, "ffda85");
            CardLabel(button, "Name", 56, 37, 12);
            ShopText(button, "Details", "", 0, 93, 92, 10, "ffffff");
            var open = ActionButton($"Open{i}", "Open", 0, 153, 92, 27, "087759", shelf);
            open.Hide();
            button.Pressed += () => SelectShelfCard(button, price, open,
                _challenge.PackPrice(_challenge.CurrentShop.Packs[index].Price));
            open.Pressed += () =>
            {
                if (_state == ChallengeState.Shopping && _challenge.TryOpenPack(index))
                {
                    ClearShopSelection();
                    ShowPack();
                }
            };
        }

        _packScreen = new Control { Name = "PackOpening", Visible = false, CustomMinimumSize = new Vector2(960, 540) };
        GetNode<Control>("Layout").AddChild(_packScreen);
        Place(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Modulate = new Color("72657d"),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore },
            "Arena", 0, 0, 960, 540, _packScreen);
        var panel = Place(new Panel(), "Panel", 12, 21, 936, 498, _packScreen);
        var frame = CardStyle("091729f4");
        frame.SetBorderWidthAll(2);
        frame.BorderColor = new Color("e9b658");
        panel.AddThemeStyleboxOverride("panel", frame);
        _packHeading = ShopText(panel, "Title", "", 0, 19, 936, 29, "ffda85");
        _packHeading.AddThemeFontOverride("font", UiTypography.Display);
        _packHint = ShopText(panel, "Hint", "", 0, 66, 936, 16, "97ebdd");
        for (int i = 0; i < _choices.Length; i++)
        {
            int index = i;
            var card = ActionButton($"Choice{i}", "", 0, 130, 166, Mathf.RoundToInt(166 * HandCardSize.Y / HandCardSize.X), "194764", panel);
            _choices[i] = card;
            ShopText(card, "Essence", "", 0, 201, 166, 14, "ffda85");
            ShopText(card, "Symbol", "", 0, 18, 166, 42, "ffda85");
            ShopText(card, "Name", "", 0, 83, 166, 20);
            var effect = Place(new Label { HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = MouseFilterEnum.Ignore }, "Effect", 10, 121, 146, 80, card);
            effect.AddThemeFontSizeOverride("font_size", 14);
            var eligibility = ShopText(card, "Eligibility", "", -5, 234, 176, 12, "f8bcab");
            eligibility.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            eligibility.MaxLinesVisible = 3;
            card.Pressed += () =>
            {
                _challenge.TogglePick(index);
                RefreshPicks();
            };
        }
        _packStatus = ShopText(panel, "Status", "", 0, 389, 936, 15);
        _skip = ActionButton("Skip", "Skip", 206, 412, 186, 41, "793444", panel);
        _claim = ActionButton("Claim", "Take cards", 410, 412, 320, 41, "087759", panel);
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
        foreach (int y in new[] { 5, 113 })
            for (int x = 7; x < foil.Size.X - 5; x += 4)
                foil.DrawRect(new Rect2(x, y, 2, 8), gold);
        for (int side = -1; side <= 1; side += 2)
        {
            var center = new Vector2(foil.Size.X / 2 + side * foil.Size.X * 0.29f, 28);
            for (int j = -1; j <= 1; j++)
            {
                var point = center + new Vector2(j * 7, 0);
                if (pack.Artwork == 0) foil.DrawCircle(point, j == 0 ? 3 : 1, gold);
                else if (pack.Artwork == 1) foil.DrawArc(point, 3, 0, Mathf.Tau, 4, gold, 1.5f);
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
            float cell = 420f / _challenge.PackSlots;
            float center = Mathf.Round(5 + cell * (i + 0.5f));
            price.Position = new Vector2(center - 52, 23);
            button.Position = new Vector2(center - HandCardSize.X / 2, 47);
            button.Size = button.GetNode<Control>("Foil").Size = HandCardSize;
            button.GetNode<Label>("Tier").Text = pack.Tier.ToString();
            button.GetNode<Label>("Name").Text = pack.Category.Replace(" ", "\n");
            var details = button.GetNode<Label>("Details");
            string reason = _challenge.PackBlock(i);
            var open = button.GetParent().GetNode<Button>($"Open{i}");
            open.Position = new Vector2(button.Position.X, 153);
            open.Disabled = reason != null;
            open.TooltipText = reason ?? "";
            button.Disabled = pack.Sold;
            button.TooltipText = $"{pack.Tier} {pack.Category} Pack\n{_challenge.PackSize(pack)} cards · Take {pack.Picks}\n" +
                (reason ?? (pack.Kind == PackKind.ForbiddenMagic
                    ? "Chosen effects apply on confirmation. No inventory slots required."
                    : $"Open for {_challenge.PackPrice(pack.Price)} coins"));
            price.Text = pack.Sold ? "Purchased" : $"{_challenge.PackPrice(pack.Price)} coins";
            button.GetNode<Label>("Symbol").Text = PackSymbol(pack.Kind);
            details.Text = $"{_challenge.PackSize(pack)} cards   ·   Take {pack.Picks}";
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
        int nextWorld = Campaign.WorldNumber(_challenge.Number + 1);
        _packScreen.GetNode<TextureRect>("Arena").Texture =
            BattleScenery.Find(BattleScenery.BiomeKey(_challenge.WorldName(nextWorld)));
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
            button.GetNode<Label>("Essence").Text = card.EssenceName();
            button.TooltipText = card.EssenceDetail();
            var block = card.Magic is ForbiddenMagic item ? _challenge.MagicBlock(item) : null;
            button.Disabled = block != null;
            var eligibility = button.GetNode<Label>("Eligibility");
            eligibility.Visible = block != null;
            eligibility.Text = block == null ? "" : $"Blocked\n{block}";
            if (block != null) button.TooltipText = block;
            SetPlayingCardPreview(button, card.Playing, new Vector2(14, 15), 1.5f);
            ArtifactCardFace.SetPreview(button, card.Artifact, card.Artifact.HasValue ? _challenge.ProgressOf(card.Artifact.Value) : null, card.Finish, inset: 8);
            var consumableFace = ArtifactCardFace.SetConsumablePreview(button, card.Consumable,
                card.Consumable is Consumable consumable ? _challenge.ConsumableDescription(consumable) : null, inset: 8,
                progress: card.Consumable is Consumable progressItem ? _challenge.MagicProgressAt(MagicCardIdentity.Of(progressItem)) : null);
            var magicFace = ArtifactCardFace.SetMagicPreview(button, card.Magic, inset: 8,
                progress: card.Magic is ForbiddenMagic spell ? _challenge.MagicProgressAt(MagicCardIdentity.Of(spell)) : null);
            if (magicFace != null) magicFace.Modulate = block != null ? new Color("87909d") : Colors.White;
            foreach (var label in new[] { "Symbol", "Name", "Effect" })
                button.GetNode<Label>(label).Visible = card.Playing == null && !card.Artifact.HasValue && consumableFace == null && magicFace == null;
            if (card.Playing != null) continue;
            var artifact = card.Artifact?.Info();
            if (_challenge.ArtifactStatus(card.Artifact) is string status)
                button.TooltipText = (status + "\n" + button.TooltipText).TrimEnd();
            string name = artifact?.Name ?? card.Magic?.DisplayName() ?? card.Consumable.Value.DisplayName();
            button.GetNode<Label>("Name").AddThemeFontSizeOverride("font_size",
                name.Length > 16 ? 14 : name.Length > 13 ? 16 : 20);
            var magic = card.Magic?.Info();
            button.GetNode<Label>("Symbol").Text = artifact?.Symbol ?? magic?.Symbol ?? PackSymbol(pack.Kind);
            button.GetNode<Label>("Name").Text = name;
            button.GetNode<Label>("Effect").Text = artifact?.Effect ?? magic?.Effect ??
                _challenge.ConsumableDescription(card.Consumable.Value).Replace("\n", " ");
            if (artifact != null) button.TooltipText = $"{artifact.Name}\n{artifact.Effect}\n{button.TooltipText}".TrimEnd();
            if (consumableFace != null) button.TooltipText = $"{name}\n{_challenge.ConsumableDescription(card.Consumable.Value)}";
            if (magicFace != null) button.TooltipText = $"{name}\n{magic.Effect}\n{block}".TrimEnd();
            if (CardRarityCatalog.Info(card) is CardRarityInfo rarity)
                button.TooltipText = (button.TooltipText + "\n" + CardRarityCatalog.Label(rarity)).TrimStart();
        }
        if (pack.Kind == PackKind.ForbiddenMagic && opening.Claimed > 0 && _challenge.LastEssenceCast != null)
            _packHint.Text = $"{_challenge.LastEssenceCast}     ·     Choose your next card";
        RefreshPicks();
        var firstAvailable = System.Array.Find(_choices, choice => choice.Visible && !choice.Disabled);
        (firstAvailable ?? _skip).GrabFocus(hideFocus: true);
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
            float scale = count > 5 ? 0.84f : 1f;
            button.Scale = Vector2.One * scale;
            button.Position = new Vector2(468 - 83 * scale + (i - (count - 1) / 2f) * 181 * scale,
                (picked ? 88 : 96) + 114 * (1 - scale));
            TintCard(button, opening.Cards[i].Artifact?.Info().Color ?? PackColor(pack.Kind), picked);
        }
        _claim.Disabled = opening.Selected.Count != 1 || _choices[opening.Selected[0]].Disabled;
        _claim.Text = pack.Kind switch
        {
            PackKind.ForbiddenMagic => "Cast magic",
            PackKind.PlayingCard => "Add to deck",
            _ => "Take card"
        };
        var currency = _challenge.Coins == 1 ? "coin" : "coins";
        string progress = $"Pick {opening.Claimed + 1} of {pack.Picks + (opening.ExtraPick ? 1 : 0)} · {_challenge.Coins} {currency} left";
        if (opening.Selected.Count == 1)
        {
            var card = opening.Cards[opening.Selected[0]];
            string name = card.Artifact?.Info().Name ?? card.Consumable?.DisplayName() ?? card.Magic?.DisplayName();
            if (card.Playing is PlayingCard playing)
                name = $"{RankLabel(playing.Rank)} of {playing.Suit}";
            string destination = pack.Kind switch
            {
                PackKind.ForbiddenMagic => "Casts immediately",
                PackKind.PlayingCard => "Adds to this run's deck",
                PackKind.Artifact => $"Artifact slots · {_challenge.ArtifactSlots - _challenge.Artifacts.Count} free",
                _ => $"Consumable slots · {_challenge.ConsumableSlots - _challenge.Consumables.Count} free"
            };
            _packStatus.Text = name == null ? $"{progress}    |    {destination}" : $"{progress}    |    {name} · {destination}";
        }
        else _packStatus.Text = progress;
    }

    private void FinishPack(bool skip)
    {
        if (_challenge.TryFinishPack(skip)) ShowShop();
    }
}
