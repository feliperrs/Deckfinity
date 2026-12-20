using Godot;
using System;

public partial class Game
{
    private readonly Button[] _activeSkillButtons = new Button[ActiveSkillTree.SlotCount];
    private ActiveSkillsView _activeSkillsView;
    private PassiveSkillsView _passiveSkillsView;

    private void SyncActiveSkillLoadout()
    {
        try { _challenge.SetActiveSkills(EquipmentStore.Load().PlayerSkills.Slots); }
        catch (Exception error)
        {
            GD.PushError($"Could not load active skills: {error.Message}");
            _challenge.SetActiveSkills(_challenge.ActiveSkills.Slots);
        }
    }

    private void SetupActiveSkillButtons()
    {
        for (int i = 0; i < _activeSkillButtons.Length; i++)
        {
            int slot = i;
            var button = ActionButton($"ActiveSkill{i}", "Empty", 240 + i * 232, 188, 224, 42, "294268");
            button.AddThemeFontSizeOverride("font_size", 14);
            button.ClipText = true;
            button.Pressed += () => UseActiveSkill(slot);
            _activeSkillButtons[i] = button;
        }
    }

    private void RefreshActiveSkillButtons()
    {
        for (int i = 0; i < _activeSkillButtons.Length; i++)
        {
            var button = _activeSkillButtons[i];
            var selected = _challenge.ActiveSkills.Slots[i];
            if (selected is not ActiveSkill skill)
            {
                button.Text = $"Skill {i + 1} · Empty";
                button.Disabled = true;
                button.TooltipText = "Equip a skill between battles.";
                continue;
            }
            var info = ActiveSkillTree.Info(skill);
            bool pending = _challenge.ActiveSkills.Pending.Contains(skill);
            bool used = _challenge.ActiveSkills.Used.Contains(skill);
            button.Text = $"{i + 1} · {info.Name} ({(pending ? "Ready" : used ? "Used" : "Use")})";
            button.Disabled = _state != ChallengeState.Playing || _animatingHand ||
                !_challenge.ActiveSkills.CanActivate(skill, _deck.Cards.Count);
            button.TooltipText = info.Effect + (used ? "\nAlready activated this battle." :
                skill == ActiveSkill.DrawTwo && _deck.Cards.Count < 2 ? "\nRequires two cards in the deck." : "\nOnce per battle.");
        }
    }

    private void UseActiveSkill(int slot)
    {
        if (_state != ChallengeState.Playing || !CanManageInventory() || _rankChoice != null ||
            _challenge.ActiveSkills.Slots[slot] is not ActiveSkill skill ||
            !_challenge.TryActivateSkill(skill, _deck.Cards.Count)) return;
        switch (skill)
        {
            case ActiveSkill.ExtraDiscard: _discardsRemaining++; break;
            case ActiveSkill.ExtraPlay: _playsRemaining++; break;
            case ActiveSkill.DrawTwo:
                var drawn = _deck.Deal(2);
                _hand.AddRange(drawn);
                foreach (var card in drawn) _challenge.RecordDraw(card);
                _challenge.AddStat("Active skills", skill, "Cards drawn", drawn.Count);
                break;
        }
        ShowHand();
    }

    private void OpenActiveSkills()
    {
        if (_activeSkillsView != null || _passiveSkillsView != null || _challenge.PendingEvent != null || _state is not (ChallengeState.Map or ChallengeState.Shopping) ||
            _challenge.CurrentShop?.Opening != null) return;
        ClearShopSelection();
        _layout.Hide();
        _activeSkillsView = new ActiveSkillsView();
        _activeSkillsView.Closed += CloseActiveSkills;
        _activeSkillsView.PassiveRequested += OpenPassiveSkills;
        AddChild(_activeSkillsView);
    }

    private void OpenPassiveSkills()
    {
        _activeSkillsView.Hide();
        _activeSkillsView.QueueFree();
        _activeSkillsView = null;
        _passiveSkillsView = new PassiveSkillsView();
        _passiveSkillsView.Closed += CloseActiveSkills;
        _passiveSkillsView.ActiveRequested += () =>
        {
            _passiveSkillsView.Hide();
            _passiveSkillsView.QueueFree();
            _passiveSkillsView = null;
            OpenActiveSkills();
        };
        AddChild(_passiveSkillsView);
    }

    private void CloseActiveSkills()
    {
        if (_activeSkillsView != null)
        {
            _activeSkillsView.Hide();
            _activeSkillsView.QueueFree();
            _activeSkillsView = null;
        }
        if (_passiveSkillsView != null)
        {
            _passiveSkillsView.Hide();
            _passiveSkillsView.QueueFree();
            _passiveSkillsView = null;
        }
        _layout.Show();
        if (_state == ChallengeState.Shopping) ShowShop();
        else RenderMap(_viewedWorld);
    }
}
