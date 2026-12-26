using Godot;
using System;
using System.Linq;

public partial class EquipmentInventoryView
{
    private sealed record EquipmentSwap(EquipmentSlot Slot, EquipmentSlot? Source, EquipmentItem Outgoing, EquipmentItem Incoming,
        int OutgoingStones, int IncomingStones, EquipmentStats Before, EquipmentStats After);

    private Control _equipmentComparison;
    private Label _weaponLoadout, _swapTitle, _swapBefore, _swapAfter, _swapDamage, _swapResistance, _swapOther, _swapNote;
    private Button _confirmSwap, _swapDetails;
    private EquipmentSwap _completedSwap;
    private bool _showOrdinaryDetails;

    private void SetupEquipmentComparison()
    {
        _equipmentComparison = Place(new Control { Name = "EquipmentComparison", Visible = false }, 641, 71, 298, 347);
        _swapTitle = Text("", 2, 0, 294, 29, 20, "ffda85", _equipmentComparison);
        _swapTitle.Name = "SwapTitle";
        _swapTitle.AddThemeFontOverride("font", UiTypography.Display);
        PanelAt(2, 35, 142, 97, _equipmentComparison);
        PanelAt(151, 35, 145, 97, _equipmentComparison);
        Text("BEFORE", 10, 41, 126, 18, 11, "aebbc9", _equipmentComparison);
        Text("AFTER", 159, 41, 128, 18, 11, "aebbc9", _equipmentComparison);
        _swapBefore = Text("", 10, 61, 126, 66, 12, "e2edff", _equipmentComparison);
        _swapAfter = Text("", 159, 61, 128, 66, 12, "e2edff", _equipmentComparison);
        Text("Loadout changes", 3, 141, 292, 21, 14, "ffda85", _equipmentComparison);
        _swapDamage = Text("", 3, 166, 292, 20, 13, "a5e3bd", _equipmentComparison);
        _swapDamage.Name = "SwapDamage";
        _swapResistance = Text("", 3, 190, 292, 20, 13, "ffaba0", _equipmentComparison);
        _swapResistance.Name = "SwapResistance";
        _swapOther = Text("", 3, 214, 292, 38, 12, "c0d8e7", _equipmentComparison);
        _swapOther.MaxLinesVisible = 2;
        _swapOther.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _swapOther.MouseFilter = MouseFilterEnum.Pass;
        _swapNote = Text("", 3, 248, 292, 51, 12, "d4deea", _equipmentComparison);
        _swapNote.Name = "SwapNote";
        _confirmSwap = ButtonAt("Replace Shield", 2, 301, 142, 37, _equipmentComparison);
        _confirmSwap.Name = "ConfirmEquipmentSwap";
        _confirmSwap.Pressed += ConfirmEquipmentSwap;
        ButtonAt("Item Details", 151, 301, 145, 37, _equipmentComparison).Pressed += () =>
        {
            _showOrdinaryDetails = true;
            RenderDetails();
        };
        _swapDetails = ButtonAt("Compare", 643, 386, 142, 32);
        _swapDetails.Pressed += () =>
        {
            _showOrdinaryDetails = false;
            RenderDetails();
        };
    }

    private void ResetEquipmentComparison()
    {
        _completedSwap = null;
        _showOrdinaryDetails = false;
    }

    private EquipmentSwap PreviewEquipmentSwap(EquipmentInventory inventory, EquipmentItem item)
    {
        if (inventory == null || item == null || !EquipmentCatalog.Fits(item.Kind, _targetSlot)) return null;
        var source = inventory.SlotOf(item.Id);
        if (source == _targetSlot) return null;

        var outgoing = inventory.At(_targetSlot);
        var equipped = inventory.Snapshot();
        var sockets = inventory.SocketsFor(item.Id);
        var next = new EquipmentLoadout(equipped.Entries
            .Where(entry => entry.Slot != _targetSlot && entry.Item.Id != item.Id)
            .Append(new EquippedItem(_targetSlot, item, sockets)));
        return new EquipmentSwap(_targetSlot, source, outgoing, item,
            outgoing == null ? 0 : inventory.SocketsFor(outgoing.Id).Length, sockets.Length, equipped.Stats, next.Stats);
    }

    private void ConfirmEquipmentSwap()
    {
        var preview = PreviewEquipmentSwap(_inventory, SelectedItem);
        if (preview == null) return;
        string message = preview.Outgoing == null ? "Equipment equipped." :
            $"{EquipmentCatalog.Name(preview.Outgoing)} returned to inventory.";
        if (Change(inventory => PreviewEquipmentSwap(inventory, inventory.Find(preview.Incoming.Id)) == preview &&
            inventory.TryEquip(preview.Incoming.Id, preview.Slot), message))
        {
            _completedSwap = preview with { After = _inventory.Snapshot().Stats };
            RenderDetails();
        }
    }

    private void PreviewDestination(EquipmentSlot slot)
    {
        if (SelectedItem is not EquipmentItem item || !EquipmentCatalog.Fits(item.Kind, slot)) return;
        ResetEquipmentComparison();
        _targetSlot = slot;
        Refresh(revealSelected: true);
        if (_confirmSwap.IsVisibleInTree()) _confirmSwap.GrabFocus();
    }

    private void RenderEquipmentComparison(EquipmentItem item)
    {
        var preview = PreviewEquipmentSwap(_inventory, item);
        var completed = _completedSwap != null && item?.Id == _completedSwap.Incoming.Id &&
            _inventory.SlotOf(item.Id) == _completedSwap.Slot ? _completedSwap : null;
        var comparison = completed ?? preview;
        bool show = comparison != null && !_showOrdinaryDetails;
        _equipmentComparison.Visible = show;
        _swapDetails.Visible = comparison != null && !show;
        foreach (var detail in new Control[] { _name, _meta, _experience, _stats, _nextStats, _comparison, _equip, _unequip, _sell })
            detail.Visible = !show;
        _offHand.Visible = !show && item?.Kind == EquipmentKind.Weapon;
        _experienceBar.Visible = !show && item != null;
        _prestigeEquipment.Visible = !show;
        _prestigeEquipment.Position = new Vector2(_swapDetails.Visible ? 792 : 643, 386);
        _prestigeEquipment.Size = new Vector2(_swapDetails.Visible ? 145 : 294, 32);
        if (!show) return;

        string slotName = EquipmentCatalog.SlotName(comparison.Slot);
        bool dualBlades = comparison.Slot == EquipmentSlot.OffHand && comparison.Incoming.Kind == EquipmentKind.Weapon &&
            comparison.Source != EquipmentSlot.MainWeapon && _inventory.At(EquipmentSlot.MainWeapon) != null;
        _swapTitle.Text = completed == null ? $"Compare {slotName}" : dualBlades ? "Dual Weapons Equipped" : $"{slotName} Equipped";
        _swapTitle.AddThemeFontSizeOverride("font_size", 18);
        string Card(EquipmentItem gear, int stones) => gear == null ? "Empty slot" :
            $"{EquipmentCatalog.Name(gear)}\nLv.{gear.Level} · P{ProgressionUi.Compact(gear.Prestige)}\nStones {stones}/{StoneCatalog.UnlockedSockets(gear)}";
        _swapBefore.Text = Card(comparison.Outgoing, comparison.OutgoingStones);
        _swapAfter.Text = Card(comparison.Incoming, comparison.IncomingStones);
        _swapBefore.AddThemeColorOverride("font_color", new Color(comparison.Outgoing == null ? "aebbc9" : EquipmentCatalog.Color(comparison.Outgoing.Rarity)));
        _swapAfter.AddThemeColorOverride("font_color", new Color(EquipmentCatalog.Color(comparison.Incoming.Rarity)));
        _swapDamage.Text = $"Damage bonus  {Percent(comparison.Before.DamageBonus)} → {Percent(comparison.After.DamageBonus)}";
        _swapResistance.Text = $"Shield resistance  {Percent(comparison.Before.ShieldResistance)} → {Percent(comparison.After.ShieldResistance)}";
        _swapDamage.AddThemeColorOverride("font_color", ChangeColor(comparison.Before.DamageBonus, comparison.After.DamageBonus));
        _swapResistance.AddThemeColorOverride("font_color", ChangeColor(comparison.Before.ShieldResistance, comparison.After.ShieldResistance));
        bool showCombat = comparison.Slot is EquipmentSlot.MainWeapon or EquipmentSlot.OffHand ||
            comparison.Before.DamageBonus != comparison.After.DamageBonus ||
            comparison.Before.ShieldResistance != comparison.After.ShieldResistance;
        _swapDamage.Visible = _swapResistance.Visible = showCombat;
        _swapOther.Position = new Vector2(3, showCombat ? 214 : 166);
        _swapOther.MaxLinesVisible = showCombat ? 2 : 4;
        var otherBefore = comparison.Before with { DamageBonus = 0, ShieldResistance = 0 };
        var otherAfter = comparison.After with { DamageBonus = 0, ShieldResistance = 0 };
        _swapOther.Text = otherBefore == otherAfter
            ? (showCombat ? "Other equipment bonuses are unchanged." : "No change in equipment bonuses.")
            : DescribeStatChange(otherBefore, otherAfter);
        _swapOther.TooltipText = _swapOther.Text;
        string returns = comparison.Outgoing == null ? "" :
            completed == null ? $"{EquipmentCatalog.Name(comparison.Outgoing)} returns to inventory." :
            $"{EquipmentCatalog.Name(comparison.Outgoing)} is back in inventory.";
        string moved = comparison.Source is EquipmentSlot source ? $"{EquipmentCatalog.SlotName(source)} becomes empty." : "";
        string reduced = comparison.Slot == EquipmentSlot.OffHand && comparison.Incoming.Kind == EquipmentKind.Weapon
            ? "Off-hand weapon at half power." : "";
        _swapNote.Text = string.Join(" ", new[] { returns, moved, reduced }.Where(text => text.Length > 0));
        _confirmSwap.Text = comparison.Outgoing == null ? "Equip Item" : "Replace Item";
        _confirmSwap.Visible = completed == null;
    }

    private static string Percent(decimal value) => $"{value * 100:0.##}%";

    private static Color ChangeColor(decimal before, decimal after) =>
        new(after > before ? "a5e3bd" : after < before ? "ffaba0" : "c0d8e7");
}
