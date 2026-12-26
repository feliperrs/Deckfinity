using Godot;
using System;
using System.Linq;

public partial class EquipmentInventoryView
{
    private sealed record StonePlacement(Guid EquipmentId, int Socket, EquipmentStone Before, EquipmentStone After,
        EquipmentStats BeforeStats, EquipmentStats AfterStats, int Credits, string BlockedReason, bool OffHand, decimal Mastery);

    private Control _stoneComparison;
    private Label _stoneComparisonTitle, _stoneComparisonContext, _stoneBeforeCard, _stoneAfterCard;
    private Label _stoneComparisonStats, _stoneComparisonPrice, _stoneComparisonNote;
    private Button _confirmStonePlacement, _showStoneComparison, _stoneDetailsButton;
    private bool _showStoneDetails;
    private StonePlacement _completedStonePlacement;

    private void SetupStoneComparison()
    {
        _stoneComparison = Place(new Control { Name = "StoneComparison", Visible = false }, 641, 72, 298, 316, _stoneScreen);
        _stoneComparisonTitle = Text("", 2, 0, 294, 25, 19, "ffda85", _stoneComparison);
        _stoneComparisonTitle.Name = "StoneComparisonTitle";
        _stoneComparisonTitle.AddThemeFontOverride("font", UiTypography.Display);
        _stoneComparisonContext = Text("", 2, 27, 294, 21, 12, "b6c6d8", _stoneComparison);
        _stoneComparisonContext.MouseFilter = MouseFilterEnum.Pass;
        PanelAt(2, 57, 142, 76, _stoneComparison);
        PanelAt(151, 57, 145, 76, _stoneComparison);
        Text("BEFORE", 11, 62, 122, 16, 10, "aebbc9", _stoneComparison);
        Text("AFTER", 161, 62, 124, 16, 10, "aebbc9", _stoneComparison);
        _stoneBeforeCard = Text("", 11, 81, 122, 46, 15, "aebbc9", _stoneComparison);
        _stoneAfterCard = Text("", 161, 81, 124, 46, 15, "aebbc9", _stoneComparison);
        _stoneComparisonStats = Text("", 2, 143, 294, 49, 14, "e2edff", _stoneComparison);
        _stoneComparisonStats.Name = "StoneComparisonStats";
        _stoneComparisonPrice = Text("", 2, 200, 294, 40, 13, "ffda85", _stoneComparison);
        _stoneComparisonPrice.Name = "StoneComparisonPrice";
        _stoneComparisonNote = Text("", 2, 244, 294, 34, 12, "b6c6d8", _stoneComparison);
        _stoneComparisonNote.Name = "StoneComparisonNote";
        _confirmStonePlacement = ButtonAt("Replace Stone", 2, 282, 142, 32, _stoneComparison);
        _confirmStonePlacement.Name = "ConfirmStonePlacement";
        _confirmStonePlacement.Pressed += ApplyStoneSelection;
        _stoneDetailsButton = ButtonAt("Stone Details", 151, 282, 145, 32, _stoneComparison);
        _stoneDetailsButton.Pressed += () =>
        {
            _showStoneDetails = true;
            RenderStoneDetails();
        };
        _showStoneComparison = ButtonAt("Compare", 643, 312, 142, 34, _stoneScreen);
        _showStoneComparison.Pressed += () =>
        {
            _showStoneDetails = false;
            RenderStoneDetails();
        };
    }

    private void ResetStoneComparison()
    {
        _completedStonePlacement = null;
        _showStoneDetails = false;
    }

    private StonePlacement PreviewStonePlacement(EquipmentInventory inventory)
    {
        var equipment = inventory?.Find(_stoneEquipmentId);
        var stone = inventory?.FindStone(_selectedStoneId);
        if (equipment == null || stone == null || inventory.AttachmentOf(stone.Id) != null) return null;
        var sockets = inventory.SocketsFor(equipment.Id);
        var before = sockets.FirstOrDefault(socket => socket.Index == _socketIndex)?.Stone;
        bool offHand = equipment.Kind == EquipmentKind.Weapon && inventory.SlotOf(equipment.Id) == EquipmentSlot.OffHand;
        decimal mastery = EquipmentSkillTree.StoneFactor(equipment);
        string blocked = _socketIndex >= StoneCatalog.UnlockedSockets(equipment) ? "This equipment has no unlocked socket here." :
            !StoneCatalog.Fits(stone.Kind, equipment.Kind) ? "This stone does not fit the selected equipment." :
            sockets.Any(socket => socket.Index != _socketIndex && socket.Stone.Kind == stone.Kind) ? "This stone type is already on the equipment." :
            inventory.Credits < StoneCatalog.SocketPrice ? "Insufficient Equipment Credits." : "";
        return new StonePlacement(equipment.Id, _socketIndex, before, stone,
            before == null ? default : StoneCatalog.Stats(before, offHand, mastery),
            StoneCatalog.Stats(stone, offHand, mastery), inventory.Credits, blocked, offHand, mastery);
    }

    private void ApplyStoneSelection()
    {
        var preview = PreviewStonePlacement(_inventory);
        if (preview == null || preview.BlockedReason.Length != 0) return;
        if (Change(inventory => PreviewStonePlacement(inventory) == preview &&
            inventory.TrySocketStone(preview.EquipmentId, preview.Socket, preview.After.Id), ""))
        {
            _completedStonePlacement = preview;
            _selectedStoneId = preview.After.Id;
            RenderStoneDetails();
            _stoneDetailsButton.GrabFocus();
        }
    }

    private void RenderStoneComparison()
    {
        var preview = PreviewStonePlacement(_inventory);
        var completed = _completedStonePlacement;
        if (completed != null && (completed.EquipmentId != _stoneEquipmentId || completed.Socket != _socketIndex ||
            completed.After.Id != _selectedStoneId ||
            !_inventory.SocketsFor(_stoneEquipmentId).Any(socket => socket.Index == _socketIndex && socket.Stone == completed.After)))
            completed = null;
        var comparison = completed ?? preview;
        bool show = comparison != null && !_showStoneDetails;
        _stoneComparison.Visible = show;
        _showStoneComparison.Visible = comparison != null && !show;
        bool xpVisible = _stoneXpBar.Visible;
        foreach (var detail in new Control[] { _stoneName, _stoneMeta, _stoneXp, _stoneStats, _stoneNext,
            _stoneLocation, _stoneTarget, _prestigeStone, _removeStone, _sellStone })
            detail.Visible = !show;
        _stoneXpBar.Visible = !show && xpVisible;
        if (!show) return;

        bool replacing = comparison.Before != null;
        _stoneComparisonTitle.Text = completed == null
            ? (replacing ? "Compare Stones" : "Insert Stone")
            : (replacing ? "Stone Replaced" : "Stone Socketed");
        _stoneComparisonContext.Text = comparison.OffHand
            ? $"Off-hand · Half power · Mastery ×{comparison.Mastery:0.##}"
            : $"Socket {comparison.Socket + 1}";
        _stoneComparisonContext.TooltipText = $"Stone Mastery potency multiplier: ×{comparison.Mastery:0.##}";
        string Card(EquipmentStone stone) => $"◆ {stone.Kind}\nLv.{stone.Level} · P{ProgressionUi.Compact(stone.Prestige)}";
        _stoneBeforeCard.Text = replacing ? Card(comparison.Before) : "Empty socket";
        _stoneAfterCard.Text = Card(comparison.After);
        _stoneBeforeCard.AddThemeColorOverride("font_color", new Color(replacing ? StoneCatalog.Color(comparison.Before.Kind) : "aebbc9"));
        _stoneAfterCard.AddThemeColorOverride("font_color", new Color(StoneCatalog.Color(comparison.After.Kind)));
        bool canApply = comparison.BlockedReason.Length == 0;
        _stoneComparisonStats.Text = canApply ? DescribeStatChange(comparison.BeforeStats, comparison.AfterStats) : "Socket action unavailable";
        int balance = comparison.Credits - StoneCatalog.SocketPrice;
        _stoneComparisonPrice.Text = canApply
            ? $"Cost  {StoneCatalog.SocketPrice} Equipment Credits\nBalance  {comparison.Credits} → {balance}"
            : $"Cost  {StoneCatalog.SocketPrice} Equipment Credits\nAvailable  {comparison.Credits}";
        _stoneComparisonNote.Text = !canApply ? comparison.BlockedReason :
            replacing ? (completed == null ? $"{comparison.Before.Kind} returns to inventory." : $"{comparison.Before.Kind} is back in inventory.") :
            completed == null ? $"Fills socket {comparison.Socket + 1}." : $"Socket {comparison.Socket + 1} now holds {comparison.After.Kind}.";
        _confirmStonePlacement.Text = replacing ? "Replace Stone" : "Insert Stone";
        _confirmStonePlacement.Visible = completed == null;
        _confirmStonePlacement.Disabled = !canApply;
    }
}
