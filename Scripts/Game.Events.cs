using Godot;
using System;
using System.Linq;

public partial class Game
{
    private Control _eventScreen;
    private TextureRect _eventLandscape;
    private Label _eventTitle, _eventDescription, _eventStatus, _eventContext, _eventResult;
    private readonly Button[] _eventChoices = new Button[2];
    private readonly CampaignEventChoicePreview[] _eventPreviews = new CampaignEventChoicePreview[2];
    private int? _selectedEventChoice;
    private ArtifactCardFace _eventConsumableArt;
    private Button _eventContinue, _eventRetry, _eventConfirm;
    private AcceptDialog _eventHistoryDialog;
    private RichTextLabel _eventHistoryText;

    private void SetupMapEvents()
    {
        ActionButton("EventHistory", "History", 844, 49, 103, 27, "294268", _mapScreen).Pressed += ShowEventHistory;
        _eventHistoryDialog = new AcceptDialog { Title = "Campaign Event History" };
        _eventHistoryText = new RichTextLabel { CustomMinimumSize = new Vector2(720, 340), ScrollActive = true };
        _eventHistoryDialog.AddChild(_eventHistoryText);
        AddChild(_eventHistoryDialog);

        _eventScreen = Place(new ColorRect { Color = new Color("050e1cf4"), ZIndex = 10, MouseFilter = MouseFilterEnum.Stop },
            "EventScreen", 0, 0, 960, 540, _mapScreen);
        _eventScreen.VisibilityChanged += () =>
        {
            foreach (var sibling in _mapScreen.GetChildren().OfType<Control>())
                if (sibling != _eventScreen)
                    sibling.FocusBehaviorRecursive = _eventScreen.Visible
                        ? FocusBehaviorRecursiveEnum.Disabled : FocusBehaviorRecursiveEnum.Inherited;
        };
        var panel = Place(new Panel(), "EventPanel", 68, 36, 824, 468, _eventScreen);
        var style = CardStyle("121d2e");
        style.SetBorderWidthAll(2);
        style.BorderColor = new Color("a4e6c5");
        panel.AddThemeStyleboxOverride("panel", style);
        _eventTitle = ShopText(panel, "Title", "", 24, 16, 548, 32, "ffda85");
        _eventTitle.AddThemeFontOverride("font", UiTypography.Display);
        _eventTitle.HorizontalAlignment = HorizontalAlignment.Left;
        _eventContext = ShopText(panel, "Context", "", 25, 61, 548, 14, "94cdd8");
        _eventContext.HorizontalAlignment = HorizontalAlignment.Left;
        _eventContext.ClipText = true;
        _eventDescription = ShopText(panel, "Description", "", 25, 86, 520, 16, "dceaff");
        _eventDescription.HorizontalAlignment = HorizontalAlignment.Left;
        _eventDescription.Size = new Vector2(520, 58);
        _eventDescription.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _eventLandscape = Place(new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore
        }, "BiomeArt", 574, 16, 226, 127, panel);
        _eventResult = ShopText(panel, "Result", "", 62, 166, 700, 21, "dceaff");
        _eventResult.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _eventResult.Hide();
        _eventConsumableArt = Place(new ArtifactCardFace { Visible = false, MouseFilter = MouseFilterEnum.Ignore },
            "ConsumableReward", 362, 221, 100, 134, panel);
        for (int i = 0; i < 2; i++)
        {
            int choice = i;
            var button = ActionButton($"Choice{i}", "", 24 + i * 394, 155, 382, 188, "25354c", panel);
            var title = ShopText(button, "OptionTitle", "", 15, 16, 352, 18, "f7d8a3");
            title.HorizontalAlignment = HorizontalAlignment.Left;
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var detail = ShopText(button, "OptionDetail", "", 15, 57, 352, 14, "dceaff");
            detail.HorizontalAlignment = HorizontalAlignment.Left;
            detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var status = ShopText(button, "OptionState", "", 15, 144, 352, 14, "9fe9c7");
            status.HorizontalAlignment = HorizontalAlignment.Left;
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            button.Pressed += () =>
            {
                if (_state != ChallengeState.Map || _challenge.PendingEvent == null || button.Disabled) return;
                _selectedEventChoice = choice;
                RefreshEventSelection();
            };
            _eventChoices[i] = button;
        }
        _eventStatus = ShopText(panel, "Status", "", 24, 350, 776, 15, "93e9dc");
        _eventStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _eventStatus.Size = new Vector2(776, 42);
        _eventConfirm = ActionButton("ConfirmChoice", "Confirm Choice", 566, 403, 234, 44, "087759", panel);
        _eventConfirm.Pressed += () =>
        {
            if (_selectedEventChoice is int choice) ResolveMapEvent(choice);
        };
        _eventContinue = ActionButton("Continue", "Continue to Shop", 566, 403, 234, 44, "087759", panel);
        _eventContinue.Pressed += ContinueEvent;
        _eventRetry = ActionButton("Retry", "Retry", 402, 403, 140, 44, "294268", panel);
        _eventRetry.Pressed += ShowPendingEvent;
        ActionButton("Menu", "Menu", 24, 403, 116, 44, "194764", panel).Pressed += OpenMenu;
        _eventScreen.Hide();
    }

    private void ShowPendingEvent()
    {
        _eventConsumableArt.Hide();
        var pending = _challenge.PendingEvent;
        if (pending == null) return;
        var info = CampaignEvents.Info(pending.Kind);
        int world = Campaign.WorldNumber(pending.Battle);
        string biome = _challenge.WorldName(world);
        var enemy = _challenge.MapEncounterAt(world, pending.Node).Opponent;
        _eventLandscape.Texture = BattleScenery.Find(BattleScenery.BiomeKey(biome));
        _eventContext.Text = $"{biome} · Before {enemy.Name}";
        _eventScreen.Show();
        _eventTitle.Text = info.Name;
        _eventDescription.Text = info.Description;
        _eventResult.Hide();
        _eventStatus.Position = new Vector2(24, 350);
        _selectedEventChoice = null;
        _eventConfirm.Show();
        _eventConfirm.Disabled = true;
        _eventContinue.Hide();
        _eventRetry.Hide();
        _eventStatus.Text = $"Coin balance: {_challenge.Coins} · Choose one reward";
        try
        {
            var profile = EquipmentStore.Load();
            var id = CampaignEvents.ReceiptId(_challenge.RunId, pending.Battle, pending.Node);
            bool previous = profile.CampaignEventClaims.TryGetValue(id, out var prior);
            for (int i = 0; i < 2; i++)
            {
                var resolution = _challenge.EventChoice(i);
                string block = previous && prior.Choice != i ? "A different choice was already recorded."
                    : _challenge.EventChoiceBlock(resolution);
                if (block == null && !profile.CanClaimCampaignEvent(resolution))
                    block = resolution.Outcome.Equipment != null && profile.Items.Count >= EquipmentInventory.Capacity ? "Equipment inventory is full."
                        : resolution.Outcome.Stone != null && profile.Stones.Count >= StoneCatalog.Capacity ? "Stone inventory is full."
                        : "This reward cannot be claimed.";
                var button = _eventChoices[i];
                var preview = CampaignEventChoicePreview.For(resolution, _challenge.Coins);
                string title = preview.Title ?? (i == 0 ? info.FirstChoice : info.SecondChoice);
                _eventPreviews[i] = preview;
                button.Show();
                button.Disabled = block != null;
                button.TooltipText = block == null ? $"{title}\n{preview.Details}" : $"{title}\n{preview.Details}\n\nBlocked · {block}";
                button.GetNode<Label>("OptionTitle").Text = title;
                button.GetNode<Label>("OptionDetail").Text = preview.Details;
                var optionState = button.GetNode<Label>("OptionState");
                optionState.Text = block == null ? "Available" : $"Blocked · {block}";
                optionState.AddThemeColorOverride("font_color", new Color(block == null ? "9fe9c7" : "ffb1a4"));
            }
            RefreshEventSelection();
            if (previous) _eventStatus.Text = "Previously recorded choice · select it to recover the same reward.";
            var first = _eventChoices.FirstOrDefault(button => !button.Disabled);
            if (first != null) first.GrabFocus();
            else
            {
                _eventRetry.Show();
                _eventStatus.Text = "No choice is currently available. Check the permanent inventory and retry.";
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            foreach (var button in _eventChoices) button.Hide();
            _eventStatus.Text = "Could not load event rewards. Retry or save and exit.";
            _eventRetry.Show();
        }
    }

    private void RefreshEventSelection()
    {
        for (int i = 0; i < _eventChoices.Length; i++)
        {
            var button = _eventChoices[i];
            button.FocusNext = new NodePath("");
            if (button.Disabled) continue;
            bool selected = _selectedEventChoice == i;
            TintCard(button, selected ? "24534e" : "25354c", selected);
            button.GetNode<Label>("OptionState").Text = selected ? "Selected" : "Available";
        }
        _eventConfirm.Disabled = !_selectedEventChoice.HasValue;
        if (_selectedEventChoice is int selectedChoice)
        {
            var button = _eventChoices[selectedChoice];
            button.FocusNext = button.GetPathTo(_eventConfirm);
            _eventConfirm.FocusPrevious = _eventConfirm.GetPathTo(button);
        }
        string balance = $"Coin balance: {_challenge.Coins}";
        _eventStatus.Text = _selectedEventChoice is int choice
            ? $"{balance} · {_eventPreviews[choice].Forecast}"
            : $"{balance} · Select an option to compare";
    }

    private void ResolveMapEvent(int choice)
    {
        if (_state != ChallengeState.Map || !_eventScreen.Visible || _challenge.PendingEvent == null) return;
        var resolution = _challenge.EventChoice(choice);
        if (!_challenge.CanApplyEvent(resolution)) return;
        try
        {
            // Persist the unresolved event before changing the permanent profile.
            WriteCurrentRun();
            EquipmentStore.Update(profile => profile.TryClaimCampaignEvent(resolution), out var inventory);
            if (!inventory.CampaignEventClaims.TryGetValue(resolution.Id, out var claimed) || claimed != resolution)
            {
                ShowPendingEvent();
                _eventStatus.Text = "Event choice could not be claimed. Select an available option.";
                return;
            }
            if (!_challenge.TryApplyEvent(claimed)) throw new InvalidOperationException("Could not apply recorded event choice.");
            _state = ChallengeState.Shopping;
            _eventTitle.Text = CampaignEvents.Info(claimed.Kind).Name;
            var info = CampaignEvents.Info(claimed.Kind);
            _eventDescription.Text = claimed.Choice == 0 ? info.FirstChoice : info.SecondChoice;
            _eventResult.Text = _challenge.EventResultDescription(claimed);
            _eventResult.Show();
            foreach (var button in _eventChoices) button.Hide();
            _eventConfirm.Hide();
            _eventRetry.Hide();
            _eventContinue.Show();
            _eventContinue.GrabFocus();
            _eventStatus.Position = new Vector2(24, 368);
            _eventStatus.Text = $"Event completed · Coin balance: {_challenge.Coins}";
            _eventConsumableArt.Visible = claimed.Outcome.Consumable.HasValue;
            if (claimed.Outcome.Consumable is Consumable reward)
            {
                _eventConsumableArt.Display(reward, _challenge.ConsumableDescription(reward),
                    _challenge.MagicProgressAt(MagicCardIdentity.Of(reward)));
                _eventConsumableArt.MouseFilter = MouseFilterEnum.Pass;
                _eventConsumableArt.TooltipText = $"{reward.DisplayName()}\n{_challenge.ConsumableDescription(reward)}";
            }
            WriteCurrentRun();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _eventStatus.Text = "Could not save event progress. Retry before continuing.";
            if (_challenge.PendingEvent != null) _eventRetry.Show();
        }
    }

    private void ContinueEvent()
    {
        if (_state != ChallengeState.Shopping || _challenge.PendingEvent != null) return;
        try
        {
            WriteCurrentRun();
            _eventScreen.Hide();
            ShowShop();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _eventStatus.Text = "Could not save event progress. Click Continue to retry.";
        }
    }

    private void ShowEventHistory()
    {
        _eventHistoryText.Text = _challenge.EventHistory.Count == 0 ? "No events encountered yet." :
            string.Join("\n\n", _challenge.EventHistory.Select(entry =>
                $"World {Campaign.WorldNumber(entry.Battle)} · Before battle {entry.Battle}: {CampaignEvents.Info(entry.Kind).Name}\n" +
                $"{(entry.Choice == 0 ? CampaignEvents.Info(entry.Kind).FirstChoice : CampaignEvents.Info(entry.Kind).SecondChoice)}\n{_challenge.EventResultDescription(entry)}"));
        _eventHistoryDialog.PopupCentered();
    }
}
