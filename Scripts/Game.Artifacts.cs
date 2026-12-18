using Godot;
using System.Collections.Generic;

public partial class Game
{
    private readonly List<ArtifactSlot> _artifactSlots = new();
    private Label _shopCount, _battleCount;
    private ConfirmationDialog _sellDialog;
    private Artifact _pendingSale;

    private void SetupArtifacts()
    {
        _sellDialog = new ConfirmationDialog { Title = "Sell Artifact", OkButtonText = "Sell" };
        AddChild(_sellDialog);
        _sellDialog.Confirmed += () =>
        {
            if (CanManageInventory() && _challenge.TrySell(_pendingSale))
                RefreshInventoryScreen();
        };

        var shopRow = ShopPanel("Artifacts", 235, 14, 397, 124, "09182cbb", "47778a");
        _shopCount = ShopText(shopRow, "Count", "", 0, 6, 397);
        Box("Artifacts", 225, 81, 233, 102, "09182cbb", "47778a");
        var battleRow = _battle.GetNode<Panel>("Artifacts");
        _battleCount = ShopText(battleRow, "Count", "", 0, 5, 233, 14);
        for (int i = 0; i < ArtifactCatalog.Capacity + 1; i++)
        {
            AddSlot(shopRow, i, compact: false);
            AddSlot(battleRow, i, compact: true);
        }
    }

    private bool CanManageInventory() => !_animatingHand && _layout.Visible && _replacementPanel == null &&
        _state is ChallengeState.Shopping or ChallengeState.Playing;

    private void AddSlot(Control row, int index, bool compact)
    {
        var slot = new ArtifactSlot { Index = index, Compact = compact };
        if (compact)
            Place(slot, $"Slot{index + 1}", 9 + 44 * index, 31, 39, 61, row);
        else
            Place(slot, $"Slot{index + 1}", 11 + 77 * index, 33, 67, 81, row);
        _artifactSlots.Add(slot);
        slot.MoveItem = (from, to) =>
        {
            if (!CanManageInventory()) return;
            _challenge.MoveArtifact(from, to);
            RefreshInventoryScreen();
        };
        slot.Pressed += () =>
        {
            if (!CanManageInventory() || slot.Item is not Artifact item) return;
            _pendingSale = item;
            var info = item.Info();
            _sellDialog.DialogText = $"Sell {info.Name} for {info.Resale} coins?\nYou will lose its effect: {info.Effect}.";
            _sellDialog.PopupCentered();
        };
    }

    private void RefreshInventoryScreen()
    {
        if (_state == ChallengeState.Shopping) ShowShop();
        else
        {
            RefreshArtifacts();
            SetCaption("Coins", $"Coins   {_challenge.Coins}");
            UpdateSelection();
        }
    }

    private void RefreshArtifacts()
    {
        var items = _challenge.Artifacts;
        int capacity = _challenge.ArtifactSlots;
        _shopCount.Text = _battleCount.Text = $"Artifacts   {items.Count} / {capacity}";
        int width = 12 + 77 * capacity;
        _shopCount.GetParent<Panel>().Size = new Vector2(width, 124);
        _shopCount.Size = new Vector2(width, 0);
        foreach (var slot in _artifactSlots)
        {
            slot.Visible = slot.Index < capacity;
            if (!slot.Visible) continue;
            if (slot.Compact)
            {
                int step = 220 / capacity;
                slot.Position = new Vector2(9 + step * slot.Index, 31);
                slot.Size = new Vector2(step - 5, 61);
            }
            slot.Display(slot.Index < items.Count ? items[slot.Index] : null);
        }
    }
}
