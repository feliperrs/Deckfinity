using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class EquipmentInventoryView
{
    private Control _stoneScreen;
    private Button _stoneBack, _insertStone, _removeStone, _sellStone, _buyStone, _prestigeStone;
    private readonly Button[] _socketButtons = new Button[3];
    private readonly List<Guid> _stoneEquipmentChoices = new();
    private readonly List<Guid> _visibleStones = new();
    private OptionButton _stoneEquipment, _stoneFilter, _stoneSort;
    private ItemList _stoneList;
    private Label _stoneCapacity, _stoneCredits, _stoneEquipmentInfo, _stoneName, _stoneMeta,
        _stoneStats, _stoneLocation, _stoneTarget, _stoneShop, _stoneMessage, _stoneXp, _stoneNext;
    private ProgressBar _stoneXpBar;
    private ConfirmationDialog _confirmStoneSale, _confirmStonePrestige;
    private Guid _stoneEquipmentId, _selectedStoneId, _pendingStoneSale, _pendingStonePrestige;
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
        _stoneEquipment = Place(new OptionButton { FitToLongestItem = false, ClipText = true }, 24, 104, 274, 36, _stoneScreen);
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
        _stoneSort = Place(new OptionButton(), 331, 113, 279, 32, _stoneScreen);
        foreach (string order in new[] { "Available / type", "Level: high to low", "Prestige: high to low", "Potency: high to low" })
            _stoneSort.AddItem(order);
        _stoneSort.ItemSelected += _ => RefreshStoneScreen();
        _stoneList = Place(new ItemList(), 331, 151, 279, 333, _stoneScreen);
        _stoneList.AddThemeFontSizeOverride("font_size", 14);
        _stoneList.ItemSelected += index =>
        {
            _selectedStoneId = _visibleStones[(int)index];
            RenderStoneDetails();
        };

        _stoneName = Text("Select a stone", 643, 72, 294, 27, 20, "ffda85", _stoneScreen);
        _stoneMeta = Text("", 643, 102, 294, 20, 13, "aebbc9", _stoneScreen);
        _stoneXp = Text("", 643, 123, 294, 18, 13, "93e9dc", _stoneScreen);
        _stoneXpBar = Place(new ProgressBar { ShowPercentage = false, MaxValue = 1 }, 643, 142, 294, 12, _stoneScreen);
        _stoneXpBar.AddThemeStyleboxOverride("background", Skin("132439", "38516b"));
        _stoneXpBar.AddThemeStyleboxOverride("fill", Skin("4d8ac1", "78e9ff"));
        _stoneStats = Text("", 643, 157, 294, 47, 13, "e2edff", _stoneScreen);
        _stoneNext = Text("", 643, 205, 294, 46, 13, "ffda85", _stoneScreen);
        _stoneLocation = Text("", 643, 252, 294, 23, 12, "93e9dc", _stoneScreen);
        _stoneTarget = Text("", 643, 275, 294, 29, 12, "ffda85", _stoneScreen);
        foreach (var detail in new[] { _stoneMeta, _stoneStats, _stoneNext, _stoneLocation, _stoneTarget })
        {
            detail.MaxLinesVisible = detail == _stoneStats || detail == _stoneNext ? 3 : 2;
            detail.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            detail.MouseFilter = MouseFilterEnum.Pass;
        }
        _insertStone = ButtonAt("Insert · 2 credits", 643, 306, 142, 35, _stoneScreen);
        _insertStone.Pressed += () => Change(inventory => inventory.TrySocketStone(_stoneEquipmentId,
            _socketIndex, _selectedStoneId), "Stone socketed.");
        _prestigeStone = ButtonAt("Prestige", 792, 306, 145, 35, _stoneScreen);
        _prestigeStone.Pressed += ConfirmStonePrestige;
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
        _stoneMessage = Text("", 20, 506, DemoInventory == null ? 920 : 710, 28, 15, "ffda85", _stoneScreen);
        if (DemoInventory != null)
            ButtonAt("Test Stones (+200 XP)", 745, 501, 197, 34, _stoneScreen).Pressed += DemoStoneVictory;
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
        _confirmStonePrestige = new ConfirmationDialog { Title = "Prestige Stone", OkButtonText = "Prestige" };
        _confirmStonePrestige.Confirmed += () =>
            Change(inventory => inventory.TryPrestigeStone(_pendingStonePrestige), "Stone prestiged. Level reset to 1.");
        AddChild(_confirmStonePrestige);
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
            var ordered = _stoneSort.Selected switch
            {
                1 => stones.OrderByDescending(stone => stone.Level).ThenByDescending(stone => stone.Prestige),
                2 => stones.OrderByDescending(stone => stone.Prestige).ThenByDescending(stone => stone.Level),
                3 => stones.OrderByDescending(StoneProgression.PotencyPercent),
                _ => stones.OrderBy(stone => _inventory.AttachmentOf(stone.Id) != null).ThenBy(stone => stone.Kind)
            };
            foreach (var stone in ordered.ThenBy(stone => stone.Id))
            {
                bool socketed = _inventory.AttachmentOf(stone.Id) != null;
                int index = _stoneList.AddItem($"{stone.Kind} · Lv.{stone.Level} P{stone.Prestige}{(socketed ? " [Socketed]" : "")}");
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
                $"Socket {i + 1} · {(stone == null ? "Empty" : $"{stone.Kind} Lv.{stone.Level} P{stone.Prestige}")}";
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
        decimal mastery = equipment == null ? 1m : EquipmentSkillTree.StoneFactor(equipment);
        _stoneName.Text = stone == null ? "Select a stone" : stone.Kind.ToString();
        _stoneName.AddThemeColorOverride("font_color", new Color(stone == null ? "ffda85" : StoneCatalog.Color(stone.Kind)));
        _stoneMeta.Text = stone == null ? "" : $"Lv. {stone.Level} · Prestige {stone.Prestige} · {StoneProgression.PotencyPercent(stone)}%";
        int required = stone == null ? 0 : StoneProgression.RequiredExperience(stone.Level);
        _stoneXp.Text = stone == null ? "" : required == 0 ? "MAX LEVEL · Prestige available" :
            $"XP {stone.Experience}/{required} · {required - stone.Experience} to next";
        _stoneXpBar.Visible = stone != null;
        _stoneXpBar.MaxValue = Math.Max(1, required);
        _stoneXpBar.Value = stone == null ? 0 : required == 0 ? 1 : stone.Experience;
        _stoneStats.Text = stone == null ? "" : "Current · " + EquipmentCatalog.Describe(StoneCatalog.Stats(stone, secondary, mastery)) +
            (stone.Kind == StoneKind.Amber ? "\nLeft Foot only" : stone.Kind == StoneKind.Diamond ? "\nShield only" : "");
        if (stone == null) _stoneNext.Text = "";
        else
        {
            var next = required == 0 ? StoneProgression.Prestige(stone) : stone with { Level = stone.Level + 1, Experience = 0 };
            _stoneNext.Text = (required == 0 ? $"Prestige {next.Prestige} · Lv. 1" : $"Next level ({next.Level})") +
                $" · {StoneProgression.PotencyPercent(next)}%\n{EquipmentCatalog.Describe(StoneCatalog.Stats(next, secondary, mastery))}";
        }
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
        _prestigeStone.Disabled = stone == null || stone.Level != StoneProgression.MaxLevel;
        _prestigeStone.TooltipText = "At level 100, reset to level 1 and gain 10% permanent potency. Prestige has no maximum.";
        foreach (var detail in new[] { _stoneMeta, _stoneStats, _stoneNext, _stoneLocation, _stoneTarget })
            detail.TooltipText = detail.Text;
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

    private void ConfirmStonePrestige()
    {
        var stone = _inventory?.FindStone(_selectedStoneId);
        if (stone == null || stone.Level != StoneProgression.MaxLevel) return;
        _pendingStonePrestige = stone.Id;
        _confirmStonePrestige.DialogText = $"Prestige {stone.Kind} to P{stone.Prestige + 1}?\n" +
            "Level and XP reset to 1 and 0. Gain +10% permanent base potency. The stone keeps its identity and socket.";
        _confirmStonePrestige.PopupCentered();
    }

    private void DemoStoneVictory()
    {
        var receiptId = Guid.NewGuid();
        if (Change(inventory => inventory.TryAwardStoneExperience(receiptId, inventory.Snapshot(), 200), "Test victory recorded."))
        {
            var gains = DemoInventory.StoneExperienceClaims[receiptId].Gains;
            _stoneMessage.Text = $"Demo · {gains.Count(gain => gain.AppliedExperience > 0)} stones earned XP · " +
                $"{gains.Count(gain => gain.LeveledUp)} stones leveled up.";
        }
    }
}
