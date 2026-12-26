using Godot;
using System;

public partial class ProgressionHub : Control
{
    public enum Page { Player, Decks, Cards, Artifacts, Equipment, Stones }
    public Page InitialPage { get; set; }
    public event Action Closed;
    private readonly Button[] _tabs = new Button[6];
    private CenterContainer _holder;
    private Control _current;

    public override void _Ready()
    {
        Name = "ProgressionHub";
        CustomMinimumSize = new Vector2(960, 540);
        Theme = ProgressionUi.Theme();
        AddChild(new ColorRect { Color = new Color("101827"), Size = new Vector2(960, 540), MouseFilter = MouseFilterEnum.Ignore });
        var strip = new Panel { Position = new Vector2(8, 5), Size = new Vector2(944, 39), MouseFilter = MouseFilterEnum.Ignore };
        strip.AddThemeStyleboxOverride("panel", ProgressionUi.Panel("19283b", "a88958"));
        AddChild(strip);
        var group = new ButtonGroup();
        foreach (Page page in Enum.GetValues<Page>())
        {
            var tab = new Button { Name = page.ToString(), Text = page == Page.Artifacts ? "Special Cards" : page.ToString(), ToggleMode = true, ButtonGroup = group,
                Position = new Vector2(14 + (int)page * 135, 9), Size = new Vector2(130, 31) };
            tab.Pressed += () => Open(page);
            AddChild(tab);
            _tabs[(int)page] = tab;
        }
        var back = new Button { Name = "CloseProgression", Text = "Main Menu", Position = new Vector2(833, 9), Size = new Vector2(113, 31) };
        back.Pressed += () => Closed?.Invoke();
        AddChild(back);
        _holder = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore, Name = "PageContent" };
        AddChild(_holder);
        Open(InitialPage);
    }

    private void SelectTab(Page page)
    {
        foreach (var tab in _tabs) tab.SetPressedNoSignal(false);
        _tabs[(int)page].SetPressedNoSignal(true);
    }

    private void Open(Page page)
    {
        SelectTab(page);
        switch (page)
        {
            case Page.Player:
                var player = new PlayerProgressionView();
                player.Closed += Close;
                player.ActiveSkillsRequested += () => OpenPlayerSkills(false);
                player.PassiveSkillsRequested += () => OpenPlayerSkills(true);
                ShowPage(player);
                break;
            case Page.Decks:
                var decks = new DeckSkillsView { AllowDeckSelection = true };
                decks.Closed += Close;
                ShowPage(decks);
                break;
            case Page.Cards:
                var cards = new CardProgressionView();
                cards.Closed += Close;
                ShowPage(cards);
                break;
            case Page.Artifacts:
                var artifacts = new ArtifactProgressionView();
                artifacts.Closed += Close;
                ShowPage(artifacts);
                break;
            case Page.Equipment:
            case Page.Stones:
                var equipment = new EquipmentInventoryView { InitialStones = page == Page.Stones };
                equipment.Closed += Close;
                equipment.StoneScreenChanged += stones => SelectTab(stones ? Page.Stones : Page.Equipment);
                ShowPage(equipment);
                break;
        }
    }

    private void OpenPlayerSkills(bool passive)
    {
        if (passive)
        {
            var skills = new PassiveSkillsView();
            skills.Closed += () => Open(Page.Player);
            skills.ActiveRequested += () => OpenPlayerSkills(false);
            ShowPage(skills);
        }
        else
        {
            var skills = new ActiveSkillsView();
            skills.Closed += () => Open(Page.Player);
            skills.PassiveRequested += () => OpenPlayerSkills(true);
            ShowPage(skills);
        }
    }

    private void ShowPage(Control content)
    {
        if (_current != null) { _holder.RemoveChild(_current); _current.QueueFree(); }
        _current = content;
        _holder.AddChild(content);
        content.MinimumSizeChanged += FitPage;
        FitPage();
        Callable.From(FitPage).CallDeferred();
    }

    private void FitPage()
    {
        if (_current == null || !IsInstanceValid(_current)) return;
        Vector2 minimum = _current.GetCombinedMinimumSize();
        var size = new Vector2(Mathf.Max(1, minimum.X), Mathf.Max(1, minimum.Y));
        float scale = Mathf.Min(1f, Mathf.Min(948f / size.X, 488f / size.Y));
        _holder.Size = size;
        _holder.Scale = Vector2.One * scale;
        _holder.Position = new Vector2((960 - size.X * scale) / 2, 47 + (488 - size.Y * scale) / 2);
    }

    private void Close() => Closed?.Invoke();

    public override void _UnhandledInput(InputEvent input)
    {
        if (!input.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
