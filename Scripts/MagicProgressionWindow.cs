using Godot;
using System;
using System.Linq;

public partial class MagicProgressionWindow : AcceptDialog
{
    public MagicCardFamily Family { get; init; }
    public event Action<EquipmentInventory> ProfileChanged;
    private EquipmentInventory _profile;
    private MagicCardIdentity[] _entries = [];
    private LineEdit _search;
    private OptionButton _cards;
    private Label _details, _status;
    private Button _prestige;
    private ConfirmationDialog _confirm;
    private MagicCardProgress _pending, _appliedBefore, _appliedAfter;

    public override void _Ready()
    {
        Title = $"{new MagicCardIdentity(Family, 0).Category} Progression";
        Name = "MagicProgression";
        OkButtonText = "Close";
        var theme = new Theme { DefaultFont = UiTypography.Interface.DefaultFont, DefaultFontSize = 14 };
        var frame = ProgressionUi.Panel("131f32", "9f865d");
        frame.ContentMarginLeft = frame.ContentMarginRight = 14;
        frame.ContentMarginTop = frame.ContentMarginBottom = 12;
        theme.SetStylebox("panel", "AcceptDialog", frame);
        theme.SetStylebox("embedded_border", "Window", frame);
        Theme = theme;
        Confirmed += QueueFree;
        Canceled += QueueFree;
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(430, 0) };
        box.AddThemeConstantOverride("separation", 8);
        AddChild(box);
        _search = new LineEdit { Name = "MagicCardSearch", PlaceholderText = "Search card", ClearButtonEnabled = true };
        _search.TextChanged += _ => RefreshCards();
        box.AddChild(_search);
        _cards = new OptionButton { Name = "MasteryCard", FitToLongestItem = false, ClipText = true };
        _cards.ItemSelected += _ => RefreshDetails();
        box.AddChild(_cards);
        _details = new Label { Name = "MasteryDetails", AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(430, 155) };
        _details.AddThemeColorOverride("font_color", new Color("dbe7f5"));
        box.AddChild(_details);
        _status = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        box.AddChild(_status);
        _prestige = new Button { Name = "PrestigeMagicCard", Text = "Prestige", Disabled = true };
        _prestige.Pressed += ConfirmPrestige;
        box.AddChild(_prestige);
        _confirm = new ConfirmationDialog { Name = "ConfirmMagicPrestige", Title = "Prestige Card", DialogAutowrap = true };
        _confirm.Confirmed += ApplyPrestige;
        AddChild(_confirm);
        try { _profile = EquipmentStore.Load(); }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not load card progression.";
        }
        RefreshCards();
    }

    private MagicCardProgress Selected => _profile != null && _cards.Selected >= 0 && _cards.Selected < _entries.Length
        ? _profile.MagicCardAt(_entries[_cards.Selected]) : null;

    private void RefreshCards()
    {
        var selected = Selected?.Identity;
        _entries = MagicCardIdentity.Catalog.Where(card => card.Family == Family &&
            card.Name.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(card => card.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        _cards.Clear();
        foreach (var card in _entries) _cards.AddItem(card.Name);
        int index = selected.HasValue ? Array.IndexOf(_entries, selected.Value) : -1;
        if (_entries.Length > 0) _cards.Select(Math.Max(0, index));
        _cards.Disabled = _entries.Length == 0;
        RefreshDetails();
    }

    private void RefreshDetails()
    {
        var card = Selected;
        _prestige.Disabled = card?.Level != MagicCardProgress.MaxLevel;
        if (card == null)
        {
            _details.Text = _profile == null ? "" : "No matching cards.";
            return;
        }
        int required = MagicCardProgress.RequiredExperience(card.Level);
        string xp = required == 0 ? "Max level" : $"{card.Experience} / {required} XP";
        var before = _appliedAfter == card ? _appliedBefore : card with { Level = MagicCardProgress.MaxLevel };
        var after = _appliedAfter == card ? card : PrestigeResult(card);
        string timing = Family == MagicCardFamily.Blessing ? "XP per encounter entered with this Blessing active." :
            "XP per successful use. Best bonus in this family applies for the battle.";
        _details.Text = $"{card.Identity.Name} · Lv. {card.Level} · Prestige {card.Prestige}\n{xp} · {card.BonusDisplay()}\n\n" +
            $"+{card.Identity.ExperiencePerUse} {timing}\n\n" +
            (_appliedAfter == card ? "Prestige applied" : required == 0 ? "Prestige preview" : "Prestige preview at level 100") +
            $"\n{before.BonusDisplay()} → {after.BonusDisplay()}\n" +
            (_appliedAfter == card ? "Level 1 · 0 XP" : required == 0 ? "Resets to level 1 with 0 XP." : "Reach level 100 to prestige.");
    }

    private static MagicCardProgress PrestigeResult(MagicCardProgress card) => card with
        { Level = 1, Experience = 0, Prestige = card.Prestige + 1 };

    private void ConfirmPrestige()
    {
        _pending = Selected;
        if (_pending?.Level != MagicCardProgress.MaxLevel) return;
        var next = PrestigeResult(_pending);
        _confirm.DialogText = $"{_pending.Identity.Name}\nPrestige {_pending.Prestige} → {next.Prestige}\n" +
            $"Level 100 → 1 · XP resets to 0\n{_pending.BonusDisplay()} → {next.BonusDisplay()}";
        _confirm.PopupCentered(new Vector2I(400, 180));
    }

    private void ApplyPrestige()
    {
        if (_pending == null) return;
        try
        {
            var before = _pending;
            bool changed = EquipmentStore.Update(profile => profile.MagicCardAt(before.Identity) == before &&
                profile.TryPrestigeMagicCard(before.Identity), out _profile);
            if (changed)
            {
                _appliedBefore = before;
                _appliedAfter = _profile.MagicCardAt(before.Identity);
                ProfileChanged?.Invoke(_profile);
            }
            _status.Text = changed ? "" : "Card progression changed. Select the card and try again.";
            RefreshDetails();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save prestige. Try again.";
        }
    }
}
