using Godot;

public partial class Game
{
    private Control _shopScreen;
    private Button _nextBattle;
    private TextureRect _nextPortrait;
    private Label _balance, _opponentName, _shopStats;
    private Button _reroll;
    private readonly Control[] _offerSlots = new Control[Shop.SlotCount + 1];
    private Button _buyBlessing;
    private Label _blessingPrice;

    private Panel ShopPanel(string name, int x, int y, int w, int h, string fill, string edge)
    {
        var panel = Place(new Panel(), name, x, y, w, h, _shopScreen);
        var style = CardStyle(fill);
        style.SetBorderWidthAll(2);
        style.BorderColor = new Color(edge);
        style.ShadowSize = 4;
        style.ShadowOffset = new Vector2(0, 3);
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    private Label ShopText(Control parent, string name, string text, int x, int y, int width,
        int size = 15, string color = "fff1cd")
    {
        var label = Place(new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore }, name, x, y, width, 0, parent);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    private void SetupShop()
    {
        _shopScreen = GetNode<Control>("Layout/Shop");
        Place(new TextureRect { Texture = _battle.GetNode<TextureRect>("Arena").Texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize }, "Arena", 214, 0, 746, 540, _shopScreen);
        var sidebar = ShopPanel("Sidebar", 0, 0, 216, 540, "0b1529", "e9b658");
        ShopText(sidebar, "Brand", "D E C K F I N I T Y", 0, 21, 216, 14, "8ddace");
        ShopText(sidebar, "Title", "SHOP", 0, 35, 216, 42, "ffda85");
        var wallet = ShopPanel("Wallet", 15, 108, 186, 60, "182c40", "37546a");
        _balance = ShopText(wallet, "Balance", "", 0, 12, 186, 24, "ffda85");
        ShopText(sidebar, "UpNext", "NEXT OPPONENT", 0, 196, 216, 14, "8ddace");
        _nextPortrait = Place(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Nearest },
            "Portrait", 18, 224, 180, 116, sidebar);
        _opponentName = ShopText(sidebar, "Name", "", 0, 344, 216, 21);
        _shopStats = ShopText(sidebar, "Stats", "", 0, 386, 216, 15, "c3dfeb");
        ActionButton("Menu", "Menu (Esc)", 18, 470, 180, 46, "194764", sidebar).Pressed += OnBackPressed;

        SetupArtifacts();
        SetupConsumables();
        ShopText(_shopScreen, "DeckSize", "", 0, 170, 216, 14, "ffda85");

        _nextBattle = ActionButton("NextBattle", "Next Battle", 235, 167, 176, 65, "087759", _shopScreen);
        _nextBattle.Pressed += OnResetPressed;
        _reroll = ActionButton("Reroll", "", 235, 247, 176, 46, "115367", _shopScreen);
        _reroll.Pressed += () =>
        {
            if (_state == ChallengeState.Shopping && _challenge.TryReroll()) ShowShop();
        };
        ShopText(_shopScreen, "RerollHint", "Individual cards only", 235, 298, 176, 13, "bdd6df");

        var singles = ShopPanel("Singles", 429, 152, 512, 174, "0b192cf5", "416782");
        for (int i = 0; i < _offerSlots.Length; i++)
            _offerSlots[i] = CreateOffer(singles, i);

        var blessing = ShopPanel("Blessing", 235, 340, 261, 185, "0b192cf5", "c79552");
        ShopText(blessing, "Title", "BLESSING", 0, 5, 261, 14, "ffda85");
        _blessingPrice = ShopText(blessing, "Price", "", 0, 26, 261, 15, "ffda85");
        _buyBlessing = ActionButton("Buy", "", 15, 50, 231, 121, "684521", blessing);
        ShopText(_buyBlessing, "Icon", "♛", 0, 4, 231, 32, "ffda85");
        ShopText(_buyBlessing, "Name", "", 0, 49, 231, 19);
        ShopText(_buyBlessing, "Effect", "", 0, 83, 231, 14, "ffffff");
        _buyBlessing.Pressed += () =>
        {
            if (_state == ChallengeState.Shopping && _challenge.TryBuyBlessing()) ShowShop();
        };

        var packs = ShopPanel("Packs", 510, 340, 431, 185, "0b192cf5", "416782");
        SetupPacks(packs);
    }

    private void RefreshBlessing()
    {
        var info = _challenge.WorldBlessing.Info();
        bool active = _challenge.BlessingPurchased;
        _blessingPrice.Text = active ? "Active for this run" : $"{info.Price} coins";
        _blessingPrice.Modulate = active ? new Color("8dffdd") : Colors.White;
        _buyBlessing.GetNode<Label>("Name").Text = info.Name;
        _buyBlessing.GetNode<Label>("Effect").Text = info.Effect;
        _buyBlessing.Disabled = active || _challenge.Coins < info.Price;
        _buyBlessing.TooltipText = active ? "Already active" :
            _buyBlessing.Disabled ? "Not enough coins" : $"Buy {info.Name} for this run";
    }

    private Control CreateOffer(Control parent, int index)
    {
        var slot = Place(new Control(), $"Offer{index + 1}", 15 + index * 250, 8, 232, 158, parent);
        ShopText(slot, "Price", "", 0, 0, 232, 16, "ffda85");
        var face = Place(new Panel(), "Face", 0, 26, 232, 91, slot);
        ShopText(face, "Kind", "", 0, 4, 232, 12, "ffda85");
        ShopText(face, "Name", "", 0, 21, 232, 19);
        var description = ShopText(face, "Effect", "", 4, 46, 224, 13, "ffffff");
        description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        description.VerticalAlignment = VerticalAlignment.Center;
        var buy = ActionButton("Buy", "Buy", 0, 124, 90, 31, "115367", slot);
        var apply = ActionButton("Apply", "Buy & Use", 98, 124, 134, 31, "087759", slot);
        void Purchase(bool immediate)
        {
            if (_state != ChallengeState.Shopping) return;
            var offer = _challenge.CurrentShop.Offers[index];
            if (offer.Sold) return;
            bool purchased = offer switch
            {
                { Artifact: Artifact artifact } => !immediate && _challenge.TryBuy(artifact),
                { Magic: ForbiddenMagic magic } => !immediate && _challenge.TryBuyMagic(magic),
                { Playing: PlayingCard playing } => !immediate && _challenge.TryBuyCard(playing),
                _ => _challenge.TryBuy(offer.Consumable.Value, immediate)
            };
            if (purchased) ShowShop();
        }
        buy.Pressed += () => Purchase(false);
        apply.Pressed += () => Purchase(true);
        return slot;
    }

    private void RefreshOffer(int index)
    {
        var slot = _offerSlots[index];
        slot.Visible = index < _challenge.OfferSlots;
        if (!slot.Visible) return;
        var offer = _challenge.CurrentShop.Offers[index];
        var face = slot.GetNode<Panel>("Face");
        var buy = slot.GetNode<Button>("Buy");
        var apply = slot.GetNode<Button>("Apply");
        bool compact = _challenge.OfferSlots == 3;
        int width = compact ? 160 : 232;
        slot.Position = new Vector2(compact ? 8 + index * 168 : 15 + index * 250, 8);
        slot.Size = new Vector2(width, 158);
        face.Size = new Vector2(width, 91);
        slot.GetNode<Label>("Price").Size = new Vector2(width, 0);
        SetPlayingCardPreview(face, offer.Playing, new Vector2(10, 6), 0.63f);
        int inset = offer.Playing == null ? 0 : 70;
        foreach (var label in new[] { face.GetNode<Label>("Kind"), face.GetNode<Label>("Name") })
        {
            label.Position = new Vector2(inset, label.Position.Y);
            label.Size = new Vector2(width - inset, 0);
        }
        var description = face.GetNode<Label>("Effect");
        description.AddThemeFontSizeOverride("font_size", compact ? 12 : 13);
        description.Position = new Vector2(inset + 4, 46);
        description.Size = new Vector2(width - inset - 8, 45);
        buy.AddThemeFontSizeOverride("font_size", compact ? 13 : 16);
        apply.AddThemeFontSizeOverride("font_size", compact ? 13 : 16);
        string kind, name, effect, color;
        int price;
        buy.Text = "Buy";
        if (offer.Playing is PlayingCard playing)
        {
            var card = playing.CreateCopy();
            kind = "PLAYING CARD";
            name = $"{RankLabel(card.Rank)} of {card.Suit}";
            effect = $"{card.BasePoints} points";
            color = "205179";
            price = PlayingCard.Price;
            apply.Hide();
            buy.Size = new Vector2(width, 31);
            buy.Text = "Buy & Add to Deck";
            buy.Disabled = _challenge.Coins < price;
            buy.TooltipText = buy.Disabled ? "Not enough coins" : "Add one copy for the rest of this run";
        }
        else if (offer.Magic is ForbiddenMagic magic)
        {
            var info = magic.Info();
            (kind, name, effect, color, price) = ("FORBIDDEN MAGIC", $"{info.Symbol}  {magic}",
                info.Effect, "702342", MagicCatalog.Price);
            apply.Hide();
            buy.Size = new Vector2(width, 31);
            buy.Text = "Buy & Cast";
            buy.Disabled = !_challenge.CanBuyMagic(magic);
            buy.TooltipText = buy.Disabled ? "Not enough coins" : "Apply immediately for the rest of this run.";
        }
        else if (offer.Artifact is Artifact artifact)
        {
            var info = artifact.Info();
            (kind, name, effect, color, price) = ("ARTIFACT", $"{info.Symbol}  {info.Name}", info.Effect, info.Color, info.Price);
            apply.Hide();
            buy.Size = new Vector2(width, 31);
            buy.Disabled = !_challenge.CanBuy(artifact);
            buy.TooltipText = _challenge.Artifacts.Count >= _challenge.ArtifactSlots ? "No free Artifact slots" :
                _challenge.Coins < price ? "Not enough coins" : $"Buy {info.Name}";
        }
        else
        {
            var item = offer.Consumable.Value;
            bool spell = item.IsSpell();
            kind = spell ? "SPELL" : "CONSTELLATION";
            color = spell ? "155461" : "493676";
            name = item.DisplayName();
            effect = item.Info().Description;
            price = item.Info().Price;
            apply.Show();
            buy.Size = new Vector2(compact ? 53 : 90, 31);
            apply.Position = new Vector2(compact ? 59 : 98, 124);
            apply.Size = new Vector2(compact ? 101 : 134, 31);
            string block = _challenge.PurchaseBlock(item, false);
            buy.Disabled = block != null;
            buy.TooltipText = block ?? "Store for later";
            block = _challenge.PurchaseBlock(item, true);
            apply.Disabled = block != null;
            apply.TooltipText = block ?? effect;
            if (block == null && item.IsEconomy())
                apply.TooltipText += $"\nBalance after purchase and use: {_challenge.Coins - price + _challenge.CoinGain(item, purchasing: true)} coins";
        }
        slot.GetNode<Label>("Price").Text = offer.Sold ? "Acquired" : $"{price} coins";
        face.AddThemeStyleboxOverride("panel", CardStyle(offer.Sold ? "233747" : color));
        face.GetNode<Label>("Kind").Text = kind;
        face.GetNode<Label>("Name").Text = name;
        description.Text = compact ? effect.Replace("\n", " ") : effect;
        buy.Visible = !offer.Sold;
        if (offer.Sold) apply.Hide();
    }

    private void ShowShop()
    {
        _state = ChallengeState.Shopping;
        SetScreen(false, false);
        if (_challenge.CurrentShop.Opening != null)
        {
            ShowPack();
            return;
        }
        RefreshBlessing();
        RefreshPacks();
        RefreshArtifacts();
        RefreshConsumables();
        _balance.Text = $"{_challenge.Coins} coins";
        _shopScreen.GetNode<Label>("DeckSize").Text = $"Deck   {_challenge.DeckSize} cards";
        var next = _challenge.NextOpponent;
        _opponentName.Text = next.Name;
        float width = _enemies.GetWidth() / (float)_challenge.Count;
        _nextPortrait.Texture = new AtlasTexture { Atlas = _enemies,
            Region = new Rect2(_challenge.Number * width, 0, width, _enemies.GetHeight()) };
        _shopStats.Text = $"{_challenge.MaxPlays} plays   ·   {next.DiscardLimit(_challenge.MaxDiscards)} discards\n{_challenge.HandSize} cards in hand";
        if (_challenge.MagicBonus != 0 || _challenge.MagicMultiplier != 0)
            _shopStats.Text += $"\n+{_challenge.MagicBonus} bonus   ·   +{_challenge.MagicMultiplier} mult";
        _reroll.Text = $"Reroll  ·  {_challenge.RerollPrice} coins";
        _reroll.Disabled = _challenge.Coins < _challenge.RerollPrice;
        _reroll.TooltipText = _reroll.Disabled ? "Not enough coins" : "Replace both individual cards. The next reroll costs 1 more coin.";
        for (int i = 0; i < _offerSlots.Length; i++) RefreshOffer(i);
        _nextBattle.GrabFocus(hideFocus: true);
    }
}
