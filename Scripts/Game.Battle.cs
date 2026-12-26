using Godot;
using System.Linq;

public partial class Game
{
    private Control _battle, _cards;
    private Texture2D _enemies;
    private Texture2D _defaultArena;
    private TextureRect _arena;
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> EnemyPortraits = new();
    private ColorRect _health, _healthPreview;
    private TextureRect _enemyPortrait;
    private Control _activeBlessing;
    private Button _clearSelection, _sortRank, _sortSuit;
    private bool _sortBySuit;
    private const float HealthWidth = 208f, HealthLeft = 727f, HealthTop = 180f;
    private const float AttackCenterX = 467f, AttackCenterY = 262f;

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
        var panel = Place(new Panel { MouseFilter = MouseFilterEnum.Ignore }, name, x, y, w, h);
        var style = CardStyle(fill);
        style.SetBorderWidthAll(2);
        style.BorderColor = new Color(border);
        panel.AddThemeStyleboxOverride("panel", style);
    }

    private void Caption(string name, int x, int y, int width, int size, string text = "", string color = "fff1cd")
    {
        var label = Place(new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, ClipText = true },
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
        _arena = Place(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore }, "Arena", 0, 0, 960, 540);
        Place(new ColorRect { Color = new Color("0a1224a8"), MouseFilter = MouseFilterEnum.Ignore }, "ArenaTint", 0, 0, 960, 540);
        Box("Header", 8, 6, 944, 38, "101a2a", "8d7652");
        Caption("BattleNumber", 16, 7, 468, 14, "", "e8c787");
        Caption("RunDeck", 16, 25, 468, 11, "", "acbacb");
        foreach (var (key, x, title, color) in new[] { ("PlayCount", 489, "PLAYS", "8de3ed"),
            ("DiscardCount", 635, "DISCARDS", "f6a297"), ("Coins", 781, "COINS", "ffcf73") })
        {
            Box(key + "Panel", x, 9, key == "Coins" ? 164 : 140, 32, "202b3c", "435165");
            Caption(key + "Label", x + 2, 11, 72, 11, title, "a4b2c0");
            Caption(key, x + 72, 10, key == "Coins" ? 90 : 66, 19, "", color);
        }
        Box("Preview", 8, 198, 218, 169, "101b2d", "a68a57");
        Caption("Combination", 14, 204, 206, 17, "", "e9d29b");
        foreach (var (key, x, title, color) in new[] { ("CardPoints", 15, "POINTS", "77cced"),
            ("HandBonus", 83, "HAND", "d7b9f9"), ("Multiplier", 151, "MULT", "f6a880") })
        {
            Box(key + "Panel", x, 229, 67, 42, "253246", "4f6278");
            Caption(key + "Label", x, 230, 67, 10, title, "c7d2df");
            Caption(key, x + 1, 245, 65, 16, "—", color);
        }
        Caption("Breakdown", 14, 274, 206, 11, "", "aebdce");
        Caption("Score", 14, 290, 206, 13, "", "dce7f5");
        Caption("Damage", 14, 307, 206, 24, "", "ffce76");
        Caption("DamageState", 14, 341, 206, 12, "", "8fdfad");
        Box("Skills", 8, 372, 218, 115, "111d2f", "5a6b84");
        Caption("SkillTitle", 14, 374, 206, 11, "ACTIVE SKILLS", "b9c9dc");
        ActionButton("PokerHands", "Hands", 8, 497, 72, 35, "30445a").TooltipText = "Poker Hands (H)";
        var menu = ActionButton("Menu", "Menu", 84, 497, 68, 35, "30445a");
        menu.TooltipText = "Game menu (Esc)";
        menu.Pressed += OpenMenu;
        var reset = ActionButton("Reset", "Reset", 156, 497, 70, 35, "26354b");
        reset.TooltipText = "Reset Deck";
        reset.Pressed += OnResetPressed;

        _enemies = BattleTexture("Enemies");
        Box("EnemyPanel", 714, 50, 238, 266, "151e2f", "a88958");
        Caption("Enemy", 720, 56, 226, 18, "", "f3cf94");
        Caption("EnemyPhase", 720, 80, 226, 11, "", "edc6b3");
        _enemyPortrait = Place(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore },
            "EnemyPortrait", 760, 91, 146, 84);
        _activeBlessing = Place(new Control { Visible = false, MouseFilter = MouseFilterEnum.Stop },
            "ActiveBlessing", 881, 94, 60, 80);
        Box("Life", 724, 177, 214, 24, "311e2e", "9f6e65");
        _health = Place(new ColorRect { Color = new Color("b84762"), MouseFilter = MouseFilterEnum.Ignore },
            "Health", HealthLeft, HealthTop, HealthWidth, 18);
        _healthPreview = Place(new ColorRect { Color = new Color("ffcb70"), MouseFilter = MouseFilterEnum.Ignore },
            "HealthPreview", HealthLeft, HealthTop, 0, 18);
        Caption("HP", 724, 178, 214, 13);
        Box("Trait", 724, 208, 218, 55, "242033", "735b66");
        Caption("Passive", 730, 210, 206, 12, "", "f4d9cf");
        var passive = _battle.GetNode<Label>("Passive");
        passive.Size = new Vector2(206, 49);
        passive.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        passive.VerticalAlignment = VerticalAlignment.Center;
        Caption("BattleEffects", 722, 265, 222, 11, "", "adb8e5");
        Caption("Gear", 722, 285, 222, 11, "", "d0c1a3");
        _battle.GetNode<Label>("BattleEffects").MouseFilter = MouseFilterEnum.Stop;
        _battle.GetNode<Label>("Gear").MouseFilter = MouseFilterEnum.Stop;
        Box("AttackZone", 236, 198, 470, 122, "111d2eb8", "5e6375");
        Caption("AttackZoneTitle", 242, 201, 458, 11, "", "c2cbd7");
        _cards = Place(new Control { MouseFilter = MouseFilterEnum.Ignore }, "Hand", 236, 334, 604, 128);
        LoadCardArt();
        SetupDeckPile();
        Caption("DeckInfo", 850, 459, 100, 14);
        SetupCardTip();
        Caption("Selection", 236, 469, 604, 13, "", "b9c9d7");
        _playHandButton = ActionButton("PlayHandButton", "Play Hand", 236, 491, 164, 42, "236d63");
        _discardButton = ActionButton("DiscardButton", "Discard", 405, 491, 141, 42, "8b3d4d");
        _playHandButton.TooltipText = "Play selected cards (F)";
        _discardButton.TooltipText = "Discard selected cards (D)";
        _sortRank = ActionButton("SortRank", "Rank", 554, 491, 62, 42, "34465e");
        _sortSuit = ActionButton("SortSuit", "Suit", 620, 491, 62, 42, "34465e");
        _clearSelection = ActionButton("ClearSelection", "Clear", 687, 491, 75, 42, "34465e");
        _sortRank.TooltipText = "Sort by rank (R)";
        _sortSuit.TooltipText = "Sort by suit (S)";
        _clearSelection.TooltipText = "Clear selection (C)";
        _sortRank.Pressed += () => SortBattleHand(false);
        _sortSuit.Pressed += () => SortBattleHand(true);
        _clearSelection.Pressed += ClearBattleSelection;
        SetupActiveSkillButtons();
    }

    private void SetCaption(string name, string text) => _battle.GetNode<Label>(name).Text = text;

    private void UpdateHealth(Enemy enemy, System.Numerics.BigInteger remaining)
    {
        var hp = System.Numerics.BigInteger.Clamp(remaining, 0, enemy.Health);
        float ratio = (float)(hp * 10000 / enemy.Health) / 10000f;
        _health.Size = new Vector2(HealthWidth * ratio, 18);
        _healthPreview.Hide();
        var caption = _battle.GetNode<Label>("HP");
        caption.Text = $"{EndlessCampaign.DisplayNumber(hp)} / {EndlessCampaign.DisplayNumber(enemy.Health)} · {ratio:P0}";
        caption.TooltipText = $"{hp} / {enemy.Health} HP";
        caption.MouseFilter = MouseFilterEnum.Stop;
        string phase = EnemyPhase(enemy, hp);
        SetCaption("EnemyPhase", string.IsNullOrEmpty(phase) ? enemy.Category : $"{enemy.Category} · {phase}");
    }

    private static string EnemyPhase(Enemy enemy, System.Numerics.BigInteger hp) =>
        enemy.Ability switch
        {
            Passive.TriplePhase => hp * 4 > enemy.Health * 3 ? "Phase I" : hp * 4 > enemy.Health ? "Phase II" : "Phase III",
            Passive.VoidPhases => hp * 2 > enemy.Health ? "Phase I" : "Phase II",
            Passive.BloodFury => hp * 4 < enemy.Health ? "Fury active" : "Fury dormant",
            Passive.LastStandGuard => hp * 2 < enemy.Health ? "Last Stand active" : "Last Stand dormant",
            Passive.FortifiedCrown => hp * 2 > enemy.Health ? "Fortified" : "Crown weakened",
            _ => System.Text.RegularExpressions.Regex.Replace(enemy.Ability.ToString(), "(?<=[a-z])(?=[A-Z])", " ").Replace("None", "")
        };

    private void ShowHealthPreview(Enemy enemy, System.Numerics.BigInteger damage)
    {
        var hp = System.Numerics.BigInteger.Clamp(enemy.Health - _damageDealt, 0, enemy.Health);
        var after = System.Numerics.BigInteger.Max(0, hp - damage);
        float start = HealthWidth * (float)(after * 10000 / enemy.Health) / 10000f;
        _healthPreview.Position = new Vector2(HealthLeft + start, HealthTop);
        _healthPreview.Size = new Vector2(Mathf.Max(0, _health.Size.X - start), 18);
        _healthPreview.Visible = damage > 0 && !_animatingHand;
        _battle.GetNode<Label>("HP").TooltipText = $"{hp} / {enemy.Health} HP\nEstimated after attack: {after} HP";
    }

    internal static Texture2D EnemyPortrait(string modelName, int portrait, Texture2D atlas)
    {
        if (EnemyPortraits.TryGetValue(modelName, out var cached))
            return cached;

        if (modelName == "Skeleton King")
            return EnemyPortraits[modelName] = BattleTexture("SkeletonKing", mipmaps: true);

        using var stream = typeof(Game).Assembly.GetManifestResourceStream($"Deckfinity.Assets.Enemies.{modelName}.jpg");
        if (stream != null)
        {
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            using var image = new Image();
            if (image.LoadJpgFromBuffer(bytes) == Error.Ok)
            {
                image.GenerateMipmaps();
                return EnemyPortraits[modelName] = ImageTexture.CreateFromImage(image);
            }
        }

        float width = atlas.GetWidth() / (float)Campaign.PortraitCount;
        return new AtlasTexture { Atlas = atlas,
            Region = new Rect2(portrait * width, 0, width, atlas.GetHeight()) };
    }

    private Texture2D EnemyPortrait(int battleNumber)
    {
        var encounter = _challenge.EncounterAt(battleNumber);
        return EnemyPortrait(encounter.Opponent.ModelName ?? encounter.Opponent.Name, encounter.Portrait, _enemies);
    }

    private void RenderBattle(Enemy enemy, System.Numerics.BigInteger remaining)
    {
        RefreshArtifacts();
        SetCaption("BattleNumber", $"{_challenge.WorldDisplay(_challenge.WorldNumber)} · {_challenge.WorldName(_challenge.WorldNumber)} · Battle {_challenge.BattleInWorld}/{Campaign.BattlesPerWorld}");
        SetCaption("RunDeck", $"{DeckCatalog.Info(_challenge.ActiveDeck.Kind).Name} · {_challenge.Mode} · Difficulty {CampaignDifficulty.Name(_challenge.Difficulty)}");
        foreach (string key in new[] { "BattleNumber", "RunDeck", "Enemy" })
            _battle.GetNode<Label>(key).MouseFilter = MouseFilterEnum.Stop;
        _battle.GetNode<Label>("BattleNumber").TooltipText = _battle.GetNode<Label>("BattleNumber").Text;
        _battle.GetNode<Label>("RunDeck").TooltipText = DeckCatalog.Info(_challenge.ActiveDeck.Kind).Ability;
        SetCaption("PlayCount", $"{_playsRemaining}/{BattlePlayLimit}");
        SetCaption("DiscardCount", $"{_discardsRemaining}/{BattleDiscardLimit + _challenge.BattleSpells.Discards + _challenge.ActiveSkills.AddedDiscards}");
        _discardButton.Text = _challenge.FreeFirstDiscard || _challenge.ActiveSkills.FreeDiscardReady ? "Discard (Free)" : "Discard";
        UpdateBattleCoins(_challenge.Coins);
        SetCaption("Enemy", enemy.Name);
        _battle.GetNode<Label>("Enemy").TooltipText = enemy.Name;
        _enemyPortrait.Texture = EnemyPortrait(_challenge.Number);
        RenderBattleArena(enemy);
        AnimateBossEntrance(enemy);
        _battle.GetNode<Control>("Trait").Show();
        _battle.GetNode<Control>("Passive").Show();
        SetCaption("Passive", enemy.Description);
        SetCaption("AttackZoneTitle", "");
        _battle.GetNode<Label>("Passive").TooltipText = enemy.Description;
        _battle.GetNode<Label>("Passive").MouseFilter = MouseFilterEnum.Stop;
        RefreshBattleEffects();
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

    private static string CompactNumber(decimal value) => System.Math.Abs(value) < 100000m ? $"{value:0.##}" :
        EndlessCampaign.DisplayNumber(new System.Numerics.BigInteger(value));

    private void SetScoreComponent(string name, decimal value, string prefix = "")
    {
        var label = _battle.GetNode<Label>(name);
        label.Text = prefix + CompactNumber(value);
        label.TooltipText = prefix + value.ToString("0.####");
        label.MouseFilter = MouseFilterEnum.Stop;
    }

    private void UpdateBattleCoins(int coins)
    {
        SetCaption("Coins", EndlessCampaign.DisplayNumber(coins));
        var label = _battle.GetNode<Label>("Coins");
        label.TooltipText = $"{coins} coins";
        label.MouseFilter = MouseFilterEnum.Stop;
    }

    private void RenderBattleArena(Enemy enemy)
    {
        string biome = _challenge.WorldName(_challenge.WorldNumber);
        var scenery = BattleScenery.Find(BattleScenery.BiomeKey(biome));
        _arena.Texture = scenery ?? (_defaultArena ??= BattleTexture("Arena"));
        _arena.Modulate = scenery != null ? Colors.White : new Color("727f8d");
        _battle.GetNode<ColorRect>("ArenaTint").Color = scenery != null
            ? (enemy.Category == "Boss" ? new Color("21133320") : new Color("0a122426"))
            : BattleAtmosphere(enemy, biome);
        var attackPanel = _battle.GetNode<Panel>("AttackZone");
        if (attackPanel.GetThemeStylebox("panel") is StyleBoxFlat style)
            style.BgColor = new Color(scenery != null ? "111d2e60" : "111d2eb8");
    }

    private static Color BattleAtmosphere(Enemy enemy, string biome)
    {
        uint hue = 0;
        foreach (char letter in biome) hue = unchecked(hue * 31 + letter);
        var baseColor = Color.FromHsv((hue % 360) / 360f, 0.35f, 0.24f, 0.78f);
        return enemy.Category switch
        {
            "Boss" => baseColor.Lerp(new Color("722b44cc"), 0.64f),
            "Elite" => baseColor.Lerp(new Color("725430c7"), 0.35f),
            _ => baseColor
        };
    }

    private void RefreshBattleEffects()
    {
        var blessing = _challenge.BlessingPurchased ? _challenge.WorldBlessing.Info().Name : "No blessing";
        _activeBlessing.Visible = _challenge.BlessingPurchased;
        _enemyPortrait.Position = new Vector2(_activeBlessing.Visible ? 728 : 760, 91);
        _enemyPortrait.Size = new Vector2(_activeBlessing.Visible ? 142 : 146, 84);
        if (_activeBlessing.Visible)
        {
            ArtifactCardFace.SetBlessingPreview(_activeBlessing, _challenge.WorldBlessing);
            _activeBlessing.TooltipText = $"{blessing}\n{CardRarityCatalog.Label(CardRarityCatalog.Info(_challenge.WorldBlessing))}\n{_challenge.WorldBlessing.Info().Effect}";
        }
        var magic = _challenge.MagicBonus != 0 || _challenge.MagicMultiplier != 0;
        var bonus = _challenge.CurrentEventBonus;
        var spells = _challenge.BattleSpells;
        string effects = magic ? " · Magic" : "";
        if (bonus != default) effects += " · Event";
        if (spells.Points != 0 || spells.Mult != 0 || spells.Factor != 1 || spells.HandSize != 0 || spells.Plays != 0 || spells.Discards != 0)
            effects += " · Spell";
        SetCaption("BattleEffects", blessing + effects);
        _battle.GetNode<Label>("BattleEffects").TooltipText = $"Blessing: {blessing}\n" +
            (_challenge.BlessingPurchased ? _challenge.WorldBlessing.Info().Effect + "\n" : "") +
            $"Forbidden Magic: +{_challenge.MagicBonus} hand bonus · +{_challenge.MagicMultiplier} Mult\n" +
            $"Battle spells: +{spells.Points} points · +{spells.Mult} Mult · ×{spells.Factor}\n" +
            $"Event: +{bonus.Plays} plays · +{bonus.Discards} discards · +{bonus.HandSize} hand · +{bonus.DamagePercent}% damage · +{bonus.ExperiencePercent}% XP · +{bonus.CoinPercent}% coins";
        SetCaption("Gear", $"Equipment · {_challenge.Equipment.Entries.Count}/10");
        _battle.GetNode<Label>("Gear").TooltipText = EquipmentCatalog.Describe(_challenge.GearStats) + "\n" +
            string.Join("\n", _challenge.Equipment.Entries.Select(entry => $"{EquipmentCatalog.SlotName(entry.Slot)}: {EquipmentCatalog.Name(entry.Item)}"));
    }

    private void RenderPreview(ScorePreview preview, EnemyHit hit)
    {
        SetCaption("Combination", preview.Multiplier == 0 ? preview.Combination
            : $"{preview.Combination}  Lv.{_challenge.HandLevel(preview.Combination)}");
        SetScoreComponent("CardPoints", hit.CardPoints);
        SetScoreComponent("HandBonus", hit.HandBonus);
        SetScoreComponent("Multiplier", hit.Multiplier, "×");
        SetCaption("Breakdown", "Resolved components");
        _battle.GetNode<Label>("Breakdown").TooltipText = FormatEnemyBreakdown(hit);
        SetCaption("Score", $"Base Score   {EndlessCampaign.DisplayNumber(preview.TotalAmount)}");
        _battle.GetNode<Label>("Score").MouseFilter = MouseFilterEnum.Stop;
        _battle.GetNode<Label>("Score").TooltipText = $"Base Score: {preview.TotalAmount}";
        SetCaption("Damage", EndlessCampaign.DisplayNumber(hit.DamageAmount));
        _battle.GetNode<Label>("Damage").MouseFilter = MouseFilterEnum.Stop;
        _battle.GetNode<Label>("Damage").TooltipText = $"Estimated damage: {hit.DamageAmount}";
        bool random = _challenge.EffectCount(Artifact.ChaosOrb) > 0 || _challenge.EffectCount(Artifact.Repetition) > 0 ||
            _scoring.Any(card => card.Enhancements.Copies(Enhancement.Lucky) > 0);
        bool lethal = hit.DamageAmount >= _challenge.Opponent.Health - _damageDealt && hit.DamageAmount > 0;
        SetCaption("DamageState", _selectedCards.Count == 0 ? "Select cards to preview" :
            lethal ? random ? "POTENTIAL FINISH" : "LETHAL PREVIEW" : random && _scoring.Count > 0 ? "Before random effects" : "Estimated damage");
        _battle.GetNode<Label>("DamageState").AddThemeColorOverride("font_color", new Color(lethal ? "a2ed9e" : "aebdce"));
        ShowHealthPreview(_challenge.Opponent, hit.DamageAmount);
        RefreshBattleEffects();
    }
}
