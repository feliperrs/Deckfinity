using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class EquipmentInventoryView
{
    private Control _stoneScreen;
    private Button _stoneBack, _insertStone, _removeStone, _sellStone, _buyStone;
    private readonly Button[] _socketButtons = new Button[3];
    private readonly List<Guid> _stoneEquipmentChoices = new();
    private readonly List<Guid> _visibleStones = new();
    private OptionButton _stoneEquipment, _stoneFilter;
    private ItemList _stoneList;
    private Label _stoneCapacity, _stoneCredits, _stoneEquipmentInfo, _stoneName, _stoneMeta,
        _stoneStats, _stoneLocation, _stoneTarget, _stoneShop, _stoneMessage;
    private ConfirmationDialog _confirmStoneSale;
    private Guid _stoneEquipmentId, _selectedStoneId, _pendingStoneSale;
    private int _socketIndex;

    private void OpenStoneScreen()
    {
        if (_stoneScreen == null) SetupStoneScreen();
        _stoneEquipmentId = SelectedItem?.Id ?? Guid.Empty;
        _socketIndex = 0;
        _gearContent.Hide();
        _stoneScreen.Show();
        RefreshStoneScreen();
        _stoneBack.GrabFocus();
    }

    private void CloseStoneScreen()
    {
        _stoneScreen.Hide();
        _gearContent.Show();
        if (_inventory?.Find(_stoneEquipmentId) != null)
        {
            _slotFilter.Select(0);
            _rarityFilter.Select(0);
            SelectItem(_stoneEquipmentId);
        }
        Refresh();
        _stonesButton.GrabFocus();
    }

    private void SetupStoneScreen()
    {
        _stoneScreen = new Control { Size = new Vector2(960, 540), Visible = false };
        AddChild(_stoneScreen);
        Place(new ColorRect { Color = new Color("071427") }, 0, 0, 960, 540, _stoneScreen);
        Text("Stones & Sockets", 20, 13, 300, 41, 27, "ffda85", _stoneScreen);
        _stoneCapacity = Text("", 325, 22, 250, 26, 16, "e2edff", _stoneScreen);
        _stoneCredits = Text("", 580, 22, 220, 26, 15, "ffda85", _stoneScreen);
        _stoneBack = ButtonAt("Back to Equipment", 801, 12, 144, 40, _stoneScreen);
        _stoneBack.Pressed += CloseStoneScreen;

        PanelAt(12, 65, 298, 431, _stoneScreen);
        PanelAt(320, 65, 301, 431, _stoneScreen);
        PanelAt(631, 65, 317, 431, _stoneScreen);
        Text("Equipment", 24, 73, 275, 24, 18, "93e9dc", _stoneScreen);
        _stoneEquipment = Place(new OptionButton(), 24, 104, 274, 36, _stoneScreen);
        _stoneEquipment.AddThemeFontSizeOverride("font_size", 13);
        _stoneEquipment.ItemSelected += index =>
        {
            if (index < 0 || index >= _stoneEquipmentChoices.Count) return;
            _stoneEquipmentId = _stoneEquipmentChoices[(int)index];
            _socketIndex = 0;
            RenderStoneSockets();
            RenderStoneDetails();
        };
        _stoneEquipmentInfo = Text("", 24, 151, 274, 46, 14, "e2edff", _stoneScreen);
        for (int i = 0; i < _socketButtons.Length; i++)
        {
            int socket = i;
            var button = ButtonAt("", 24, 203 + i * 58, 274, 46, _stoneScreen);
            button.Pressed += () =>
            {
                _socketIndex = socket;
                RenderStoneSockets();
                RenderStoneDetails();
            };
            _socketButtons[i] = button;
        }
        Text("Insertion: 2 credits. Removal is free. One stone of each kind per equipment.",
            24, 405, 274, 76, 13, "aebbc9", _stoneScreen);

        _stoneFilter = Place(new OptionButton(), 331, 76, 279, 32, _stoneScreen);
        _stoneFilter.AddItem("All stone types");
        foreach (var kind in Enum.GetValues<StoneKind>()) _stoneFilter.AddItem(kind.ToString());
        _stoneFilter.ItemSelected += _ => RefreshStoneScreen();
        _stoneList = Place(new ItemList(), 331, 115, 279, 369, _stoneScreen);
        _stoneList.AddThemeFontSizeOverride("font_size", 14);
        _stoneList.ItemSelected += index =>
        {
            _selectedStoneId = _visibleStones[(int)index];
            RenderStoneDetails();
        };

        _stoneName = Text("Select a stone", 643, 74, 294, 32, 22, "ffda85", _stoneScreen);
        _stoneMeta = Text("", 643, 107, 294, 24, 14, "aebbc9", _stoneScreen);
        _stoneStats = Text("", 643, 137, 294, 62, 15, "e2edff", _stoneScreen);
        _stoneLocation = Text("", 643, 204, 294, 48, 14, "93e9dc", _stoneScreen);
        _stoneTarget = Text("", 643, 257, 294, 46, 14, "ffda85", _stoneScreen);
        _insertStone = ButtonAt("Insert · 2 credits", 643, 306, 294, 35, _stoneScreen);
        _insertStone.Pressed += () => Change(inventory => inventory.TrySocketStone(_stoneEquipmentId,
            _socketIndex, _selectedStoneId), "Stone socketed.");
        _removeStone = ButtonAt("Remove", 643, 347, 142, 35, _stoneScreen);
        _removeStone.Pressed += () => Change(inventory => inventory.TryRemoveStone(_stoneEquipmentId, _socketIndex),
            "Stone returned to inventory.");
        _sellStone = ButtonAt("Sell · 2 credits", 792, 347, 145, 35, _stoneScreen);
        _sellStone.Pressed += ConfirmStoneSale;
        _stoneShop = Text("", 643, 391, 294, 50, 13, "ffda85", _stoneScreen);
        _buyStone = ButtonAt("Buy stone", 643, 446, 294, 38, _stoneScreen);
        _buyStone.Pressed += () =>
        {
            if (StoneOffer != null) Change(inventory => inventory.TryPurchaseStone(StoneOffer), "Stone purchased.");
        };
        _stoneMessage = Text("", 20, 506, 920, 28, 15, "ffda85", _stoneScreen);
        _confirmStoneSale = new ConfirmationDialog { Title = "Sell Stone", OkButtonText = "Sell" };
        _confirmStoneSale.Confirmed += () =>
        {
            if (Change(inventory => inventory.TrySellStone(_pendingStoneSale), "Stone sold for permanent credits."))
            {
                _selectedStoneId = Guid.Empty;
                RefreshStoneScreen();
            }
        };
        AddChild(_confirmStoneSale);
    }

    private void RefreshStoneScreen()
    {
        _stoneCapacity.Text = $"Stones  {_inventory?.Stones.Count ?? 0} / {StoneCatalog.Capacity}";
        _stoneCredits.Text = $"Equipment Credits  {_inventory?.Credits ?? 0}";
        _stoneMessage.Text = _message.Text;
        _stoneEquipmentChoices.Clear();
        _stoneEquipment.Clear();
        if (_inventory != null)
            foreach (var item in _inventory.Items.OrderByDescending(item => _inventory.SlotOf(item.Id).HasValue)
                .ThenByDescending(item => item.Rarity).ThenBy(item => item.Kind).ThenBy(item => item.Id))
            {
                _stoneEquipmentChoices.Add(item.Id);
                _stoneEquipment.AddItem($"{EquipmentCatalog.Name(item)} Lv.{item.Level}");
            }
        if (!_stoneEquipmentChoices.Contains(_stoneEquipmentId))
        {
            _stoneEquipmentId = _stoneEquipmentChoices.FirstOrDefault();
            _socketIndex = 0;
        }
        int equipmentIndex = _stoneEquipmentChoices.IndexOf(_stoneEquipmentId);
        _stoneEquipment.Disabled = equipmentIndex < 0;
        if (equipmentIndex >= 0) _stoneEquipment.Select(equipmentIndex);

        _visibleStones.Clear();
        _stoneList.Clear();
        if (_inventory != null)
        {
            IEnumerable<EquipmentStone> stones = _inventory.Stones;
            if (_stoneFilter.Selected > 0) stones = stones.Where(stone => (int)stone.Kind == _stoneFilter.Selected - 1);
            foreach (var stone in stones.OrderBy(stone => _inventory.AttachmentOf(stone.Id) != null)
                .ThenBy(stone => stone.Kind).ThenByDescending(stone => stone.Level).ThenBy(stone => stone.Id))
            {
                bool socketed = _inventory.AttachmentOf(stone.Id) != null;
                int index = _stoneList.AddItem($"{stone.Kind} · Lv.{stone.Level}{(socketed ? " [Socketed]" : "")}");
                _stoneList.SetItemCustomFgColor(index, new Color(StoneCatalog.Color(stone.Kind)));
                _visibleStones.Add(stone.Id);
                if (stone.Id == _selectedStoneId) _stoneList.Select(index);
            }
        }
        if (!_visibleStones.Contains(_selectedStoneId)) _selectedStoneId = Guid.Empty;
        RenderStoneSockets();
        RenderStoneDetails();
    }

    private void RenderStoneSockets()
    {
        var equipment = _inventory?.Find(_stoneEquipmentId);
        int maximum = equipment == null ? 0 : StoneCatalog.MaximumSockets(equipment.Rarity);
        int unlocked = equipment == null ? 0 : StoneCatalog.UnlockedSockets(equipment);
        var sockets = equipment == null ? Array.Empty<SocketedStone>() : _inventory.SocketsFor(equipment.Id);
        if (_socketIndex >= unlocked) _socketIndex = 0;
        _stoneEquipmentInfo.Text = equipment == null ? "No equipment available" :
            $"{equipment.Rarity} · Level {equipment.Level}\n{unlocked}/{maximum} unlocked · {sockets.Length} filled";
        for (int i = 0; i < _socketButtons.Length; i++)
        {
            var button = _socketButtons[i];
            var stone = sockets.FirstOrDefault(socket => socket.Index == i)?.Stone;
            button.Text = i >= maximum ? $"Socket {i + 1} · Unavailable" :
                i >= unlocked ? $"Socket {i + 1} · Requires Lv.{StoneCatalog.RequiredLevel(i)}" :
                $"Socket {i + 1} · {(stone == null ? "Empty" : stone.Kind.ToString())}";
            button.Disabled = i >= unlocked;
            button.AddThemeColorOverride("font_color", new Color(stone == null ? "e2edff" : StoneCatalog.Color(stone.Kind)));
            button.AddThemeStyleboxOverride("normal", Skin(i == _socketIndex ? "315472" : "13374b",
                i == _socketIndex ? "ffda85" : "668798"));
        }
    }

    private void RenderStoneDetails()
    {
        var stone = _inventory?.FindStone(_selectedStoneId);
        var equipment = _inventory?.Find(_stoneEquipmentId);
        var attachment = stone == null ? null : _inventory.AttachmentOf(stone.Id);
        var occupant = equipment == null ? null : _inventory.SocketsFor(equipment.Id).FirstOrDefault(socket => socket.Index == _socketIndex);
        bool secondary = equipment?.Kind == EquipmentKind.Weapon && _inventory?.SlotOf(equipment.Id) == EquipmentSlot.OffHand;
        _stoneName.Text = stone == null ? "Select a stone" : stone.Kind.ToString();
        _stoneName.AddThemeColorOverride("font_color", new Color(stone == null ? "ffda85" : StoneCatalog.Color(stone.Kind)));
        _stoneMeta.Text = stone == null ? "" : $"Level {stone.Level} · Prestige {stone.Prestige}";
        _stoneStats.Text = stone == null ? "" : EquipmentCatalog.Describe(StoneCatalog.Stats(stone, secondary)) +
            (stone.Kind == StoneKind.Amber ? "\nLeft Foot only" : stone.Kind == StoneKind.Diamond ? "\nShield only" : "");
        _stoneLocation.Text = stone == null ? "" : attachment == null ? "Available in inventory" :
            $"Socketed in {EquipmentCatalog.Name(_inventory.Find(attachment.EquipmentId))} · Socket {attachment.Index + 1}";
        _stoneTarget.Text = equipment == null ? "" : $"Target: {EquipmentCatalog.Name(equipment)}\n" +
            $"Socket {_socketIndex + 1} · {(occupant == null ? "Empty" : occupant.Stone.Kind.ToString())}";
        if (equipment != null && stone != null && !StoneCatalog.Fits(stone.Kind, equipment.Kind))
            _stoneTarget.Text += " · Incompatible";
        _insertStone.Text = occupant == null ? "Insert · 2 credits" : "Replace · 2 credits";
        _insertStone.Disabled = _inventory == null || !_inventory.CanSocketStone(_stoneEquipmentId, _socketIndex, _selectedStoneId);
        _insertStone.TooltipText = "Requires an owned, unattached compatible stone, an unlocked socket, a unique stone type, and 2 Equipment Credits.";
        _removeStone.Disabled = occupant == null;
        _sellStone.Disabled = stone == null || attachment != null;
        _sellStone.TooltipText = attachment != null ? "Remove the stone before selling." : "Sell for 2 Equipment Credits.";
        _stoneShop.Visible = StoneOffer != null;
        _buyStone.Visible = StoneOffer != null;
        if (StoneOffer != null)
        {
            bool purchased = _inventory?.ClaimedStones.Contains(StoneOffer.Id) == true;
            _stoneShop.Text = $"Shop · {StoneOffer.Kind} · {StoneCatalog.Price} credits\n{EquipmentCatalog.Describe(StoneCatalog.Stats(StoneOffer))}";
            _buyStone.Text = purchased ? "Purchased" : "Buy stone";
            _buyStone.Disabled = _inventory == null || purchased || _inventory.Stones.Count >= StoneCatalog.Capacity ||
                _inventory.Credits < StoneCatalog.Price;
        }
    }

    private void ConfirmStoneSale()
    {
        var stone = _inventory?.FindStone(_selectedStoneId);
        if (stone == null || _inventory.AttachmentOf(stone.Id) != null) return;
        _pendingStoneSale = stone.Id;
        _confirmStoneSale.DialogText = $"Sell {stone.Kind} for {StoneCatalog.Resale} Equipment Credits?";
        _confirmStoneSale.PopupCentered();
    }
}
