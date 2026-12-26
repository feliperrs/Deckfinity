using Godot;
using System.Linq;

public partial class Game
{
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

    private void SetScreen(bool playing)
    {
        _runSummary.Hide();
        _battle.Visible = playing;
        _shopScreen.Visible = _state == ChallengeState.Shopping;
        _mapScreen.Visible = _state == ChallengeState.Map;
        _packScreen.Hide();
    }

    private void SetupVictory()
    {
        _coinDetailsDialog = new AcceptDialog { Title = "Battle Rewards" };
        _coinDetails = new RichTextLabel { CustomMinimumSize = new Vector2(430, 230), ScrollActive = true };
        _coinDetailsDialog.AddChild(_coinDetails);
        AddChild(_coinDetailsDialog);
        _experienceDialog = new AcceptDialog { Title = "Victory Experience" };
        _experienceDetails = new RichTextLabel
        {
            CustomMinimumSize = new Vector2(760, 340),
            ScrollActive = true, FitContent = false
        };
        _experienceDialog.AddChild(_experienceDetails);
        AddChild(_experienceDialog);
    }

    private void ShowVictory()
    {
        var reward = _challenge.Reward;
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
        _experienceReceipt = null;
        _stoneExperienceReceipt = null;
        _deckExperienceReceipt = null;
        _cardExperienceReceipt = null;
        _artifactExperienceReceipt = null;
        _playerExperienceReceipt = null;
        _activeSkillPointEarned = false;
        _passiveSkillPointEarned = false;
        EnsureEquipmentExperience();
        string loot = $"{CollectEquipmentDrop()}  ·  {CollectStoneDrop()}";
        string gift = reward.Legacy is Artifact legacy ? $"Divine Legacy: +1 {legacy.Info().Name}" :
            reward.Gift is Consumable consumable ? $"{_challenge.WorldBlessing.Info().Name}: +1 {consumable.DisplayName()}" : "";
        string wisdom = reward.WisdomCard is Consumable card
            ? $"Wisdom: +{reward.WisdomGranted} {card.DisplayName()}" +
                (reward.WisdomGranted < reward.WisdomTotal ? $" · {reward.WisdomTotal - reward.WisdomGranted} lost (full)" : "")
            : "";
        _coinDetails.Text += $"\nCoin balance   {_challenge.Coins}\n\n" +
            string.Join("\n", new[] { loot, gift, wisdom }.Where(line => line.Length > 0));
        ShowRunSummary(won: true);
    }

    private bool EnsureEquipmentExperience()
    {
        if (_experienceReceipt == null || _stoneExperienceReceipt == null || _deckExperienceReceipt == null || _cardExperienceReceipt == null || _artifactExperienceReceipt == null || _playerExperienceReceipt == null)
            (_experienceReceipt, _stoneExperienceReceipt, _deckExperienceReceipt, _cardExperienceReceipt, _artifactExperienceReceipt, _playerExperienceReceipt, _activeSkillPointEarned, _passiveSkillPointEarned) = CollectProgressionExperience();
        if (_experienceReceipt == null || _stoneExperienceReceipt == null || _deckExperienceReceipt == null || _cardExperienceReceipt == null || _artifactExperienceReceipt == null || _playerExperienceReceipt == null)
        {
            return false;
        }

        RecordVictoryExperience();
        return true;
    }

    private void ShowEquipmentExperience()
    {
        if (!EnsureEquipmentExperience())
        {
            _summaryStatus.Text = "Could not save progression. Try XP Details again.";
            return;
        }
        if (_runSummary.Visible) ShowRunSummary(won: true);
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
