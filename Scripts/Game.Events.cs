using Godot;
using System;
using System.Linq;

public partial class Game
{
    private Control _eventScreen;
    private Label _eventTitle, _eventDescription, _eventStatus;
    private readonly Button[] _eventChoices = new Button[2];
    private ArtifactCardFace _eventSpellArt;
    private Button _eventContinue, _eventRetry;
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
        var panel = Place(new Panel(), "EventPanel", 118, 52, 724, 436, _eventScreen);
        var style = CardStyle("12263c");
        style.SetBorderWidthAll(2);
        style.BorderColor = new Color("a4e6c5");
        panel.AddThemeStyleboxOverride("panel", style);
        _eventTitle = ShopText(panel, "Title", "", 20, 20, 684, 30, "ffda85");
        _eventDescription = ShopText(panel, "Description", "", 30, 82, 664, 19, "dceaff");
        _eventDescription.Size = new Vector2(664, 92);
        _eventDescription.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _eventDescription.VerticalAlignment = VerticalAlignment.Center;
        _eventSpellArt = Place(new ArtifactCardFace { Visible = false, MouseFilter = MouseFilterEnum.Ignore },
            "SpellReward", 312, 181, 100, 134, panel);
        for (int i = 0; i < 2; i++)
        {
            int choice = i;
            var button = ActionButton($"Choice{i}", "", 62, 190 + i * 61, 600, 53, "20556a", panel);
            button.AddThemeFontSizeOverride("font_size", 18);
            button.Pressed += () => ResolveMapEvent(choice);
            _eventChoices[i] = button;
        }
        _eventStatus = ShopText(panel, "Status", "", 24, 323, 676, 15, "93e9dc");
        _eventStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _eventStatus.Size = new Vector2(676, 44);
        _eventContinue = ActionButton("Continue", "Continue to Shop", 238, 372, 248, 44, "087759", panel);
        _eventContinue.Pressed += ContinueEvent;
        _eventRetry = ActionButton("Retry", "Retry", 238, 372, 248, 44, "294268", panel);
        _eventRetry.Pressed += ShowPendingEvent;
        ActionButton("Menu", "Menu", 22, 372, 116, 44, "194764", panel).Pressed += OpenMenu;
        _eventScreen.Hide();
    }

    private void ShowPendingEvent()
    {
        _eventSpellArt.Hide();
        var pending = _challenge.PendingEvent;
        if (pending == null) return;
        var info = CampaignEvents.Info(pending.Kind);
        _eventScreen.Show();
        _eventTitle.Text = info.Name;
        _eventDescription.Text = info.Description;
        _eventChoices[0].Text = info.FirstChoice;
        _eventChoices[1].Text = info.SecondChoice;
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
                bool available = _challenge.CanApplyEvent(resolution) && profile.CanClaimCampaignEvent(resolution);
                _eventChoices[i].Show();
                _eventChoices[i].Disabled = !available;
                _eventChoices[i].TooltipText = available ? "Choose this option" : previous && prior.Choice != i
                    ? "A different choice was already recorded for this event." : "Requires enough coins, inventory space, or an eligible card.";
            }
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
            foreach (var button in _eventChoices) button.Disabled = true;
            _eventStatus.Text = "Could not load event rewards. Retry or save and exit.";
            _eventRetry.Show();
        }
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
            _eventDescription.Text = _challenge.EventResultDescription(claimed);
            foreach (var button in _eventChoices) button.Hide();
            _eventRetry.Hide();
            _eventContinue.Show();
            _eventContinue.GrabFocus();
            _eventStatus.Text = $"Event completed · Coin balance: {_challenge.Coins}";
            _eventSpellArt.Visible = claimed.Outcome.Consumable is Consumable reward && reward.IsSpell();
            if (_eventSpellArt.Visible)
            {
                var spell = claimed.Outcome.Consumable.Value;
                _eventSpellArt.Display(spell, _challenge.ConsumableDescription(spell));
                _eventSpellArt.TooltipText = $"{spell.DisplayName()}\n{_challenge.ConsumableDescription(spell)}";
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
