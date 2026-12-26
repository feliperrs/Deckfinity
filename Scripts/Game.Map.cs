using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    private enum MapNodeState { Completed, Available, Locked, Skipped }

    private static readonly Vector2[] MapPositions =
    {
        new(223, 151), new(465, 151),
        new(126, 251), new(344, 251), new(562, 251),
        new(223, 351), new(465, 351), new(344, 451)
    };
    private const int MapNodeWidth = 180;
    private const int MapNodeHeight = 70;
    private Control _mapScreen;
    private Label _mapHeading, _mapDetail, _mapHint, _mapEncounterName;
    private Button _mapSeed, _mapConfirm;
    private TextureRect _mapArena, _mapEncounterArt;
    private int? _selectedMapNode;
    private readonly Button[] _mapNodes = new Button[Campaign.NodesPerWorld];
    private readonly TextureRect[] _mapNodeArt = new TextureRect[Campaign.NodesPerWorld];
    private readonly Label[] _mapNodeNames = new Label[Campaign.NodesPerWorld];
    private readonly Label[] _mapNodeStats = new Label[Campaign.NodesPerWorld];
    private readonly Label[] _mapNodeStates = new Label[Campaign.NodesPerWorld];
    private readonly Button[] _worldTabs = new Button[Campaign.WorldCount];
    private readonly Dictionary<(int From, int To), Line2D> _mapLinks = new();
    private int _viewedWorld;

    private void SetupMap()
    {
        _mapScreen = GetNode<Control>("Layout/Map");
        _mapArena = Place(new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            Modulate = new Color("878899"),
            MouseFilter = MouseFilterEnum.Ignore
        }, "Arena", 0, 0, 960, 540, _mapScreen);
        Place(new ColorRect { Color = new Color("090f1b82"), MouseFilter = MouseFilterEnum.Ignore },
            "MapShade", 0, 0, 960, 540, _mapScreen);

        var sidebar = Place(new Panel(), "Sidebar", 684, 10, 264, 520, _mapScreen);
        var skin = CardStyle("101827f5");
        skin.SetBorderWidthAll(1);
        skin.BorderColor = new Color("74654e");
        sidebar.AddThemeStyleboxOverride("panel", skin);
        _mapEncounterName = MapText(sidebar, "EncounterName", 14, 14, 236, 18, "ffe3a5");
        _mapEncounterArt = MapPortrait(sidebar, 14, 48, 236, 133);
        for (int i = 0; i < _worldTabs.Length; i++)
        {
            int world = i + 1;
            var tab = ActionButton($"World{world}", $"World {world}", 20 + i * 101, 62, 94, 32, "26354b", _mapScreen);
            tab.ToggleMode = true;
            tab.AddThemeFontSizeOverride("font_size", 13);
            tab.Pressed += () => RenderMap(_challenge.IsEndless ? MapTabWorld(world - 1) : world);
            _worldTabs[i] = tab;
        }

        _mapSeed = ActionButton("Seed", "Classic", 329, 62, 208, 32, "26354b", _mapScreen);
        _mapSeed.AddThemeFontSizeOverride("font_size", 12);
        _mapSeed.Pressed += () =>
        {
            if (_challenge.CampaignSeed is System.Guid seed)
            {
                DisplayServer.ClipboardSet(ProceduralCampaign.FormatSeed(seed, _challenge.GeneratorVersion));
                _mapSeed.Text = "Seed copied!";
            }
        };
        var detailScroll = Place(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled },
            "DetailsScroll", 14, 195, 236, 213, sidebar);
        _mapDetail = ShopText(detailScroll, "Details", "", 0, 0, 224, 14, "e3eaff");
        _mapDetail.HorizontalAlignment = HorizontalAlignment.Left;
        _mapDetail.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _mapDetail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _mapConfirm = ActionButton("ConfirmRoute", "Confirm Route", 14, 419, 236, 42, "386053", sidebar);
        _mapConfirm.Pressed += () =>
        {
            if (!_mapConfirm.Disabled && _selectedMapNode is int node) ChooseMapEncounter(node);
        };
        var skills = ActionButton("ActiveSkills", "Skills", 14, 473, 114, 34, "26354b", sidebar);
        skills.TooltipText = "Active and Passive Skills";
        skills.AddThemeFontSizeOverride("font_size", 13);
        skills.Pressed += OpenActiveSkills;
        ActionButton("Menu", "Menu", 136, 473, 114, 34, "26354b", sidebar).Pressed += OpenMenu;

        _mapHeading = MapText(_mapScreen, "Heading", 20, 14, 650, 27, "ffe3a5");
        _mapHeading.AddThemeFontOverride("font", UiTypography.Display);
        _mapHint = ShopText(_mapScreen, "Hint", "", 20, 504, 648, 14, "e2edff");
        for (int from = 0; from < Campaign.NodesPerWorld; from++)
            for (int to = from + 1; to < Campaign.NodesPerWorld; to++)
            if (Campaign.StageOf(to) == Campaign.StageOf(from) + 1)
            {
                var line = new Line2D { Width = 3, Antialiased = true, DefaultColor = new Color("5e6b78") };
                var start = MapPositions[from] + new Vector2(0, MapNodeHeight / 2);
                var end = MapPositions[to] - new Vector2(0, MapNodeHeight / 2);
                for (int point = 0; point <= 16; point++)
                {
                    float t = point / 16f;
                    line.AddPoint(new Vector2(Mathf.Lerp(start.X, end.X, t * t * (3 - 2 * t)), Mathf.Lerp(start.Y, end.Y, t)));
                }
                _mapScreen.AddChild(line);
                _mapLinks.Add((from, to), line);
            }

        for (int i = 0; i < _mapNodes.Length; i++)
        {
            int node = i;
            var position = MapPositions[node];
            var button = ActionButton($"Encounter{node}", "", (int)position.X - MapNodeWidth / 2,
                (int)position.Y - MapNodeHeight / 2, MapNodeWidth, MapNodeHeight, "26354b", _mapScreen);
            _mapNodeArt[node] = MapPortrait(button, 5, 5, 60, 60);
            _mapNodeNames[node] = MapText(button, "EnemyName", 72, 6, 103, 12, "edf2ff");
            _mapNodeStats[node] = MapText(button, "Stats", 72, 26, 103, 11, "c2cde1");
            _mapNodeStates[node] = MapText(button, "State", 72, 47, 103, 10, "e2edff");
            button.Pressed += () =>
            {
                if (_state == ChallengeState.Map && !_eventScreen.Visible)
                    RenderMap(_viewedWorld, node);
            };
            _mapNodes[node] = button;
        }
        SetupMapEvents();
    }

    private TextureRect MapPortrait(Control parent, int x, int y, int width, int height) =>
        Place(new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore
        }, "Portrait", x, y, width, height, parent);

    private Label MapText(Control parent, string name, int x, int y, int width, int size, string color)
    {
        var label = ShopText(parent, name, "", x, y, width, size, color);
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return label;
    }

    private void ShowMap()
    {
        ClearShopSelection();
        _state = ChallengeState.Map;
        SetScreen(false);
        RenderMap(Campaign.WorldNumber(_challenge.ChoiceBattle));
        if (_challenge.PendingEvent != null) ShowPendingEvent();
        else _eventScreen.Hide();
    }

    private int MapTabWorld(int index)
    {
        int active = Campaign.WorldNumber(_challenge.ChoiceBattle);
        return System.Math.Max(1, active - Campaign.WorldCount + 1) + index;
    }

    private void RenderMap(int world, int? selection = null)
    {
        int activeWorld = Campaign.WorldNumber(_challenge.ChoiceBattle);
        if (world < 1 || world > activeWorld) return;
        _viewedWorld = world;
        string worldName = _challenge.WorldName(world);
        _mapArena.Texture = BattleScenery.Find(BattleScenery.BiomeKey(worldName));
        _mapSeed.Text = _challenge.CampaignSeed.HasValue
            ? $"{(_challenge.IsEndless ? "Endless" : "Procedural")} V{_challenge.GeneratorVersion} | Copy Seed" : "Classic";
        _mapSeed.Disabled = !_challenge.CampaignSeed.HasValue;
        _mapSeed.TooltipText = _challenge.CampaignSeed is System.Guid currentSeed ? ProceduralCampaign.FormatSeed(currentSeed, _challenge.GeneratorVersion) : "Original campaign";
        var completed = _challenge.Route.Skip((world - 1) * Campaign.BattlesPerWorld)
            .Take(Campaign.BattlesPerWorld).ToHashSet();
        var available = world == activeWorld
            ? _challenge.AvailableEncounters().ToHashSet()
            : new HashSet<int>();
        _selectedMapNode = selection;
        _mapConfirm.Disabled = selection is not int selected || !available.Contains(selected) || _challenge.PendingEvent != null;
        var reachable = new HashSet<int>(available);
        for (int node = 0; node < Campaign.NodesPerWorld; node++)
            if (reachable.Contains(node))
                reachable.UnionWith(_challenge.ConnectionsFrom(world, node));

        _mapHeading.Text = $"{_challenge.WorldDisplay(world)} · {worldName}";
        _mapHeading.TooltipText = _mapHeading.Text;
        _mapHint.Text = world == activeWorld
            ? $"Battle {Campaign.BattleInWorld(_challenge.ChoiceBattle)}/{Campaign.BattlesPerWorld}  ·  Difficulty {CampaignDifficulty.Name(_challenge.Difficulty)}"
            : "World completed";
        for (int i = 0; i < _worldTabs.Length; i++)
        {
            int tabWorld = _challenge.IsEndless ? MapTabWorld(i) : i + 1;
            _worldTabs[i].Text = $"World {tabWorld}";
            _worldTabs[i].Disabled = tabWorld > activeWorld;
            _worldTabs[i].SetPressedNoSignal(tabWorld == world);
        }

        if (_selectedMapNode is int selectedNode)
            DescribeMapEncounter(selectedNode, available.Contains(selectedNode), completed.Contains(selectedNode));
        else
        {
            _mapEncounterName.Text = worldName;
            _mapEncounterName.TooltipText = worldName;
            _mapEncounterArt.Texture = _mapArena.Texture;
            _mapDetail.Text = available.Count > 0
                ? "Inspect any encounter to see its passive, reward and onward routes. Confirm a highlighted encounter to advance."
                : "Review the route taken through this world.";
        }
        _mapDetail.GetParent<ScrollContainer>().ScrollVertical = 0;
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
            bool preview = _selectedMapNode == link.From || _selectedMapNode == link.To &&
                (open || reachable.Contains(link.From) || traversed);
            line.DefaultColor = new Color(preview ? "98eff1" : traversed ? "54cf9a" : open ? "ffda85" :
                reachable.Contains(link.From) && reachable.Contains(link.To) ? "8495aa" : "374453");
            line.Width = preview || traversed || open ? 4 : 2;
        }
        if (_selectedMapNode.HasValue || available.Count > 0)
        {
            var focused = _mapNodes[_selectedMapNode ?? available.Min()];
            if (!_mapConfirm.Disabled)
            {
                focused.FocusNext = focused.GetPathTo(_mapConfirm);
                _mapConfirm.FocusPrevious = _mapConfirm.GetPathTo(focused);
            }
            focused.GrabFocus(hideFocus: true);
        }
        else
            _worldTabs[_challenge.IsEndless ? world - MapTabWorld(0) : world - 1].GrabFocus(hideFocus: true);
    }

    private void RenderMapNode(int node, MapNodeState status)
    {
        var button = _mapNodes[node];
        var encounter = _challenge.MapEncounterAt(_viewedWorld, node);
        var enemy = encounter.Opponent;
        int battle = (_viewedWorld - 1) * Campaign.BattlesPerWorld + Campaign.StageOf(node);
        int reward = _challenge.CalculateReward(battle, 0, 0).BaseReward;
        var mapEvent = _challenge.EventAt(_viewedWorld, node);
        bool visitedEvent = _challenge.EventHistory.Any(entry => entry.Battle == battle && entry.Node == node);
        bool latest = status == MapNodeState.Completed && _viewedWorld == Campaign.WorldNumber(_challenge.ChoiceBattle) &&
            _challenge.Route.Count > 0 && _challenge.Route[^1] == node;
        bool inspected = _selectedMapNode == node;
        string marker = inspected && status == MapNodeState.Available ? "Selected" : latest ? "Last battle" : status.ToString();
        string stateDetail = mapEvent.HasValue ? " · Event" : enemy.Category is "Elite" or "Boss" ? $" · {enemy.Category}" : "";
        _mapNodeArt[node].Texture = EnemyPortrait(enemy.ModelName ?? enemy.Name, encounter.Portrait, _enemies);
        _mapNodeArt[node].Modulate = new Color(status switch
        {
            MapNodeState.Skipped => "707886",
            MapNodeState.Locked => "a2a8b6",
            _ => "ffffff"
        });
        _mapNodeNames[node].Text = enemy.Name;
        _mapNodeStats[node].Text = $"{EndlessCampaign.DisplayNumber(enemy.Health)} HP · {reward} coins";
        _mapNodeStates[node].Text = marker + stateDetail;
        button.TooltipText = $"{enemy.Name} · {enemy.Category}\n{marker} · {enemy.Health} HP\n{enemy.Description}\nBase reward: {reward} coins" +
            (mapEvent is CampaignEventKind kind ? $"\n{(visitedEvent ? "Completed event" : "Event")}: {CampaignEvents.Info(kind).Name}" : "");
        button.FocusNext = new NodePath("");
        string fill = status switch
        {
            MapNodeState.Completed => "142a28",
            MapNodeState.Available when _selectedMapNode == node => "17383d",
            MapNodeState.Available => "29251e",
            MapNodeState.Locked => "1b2432",
            _ => "131a25"
        };
        string border = status switch
        {
            MapNodeState.Completed => "54cf9a",
            MapNodeState.Available when _selectedMapNode == node => "98eff1",
            MapNodeState.Available => "ffda85",
            _ => enemy.Category == "Boss" ? "bb6676" : status == MapNodeState.Locked ? "6a7a92" : "46515d"
        };
        _mapNodeStates[node].AddThemeColorOverride("font_color", new Color(border).Lightened(0.16f));
        foreach (string style in new[] { "normal", "hover", "pressed", "disabled" })
        {
            var box = CardStyle(fill);
            box.BorderColor = new Color(inspected ? "98eff1" : border);
            box.SetBorderWidthAll(inspected ? 2 : 1);
            if (style == "hover") box.BgColor = box.BgColor.Lightened(0.12f);
            if (style == "pressed") box.BgColor = box.BgColor.Darkened(0.12f);
            button.AddThemeStyleboxOverride(style, box);
        }
    }

    private void DescribeMapEncounter(int node, bool available, bool completed)
    {
        var encounter = _challenge.MapEncounterAt(_viewedWorld, node);
        var enemy = encounter.Opponent;
        int battle = (_viewedWorld - 1) * Campaign.BattlesPerWorld + Campaign.StageOf(node);
        int reward = _challenge.CalculateReward(battle, 0, 0).BaseReward;
        _mapEncounterName.Text = enemy.Name;
        _mapEncounterName.TooltipText = enemy.Name;
        _mapEncounterArt.Texture = EnemyPortrait(enemy.ModelName ?? enemy.Name, encounter.Portrait, _enemies);
        _mapDetail.Text = $"{enemy.Category} · {EndlessCampaign.DisplayNumber(enemy.Health)} HP · {reward} coins\n\n{enemy.Description}";
        if (!completed && battle > 1)
            _mapDetail.Text += "\nShop before battle";
        if (!available && !completed)
            _mapDetail.Text += "\nUnavailable this turn";
        if (_challenge.EventAt(_viewedWorld, node) is CampaignEventKind kind)
            _mapDetail.Text += $"\nEvent: {CampaignEvents.Info(kind).Name}";
        var next = _challenge.ConnectionsFrom(_viewedWorld, node);
        if (next.Count > 0)
            _mapDetail.Text += "\n\nOpens paths to\n" + string.Join("\n", next.Select(index =>
                _challenge.MapEncounterAt(_viewedWorld, index).Opponent.Name));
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
