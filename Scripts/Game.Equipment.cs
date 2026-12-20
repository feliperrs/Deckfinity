using Godot;
using System;

public partial class Game
{
    private EquipmentInventoryView _equipmentView;

    private EquipmentExperienceReceipt CollectEquipmentExperience()
    {
        int experience = EquipmentProgression.VictoryExperience(_challenge.WorldNumber, _challenge.Opponent.Category);
        if (_challenge.Equipment.Entries.Count == 0)
            return new EquipmentExperienceReceipt(experience, new());

        var receiptId = EquipmentCatalog.StableId($"{_challenge.RunId:N}:{_challenge.Number}:equipment-xp");
        try
        {
            EquipmentStore.Update(inventory => inventory.TryAwardExperience(receiptId, _challenge.Equipment, experience),
                out var inventory);
            return inventory.ExperienceClaims.TryGetValue(receiptId, out var receipt) ? receipt : null;
        }
        catch (Exception error)
        {
            GD.PushError($"Could not save equipment experience: {error.Message}");
            return null;
        }
    }

    private void SyncEquipment()
    {
        try
        {
            _challenge.SetEquipment(EquipmentStore.Load().Snapshot());
        }
        catch (Exception error)
        {
            GD.PushError($"Could not load equipment: {error.Message}");
        }
    }

    private string CollectEquipmentDrop()
    {
        var item = EquipmentCatalog.RollDrop(_challenge.RunId, _challenge.Number, _challenge.Opponent.Category);
        if (item == null) return "Gear: none";
        try
        {
            bool granted = EquipmentStore.Update(inventory => inventory.TryGrant(item), out var inventory);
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
        var stone = StoneCatalog.RollDrop(_challenge.RunId, _challenge.Number, _challenge.Opponent.Category);
        if (stone == null) return "Stone: none";
        try
        {
            bool granted = EquipmentStore.Update(inventory => inventory.TryGrantStone(stone), out var inventory);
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
        _payout?.Kill();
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
            ShowVictory(false);
    }
}
