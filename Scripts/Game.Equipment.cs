using Godot;
using System;

public partial class Game
{
    private EquipmentInventoryView _equipmentView;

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
        if (item == null) return "No equipment drop";
        try
        {
            bool granted = EquipmentStore.Update(inventory => inventory.TryGrant(item), out var inventory);
            return granted || inventory.Claimed.Contains(item.Id)
                ? $"Equipment earned · {EquipmentCatalog.Name(item)}"
                : $"Inventory full · {EquipmentCatalog.Name(item)}";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            return "Equipment save failed · open inventory to retry";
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
        _equipmentView = new EquipmentInventoryView { Offer = offer, CustomMinimumSize = new Vector2(960, 540) };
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
