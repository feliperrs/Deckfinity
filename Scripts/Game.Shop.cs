using Godot;

public partial class Game
{
    private Control _shopScreen;
    private Button _nextBattle;
    private TextureRect _nextPortrait;
    private Label _balance, _opponentName, _shopStats;
    private Button _reroll;
    private readonly Control[] _offerSlots = new Control[Shop.SlotCount];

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
        ShopText(blessing, "Title", "BLESSING   ·   PREVIEW", 0, 8, 261, 14, "ffda85");
        var seal = Place(new Panel(), "Seal", 21, 43, 219, 116, blessing);
        seal.AddThemeStyleboxOverride("panel", CardStyle("483423"));
        ShopText(seal, "Icon", "♛", 0, 5, 219, 40, "ffda85");
        ShopText(seal, "Label", "One per world", 0, 70, 219, 17);

        var packs = ShopPanel("Packs", 510, 340, 431, 185, "0b192cf5", "416782");
        ShopText(packs, "Title", "PACKS   ·   PREVIEW", 0, 8, 431, 14, "93e9dc");
        AddPackPreview(packs, 28, "Artifact", "624197", "✧");
        AddPackPreview(packs, 230, "Spell", "126061", "☽");
    }

    private Control CreateOffer(Control parent, int index)
    {
        var slot = Place(new Control(), $"Offer{index + 1}", 15 + index * 250, 8, 232, 158, parent);
        ShopText(slot, "Price", "", 0, 0, 232, 16, "ffda85");
        var face = Place(new Panel(), "Face", 0, 26, 232, 91, slot);
        ShopText(face, "Kind", "", 0, 4, 232, 12, "ffda85");
        ShopText(face, "Name", "", 0, 21, 232, 19);
        ShopText(face, "Effect", "", 8, 49, 216, 13, "ffffff");
        var buy = ActionButton("Buy", "Buy", 0, 124, 90, 31, "115367", slot);
        var apply = ActionButton("Apply", "Buy & Use", 98, 124, 134, 31, "087759", slot);
        void Purchase(bool immediate)
        {
            if (_state != ChallengeState.Shopping) return;
            var offer = _challenge.CurrentShop.Offers[index];
            if (offer.Sold) return;
            bool purchased = offer.Artifact is Artifact artifact
                ? !immediate && _challenge.TryBuy(artifact)
                : _challenge.TryBuy(offer.Consumable.Value, immediate);
            if (purchased) ShowShop();
        }
        buy.Pressed += () => Purchase(false);
        apply.Pressed += () => Purchase(true);
        return slot;
    }

    private void RefreshOffer(int index)
    {
        var slot = _offerSlots[index];
        var offer = _challenge.CurrentShop.Offers[index];
        var face = slot.GetNode<Panel>("Face");
        var buy = slot.GetNode<Button>("Buy");
        var apply = slot.GetNode<Button>("Apply");
        string kind, name, effect, color;
        int price;
        if (offer.Artifact is Artifact artifact)
        {
            var info = artifact.Info();
            (kind, name, effect, color, price) = ("ARTIFACT", $"{info.Symbol}  {info.Name}", info.Effect, info.Color, info.Price);
            apply.Hide();
            buy.Size = new Vector2(232, 31);
            buy.Disabled = !_challenge.CanBuy(artifact);
            buy.TooltipText = _challenge.Artifacts.Count >= ArtifactCatalog.Capacity ? "No free Artifact slots" :
                _challenge.Coins < price ? "Not enough coins" : $"Buy {info.Name}";
        }
        else
        {
            var item = offer.Consumable.Value;
            bool spell = item is Consumable.Rose or Consumable.Orbit;
            kind = spell ? "SPELL" : "CONSTELLATION";
            color = spell ? "155461" : "493676";
            name = item.ToString();
            effect = item.Info().Description;
            price = item.Info().Price;
            apply.Show();
            buy.Size = new Vector2(90, 31);
            string block = _challenge.PurchaseBlock(item, false);
            buy.Disabled = block != null;
            buy.TooltipText = block ?? "Store for later";
            block = _challenge.PurchaseBlock(item, true);
            apply.Disabled = block != null;
            apply.TooltipText = block ?? effect;
        }
        slot.GetNode<Label>("Price").Text = offer.Sold ? "Purchased" : $"{price} coins";
        face.AddThemeStyleboxOverride("panel", CardStyle(offer.Sold ? "233747" : color));
        face.GetNode<Label>("Kind").Text = kind;
        face.GetNode<Label>("Name").Text = name;
        face.GetNode<Label>("Effect").Text = effect;
        buy.Visible = !offer.Sold;
        if (offer.Sold) apply.Hide();
    }

    private void AddPackPreview(Control parent, int x, string title, string color, string symbol)
    {
        ShopText(parent, title + "Price", "4 coins", x, 30, 173, 16, "ffda85");
        var wrapper = Place(new Panel(), title, x, 57, 173, 112, parent);
        wrapper.AddThemeStyleboxOverride("panel", CardStyle(color));
        wrapper.Draw += () =>
        {
            var foil = new Color("ffe6af");
            foreach (int y in new[] { 3, 101 })
                for (int i = 5; i < 170; i += 4)
                    wrapper.DrawRect(new Rect2(i, y, 2, 8), foil);
            wrapper.DrawRect(new Rect2(6, 14, 161, 84), foil, false);
        };
        ShopText(wrapper, "Symbol", symbol, 0, 14, 173, 32, "ffda85");
        ShopText(wrapper, "Title", $"Basic {title} Pack", 0, 63, 173, 16);
    }

    private void ShowShop()
    {
        _state = ChallengeState.Shopping;
        SetScreen(false, false);
        RefreshArtifacts();
        RefreshConsumables();
        _balance.Text = $"{_challenge.Coins} coins";
        var next = _challenge.NextOpponent;
        _opponentName.Text = next.Name;
        float width = _enemies.GetWidth() / (float)_challenge.Count;
        _nextPortrait.Texture = new AtlasTexture { Atlas = _enemies,
            Region = new Rect2(_challenge.Number * width, 0, width, _enemies.GetHeight()) };
        _shopStats.Text = $"{_challenge.MaxPlays} plays   ·   {next.DiscardLimit(_challenge.MaxDiscards)} discards\n{_challenge.HandSize} cards in hand";
        _reroll.Text = $"Reroll  ·  {_challenge.RerollPrice} coins";
        _reroll.Disabled = _challenge.Coins < _challenge.RerollPrice;
        _reroll.TooltipText = _reroll.Disabled ? "Not enough coins" : "Replace both individual cards. The next reroll costs 1 more coin.";
        for (int i = 0; i < _offerSlots.Length; i++) RefreshOffer(i);
        _nextBattle.GrabFocus(hideFocus: true);
    }
}
