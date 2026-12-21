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
    private AcceptDialog _experienceDialog;
    private RichTextLabel _experienceDetails;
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
            Texture = _battle.GetNode<TextureRect>("Arena").Texture,
            TextureFilter = TextureFilterEnum.Nearest,
            Modulate = new Color("8793a9")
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
        Text("Opponent", "", 105, 17, "93e9dc");
        Text("Progress", "", 125, 14, "93e9dc");
        Place(new ColorRect { Color = new Color("35506a") }, "Divider", 280, 145, 400, 2, _victory);
        string[] keys = { "Base", "Plays", "Discards", "Artifacts", "Golden", "Blessing", "Equipment", "Deck", "ActiveSkill", "Greed", "Difficulty" };
        for (int i = 0; i < keys.Length; i++)
        {
            int y = 148 + i * 12;
            Text(keys[i], "", y, 12, "e2edff", HorizontalAlignment.Left);
            Text(keys[i] + "Value", "", y, 12, "ffda80", HorizontalAlignment.Right);
        }
        var strip = Place(new Panel(), "TotalStrip", 262, 287, 436, 58, _victory);
        strip.AddThemeStyleboxOverride("panel", CardStyle("15394a"));
        Text("TotalLabel", "Coins earned", 298, 23, "98f4d3", HorizontalAlignment.Left);
        Text("Earned", "", 294, 28, "ffda80", HorizontalAlignment.Right);
        Text("Balance", "", 347, 21, "fff2d2");
        Text("Wisdom", "", 373, 13, "89d6ff");
        Text("Gift", "", 389, 13, "ffda85");
        Text("Loot", "", 405, 13, "93e9dc");
        var loot = _victory.GetNode<Label>("Loot");
        loot.ClipText = true;
        loot.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        loot.MouseFilter = MouseFilterEnum.Pass;
        _experienceButton = ActionButton("Experience", "", 280, 425, 400, 23, "194764", _victory);
        _experienceButton.AddThemeFontSizeOverride("font_size", 12);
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
        Set("Base", "Base reward");
        int playRate = _challenge.CalculateReward(_challenge.Number, 1, 0).PlaysBonus;
        Set("Plays", $"Unused plays   ({_playsRemaining} × {playRate})");
        Set("Discards", $"Unused discards   ({_discardsRemaining} × {RewardCalculator.CoinsPerUnusedDiscard})");
        Set("Artifacts", "Artifact bonuses");
        _victory.GetNode<Label>("Artifacts").Visible = reward.ArtifactBonus > 0;
        _victory.GetNode<Label>("ArtifactsValue").Visible = reward.ArtifactBonus > 0;
        Set("Golden", $"Golden held   ({reward.GoldenBonus / RewardCalculator.CoinsPerGoldenCard} × {RewardCalculator.CoinsPerGoldenCard})");
        _victory.GetNode<Label>("Golden").Visible = reward.GoldenBonus > 0;
        _victory.GetNode<Label>("GoldenValue").Visible = reward.GoldenBonus > 0;
        Set("Blessing", _challenge.WorldBlessing.Info().Name);
        _victory.GetNode<Label>("Blessing").Visible = reward.BlessingBonus > 0;
        _victory.GetNode<Label>("BlessingValue").Visible = reward.BlessingBonus > 0;
        Set("Equipment", "Equipment bonuses");
        _victory.GetNode<Label>("Equipment").Visible = reward.EquipmentBonus > 0;
        _victory.GetNode<Label>("EquipmentValue").Visible = reward.EquipmentBonus > 0;
        Set("Deck", "Deck skill bonuses");
        _victory.GetNode<Label>("Deck").Visible = reward.DeckBonus > 0;
        _victory.GetNode<Label>("DeckValue").Visible = reward.DeckBonus > 0;
        Set("ActiveSkill", "Player skill bonuses");
        int playerSkillCoins = ScoreMath.ClampCoins((long)reward.ActiveSkillBonus + reward.PassiveSkillBonus);
        _victory.GetNode<Label>("ActiveSkill").Visible = playerSkillCoins > 0;
        _victory.GetNode<Label>("ActiveSkillValue").Visible = playerSkillCoins > 0;
        Set("Greed", "Greed   (×2)");
        _victory.GetNode<Label>("Greed").Visible = reward.GreedBonus > 0;
        _victory.GetNode<Label>("GreedValue").Visible = reward.GreedBonus > 0;
        int campaignBonus = ScoreMath.ClampCoins((long)reward.DifficultyBonus + reward.EndlessBonus + reward.EventBonus);
        Set("Difficulty", reward.EventBonus > 0 ? "Event / campaign bonuses" : _challenge.IsEndless ? "Difficulty / Endless bonuses" : $"Difficulty bonus (+{CampaignDifficulty.CoinPercent(_challenge.Difficulty)}%)");
        _victory.GetNode<Label>("Difficulty").TooltipText = $"Event: +{reward.EventBonus} | Difficulty: +{reward.DifficultyBonus} | Endless: +{reward.EndlessBonus}";
        _victory.GetNode<Label>("Difficulty").Visible = campaignBonus > 0;
        _victory.GetNode<Label>("DifficultyValue").Visible = campaignBonus > 0;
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
        Count(animate ? 0 : reward.Total);
        if (animate) _payout = CreateTween();
        int subtotal = 0;
        void Reveal(string name, int amount)
        {
            var label = _victory.GetNode<Label>(name + "Value");
            label.Text = $"+{amount}";
            label.Modulate = animate ? Colors.Transparent : Colors.White;
            if (!animate) return;
            _payout.TweenProperty(label, "modulate", Colors.White, 0.12);
            int next = ScoreMath.ClampCoins((long)subtotal + amount);
            _payout.TweenMethod(Callable.From<float>(Count), (float)subtotal, (float)next, 0.28);
            subtotal = next;
        }
        Reveal("Base", reward.BaseReward);
        Reveal("Plays", reward.PlaysBonus);
        Reveal("Discards", reward.DiscardBonus);
        if (reward.ArtifactBonus > 0) Reveal("Artifacts", reward.ArtifactBonus);
        if (reward.GoldenBonus > 0) Reveal("Golden", reward.GoldenBonus);
        if (reward.BlessingBonus > 0) Reveal("Blessing", reward.BlessingBonus);
        if (reward.EquipmentBonus > 0) Reveal("Equipment", reward.EquipmentBonus);
        if (reward.DeckBonus > 0) Reveal("Deck", reward.DeckBonus);
        if (playerSkillCoins > 0) Reveal("ActiveSkill", playerSkillCoins);
        if (reward.GreedBonus > 0) Reveal("Greed", reward.GreedBonus);
        if (campaignBonus > 0) Reveal("Difficulty", campaignBonus);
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
