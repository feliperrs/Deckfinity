using Godot;
using System.Collections.Generic;

public partial class Game
{
    private readonly List<ArtifactSlot> _artifactSlots = new();
    private Label _shopCount, _battleCount;
    private ConfirmationDialog _sellDialog;
    private int _pendingSale;

    private void SetupArtifacts()
    {
        _sellDialog = new ConfirmationDialog { Title = "Sell Artifact", OkButtonText = "Sell" };
        AddChild(_sellDialog);
        _sellDialog.Confirmed += () =>
        {
            if (!CanManageInventory() || SaleBlocked(_pendingSale)) return;
            int plays = _challenge.PlayLimit, discards = BattleDiscardLimit;
            if (_challenge.TrySellAt(_pendingSale)) RefreshArtifactLimits(plays, discards);
        };

        var shopRow = ShopPanel("Artifacts", 235, 6, 474, 140, "09182cbb", "47778a");
        _shopCount = ShopText(shopRow, "Count", "", 0, 5, 474);
        Box("Artifacts", 8, 50, 442, 140, "111d2fec", "a88958");
        var battleRow = _battle.GetNode<Panel>("Artifacts");
        _battleCount = ShopText(battleRow, "Count", "", 0, 5, 442);
    }

    private void EnsureArtifactSlots(int capacity)
    {
        for (int i = _artifactSlots.Count / 2; i < capacity; i++)
        {
            AddSlot(_shopCount.GetParent<Panel>(), i);
            AddSlot(_battleCount.GetParent<Panel>(), i);
        }
    }

    private bool CanManageInventory() => !_animatingHand && _layout.Visible && _replacementPanel == null &&
        _state is ChallengeState.Shopping or ChallengeState.Playing;

    private bool SaleBlocked(int index) => _state == ChallengeState.Playing &&
        _playsRemaining + _challenge.PlaysAfterSale(index) <= _challenge.PlayLimit;

    private int BattleDiscardLimit => _challenge.Opponent.DiscardLimit(_challenge.DiscardLimit);

    private void RefreshArtifactLimits(int plays, int discards)
    {
        if (_state != ChallengeState.Playing)
        {
            RefreshInventoryScreen();
            return;
        }
        _playsRemaining = System.Math.Max(1, _playsRemaining + _challenge.PlayLimit - plays);
        // Keep spent discards accounted for even if a temporary limit drops below usage.
        int remaining = _discardsRemaining + BattleDiscardLimit - discards - _challenge.ExcessDiscards;
        _challenge.ExcessDiscards = System.Math.Max(0, -remaining);
        _discardsRemaining = System.Math.Max(0, remaining);
        ShowHand();
    }

    private void AddSlot(Control row, int index)
    {
        var slot = new ArtifactSlot { Index = index };
        Place(slot, $"Slot{index + 1}", 0, 0, 0, 0, row);
        _artifactSlots.Add(slot);
        slot.MoveItem = (from, to) =>
        {
            if (!CanManageInventory()) return;
            int plays = _challenge.PlayLimit, discards = BattleDiscardLimit;
            _challenge.MoveArtifact(from, to);
            if (_state == ChallengeState.Playing && _playsRemaining + _challenge.PlayLimit <= plays)
            {
                _challenge.MoveArtifact(System.Math.Min(to, _challenge.Artifacts.Count - 1), from);
                return;
            }
            RefreshArtifactLimits(plays, discards);
        };
        void ConfirmSale()
        {
            if (!CanManageInventory() || slot.Item is not Artifact item) return;
            ClearShopSelection();
            _pendingSale = index;
            var info = item.Info();
            _sellDialog.DialogText = $"Sell {info.Name} for {_challenge.SalePrice(info.Resale)} coins?\nYou will lose its effect: {info.Effect}.";
            if (_state == ChallengeState.Playing && _challenge.ResolveEffect(index) is Artifact risk && risk.HasBattlePenalty())
                _sellDialog.DialogText = $"Sell {info.Name} for {_challenge.SalePrice(info.Resale)} coins?\nThe benefit ends now. The penalty lasts until the battle ends.";
            if (_challenge.EvolutionLabel(item) is string bonus && _challenge.Artifacts.LastIndexOf(item) == _challenge.Artifacts.IndexOf(item))
                _sellDialog.DialogText += $"\nCurrent bonus: {bonus}. Selling resets all progress.";
            var essence = _challenge.EssenceAt(index);
            if (essence != ArtifactEssence.None)
                _sellDialog.DialogText += $"\nAlso lost: {essence.Description()}";
            _sellDialog.GetOkButton().Disabled = SaleBlocked(index);
            if (_sellDialog.GetOkButton().Disabled)
                _sellDialog.DialogText = $"Cannot sell {info.Name}. You must keep at least one play.";
            _sellDialog.PopupCentered();
        }
        if (row == _battleCount.GetParent())
        {
            slot.Pressed += ConfirmSale;
            return;
        }
        var sell = ActionButton($"Sell{index}", "Sell", 0, 0, 70, 26, "87384a", row);
        sell.Hide();
        sell.Pressed += ConfirmSale;
        slot.Pressed += () =>
        {
            if (!CanManageInventory() || slot.Item is not Artifact item) return;
            sell.Text = $"Sell · {_challenge.SalePrice(item.Info().Resale)}";
            sell.Position = new Vector2(slot.Position.X + (slot.Size.X - sell.Size.X) / 2,
                slot.Position.Y + slot.Size.Y - 6);
            sell.ZIndex = 3;
            sell.MoveToFront();
            ToggleShopCard(slot, sell);
        };
    }

    private void RefreshInventoryScreen()
    {
        if (_state == ChallengeState.Shopping) ShowShop();
        else
        {
            RefreshArtifacts();
            UpdateBattleCoins(_challenge.Coins);
            UpdateSelection();
        }
    }

    private void RefreshArtifacts()
    {
        var items = _challenge.Artifacts;
        int capacity = _challenge.ArtifactSlots;
        EnsureArtifactSlots(capacity);
        _shopCount.Text = _battleCount.Text = $"Artifacts   {items.Count} / {capacity}";
        foreach (var slot in _artifactSlots)
        {
            slot.Visible = slot.Index < capacity;
            if (!slot.Visible) continue;
            var bounds = InventoryCardBounds(slot.GetParent<Panel>(), capacity, slot.Index);
            slot.Position = bounds.Position;
            bool battleSlot = slot.GetParent() == _battleCount.GetParent();
            Artifact? item = slot.Index < items.Count ? items[slot.Index] : null;
            var effect = _challenge.ResolveEffect(slot.Index);
            slot.Display(item, item.HasValue ? _challenge.SalePrice(item.Value.Info().Resale) : 0,
                item.HasValue ? _challenge.EssenceAt(slot.Index) : ArtifactEssence.None,
                bounds.Size.X < 58 || (battleSlot && bounds.Size.Y < 78), item.HasValue ? _challenge.EvolutionLabel(item.Value) : null,
                item == Artifact.Chameleon && _challenge.ChameleonRank is Rank rank ? RankLabel(rank) : null,
                item.HasValue ? _challenge.CopyStatus(slot.Index) : null,
                item.HasValue ? _challenge.DiscardStatus(slot.Index) ?? _challenge.ArtifactStatus(effect) : null);
            slot.Size = bounds.Size;
            if (battleSlot) slot.ClipText = true;
            if (item.HasValue)
            {
                var progress = _challenge.ProgressOf(item.Value);
                slot.TooltipText += $"\nLv. {progress.Level} · P{progress.Prestige} · {progress.MultiplierDisplay} Mult";
                if (battleSlot && bounds.Size.Y >= 83 && bounds.Size.X >= 53)
                    slot.Text += $"\nLv.{progress.Level} P{EndlessCampaign.DisplayNumber(progress.Prestige)}";
            }
        }
    }

    private void HighlightBattleArtifacts(ISet<int> active)
    {
        foreach (var slot in _artifactSlots)
            if (slot.GetParent() == _battleCount.GetParent() && slot.Visible)
                slot.HighlightActivation(active.Contains(slot.Index));
    }

    private ArtifactSlot BattleArtifactSlot(int index) => _artifactSlots.Find(slot =>
        slot.Index == index && slot.GetParent() == _battleCount.GetParent());
}
