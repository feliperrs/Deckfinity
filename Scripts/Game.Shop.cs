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
        ShopText(sidebar, "Progress", "", 0, 212, 216, 13, "c3dfeb");
        _nextPortrait = Place(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps },
            "Portrait", 18, 235, 180, 105, sidebar);
        _opponentName = ShopText(sidebar, "Name", "", 0, 344, 216, 21);
        _shopStats = ShopText(sidebar, "Stats", "", 0, 376, 216, 14, "c3dfeb");
        var gear = ActionButton("Equipment", "Equipment", 16, 470, 74, 46, "194764", sidebar);
        gear.AddThemeFontSizeOverride("font_size", 12);
        gear.Pressed += OpenEquipment;
        var skills = ActionButton("ActiveSkills", "Skills", 94, 470, 50, 46, "294268", sidebar);
        skills.AddThemeFontSizeOverride("font_size", 12);
        skills.TooltipText = "Active and Passive Skills";
        skills.Pressed += OpenActiveSkills;
        var menu = ActionButton("Menu", "Menu", 148, 470, 52, 46, "194764", sidebar);
        menu.AddThemeFontSizeOverride("font_size", 12);
        menu.Pressed += OnBackPressed;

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

        var singles = ShopPanel("Singles", 429, 150, 512, 184, "0b192cf5", "416782");
        for (int i = 0; i < _offerSlots.Length; i++)
            _offerSlots[i] = CreateOffer(singles, i);

        var blessing = ShopPanel("Blessing", 235, 340, 261, 185, "0b192cf5", "c79552");
        ShopText(blessing, "Title", "BLESSING", 0, 5, 261, 14, "ffda85");
        _blessingPrice = ShopText(blessing, "Price", "", 0, 23, 261, 14, "ffda85");
        _buyBlessing = ActionButton("Buy", "", 16, 45, 92, 126, "684521", blessing);
        ShopText(_buyBlessing, "Icon", "♛", 0, 17, 92, 36, "ffda85");
        CardLabel(_buyBlessing, "Name", 65, 49, 14);
        var effect = ShopText(blessing, "Effect", "", 116, 49, 137, 14, "ffffff");
        effect.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        effect.VerticalAlignment = VerticalAlignment.Center;
        effect.Size = new Vector2(137, 74);
        var buy = ActionButton("Purchase", "Buy", 16, 152, 92, 27, "115367", blessing);
        buy.Hide();
        _buyBlessing.Pressed += () => SelectShelfCard(_buyBlessing, _blessingPrice, buy);
        buy.Pressed += () =>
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
        _blessingPrice.Text = active ? "Active for this run" : $"{_challenge.ShopPrice(info.Price)} coins";
        _blessingPrice.Modulate = active ? new Color("8dffdd") : Colors.White;
        _buyBlessing.GetNode<Label>("Name").Text = info.Name;
        _buyBlessing.GetNode<Label>("Name").Hide();
        _buyBlessing.GetNode<Label>("Icon").Hide();
        ArtifactCardFace.SetBlessingPreview(_buyBlessing, _challenge.WorldBlessing);
        var shelf = _buyBlessing.GetParent<Panel>();
        shelf.GetNode<Label>("Effect").Text = info.Effect;
        var buy = shelf.GetNode<Button>("Purchase");
        buy.Text = active ? "Active" : "Buy";
        _buyBlessing.Disabled = active;
        buy.Disabled = active || _challenge.Coins < _challenge.ShopPrice(info.Price);
        _buyBlessing.TooltipText = active ? "Already active" :
            buy.Disabled ? "Not enough coins" : $"Buy {info.Name} for this run";
        _buyBlessing.TooltipText = $"{info.Name}\n{CardRarityCatalog.Label(CardRarityCatalog.Info(_challenge.WorldBlessing))}\n{info.Effect}\n{_buyBlessing.TooltipText}";
    }

    private Label CardLabel(Control face, string key, int y, int height, int fontSize)
    {
        var label = ShopText(face, key, "", 3, y, 86, fontSize);
        label.Size = new Vector2(86, height);
        label.VerticalAlignment = VerticalAlignment.Center;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.ClipText = true;
        label.MaxLinesVisible = height / (fontSize + 3);
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return label;
    }

    private Control CreateOffer(Control parent, int index)
    {
        var slot = Place(new Control(), $"Offer{index + 1}", 0, 0, 232, 182, parent);
        ShopText(slot, "Price", "", 0, 0, 232, 15, "ffda85");
        var face = Place(new Panel(), "Face", 0, 22, 92, 126, slot);
        CardLabel(face, "Kind", 3, 29, 10).AddThemeColorOverride("font_color", new Color("ffda85"));
        CardLabel(face, "Name", 32, 34, 13);
        CardLabel(face, "Effect", 66, 56, 11);
        var buy = ActionButton("Buy", "Buy", 0, 151, 90, 31, "115367", slot);
        var apply = ActionButton("Apply", "Buy & Use", 98, 151, 134, 31, "087759", slot);
        EnableShopSelection(face, () =>
        {
            var offer = _challenge.CurrentShop.Offers[index];
            if (!offer.Sold) ToggleShopCard(face, offer.Consumable.HasValue ? [buy, apply] : [buy]);
        });
        void Purchase(bool immediate)
        {
            if (_state != ChallengeState.Shopping) return;
            var offer = _challenge.CurrentShop.Offers[index];
            if (offer.Sold) return;
            if (immediate && offer.Consumable is Consumable choice && choice.RequiresChoice())
            {
                ShowSpellChoice(choice, null);
                return;
            }
            if (immediate && offer.Consumable is Consumable spell && spell.IsEssenceSpell())
            {
                ShowEssenceTargets(spell, null);
                return;
            }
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
        slot.Position = new Vector2(compact ? 8 + index * 168 : 15 + index * 250, 0);
        slot.Size = new Vector2(width, 182);
        face.Position = new Vector2((width - HandCardSize.X) / 2, 27);
        face.Size = HandCardSize;
        slot.GetNode<Label>("Price").Size = new Vector2(width, 0);
        SetPlayingCardPreview(face, offer.Playing, Vector2.Zero, 1f);
        ArtifactCardFace.SetPreview(face, offer.Artifact, offer.Artifact.HasValue ? _challenge.ProgressOf(offer.Artifact.Value) : null, offer.Finish);
        if (face.GetNodeOrNull<ArtifactCardFace>("ArtifactArtFace") is ArtifactCardFace illustrated)
            illustrated.Modulate = offer.Sold ? new Color("87909d") : Colors.White;
        var consumableFace = ArtifactCardFace.SetConsumablePreview(face, offer.Consumable,
            offer.Consumable is Consumable itemPreview ? _challenge.ConsumableDescription(itemPreview) : null);
        if (consumableFace != null) consumableFace.Modulate = offer.Sold ? new Color("87909d") : Colors.White;
        var magicFace = ArtifactCardFace.SetMagicPreview(face, offer.Magic);
        if (magicFace != null) magicFace.Modulate = offer.Sold ? new Color("87909d") : Colors.White;
        foreach (var key in new[] { "Kind", "Name", "Effect" })
            face.GetNode<Label>(key).Visible = offer.Playing == null && !offer.Artifact.HasValue && consumableFace == null && magicFace == null;
        var description = face.GetNode<Label>("Effect");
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
            price = _challenge.CardPrice(PlayingCard.Price);
            apply.Hide();
            buy.Size = new Vector2(width, 31);
            buy.Text = "Buy & Add to Deck";
            buy.Disabled = _challenge.Coins < price;
            buy.TooltipText = buy.Disabled ? "Not enough coins" : "Add one copy for the rest of this run";
        }
        else if (offer.Magic is ForbiddenMagic magic)
        {
            var info = magic.Info();
            (kind, name, effect, color, price) = ($"{info.Symbol} Magic", magic.DisplayName(),
                info.Effect, "321018", _challenge.CardPrice(MagicCatalog.Price));
            apply.Hide();
            buy.Size = new Vector2(width, 31);
            buy.Text = "Buy & Cast";
            buy.Disabled = !_challenge.CanBuyMagic(magic);
            buy.TooltipText = _challenge.MagicBlock(magic) ??
                (buy.Disabled ? "Not enough coins" : "Apply immediately for the rest of this run.");
            buy.TooltipText = $"{magic.DisplayName()}\n{info.Effect}\n{buy.TooltipText}";
        }
        else if (offer.Artifact is Artifact artifact)
        {
            var info = artifact.Info();
            (kind, name, effect, color, price) = ("ARTIFACT", $"{info.Symbol}  {info.Name}", info.Effect, info.Color, _challenge.CardPrice(info.Price));
            apply.Hide();
            buy.Size = new Vector2(width, 31);
            buy.Disabled = !_challenge.CanBuy(artifact);
            buy.TooltipText = _challenge.Artifacts.Count >= _challenge.ArtifactSlots &&
                offer.Finish != ArtifactEssence.Abyssal ? "No free Artifact slots" :
                _challenge.Coins < price ? "Not enough coins" : $"Buy {info.Name}";
        }
        else
        {
            var item = offer.Consumable.Value;
            bool spell = item.IsSpell();
            kind = spell ? "SPELL" : "CONSTELLATION";
            color = spell ? "155461" : "14543e";
            name = item.DisplayName();
            effect = _challenge.ConsumableDescription(item);
            price = _challenge.CardPrice(item.Info().Price);
            apply.Show();
            buy.Size = new Vector2(compact ? 53 : 90, 31);
            apply.Position = new Vector2(compact ? 59 : 98, 151);
            apply.Size = new Vector2(compact ? 101 : 134, 31);
            string block = _challenge.PurchaseBlock(item, false);
            buy.Disabled = block != null;
            buy.TooltipText = block ?? "Store for later";
            block = _challenge.PurchaseBlock(item, true);
            apply.Disabled = block != null;
            apply.TooltipText = block ?? effect;
            if (block == null && item.IsEconomy() && !(_challenge.BlessingPurchased && _challenge.WorldBlessing == Blessing.EternalFortune))
                apply.TooltipText += $"\nBalance after purchase and use: {ScoreMath.ClampCoins((long)_challenge.Coins - price + _challenge.CoinGain(item, purchasing: true) + _challenge.MerchantCoins())} coins";
        }
        string essence = offer.EssenceName();
        var priceLabel = slot.GetNode<Label>("Price");
        priceLabel.Text = offer.Sold ? "Acquired" : $"{price} coins" + (essence == "" ? "" : $" · {essence}");
        priceLabel.AddThemeFontSizeOverride("font_size", compact && essence != "" ? 13 : 15);
        face.AddThemeStyleboxOverride("panel", CardStyle(offer.Sold ? "233747" : color));
        face.GetNode<Label>("Kind").Text = kind;
        var title = face.GetNode<Label>("Name");
        bool compactTitle = offer.Artifact?.UsesCompactTitle() == true;
        title.Text = compactTitle ? offer.Artifact.Value.Info().Name.Replace("Treasure Chest", "Treasure\nChest") : name;
        title.AddThemeFontSizeOverride("font_size", compactTitle || offer.Magic.HasValue ? 11 : 13);
        title.Position = new Vector2(3, offer.Magic.HasValue ? 23 : 32);
        title.Size = new Vector2(86, offer.Magic.HasValue ? 43 : 34);
        if (offer.Magic.HasValue) title.Text = name.Replace(" ", "\n");
        description.AddThemeConstantOverride("line_spacing", offer.Magic.HasValue ? 0 : 3);
        description.AddThemeFontSizeOverride("font_size", offer.Magic.HasValue ? 10 : 11);
        description.MaxLinesVisible = offer.Magic.HasValue ? 4 : 3;
        if (offer.Artifact == Artifact.ForbiddenKnowledge) title.Text = "Forbidden\nKnowledge";
        if (offer.Artifact == Artifact.HourglassOfEternity) title.Text = "Hourglass\nof Eternity";
        if (offer.Artifact == Artifact.PhilosophersStone) title.Text = "Philosopher's\nStone";
        description.Text = offer.Consumable is Consumable star && !star.IsSpell()
            ? effect.Split('\n')[0]
            : effect.Replace("\n", " ");
        face.TooltipText = $"{name}\n{effect}";
        if (CardRarityCatalog.Info(offer) is CardRarityInfo rarity)
            face.TooltipText += "\n" + CardRarityCatalog.Label(rarity);
        if (offer.Magic is ForbiddenMagic forbidden && !offer.Sold && _challenge.MagicBlock(forbidden) is string magicBlock)
            face.TooltipText += "\n" + magicBlock;
        if (_challenge.ArtifactStatus(offer.Artifact, offer.Sold ? 0 : price) is string status)
            face.TooltipText += "\n" + status;
        if (essence != "") face.TooltipText += "\n" + offer.EssenceDetail();
        buy.Hide();
        apply.Hide();
    }

    private void ShowShop()
    {
        ClearShopSelection();
        _state = ChallengeState.Shopping;
        SyncEquipment();
        if (ShowChameleonChoice()) return;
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
        _shopScreen.GetNode<Label>("RerollHint").Text = _challenge.LastPurchaseFree ? "Free purchase!" : "Individual cards only";
        _balance.Text = $"{_challenge.Coins} coins";
        _shopScreen.GetNode<Label>("DeckSize").Text = $"Deck   {_challenge.DeckSize} cards";
        var next = _challenge.NextOpponent;
        int nextBattle = _challenge.Number + 1;
        _shopScreen.GetNode<Label>("Sidebar/Progress").Text =
            $"{_challenge.WorldDisplay(Campaign.WorldNumber(nextBattle))} · Battle {Campaign.BattleInWorld(nextBattle)}/{Campaign.BattlesPerWorld} · {next.Category}";
        _nextBattle.Text = _challenge.IsWorldBoss ? "Next World" : "Next Battle";
        _opponentName.Text = next.Name;
        _nextPortrait.Texture = EnemyPortrait(nextBattle);
        _nextPortrait.TooltipText = $"{next.Name} · {next.Health} HP\n{next.Description}";
        _shopStats.Text = $"{_challenge.PlaysAgainst(next)} plays   ·   {next.DiscardLimit(_challenge.DiscardsAgainst(next))} discards\n{_challenge.HandLimit} cards in hand";
        if (_challenge.MagicBonus != 0 || _challenge.MagicMultiplier != 0)
            _shopStats.Text += $"\n+{_challenge.MagicBonus} bonus   ·   +{_challenge.MagicMultiplier} mult";
        if (_challenge.LastEssenceCast != null) _shopStats.Text += $"\n{_challenge.LastEssenceCast}";
        _reroll.Text = $"Reroll  ·  {_challenge.EffectiveRerollPrice} coins";
        _reroll.Disabled = _challenge.Coins < _challenge.EffectiveRerollPrice;
        _reroll.TooltipText = _reroll.Disabled ? "Not enough coins" :
            "Replace individual cards. Base cost increases by 1 per reroll and resets at the next shop.";
        for (int i = 0; i < _offerSlots.Length; i++) RefreshOffer(i);
        _nextBattle.GrabFocus(hideFocus: true);
    }
}
