using Godot;
using System.Linq;

public partial class Game
{
    private Control _battle, _cards;
    private Texture2D _enemies;
    private ColorRect _health;

    // Embedded textures also work on a fresh checkout before the editor imports assets.
    internal static Texture2D BattleTexture(string name, bool mipmaps = false)
    {
        using var stream = typeof(Game).Assembly.GetManifestResourceStream($"Deckfinity.Assets.Battle.{name}.png");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        using var image = new Image();
        image.LoadPngFromBuffer(bytes);
        if (mipmaps) image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private T Place<T>(T node, string name, float x, float y, float w, float h, Control parent = null) where T : Control
    {
        node.Name = name;
        node.Position = new Vector2(x, y);
        node.Size = new Vector2(w, h);
        (parent ?? _battle).AddChild(node);
        return node;
    }

    private void Box(string name, int x, int y, int w, int h, string fill, string border)
    {
        var panel = Place(new Panel(), name, x, y, w, h);
        var style = CardStyle(fill);
        style.SetBorderWidthAll(2);
        style.BorderColor = new Color(border);
        panel.AddThemeStyleboxOverride("panel", style);
    }

    private void Caption(string name, int x, int y, int width, int size, string text = "", string color = "fff1cd")
    {
        var label = Place(new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center },
            name, x, y, width, 0);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        label.AddThemeColorOverride("font_outline_color", new Color("070f21"));
        label.AddThemeConstantOverride("outline_size", 4);
    }

    private Button ActionButton(string name, string text, int x, int y, int w, int h, string color = "115367", Control parent = null)
    {
        var button = Place(new Button { Text = text }, name, x, y, w, h, parent);
        button.AddThemeFontSizeOverride("font_size", h >= 50 ? 21 : 16);
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled" })
        {
            var skin = CardStyle(color);
            skin.BgColor = state switch
            {
                "disabled" => new Color("233747"),
                "hover" => skin.BgColor.Lightened(0.15f),
                "pressed" => skin.BgColor.Darkened(0.2f),
                _ => skin.BgColor
            };
            skin.SetBorderWidthAll(2);
            skin.BorderColor = new Color(state == "disabled" ? "41606a" : "f2c065");
            skin.ShadowSize = 3;
            skin.ShadowOffset = new Vector2(0, 3);
            button.AddThemeStyleboxOverride(state, skin);
        }
        return button;
    }

    private void SetupBattle()
    {
        _battle = GetNode<Control>("Layout/Battle");
        Place(new TextureRect { Texture = BattleTexture("Arena"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize },
            "Arena", 214, 0, 746, 540);
        Box("Sidebar", 0, 0, 216, 540, "0b1529", "e9b658");
        Caption("Enemy", 0, 2, 216, 20, "", "ffda85");
        Box("Life", 12, 33, 192, 26, "231323", "ffcc77");
        _health = Place(new ColorRect { Color = new Color("d43c53") }, "Health", 15, 36, 186, 20);
        Caption("HP", 12, 35, 192, 15);
        Caption("BattleNumber", 0, 61, 216, 13);
        Box("Resources", 12, 85, 192, 100, "12253c", "345673");
        Caption("Plays", 14, 92, 90, 15, "Plays");
        Caption("Discards", 104, 92, 96, 15, "Discards");
        Caption("PlayCount", 14, 111, 90, 23, "", "63e9ff");
        Caption("DiscardCount", 104, 111, 96, 23, "", "ff9686");
        Caption("Coins", 0, 149, 216, 19, "", "ffce68");
        Box("Preview", 12, 196, 192, 167, "101f36", "258d91");
        Caption("Combination", 14, 207, 188, 19, "", "81ffcf");
        Caption("Breakdown", 14, 243, 188, 14);
        Caption("Score", 14, 270, 188, 17);
        Caption("Damage", 14, 304, 188, 24, "", "ffd466");
        ActionButton("PokerHands", "Poker Hands", 16, 379, 184, 42);
        ActionButton("Menu", "Menu (Esc)", 16, 430, 184, 42).Pressed += OpenMenu;
        ActionButton("Reset", "Reset Deck", 16, 481, 184, 40, "26354b").Pressed += OnResetPressed;

        _enemies = BattleTexture("Enemies");
        Box("Trait", 234, 246, 702, 42, "091832ec", "c29a5d");
        Caption("Passive", 244, 250, 682, 15);
        var passive = _battle.GetNode<Label>("Passive");
        passive.Size = new Vector2(682, 34);
        passive.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        passive.VerticalAlignment = VerticalAlignment.Center;
        _cards = Place(new Control(), "Hand", 228, 295, 614, 143);
        LoadCardArt();
        SetupDeckPile();
        Caption("DeckInfo", 849, 437, 100, 16);
        SetupCardTip();
        Caption("Selection", 228, 438, 614, 15);
        _playHandButton = ActionButton("PlayHandButton", "Play Hand", 336, 469, 190, 54, "087759");
        _discardButton = ActionButton("DiscardButton", "Discard", 544, 469, 190, 54, "b73642");
        SetupActiveSkillButtons();
    }

    private void SetCaption(string name, string text) => _battle.GetNode<Label>(name).Text = text;

    private void UpdateHealth(Enemy enemy, System.Numerics.BigInteger remaining)
    {
        var hp = System.Numerics.BigInteger.Clamp(remaining, 0, enemy.Health);
        float ratio = (float)(hp * 10000 / enemy.Health) / 10000f;
        _health.Size = new Vector2(186f * ratio, 20);
        var caption = _battle.GetNode<Label>("HP");
        caption.Text = $"{EndlessCampaign.DisplayNumber(hp)} / {EndlessCampaign.DisplayNumber(enemy.Health)} HP";
        caption.TooltipText = $"{hp} / {enemy.Health} HP";
    }

    private AtlasTexture EnemyPortrait(int battleNumber)
    {
        float width = _enemies.GetWidth() / (float)Campaign.PortraitCount;
        return new AtlasTexture { Atlas = _enemies,
            Region = new Rect2(_challenge.EncounterAt(battleNumber).Portrait * width, 0, width, _enemies.GetHeight()) };
    }

    private void RenderBattle(Enemy enemy, System.Numerics.BigInteger remaining)
    {
        RefreshArtifacts();
        SetCaption("BattleNumber", $"{_challenge.WorldDisplay(_challenge.WorldNumber)} · Battle {_challenge.BattleInWorld}/{Campaign.BattlesPerWorld} · {enemy.Category}");
        SetCaption("PlayCount", $"{_playsRemaining}/{BattlePlayLimit}");
        SetCaption("DiscardCount", $"{_discardsRemaining}/{BattleDiscardLimit + _challenge.BattleSpells.Discards + _challenge.ActiveSkills.AddedDiscards}");
        _discardButton.Text = _challenge.FreeFirstDiscard || _challenge.ActiveSkills.FreeDiscardReady ? "Discard (Free)" : "Discard";
        SetCaption("Coins", $"Coins   {_challenge.Coins}");
        SetCaption("Enemy", enemy.Name);
        _battle.GetNode<Control>("Trait").Show();
        _battle.GetNode<Control>("Passive").Show();
        SetCaption("Passive", enemy.Description);
        UpdateHealth(enemy, remaining);
        ShowPile(_deck.Cards.Count);
        _hoveredButton = null;
        _hoveredCard = null;
        foreach (Node old in _cards.GetChildren())
        {
            _cards.RemoveChild(old);
            old.QueueFree();
        }
        foreach (var card in _hand)
            AddPlayingCard(card);
        UpdateSelection();
        if (_state == ChallengeState.Playing)
            _cards.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled)?.GrabFocus(hideFocus: true);
    }

    private static string FormatEnemyBreakdown(EnemyHit hit) =>
        $"({hit.CardPoints:0.##} + {hit.HandBonus:0.##}) × {hit.Multiplier:0.####}";

    private void RenderPreview(ScorePreview preview, EnemyHit hit)
    {
        SetCaption("Combination", preview.Multiplier == 0 ? preview.Combination
            : $"{preview.Combination}  Lv.{_challenge.HandLevel(preview.Combination)}");
        SetCaption("Breakdown", FormatEnemyBreakdown(hit));
        SetCaption("Score", $"Base Score   {EndlessCampaign.DisplayNumber(preview.TotalAmount)}");
        SetCaption("Damage", $"Damage   {EndlessCampaign.DisplayNumber(hit.DamageAmount)}");

    }
}
