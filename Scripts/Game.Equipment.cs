using Godot;
using System;

public partial class Game
{
    private EquipmentInventoryView _equipmentView;

    private (EquipmentExperienceReceipt Equipment, StoneExperienceReceipt Stones, DeckExperienceReceipt Deck, CardExperienceReceipt Cards, ArtifactExperienceReceipt Artifacts, PlayerExperienceReceipt Player, bool SkillPoint, bool PassivePoint) CollectProgressionExperience()
    {
        var (experience, stoneExperience, deckExperience, cardExperience, artifactExperience, playerExperience) = _challenge.CalculateVictoryExperience();
        var receiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:equipment-xp");
        var stoneReceiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:stone-xp");
        var deckReceiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:deck-xp");
        var cardReceiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:card-xp");
        var artifactReceiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:artifact-xp");
        var skillReceiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:active-skill-point");
        var passiveReceiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:passive-skill-point");
        var playerReceiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:player-xp");
        try
        {
            bool recordChanged = false;
            EquipmentStore.Update(inventory =>
            {
                bool equipmentChanged = inventory.TryAwardExperience(receiptId, _challenge.Equipment, experience);
                bool stonesChanged = inventory.TryAwardStoneExperience(stoneReceiptId, _challenge.Equipment, stoneExperience);
                bool deckChanged = inventory.TryAwardDeckExperience(deckReceiptId, _challenge.ActiveDeck.Kind, deckExperience);
                bool cardsChanged = inventory.TryAwardCardExperience(cardReceiptId, _challenge.ScoredCardIdentities, cardExperience,
                    _challenge.PlayedCardIdentities);
                bool artifactsChanged = inventory.TryAwardArtifactExperience(artifactReceiptId, _challenge.VictoryArtifacts, artifactExperience);
                bool skillChanged = inventory.TryAwardActiveSkillPoint(skillReceiptId, _challenge.Opponent.Category);
                bool passiveChanged = inventory.TryAwardPassiveSkillPoint(passiveReceiptId, _challenge.Opponent.Category);
                bool playerChanged = inventory.TryAwardPlayerExperience(playerReceiptId, playerExperience);
                bool deckVictoryChanged = inventory.RecordDeckUnlockVictory(playerReceiptId, _challenge.RunId, _challenge.Opponent.Category, _challenge.Number == Campaign.BattleCount);
                bool difficultyChanged = _challenge.Number == Campaign.BattleCount &&
                    inventory.TryRecordDifficultyCompletion(_challenge.RunId, _challenge.Difficulty);
                recordChanged = _challenge.IsEndless && inventory.TryRecordEndlessVictory(
                    _challenge.ActiveDeck.Kind, _challenge.Difficulty, _challenge.Number, _challenge.CampaignSeed.Value, _challenge.GeneratorVersion);
                bool unlockChanged = inventory.RefreshDeckUnlocks();
                return equipmentChanged || stonesChanged || deckChanged || cardsChanged || artifactsChanged || skillChanged || passiveChanged || playerChanged || deckVictoryChanged || difficultyChanged || recordChanged || unlockChanged;
            }, out var inventory);
            if (recordChanged) _summaryRecordRun = _challenge.RunId;
            inventory.ExperienceClaims.TryGetValue(receiptId, out var equipmentReceipt);
            inventory.StoneExperienceClaims.TryGetValue(stoneReceiptId, out var stonesReceipt);
            inventory.DeckExperienceClaims.TryGetValue(deckReceiptId, out var deckReceipt);
            inventory.CardExperienceClaims.TryGetValue(cardReceiptId, out var cardReceipt);
            inventory.ArtifactExperienceClaims.TryGetValue(artifactReceiptId, out var artifactReceipt);
            inventory.PlayerExperienceClaims.TryGetValue(playerReceiptId, out var playerReceipt);
            return (equipmentReceipt, stonesReceipt, deckReceipt, cardReceipt, artifactReceipt, playerReceipt, inventory.PlayerSkills.BossClaims.Contains(skillReceiptId),
                inventory.PlayerPassives.EncounterClaims.Contains(passiveReceiptId));
        }
        catch (Exception error)
        {
            GD.PushError($"Could not save progression experience: {error.Message}");
            return (null, null, null, null, null, null, false, false);
        }
    }

    private void SyncEquipment()
    {
        try
        {
            var inventory = EquipmentStore.Load();
            _challenge.SetEquipment(inventory.Snapshot());
            _challenge.SetDeckProgress(inventory.DeckAt(_challenge.ActiveDeck.Kind));
            _challenge.SetCardProgress(inventory.Cards);
            _challenge.SetArtifactProgress(inventory.ArtifactLevels);
            _challenge.SetMagicProgress(inventory.MagicCardLevels);
            _challenge.SetPassiveSkills(inventory.PlayerPassives.Ranks);
            _challenge.SetPlayerProgress(inventory.Player);
        }
        catch (Exception error)
        {
            GD.PushError($"Could not load equipment: {error.Message}");
        }
    }

    private string CollectEquipmentDrop()
    {
        var item = EquipmentCatalog.RollDrop(_challenge.RunId, _challenge.Number, _challenge.Opponent.Category, _challenge.Difficulty);
        if (item == null) return "Gear: none";
        try
        {
            bool granted = EquipmentStore.Update(inventory => inventory.TryGrant(item), out var inventory);
            if (inventory.Claimed.Contains(item.Id) && _challenge.Statistics?.ClaimFact(item.Id) == true)
            {
                _challenge.CountStat("Equipment", StatisticsIdentity.Equipment(item), "Battle drops");
                _challenge.CountStat("Equipment instances", StatisticsIdentity.EquipmentInstance(item.Kind, item.Rarity, item.Id), "Battle drops");
            }
            return granted || inventory.Claimed.Contains(item.Id)
                ? $"Gear: {EquipmentCatalog.Name(item)}"
                : $"Gear inventory full: {EquipmentCatalog.Name(item)}";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            return "Gear save failed · open inventory to retry";
        }
    }

    private string CollectStoneDrop()
    {
        var stone = StoneCatalog.RollDrop(_challenge.RunId, _challenge.Number, _challenge.Opponent.Category, _challenge.Difficulty);
        if (stone == null) return "Stone: none";
        try
        {
            bool granted = EquipmentStore.Update(inventory => inventory.TryGrantStone(stone), out var inventory);
            if (inventory.ClaimedStones.Contains(stone.Id) && _challenge.Statistics?.ClaimFact(stone.Id) == true)
            {
                _challenge.CountStat("Stones", stone.Kind, "Battle drops");
                _challenge.CountStat("Stone instances", StatisticsIdentity.StoneInstance(stone.Kind, stone.Id), "Battle drops");
            }
            return granted || inventory.ClaimedStones.Contains(stone.Id)
                ? $"Stone: {stone.Kind}"
                : $"Stone inventory full: {stone.Kind}";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            return "Stone save failed · open inventory to retry";
        }
    }

    private void OpenEquipment()
    {
        if (_equipmentView != null || _state is not (ChallengeState.Shopping or ChallengeState.ChallengeCleared or ChallengeState.Victory))
            return;
        if (_state == ChallengeState.Shopping && _challenge.CurrentShop.Opening != null) return;
        ClearShopSelection();
        EquipmentItem offer = _state == ChallengeState.Shopping
            ? EquipmentCatalog.ShopOffer(_challenge.RunId, _challenge.Number)
            : null;
        _equipmentView = new EquipmentInventoryView
        {
            Offer = offer,
            StoneOffer = _state == ChallengeState.Shopping ? StoneCatalog.ShopOffer(_challenge.RunId, _challenge.Number) : null,
            CustomMinimumSize = new Vector2(960, 540)
        };
        _equipmentView.Closed += CloseEquipment;
        _layout.Hide();
        AddChild(_equipmentView);
    }

    private void CloseEquipment()
    {
        _equipmentView.Hide();
        _equipmentView.QueueFree();
        _equipmentView = null;
        _layout.Show();
        if (_state == ChallengeState.Shopping)
            ShowShop();
        else
            ShowVictory();
    }
}
