using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    private enum MapNodeState { Completed, Available, Locked, Skipped }

    private static readonly Vector2[] MapPositions =
    {
        new(445, 121), new(735, 121),
        new(345, 231), new(590, 231), new(835, 231),
        new(445, 341), new(735, 341), new(590, 451)
    };
    private const int MapNodeWidth = 190;
    private const int MapNodeHeight = 78;
    private Control _mapScreen;
    private Label _mapHeading, _mapDetail, _mapHint;
    private Button _mapSeed;
    private readonly Button[] _mapNodes = new Button[Campaign.NodesPerWorld];
    private readonly Button[] _worldTabs = new Button[Campaign.WorldCount];
    private readonly Dictionary<(int From, int To), Line2D> _mapLinks = new();
    private int _viewedWorld;

    private void SetupMap()
    {
        _mapScreen = GetNode<Control>("Layout/Map");
        Place(new TextureRect
        {
            Texture = _battle.GetNode<TextureRect>("Arena").Texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Modulate = new Color("34445e")
        }, "Arena", 220, 0, 740, 540, _mapScreen);

        var sidebar = Place(new Panel(), "Sidebar", 0, 0, 220, 540, _mapScreen);
        var skin = CardStyle("0b1529");
        skin.SetBorderWidthAll(2);
        skin.BorderColor = new Color("e9b658");
        sidebar.AddThemeStyleboxOverride("panel", skin);
        ShopText(sidebar, "Title", "CAMPAIGN MAP", 0, 20, 220, 23, "ffda85");
        for (int i = 0; i < _worldTabs.Length; i++)
        {
            int world = i + 1;
            var tab = ActionButton($"World{world}", $"World {world}", 10 + i * 67, 62, 64, 34, "26354b", sidebar);
            tab.AddThemeFontSizeOverride("font_size", 13);
            tab.Pressed += () => RenderMap(_challenge.IsEndless ? MapTabWorld(world - 1) : world);
            _worldTabs[i] = tab;
        }

        _mapSeed = ActionButton("Seed", "Classic", 15, 98, 190, 26, "26354b", sidebar);
        _mapSeed.AddThemeFontSizeOverride("font_size", 12);
        _mapSeed.Pressed += () =>
        {
            if (_challenge.CampaignSeed is System.Guid seed)
            {
                DisplayServer.ClipboardSet(ProceduralCampaign.FormatSeed(seed, _challenge.GeneratorVersion));
                _mapSeed.Text = "Seed copied!";
            }
        };
        var legend = new[] { ("Completed", "54cf9a"), ("Available", "ffda85"), ("Locked", "aebbc9"),
            ("Skipped", "778391"), ("Boss", "ff828e") };
        for (int i = 0; i < legend.Length; i++)
        {
            int y = 144 + i * 25;
            Place(new ColorRect { Color = new Color(legend[i].Item2) }, $"Swatch{i}", 23, y + 4, 12, 12, sidebar);
            var label = ShopText(sidebar, $"Legend{i}", legend[i].Item1, 44, y, 160, 15, legend[i].Item2);
            label.HorizontalAlignment = HorizontalAlignment.Left;
        }
        Place(new ColorRect { Color = new Color("35506a") }, "Divider", 16, 278, 188, 2, sidebar);
        _mapDetail = ShopText(sidebar, "Details", "", 14, 292, 192, 14);
        _mapDetail.Size = new Vector2(192, 168);
        _mapDetail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var skills = ActionButton("ActiveSkills", "Skills", 18, 470, 96, 46, "294268", sidebar);
        skills.TooltipText = "Active and Passive Skills";
        skills.AddThemeFontSizeOverride("font_size", 13);
        skills.Pressed += OpenActiveSkills;
        ActionButton("Menu", "Menu", 120, 470, 82, 46, "194764", sidebar).Pressed += OpenMenu;

        _mapHeading = ShopText(_mapScreen, "Heading", "", 220, 15, 740, 28, "ffda85");
        _mapHint = ShopText(_mapScreen, "Hint", "", 220, 505, 740, 15, "e2edff");
        for (int from = 0; from < Campaign.NodesPerWorld; from++)
            for (int to = from + 1; to < Campaign.NodesPerWorld; to++)
            if (Campaign.StageOf(to) == Campaign.StageOf(from) + 1)
            {
                var line = new Line2D { Width = 3, Antialiased = true, DefaultColor = new Color("5e6b78") };
                line.AddPoint(MapPositions[from] + new Vector2(0, MapNodeHeight / 2));
                line.AddPoint(MapPositions[to] - new Vector2(0, MapNodeHeight / 2));
                _mapScreen.AddChild(line);
                _mapLinks.Add((from, to), line);
            }

        for (int i = 0; i < _mapNodes.Length; i++)
        {
            int node = i;
            var position = MapPositions[node];
            var button = ActionButton($"Encounter{node}", "", (int)position.X - MapNodeWidth / 2,
                (int)position.Y - MapNodeHeight / 2, MapNodeWidth, MapNodeHeight, "26354b", _mapScreen);
            button.AddThemeFontSizeOverride("font_size", 14);
            button.AddThemeColorOverride("font_disabled_color", new Color("e2edff"));
            button.Pressed += () => ChooseMapEncounter(node);
            button.MouseEntered += () => DescribeMapEncounter(node);
            button.FocusEntered += () => DescribeMapEncounter(node);
            _mapNodes[node] = button;
        }
        SetupMapEvents();
    }

    private void ShowMap()
    {
        ClearShopSelection();
        _state = ChallengeState.Map;
        _defeat.Hide();
        SetScreen(false, false);
        RenderMap(Campaign.WorldNumber(_challenge.ChoiceBattle));
        if (_challenge.PendingEvent != null) ShowPendingEvent();
        else _eventScreen.Hide();
    }

    private int MapTabWorld(int index)
    {
        int active = Campaign.WorldNumber(_challenge.ChoiceBattle);
        return System.Math.Max(1, active - Campaign.WorldCount + 1) + index;
    }

    private void RenderMap(int world)
    {
        int activeWorld = Campaign.WorldNumber(_challenge.ChoiceBattle);
        if (world < 1 || world > activeWorld) return;
        _viewedWorld = world;
        _mapSeed.Text = _challenge.CampaignSeed.HasValue
            ? $"{(_challenge.IsEndless ? "Endless" : "Procedural")} V{_challenge.GeneratorVersion} | Copy Seed" : "Classic";
        _mapSeed.Disabled = !_challenge.CampaignSeed.HasValue;
        _mapSeed.TooltipText = _challenge.CampaignSeed is System.Guid currentSeed ? ProceduralCampaign.FormatSeed(currentSeed, _challenge.GeneratorVersion) : "Original campaign";
        var completed = _challenge.Route.Skip((world - 1) * Campaign.BattlesPerWorld)
            .Take(Campaign.BattlesPerWorld).ToHashSet();
        var available = world == activeWorld
            ? _challenge.AvailableEncounters().ToHashSet()
            : new HashSet<int>();
        var reachable = new HashSet<int>(available);
        for (int node = 0; node < Campaign.NodesPerWorld; node++)
            if (reachable.Contains(node))
                reachable.UnionWith(_challenge.ConnectionsFrom(world, node));

        _mapHeading.Text = $"{_challenge.WorldDisplay(world)} · {_challenge.WorldName(world)} | Difficulty {CampaignDifficulty.Name(_challenge.Difficulty)}";
        _mapHint.Text = world == activeWorld ? "Choose a connected encounter. Event paths are marked in green." : "World completed";
        for (int i = 0; i < _worldTabs.Length; i++)
        {
            int tabWorld = _challenge.IsEndless ? MapTabWorld(i) : i + 1;
            _worldTabs[i].Text = $"World {tabWorld}";
            _worldTabs[i].Disabled = tabWorld > activeWorld;
        }

        _mapDetail.Text = "Hover over an encounter to view its passive ability and base reward.";
        for (int node = 0; node < _mapNodes.Length; node++)
        {
            var status = completed.Contains(node) ? MapNodeState.Completed :
                available.Contains(node) ? MapNodeState.Available :
                reachable.Contains(node) ? MapNodeState.Locked : MapNodeState.Skipped;
            RenderMapNode(node, status);
        }
        foreach (var (link, line) in _mapLinks)
        {
            line.Visible = _challenge.ConnectionsFrom(world, link.From).Contains(link.To);
            if (!line.Visible) continue;
            bool traversed = completed.Contains(link.From) && completed.Contains(link.To);
            bool open = completed.Contains(link.From) && available.Contains(link.To);
            line.DefaultColor = new Color(traversed ? "54cf9a" : open ? "ffda85" :
                reachable.Contains(link.From) && reachable.Contains(link.To) ? "8495aa" : "374453");
            line.Width = traversed || open ? 5 : 3;
        }
        if (available.Count > 0)
            _mapNodes[available.Min()].GrabFocus(hideFocus: true);
        else
            _worldTabs[_challenge.IsEndless ? world - MapTabWorld(0) : world - 1].GrabFocus(hideFocus: true);
    }

    private void RenderMapNode(int node, MapNodeState status)
    {
        var button = _mapNodes[node];
        var enemy = _challenge.MapEncounterAt(_viewedWorld, node).Opponent;
        int battle = (_viewedWorld - 1) * Campaign.BattlesPerWorld + Campaign.StageOf(node);
        int reward = _challenge.CalculateReward(battle, 0, 0).BaseReward;
        var mapEvent = _challenge.EventAt(_viewedWorld, node);
        bool visitedEvent = _challenge.EventHistory.Any(entry => entry.Battle == battle && entry.Node == node);
        string eventLabel = mapEvent.HasValue ? visitedEvent ? " · Event completed" : " · Event" : "";
        button.Text = $"{enemy.Category} · {enemy.Name}\n{EndlessCampaign.DisplayNumber(enemy.Health)} HP · {reward} base coins\n{status}{eventLabel}";
        button.AddThemeFontSizeOverride("font_size", _challenge.Mode != CampaignMode.Classic ? 11 : 14);
        button.TooltipText = $"{enemy.Name}\n{enemy.Health} HP\n{enemy.Description}\nBase reward: {reward} coins" +
            (mapEvent is CampaignEventKind kind ? $"\nEvent: {CampaignEvents.Info(kind).Name}" : "");
        button.Disabled = status != MapNodeState.Available;
        string fill = status switch
        {
            MapNodeState.Completed => "174b40",
            MapNodeState.Available => enemy.Category == "Boss" ? "7c263b" : "69521c",
            MapNodeState.Locked => "283747",
            _ => "17202b"
        };
        string border = status switch
        {
            MapNodeState.Completed => "54cf9a",
            MapNodeState.Available when mapEvent.HasValue => "9be5bd",
            MapNodeState.Available => "ffda85",
            _ => enemy.Category == "Boss" ? "c54a5a" : status == MapNodeState.Locked ? "8495aa" : "46515d"
        };
        foreach (string style in new[] { "normal", "hover", "pressed", "disabled" })
        {
            var box = CardStyle(fill);
            box.BorderColor = new Color(border);
            box.SetBorderWidthAll(2);
            if (style == "hover") box.BgColor = box.BgColor.Lightened(0.12f);
            if (style == "pressed") box.BgColor = box.BgColor.Darkened(0.12f);
            button.AddThemeStyleboxOverride(style, box);
        }
    }

    private void DescribeMapEncounter(int node)
    {
        var enemy = _challenge.MapEncounterAt(_viewedWorld, node).Opponent;
        int battle = (_viewedWorld - 1) * Campaign.BattlesPerWorld + Campaign.StageOf(node);
        int reward = _challenge.CalculateReward(battle, 0, 0).BaseReward;
        _mapDetail.Text = $"{enemy.Name} · {enemy.Category}\n{EndlessCampaign.DisplayNumber(enemy.Health)} HP\n\n{enemy.Description}\n\nBase reward: {reward} coins";
        if (_challenge.EventAt(_viewedWorld, node) is CampaignEventKind kind)
            _mapDetail.Text += $"\nEvent: {CampaignEvents.Info(kind).Name}";
    }

    private void ChooseMapEncounter(int node)
    {
        if (_state != ChallengeState.Map || _viewedWorld != Campaign.WorldNumber(_challenge.ChoiceBattle) ||
            !_challenge.TryChooseMapEncounter(node)) return;
        if (_challenge.PendingEvent != null)
        {
            ShowPendingEvent();
            return;
        }
        if (_challenge.Reward == null)
            ResetDeck();
        else
            ShowShop();
    }
}
