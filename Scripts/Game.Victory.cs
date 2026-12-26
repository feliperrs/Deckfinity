using Godot;
using System;
using System.Linq;

public partial class Game
{
    private Control _victory;
    private ArtifactCardFace _legacyArt;
    private ArtifactCardFace _wisdomArt;
    private Button _next, _victoryMenu, _victoryGear;
    private Button _experienceButton;
    private AcceptDialog _experienceDialog, _coinDetailsDialog;
    private RichTextLabel _experienceDetails, _coinDetails;
    private EquipmentExperienceReceipt _experienceReceipt;
    private StoneExperienceReceipt _stoneExperienceReceipt;
    private DeckExperienceReceipt _deckExperienceReceipt;
    private CardExperienceReceipt _cardExperienceReceipt;
    private ArtifactExperienceReceipt _artifactExperienceReceipt;
    private PlayerExperienceReceipt _playerExperienceReceipt;
    private bool _activeSkillPointEarned;
    private bool _passiveSkillPointEarned;
    private Tween _payout;

    private void SetScreen(bool playing, bool won)
    {
        _battle.Visible = playing;
        _victory.Visible = won;
        _shopScreen.Visible = _state == ChallengeState.Shopping;
        _mapScreen.Visible = _state == ChallengeState.Map;
        _packScreen.Hide();
    }

    private void SetupVictory()
    {
        _victory = GetNode<Control>("Layout/Victory");
        Place(new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = new Color("72657d")
        }, "Arena", 0, 0, 960, 540, _victory);

        var panel = Place(new Panel(), "Panel", 238, 31, 484, 478, _victory);
        _legacyArt = Place(new ArtifactCardFace { Visible = false, MouseFilter = MouseFilterEnum.Ignore },
            "LegacyArtifactArt", 69, 177, 120, 160, _victory);
        _wisdomArt = Place(new ArtifactCardFace { Visible = false, MouseFilter = MouseFilterEnum.Ignore },
            "WisdomConstellationArt", 771, 177, 120, 160, _victory);
        var frame = CardStyle("0a1629f8");
        frame.SetBorderWidthAll(3);
        frame.BorderColor = new Color("efbf68");
        frame.ShadowSize = 10;
        panel.AddThemeStyleboxOverride("panel", frame);

        void Text(string name, string text, int y, int size, string color,
            HorizontalAlignment alignment = HorizontalAlignment.Center)
        {
            var label = Place(new Label { Text = text, HorizontalAlignment = alignment },
                name, 280, y, 400, 0, _victory);
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", new Color(color));
        }

        Text("Heading", "", 49, 36, "ffdc87");
        _victory.GetNode<Label>("Heading").AddThemeFontOverride("font", UiTypography.Display);
        Text("Opponent", "", 105, 17, "93e9dc");
        Text("Progress", "", 125, 14, "93e9dc");
        Place(new ColorRect { Color = new Color("35506a") }, "Divider", 280, 145, 400, 2, _victory);
        var strip = Place(new Panel(), "TotalStrip", 262, 164, 436, 66, _victory);
        strip.AddThemeStyleboxOverride("panel", CardStyle("15394a"));
        Text("TotalLabel", "Coins earned", 181, 19, "98f4d3", HorizontalAlignment.Left);
        Text("Earned", "", 175, 29, "ffda80", HorizontalAlignment.Right);
        Text("Balance", "", 238, 16, "fff2d2");
        _victory.GetNode<Label>("Earned").AddThemeFontOverride("font", UiTypography.Numbers);
        _victory.GetNode<Label>("Balance").AddThemeFontOverride("font", UiTypography.Numbers);
        Text("Gift", "", 304, 14, "ffda85");
        Text("Wisdom", "", 326, 14, "89d6ff");
        Text("Loot", "", 348, 14, "93e9dc");
        var loot = _victory.GetNode<Label>("Loot");
        loot.ClipText = true;
        loot.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        loot.MouseFilter = MouseFilterEnum.Pass;
        var coins = ActionButton("CoinDetails", "Coin Breakdown", 280, 270, 400, 28, "194764", _victory);
        coins.AddThemeFontSizeOverride("font_size", 14);
        _coinDetailsDialog = new AcceptDialog { Title = "Coin Breakdown" };
        _coinDetails = new RichTextLabel { CustomMinimumSize = new Vector2(430, 230), ScrollActive = true };
        _coinDetailsDialog.AddChild(_coinDetails);
        AddChild(_coinDetailsDialog);
        coins.Pressed += () => _coinDetailsDialog.PopupCentered();
        _experienceButton = ActionButton("Experience", "", 280, 380, 400, 44, "194764", _victory);
        _experienceButton.ClipText = true;
        _experienceButton.AddThemeFontSizeOverride("font_size", 14);
        _experienceButton.Pressed += ShowEquipmentExperience;
        _experienceDialog = new AcceptDialog { Title = "Victory Experience" };
        _experienceDetails = new RichTextLabel
        {
            CustomMinimumSize = new Vector2(760, 340),
            ScrollActive = true, FitContent = false
        };
        _experienceDialog.AddChild(_experienceDetails);
        AddChild(_experienceDialog);
        _victoryMenu = ActionButton("Menu", "Main Menu", 263, 451, 132, 50, "194764", _victory);
        _victoryGear = ActionButton("Gear", "Equipment", 403, 451, 132, 50, "194764", _victory);
        _next = ActionButton("Next", "Shop", 543, 451, 154, 50, "087759", _victory);
        _victoryMenu.Pressed += () =>
        {
            if (EnsureEquipmentExperience()) OnBackPressed();
        };
        _victoryGear.Pressed += OpenEquipment;
        _next.Pressed += () =>
        {
            if (!EnsureEquipmentExperience()) return;
            _payout?.Kill();
            OnResetPressed();
        };
    }

    private void ShowVictory(bool animate)
    {
        var reward = _challenge.Reward;
        _victory.GetNode<TextureRect>("Arena").Texture =
            BattleScenery.Find(BattleScenery.BiomeKey(_challenge.WorldName(_challenge.WorldNumber)));
        bool final = _state == ChallengeState.Victory;
        _next.Text = final ? "Play Again" : "Choose Path";
        _victoryMenu.Visible = final;
        _victoryGear.Position = new Vector2(final ? 403 : 300, 451);
        _next.Position = new Vector2(final ? 543 : 459, 451);
        _next.Size = new Vector2(final ? 154 : 238, 50);
        _next.GrabFocus(hideFocus: true);

        void Set(string name, string text) => _victory.GetNode<Label>(name).Text = text;
        Set("Heading", final ? "Campaign Victory!" : _challenge.IsWorldBoss ? "World Cleared!" : "Battle Won!");
        Set("Progress", $"{_challenge.WorldDisplay(_challenge.WorldNumber)} · Battle {_challenge.BattleInWorld}/{Campaign.BattlesPerWorld} · Difficulty {CampaignDifficulty.Name(_challenge.Difficulty)}");
        Set("Opponent", _challenge.PhoenixHeartUsed
            ? $"{_challenge.Opponent.Name}   ·   Phoenix Heart consumed"
            : $"Battle {_challenge.BattleDisplay}   ·   {_challenge.Opponent.Name} defeated");
        int playerSkillCoins = ScoreMath.ClampCoins((long)reward.ActiveSkillBonus + reward.PassiveSkillBonus);
        var payout = new (string Category, int Coins)[]
        {
            ("Base reward", reward.BaseReward), ("Unused plays", reward.PlaysBonus),
            ("Unused discards", reward.DiscardBonus), ("Golden cards", reward.GoldenBonus),
            ("Artifacts", reward.ArtifactBonus), ("Blessing", reward.BlessingBonus),
            ("Equipment", reward.EquipmentBonus), ("Deck skills", reward.DeckBonus),
            ("Player skills", playerSkillCoins), ("Greed", reward.GreedBonus),
            ("Event", reward.EventBonus), ("Difficulty", reward.DifficultyBonus), ("Endless", reward.EndlessBonus)
        };
        _coinDetails.Text = string.Join("\n", payout.Where(entry => entry.Coins > 0)
            .Select(entry => $"{entry.Category}   +{entry.Coins}")) + $"\n\nTotal   +{reward.Total}";
        Set("Gift", reward.Legacy is Artifact legacy ? $"Divine Legacy  +1 {legacy.Info().Name}" :
            reward.Gift is Consumable gift ? $"{_challenge.WorldBlessing.Info().Name}  +1 {gift.DisplayName()}" : "");
        _legacyArt.Visible = reward.Legacy.HasValue || reward.Gift.HasValue;
        if (reward.Legacy is Artifact received) _legacyArt.Display(received, _challenge.ProgressOf(received));
        else if (reward.Gift is Consumable receivedGift)
            _legacyArt.Display(receivedGift, _challenge.ConsumableDescription(receivedGift));
        _wisdomArt.Visible = reward.WisdomCard.HasValue && reward.WisdomGranted > 0;
        if (_wisdomArt.Visible)
            _wisdomArt.Display(reward.WisdomCard.Value, _challenge.ConsumableDescription(reward.WisdomCard.Value));
        Set("Wisdom", reward.WisdomCard is Consumable card
            ? $"Wisdom   ·   {card.DisplayName()}   +{reward.WisdomGranted}" +
                (reward.WisdomGranted < reward.WisdomTotal ? $"   ·   {reward.WisdomTotal - reward.WisdomGranted} lost (full)" : "")
            : "");
        _experienceReceipt = null;
        _stoneExperienceReceipt = null;
        _deckExperienceReceipt = null;
        _cardExperienceReceipt = null;
        _artifactExperienceReceipt = null;
        _playerExperienceReceipt = null;
        _activeSkillPointEarned = false;
        _passiveSkillPointEarned = false;
        if (EnsureEquipmentExperience() && final)
        {
            string cleared = $"Difficulty {CampaignDifficulty.Name(_challenge.Difficulty)} cleared";
            Set("Progress", _challenge.Difficulty < CampaignDifficulty.MaxLevel
                ? $"{cleared} | Difficulty {CampaignDifficulty.Name(_challenge.Difficulty + 1)} available"
                : cleared);
        }
        string lootText = $"{CollectEquipmentDrop()}  ·  {CollectStoneDrop()}";
        Set("Loot", lootText);
        _victory.GetNode<Label>("Loot").TooltipText = lootText;

        // AwardVictory already credited the wallet. Only animate the displayed numbers.
        int previous = _challenge.Coins - reward.Total;
        void Count(float value)
        {
            int earned = (int)Math.Clamp(Math.Round((double)value), 0, reward.Total);
            Set("Earned", $"+{earned}");
            Set("Balance", $"Coin balance    {ScoreMath.ClampCoins((long)previous + earned)}");
        }

        _payout?.Kill();
        if (animate && !_reducedEffects && reward.Total > 0)
        {
            Count(0);
            _payout = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            _payout.TweenMethod(Callable.From<float>(Count), 0f, (float)reward.Total, 0.55);
        }
        else Count(reward.Total);
    }

    private bool EnsureEquipmentExperience()
    {
        if (_experienceReceipt == null || _stoneExperienceReceipt == null || _deckExperienceReceipt == null || _cardExperienceReceipt == null || _artifactExperienceReceipt == null || _playerExperienceReceipt == null)
            (_experienceReceipt, _stoneExperienceReceipt, _deckExperienceReceipt, _cardExperienceReceipt, _artifactExperienceReceipt, _playerExperienceReceipt, _activeSkillPointEarned, _passiveSkillPointEarned) = CollectProgressionExperience();
        if (_experienceReceipt == null || _stoneExperienceReceipt == null || _deckExperienceReceipt == null || _cardExperienceReceipt == null || _artifactExperienceReceipt == null || _playerExperienceReceipt == null)
        {
            _experienceButton.Text = "XP save failed · click to retry";
            _experienceButton.TooltipText = "Retry saving progression experience.";
            return false;
        }

        int earned = _experienceReceipt.Gains.Count(gain => gain.AppliedExperience > 0);
        int leveled = _experienceReceipt.Gains.Count(gain => gain.LeveledUp);
        int stonesEarned = _stoneExperienceReceipt.Gains.Count(gain => gain.AppliedExperience > 0);
        int stonesLeveled = _stoneExperienceReceipt.Gains.Count(gain => gain.LeveledUp);
        int cardsEarned = _cardExperienceReceipt.Gains.Count(gain => gain.AppliedExperience > 0);
        int cardsLeveled = _cardExperienceReceipt.Gains.Count(gain => gain.After.Level > gain.Before.Level);
        int artifactsEarned = _artifactExperienceReceipt.Gains.Count(gain => gain.AppliedExperience > 0);
        int artifactsLeveled = _artifactExperienceReceipt.Gains.Count(gain => gain.After.Level > gain.Before.Level);
        int activePoints = (_activeSkillPointEarned ? 1 : 0) + _playerExperienceReceipt.PointsGained;
        int passivePoints = (_passiveSkillPointEarned ? 1 : 0) + _playerExperienceReceipt.PointsGained;
        string points = (activePoints > 0 ? $" · +{activePoints} Active SP" : "") + (passivePoints > 0 ? $" · +{passivePoints} Passive SP" : "");
        _experienceButton.Text = $"Player +{_playerExperienceReceipt.AppliedExperience} XP · Lv.{_playerExperienceReceipt.After.Level}" +
            (points.Length > 0 ? points : $" · Deck +{_deckExperienceReceipt.AppliedExperience} XP · Details");
        _experienceButton.TooltipText = $"Artifacts: {artifactsEarned} gained XP ({artifactsLeveled} ↑) · Cards: {cardsEarned} ({cardsLeveled} ↑) · Gear: {earned} ({leveled} ↑) · Stones: {stonesEarned} ({stonesLeveled} ↑). Click for details.";
        RecordVictoryExperience();
        return true;
    }

    private void ShowEquipmentExperience()
    {
        if (!EnsureEquipmentExperience()) return;
        string equipment = _experienceReceipt.Gains.Count == 0
            ? "No owned equipment was used in this battle."
            : string.Join("\n", _experienceReceipt.Gains.Select(gain =>
            {
                string progress = gain.Level == EquipmentProgression.MaxLevel ? "Max level" :
                    $"{gain.Experience}/{EquipmentProgression.RequiredExperience(gain.Level)} XP";
                return $"{EquipmentCatalog.SlotName(gain.Slot)} · {gain.Name} P{gain.Prestige}: " +
                    $"Lv. {gain.PreviousLevel} → {gain.Level} (+{gain.AppliedExperience} XP) · {progress}";
            }));
        string stones = _stoneExperienceReceipt.Gains.Count == 0
            ? "No owned socketed stones were used in this battle."
            : string.Join("\n", _stoneExperienceReceipt.Gains.Select(gain =>
            {
                string progress = gain.Level == StoneProgression.MaxLevel ? "Max level · prestige available" :
                    $"{gain.Experience}/{StoneProgression.RequiredExperience(gain.Level)} XP";
                return $"{EquipmentCatalog.SlotName(gain.Slot)} #{gain.SocketIndex + 1} · {gain.Kind} P{gain.Prestige}: " +
                    $"Lv. {gain.PreviousLevel} → {gain.Level} (+{gain.AppliedExperience} XP) · {progress}";
            }));
        var deck = _deckExperienceReceipt.After;
        string deckProgress = deck.Level == DeckProgression.MaxLevel ? "Max level" :
            $"{deck.Experience}/{DeckProgression.RequiredExperience(deck.Level)} XP";
        string cards = _cardExperienceReceipt.Gains.Count == 0 ? "No recorded played cards in this battle." :
            string.Join("\n", _cardExperienceReceipt.Gains.OrderBy(gain => gain.After.Identity.Suit).ThenBy(gain => gain.After.Identity.Rank).Select(gain =>
            {
                var card = gain.After;
                string progress = card.Level == CardProgression.MaxLevel ? "Max level" :
                    $"{card.Experience}/{CardProgression.RequiredExperience(card.Level)} XP";
                string eligibility = gain.PlayedOnly ? " · played (50%)" : " · scored (100%)";
                return $"{card.Identity.Name} P{card.Prestige} · Lv. {gain.Before.Level} → {card.Level} (+{gain.AppliedExperience} XP){eligibility} · {progress} · +{card.PointBonus} Card Points ({card.PermanentPointBonus} permanent)";
            }));
        string artifacts = _artifactExperienceReceipt.Gains.Count == 0 ? "No recorded equipped Artifacts at victory." :
            string.Join("\n", _artifactExperienceReceipt.Gains.Select(gain =>
            {
                var artifact = gain.After;
                string progress = artifact.Level == ArtifactProgression.MaxLevel ? "Max level" :
                    $"{artifact.Experience}/{ArtifactProgression.RequiredExperience(artifact.Level)} XP";
                return $"{artifact.Identity.Info().Name} P{artifact.Prestige} · Lv. {gain.Before.Level} → {artifact.Level} (+{gain.AppliedExperience} XP) · {progress} · {artifact.MultiplierDisplay} Mult ({artifact.PermanentMultiplierDisplay} permanent)";
            }));
        string playerPoints = (_activeSkillPointEarned ? "+1 permanent active skill point (boss victory)\n" : "") +
            (_passiveSkillPointEarned ? "+1 permanent passive skill point (elite or boss victory)\n" : "");
        var player = _playerExperienceReceipt.After;
        string playerProgress = player.Level == PlayerProgression.MaxLevel ? "Max level · prestige available" :
            $"{player.Experience}/{PlayerProgression.RequiredExperience(player.Level)} XP";
        if (_playerExperienceReceipt.PointsGained > 0) playerPoints += $"+{_playerExperienceReceipt.PointsGained} active and passive skill points from player levels (each tree)\n";
        string playerReward = $"PLAYER\nP{player.Prestige} · Lv. {_playerExperienceReceipt.Before.Level} → {player.Level} (+{_playerExperienceReceipt.AppliedExperience} XP) · {playerProgress}\n" +
            $"Score bonus: {player.ScoreBonusDisplay}\n{playerPoints}Active skill coins: +{_challenge.Reward.ActiveSkillBonus} · Passive skill coins: +{_challenge.Reward.PassiveSkillBonus}\n\n";
        _experienceDetails.Text = playerReward + $"DECK\n{deck.Name} P{deck.Prestige} · Lv. {_deckExperienceReceipt.Before.Level} → {deck.Level} (+{_deckExperienceReceipt.AppliedExperience} XP) · {deckProgress}\nScore bonus: {deck.ScoreBonusDisplay} · Available skill points: {deck.AvailableSkillPoints} · Invested: {deck.Skills.Spent}\n\nARTIFACTS\n{artifacts}\n\nCARDS\n{cards}\n\nEQUIPMENT\n{equipment}\n\nSTONES\n{stones}";
        _experienceDialog.PopupCentered();
    }
}
