using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using BigInteger = System.Numerics.BigInteger;

public partial class BestiaryView : VBoxContainer
{
    public event Action Closed;
    private enum Page { Enemies, Biomes, Passives }
    private Page _page;
    private BestiaryIndex _all;
    private BestiaryIndex _filtered;
    private RunStatistics[] _runs;
    private OptionButton _mode, _category, _biome, _passive, _discovery;
    private LineEdit _search;
    private Label _progress;
    private Label _detailHeading;
    private Label _detailSubtitle;
    private Button _returnToResults, _openPassive;
    private Button _clearFilters;
    private OptionButton _passiveLinks;
    private Passive[] _linkedPassives = [];
    private Passive? _passiveJump;
    private string _enemyBeforeJump;
    private ItemList _list;
    private RichTextLabel _details;
    private TextureRect _portrait;
    private Texture2D _atlas;
    private readonly Button[] _pageButtons = new Button[3];
    private readonly List<BestiaryProgress> _visibleEnemies = new();
    private readonly List<BestiaryBiomeProgress> _visibleBiomes = new();
    private readonly List<Passive> _visiblePassives = new();
    private static readonly string[] Categories = { "Normal", "Elite", "Boss" };

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(940, 510);
        AddThemeConstantOverride("separation", 7);
        var title = new Label { Text = "Bestiary" };
        title.AddThemeFontSizeOverride("font_size", 28);
        title.AddThemeFontOverride("font", UiTypography.Display);
        title.AddThemeColorOverride("font_color", new Color("f4d89f"));
        AddChild(title);
        try
        {
            _runs = EquipmentStore.Load().Statistics.Runs.Values.ToArray();
            _all = new BestiaryIndex(_runs);
            _filtered = _all;
            _atlas = Game.BattleTexture("Enemies");
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            AddChild(new Label { Text = "Could not load the bestiary. Return and try again." });
            AddBack();
            return;
        }

        var pages = new HBoxContainer();
        AddChild(pages);
        foreach (Page page in Enum.GetValues<Page>())
        {
            var button = new Button { Text = page.ToString(), ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            button.AddThemeStyleboxOverride("pressed", Frame("263848", "9b8052", 5));
            button.AddThemeColorOverride("font_pressed_color", new Color("f4d89f"));
            button.Pressed += () => { _passiveJump = null; _page = page; Refresh(); };
            pages.AddChild(button);
            _pageButtons[(int)page] = button;
        }

        var searchRow = new HBoxContainer();
        AddChild(searchRow);
        _search = new LineEdit { Name = "BestiarySearch", PlaceholderText = "Search name, passive or effect",
            ClearButtonEnabled = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 3 };
        searchRow.AddChild(_search);
        _category = Picker(searchRow, "All Categories", Categories);
        _category.Name = "CategoryFilter";
        _search.TextChanged += _ => Refresh();

        var moreFilters = new Button { Text = "More filters", ToggleMode = true };
        searchRow.AddChild(moreFilters);
        var filters = new HBoxContainer { Visible = false };
        AddChild(filters);
        moreFilters.Toggled += expanded =>
        {
            filters.Visible = expanded;
            moreFilters.Text = expanded ? "Hide filters" : "More filters";
        };
        _mode = Picker(filters, "All Modes", Enum.GetNames<CampaignMode>());
        _biome = Picker(filters, "All Biomes", BestiaryCatalog.Biomes.Select(b => b.Name));
        _passive = Picker(filters, "All Passives", Enum.GetValues<Passive>().Select(BestiaryCatalog.PassiveName));
        _discovery = Picker(filters, "All Discovery States", Enum.GetNames<BestiaryDiscovery>());
        _clearFilters = new Button { Name = "BestiaryClearFilters", Text = "Clear filters" };
        _clearFilters.Pressed += ClearFilters;
        searchRow.AddChild(_clearFilters);

        _progress = new Label();
        _progress.AddThemeFontSizeOverride("font_size", 13);
        _progress.AddThemeColorOverride("font_color", new Color("b5bfcb"));
        AddChild(_progress);

        var content = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("separation", 12);
        AddChild(content);
        _list = new ItemList { Name = "BestiaryResults", CustomMinimumSize = new Vector2(252, 0), SizeFlagsVertical = SizeFlags.ExpandFill };
        _list.AddThemeStyleboxOverride("panel", Frame("151f2c", "384959", 8));
        _list.AddThemeStyleboxOverride("selected", Frame("384354", "b99657", 4));
        _list.AddThemeStyleboxOverride("selected_focus", Frame("384354", "f4d89f", 4));
        _list.AddThemeStyleboxOverride("focus", Frame("151f2c00", "718398", 0));
        _list.AddThemeConstantOverride("v_separation", 14);
        _list.ItemSelected += index => Select((int)index);
        content.AddChild(_list);

        var dossierPanel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        dossierPanel.AddThemeStyleboxOverride("panel", Frame("192533", "46596a", 12));
        content.AddChild(dossierPanel);
        var dossier = new VBoxContainer();
        dossier.AddThemeConstantOverride("separation", 9);
        dossierPanel.AddChild(dossier);
        var identity = new HBoxContainer();
        identity.AddThemeConstantOverride("separation", 14);
        dossier.AddChild(identity);
        var imagePanel = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        imagePanel.AddThemeStyleboxOverride("panel", Frame("25394c", "4d6377", 2));
        _portrait = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        imagePanel.AddChild(_portrait);
        identity.AddChild(imagePanel);
        var heading = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        identity.AddChild(heading);
        _detailHeading = new Label { Name = "DetailHeading", ClipText = true };
        _detailHeading.AddThemeFontOverride("font", UiTypography.Display);
        _detailHeading.AddThemeFontSizeOverride("font_size", 26);
        _detailHeading.AddThemeColorOverride("font_color", new Color("f4d89f"));
        heading.AddChild(_detailHeading);
        _detailSubtitle = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _detailSubtitle.AddThemeFontSizeOverride("font_size", 14);
        _detailSubtitle.AddThemeColorOverride("font_color", new Color("bdcad8"));
        heading.AddChild(_detailSubtitle);
        var navigation = new HBoxContainer();
        heading.AddChild(navigation);
        _passiveLinks = new OptionButton { Name = "PassiveLinks", Visible = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        navigation.AddChild(_passiveLinks);
        _openPassive = new Button { Name = "OpenPassive", Visible = false };
        _openPassive.AddThemeStyleboxOverride("normal", Frame("334957", "ba975c", 5));
        _openPassive.AddThemeStyleboxOverride("hover", Frame("425d6b", "f4d89f", 5));
        _openPassive.AddThemeColorOverride("font_color", new Color("ffe7b7"));
        _openPassive.Pressed += JumpToPassive;
        navigation.AddChild(_openPassive);
        _returnToResults = new Button { Name = "ReturnToResults", Text = "Back to enemy results", Visible = false };
        _returnToResults.Pressed += ReturnToEnemyResults;
        navigation.AddChild(_returnToResults);
        dossier.AddChild(new HSeparator());
        _details = new RichTextLabel { Name = "BestiaryDetails", SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill, ScrollActive = true, SelectionEnabled = true, BbcodeEnabled = true };
        _details.AddThemeConstantOverride("line_separation", 5);
        _details.AddThemeColorOverride("default_color", new Color("e2eaf3"));
        dossier.AddChild(_details);

        AddBack();
        foreach (var picker in new[] { _category, _biome, _passive, _discovery }) picker.ItemSelected += _ => Refresh();
        _mode.ItemSelected += _ =>
        {
            _filtered = _mode.Selected == 0 ? _all :
                new BestiaryIndex(_runs.Where(run => (int)run.Mode == _mode.Selected - 1));
            Refresh();
        };
        Refresh();
    }

    private void ClearFilters()
    {
        _search.Clear();
        foreach (var picker in new[] { _category, _biome, _passive, _discovery, _mode })
            picker.Select(0);
        _filtered = _all;
        Refresh();
    }

    private static StyleBoxFlat Frame(string background, string border, int padding)
    {
        var style = new StyleBoxFlat { BgColor = new Color(background), BorderColor = new Color(border) };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(8);
        foreach (Side side in Enum.GetValues<Side>()) style.SetContentMargin(side, padding);
        return style;
    }

    private void AddBack()
    {
        var button = new Button { Text = "Back", CustomMinimumSize = new Vector2(0, 32) };
        button.Pressed += () => Closed?.Invoke();
        AddChild(button);
    }

    private static OptionButton Picker(Control parent, string all, IEnumerable<string> options)
    {
        var picker = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true };
        picker.AddItem(all);
        foreach (string option in options) picker.AddItem(option);
        parent.AddChild(picker);
        return picker;
    }

    private bool SearchMatches(string text) => _search.Text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
        .All(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
    private bool DiscoveryMatches(BestiaryDiscovery discovery) => _discovery.Selected == 0 ||
        _discovery.Selected - 1 == (int)discovery;
    private bool ModeMatches(BestiaryEnemy entry) => _mode.Selected == 0 || entry.Supports((CampaignMode)(_mode.Selected - 1));
    private bool CategoryMatches(BestiaryEnemy entry) => _category.Selected == 0 || entry.Category == Categories[_category.Selected - 1];
    private bool BiomeMatches(BestiaryProgress progress)
    {
        if (_biome.Selected == 0) return true;
        string name = BestiaryCatalog.Biomes[_biome.Selected - 1].Name;
        return progress.Enemy.Biomes.Contains(name) || progress.Variants.Values.Any(variant => variant.Biome == name);
    }
    private static Passive[] VisiblePassives(BestiaryProgress progress)
    {
        if (progress.Discovery == BestiaryDiscovery.Undiscovered) return [];
        var observed = progress.Variants.Values.Select(variant => variant.Passive).Distinct().Order().ToArray();
        return observed.Length == 0 && progress.Enemy.Classic ? progress.Enemy.Passives : observed;
    }

    private void Refresh(string enemyToRestore = null)
    {
        if (_list == null) return;
        for (int i = 0; i < _pageButtons.Length; i++)
            _pageButtons[i].SetPressedNoSignal(i == (int)_page);
        _category.Disabled = _page != Page.Enemies;
        _biome.Disabled = _page == Page.Passives;
        _passive.Disabled = _page != Page.Enemies;
        _search.Editable = !_passiveJump.HasValue;
        _mode.Disabled = _passiveJump.HasValue;
        _discovery.Disabled = _passiveJump.HasValue;
        _clearFilters.Disabled = _passiveJump.HasValue;
        _openPassive.Hide();
        _passiveLinks.Hide();
        _returnToResults.Visible = _passiveJump.HasValue;
        _detailHeading.Text = "";
        _detailSubtitle.Text = "";
        _list.Clear(); _visibleEnemies.Clear(); _visibleBiomes.Clear(); _visiblePassives.Clear();
        bool biomes = _page == Page.Biomes;
        var imagePanel = _portrait.GetParent<PanelContainer>();
        imagePanel.Visible = _page != Page.Passives;
        imagePanel.CustomMinimumSize = biomes ? new Vector2(150, 85) : new Vector2(80, 82);
        _portrait.Texture = null;
        switch (_page)
        {
            case Page.Enemies: ShowEnemies(); break;
            case Page.Biomes: ShowBiomes(); break;
            case Page.Passives: ShowPassives(); break;
        }
        if (_list.ItemCount > 0)
        {
            int restored = enemyToRestore == null ? -1 : _visibleEnemies.FindIndex(entry => entry.Enemy.Id == enemyToRestore);
            int index = Math.Max(0, restored);
            _list.Select(index);
            _list.EnsureCurrentIsVisible();
            Select(index);
        }
        else
        {
            imagePanel.Hide();
            _detailHeading.Text = "No results";
            _details.Text = "Try another search or clear the filters.";
        }
        _progress.Text = _page == Page.Enemies
            ? $"{_list.ItemCount} results   ·   {ProgressText(_all.Enemies.Values.Where(entry => ModeMatches(entry.Enemy)))} discovered"
            : $"{_list.ItemCount} results   ·   {_progress.Text}";
    }

    private static string ProgressText(IEnumerable<BestiaryProgress> entries)
    {
        var values = entries.ToArray();
        int discovered = values.Count(entry => entry.Discovery != BestiaryDiscovery.Undiscovered);
        return $"{discovered}/{values.Length} ({(values.Length == 0 ? 0 : 100.0 * discovered / values.Length):0.#}%)";
    }

    private void ShowEnemies()
    {
        var eligible = _all.Enemies.Values.Where(progress => ModeMatches(progress.Enemy)).ToArray();
        foreach (var progress in eligible.OrderBy(entry => entry.Enemy.Classic ? 0 : 1).ThenBy(entry => entry.Enemy.Group)
            .ThenBy(entry => Array.IndexOf(Categories, entry.Enemy.Category)).ThenBy(entry => entry.Enemy.Name))
        {
            var enemy = progress.Enemy;
            string name = progress.Discovery == BestiaryDiscovery.Undiscovered ? "Undiscovered" : enemy.Name;
            if (!CategoryMatches(enemy) || !BiomeMatches(progress) || !DiscoveryMatches(progress.Discovery)) continue;
            var passives = VisiblePassives(progress);
            if (_passive.Selected != 0 && !passives.Contains((Passive)(_passive.Selected - 1))) continue;
            string keywords = string.Join(" ", passives.Select(PassiveKeywords));
            if (!SearchMatches($"{enemy.Category} {name} {progress.Discovery} {keywords}")) continue;
            _visibleEnemies.Add(progress);
            string text = _category.Selected == 0 ? $"{name} · {enemy.Category}" : name;
            _list.AddItem(text);
            _list.SetItemTooltip(_list.ItemCount - 1, $"{name} · {enemy.Category} · {progress.Discovery}");
        }
    }

    private static BestiaryDiscovery BiomeDiscovery(BestiaryBiomeProgress progress) => progress.Completed > 0
        ? BestiaryDiscovery.Defeated : progress.Visits > 0 ? BestiaryDiscovery.Encountered : BestiaryDiscovery.Undiscovered;

    private static string BiomeStatus(BestiaryBiomeProgress progress) => BiomeDiscovery(progress) switch
    {
        BestiaryDiscovery.Defeated => "Completed",
        BestiaryDiscovery.Encountered => "Visited",
        _ => "Undiscovered"
    };

    private void ShowBiomes()
    {
        var eligible = _all.Biomes.Values.Where(progress => _mode.Selected != (int)CampaignMode.Classic + 1 ||
            BestiaryCatalog.Biomes.First(b => b.Group == progress.Biome.Group) == progress.Biome).ToArray();
        _progress.Text = $"Biomes visited: {eligible.Count(b => b.Visits > 0)}/{eligible.Length}    |    Completed: {eligible.Count(b => b.Completed > 0)}/{eligible.Length}";
        foreach (var progress in eligible)
        {
            if (!DiscoveryMatches(BiomeDiscovery(progress)) || !SearchMatches(progress.Biome.Name) ||
                (_biome.Selected != 0 && progress.Biome.Name != BestiaryCatalog.Biomes[_biome.Selected - 1].Name)) continue;
            _visibleBiomes.Add(progress);
            _list.AddItem($"{progress.Biome.Name} · {BiomeStatus(progress)}");
        }
    }

    private BestiaryDiscovery PassiveDiscovery(Passive passive) => _all.PassiveVictories.GetValueOrDefault(passive) > 0
        ? BestiaryDiscovery.Defeated : _all.PassiveEncounters.GetValueOrDefault(passive) > 0
            ? BestiaryDiscovery.Encountered : BestiaryDiscovery.Undiscovered;

    private void ShowPassives()
    {
        var passives = Enum.GetValues<Passive>();
        _progress.Text = $"Passives encountered: {passives.Count(p => PassiveDiscovery(p) != BestiaryDiscovery.Undiscovered)}/{passives.Length}";
        foreach (var passive in passives)
        {
            if (_passiveJump is Passive target ? passive != target :
                !DiscoveryMatches(PassiveDiscovery(passive)) ||
                !SearchMatches(PassiveKeywords(passive))) continue;
            _visiblePassives.Add(passive);
            _list.AddItem(BestiaryCatalog.PassiveName(passive));
        }
    }

    private void Select(int index)
    {
        switch (_page)
        {
            case Page.Enemies: if (index < _visibleEnemies.Count) EnemyDetails(_visibleEnemies[index]); break;
            case Page.Biomes: if (index < _visibleBiomes.Count) BiomeDetails(_visibleBiomes[index]); break;
            case Page.Passives: if (index < _visiblePassives.Count) PassiveDetails(_visiblePassives[index]); break;
        }
        _details.ScrollToLine(0);
    }

    private void EnemyDetails(BestiaryProgress progress)
    {
        var enemy = progress.Enemy;
        _enemyBeforeJump = enemy.Id;
        _detailHeading.Text = progress.Discovery == BestiaryDiscovery.Undiscovered ? "Undiscovered" : enemy.Name;
        _detailSubtitle.Text = $"{enemy.Category}  ·  {progress.Discovery}  ·  {(enemy.Classic ? "Classic campaign" : "Procedural / Endless")}";
        _openPassive.Hide();
        _passiveLinks.Hide();
        _portrait.Texture = Game.EnemyPortrait(enemy.Name, enemy.Portrait, _atlas);
        _portrait.Modulate = progress.Discovery == BestiaryDiscovery.Undiscovered ? new Color("080d16") : Colors.White;
        if (progress.Discovery == BestiaryDiscovery.Undiscovered)
        {
            _details.Text = $"UNDISCOVERED\n\nCategory: {enemy.Category}\nSource: {(enemy.Classic ? "Classic campaign" : "Procedural / Endless")}\n\nEnter a battle with this enemy to discover its identity.";
            return;
        }
        var selected = _filtered.Enemies[enemy.Id];
        var lines = new List<string>();
        var knownPassives = VisiblePassives(progress);
        ConfigurePassiveLinks(knownPassives);
        if (knownPassives.Length > 0)
        {
            lines.Add(Section(knownPassives.Length == 1 ? "Passive" : "Passives"));
            foreach (var passive in knownPassives)
            {
                lines.Add($"[b]{BestiaryCatalog.PassiveName(passive)}[/b]");
                lines.AddRange(PassiveRules(passive));
            }
        }
        lines.Add("\n" + Section("Habitat and health"));
        lines.Add(string.Join(", ", enemy.Biomes));
        lines.Add($"Difficulty I  ·  {HpRange(enemy, 1)} HP");
        lines.Add("\n" + Section("Battle record"));
        lines.Add($"Encounters: {selected.Encounters:N0} · Highest HP: {(selected.HighestHp > 0 ? selected.HighestHp.ToString("N0") : "—")}");
        if (progress.Discovery == BestiaryDiscovery.Encountered)
        {
            if (knownPassives.Length == 0) lines.Add("Passive observations begin with detailed bestiary encounters.");
            foreach (string name in selected.HistoricalNames.Order()) lines.Add($"Recorded name: {name}");
            lines.Add("\nDefeat this enemy to reveal rewards and complete statistics.");
            _details.Text = string.Join("\n", lines);
            return;
        }

        BigInteger resolved = selected.Wins + selected.Losses;
        string winRate = resolved == 0 ? "—" : $"{(int)(selected.Wins * 1000 / resolved) / 10.0:0.0}%";
        lines.AddRange(new[]
        {
            $"Victories: {selected.Wins:N0}   |   Defeats: {selected.Losses:N0}   |   Win rate: {winRate}",
            $"Highest difficulty defeated: {(selected.HighestDifficultyWon > 0 ? CampaignDifficulty.Name(selected.HighestDifficultyWon) : "—")}",
            $"Largest recorded hit: {(selected.BestHit > 0 ? selected.BestHit.ToString("N0") : "—")}",
            $"Decks: {(selected.Decks.Count > 0 ? string.Join(", ", selected.Decks.Order().Select(deck => DeckCatalog.Info(deck).Name)) : "—")}",
            $"Modes encountered: {(selected.Modes.Count > 0 ? string.Join(", ", selected.Modes.Order()) : "—")}",
            "\n" + Section("Reference victory rewards"),
            ReferenceRewards(enemy),
            $"Maximum equipment rarity: {EquipmentCatalog.MaximumRarity(enemy.Group, enemy.Category == "Boss")}",
            $"Endless late-world rarity cap: {EquipmentCatalog.MaximumRarity(Campaign.WorldCount, enemy.Category == "Boss")}"
        });
        for (int tier = 1; tier <= CampaignDifficulty.MaxLevel; tier++)
            lines.Add($"{CampaignDifficulty.Name(tier)} · HP {HpRange(enemy, tier)} · Gear {EquipmentCatalog.DropChance(enemy.Category, tier)}% · Stone {StoneCatalog.DropChance(enemy.Category, tier)}%");
        if (!enemy.Classic) lines.Add("Procedural HP includes seeded variation. Endless HP scales further after world III.");
        lines.Add("\n" + Section("Observed variants"));
        foreach (var variant in selected.Variants.Values.OrderBy(v => v.Biome).ThenBy(v => v.Name).ThenBy(v => v.Passive))
            lines.Add($"{variant.Name} · {variant.Biome} · {variant.Category}\n{BestiaryCatalog.PassiveName(variant.Passive)} | {variant.Encounters:N0} seen / {variant.Wins:N0} won / {variant.Losses:N0} lost | HP up to {variant.HighestHp:N0}");
        if (selected.Encounters > selected.DetailedEncounters)
        {
            lines.Add($"Earlier encounters without variant details: {selected.Encounters - selected.DetailedEncounters:N0}");
            foreach (string name in selected.HistoricalNames.Order()) lines.Add($"Recorded name: {name}");
        }
        _details.Text = string.Join("\n", lines);
    }

    private static string Section(string title) => $"[color=#f4d89f][b]{title}[/b][/color]";

    private static string ReferenceRewards(BestiaryEnemy enemy)
    {
        int[] nodes = enemy.Classic
            ? Enumerable.Range(0, Campaign.NodesPerWorld).Where(node => Campaign.EncounterAt(enemy.Group, node).Opponent.Name == enemy.Name).ToArray()
            : enemy.Category == "Normal" ? new[] { 0, 2 } : enemy.Category == "Elite" ? new[] { 5 } : new[] { 7 };
        var coins = nodes.Select(node => RewardCalculator.Calculate((enemy.Group - 1) * Campaign.BattlesPerWorld + Campaign.StageOf(node), 0, 0).BaseReward).ToArray();
        int xp = PlayerProgression.VictoryExperience(enemy.Group, enemy.Category);
        string coinRange = coins.Min() == coins.Max() ? coins.Min().ToString() : $"{coins.Min()}–{coins.Max()}";
        return $"Base coins: {coinRange} | Base player XP: {xp}";
    }

    private void ConfigurePassiveLinks(Passive[] passives)
    {
        _linkedPassives = passives;
        _passiveLinks.Clear();
        foreach (var passive in passives)
            _passiveLinks.AddItem(BestiaryCatalog.PassiveName(passive));
        _passiveLinks.Visible = passives.Length > 1;
        _openPassive.Visible = passives.Length > 0;
        _openPassive.Text = passives.Length == 1
            ? $"Open {BestiaryCatalog.PassiveName(passives[0])}"
            : "Open Passive";
    }

    private void JumpToPassive()
    {
        if (_linkedPassives.Length == 0) return;
        _passiveJump = _linkedPassives[Math.Max(0, _passiveLinks.Selected)];
        _page = Page.Passives;
        Refresh();
        _returnToResults.GrabFocus();
    }

    private void ReturnToEnemyResults()
    {
        _passiveJump = null;
        _page = Page.Enemies;
        Refresh(_enemyBeforeJump);
        _list.GrabFocus();
    }

    private static string[] PassiveRules(Passive passive) => passive switch
    {
        Passive.LowerMultiplier => ["Every attack: −1 multiplier (minimum ×1)."],
        Passive.VoidPhases =>
        [
            "Phase I · Above 50% HP: −20% damage.",
            "Phase II · At 50% HP or lower: −2 multiplier (minimum ×1)."
        ],
        _ => [BestiaryCatalog.PassiveDescription(passive)]
    };

    private static string PassiveKeywords(Passive passive) =>
        $"{BestiaryCatalog.PassiveName(passive)} {BestiaryCatalog.PassiveDescription(passive)} {string.Join(" ", PassiveRules(passive))}";

    private static string HpRange(BestiaryEnemy enemy, int tier)
    {
        int min = CampaignDifficulty.EnemyHp(enemy.MinimumHp, tier);
        int max = CampaignDifficulty.EnemyHp(enemy.MaximumHp, tier);
        return min == max ? min.ToString("N0") : $"{min:N0}–{max:N0}";
    }

    private void BiomeDetails(BestiaryBiomeProgress progress)
    {
        var biome = progress.Biome;
        _detailHeading.Text = biome.Name;
        _detailSubtitle.Text = $"{BiomeStatus(progress)}  ·  Progression group {biome.Group}";
        _portrait.Texture = BattleScenery.Find(biome.Name);
        _portrait.Modulate = Colors.White;
        var record = _filtered.Biomes[biome.Name];
        var entries = biome.EnemyIds.Concat(progress.FoundModels).Distinct().Select(id => _all.Enemies[id]).Where(e => ModeMatches(e.Enemy)).ToArray();
        var lines = new List<string>
        {
            Section("Exploration record"),
            $"Visits: {record.Visits:N0}   |   Completed: {record.Completed:N0}",
            $"Highest recorded Endless world: {(record.BestEndlessWorld > 0 ? record.BestEndlessWorld.ToString() : "—")}",
            $"Highest recorded Endless world cleared: {(record.BestEndlessCleared > 0 ? record.BestEndlessCleared.ToString() : "—")}",
            $"Models discovered here: {record.FoundModels.Count}/{entries.Length}",
            "\n" + Section("Eligible enemies")
        };
        foreach (string category in Categories)
        {
            var group = entries.Where(entry => entry.Enemy.Category == category).ToArray();
            if (group.Length == 0) continue;
            lines.Add($"[b]{category}[/b]");
            foreach (var enemy in group.Where(entry => entry.Discovery != BestiaryDiscovery.Undiscovered))
            {
                lines.Add($"{enemy.Enemy.Name} · {(enemy.Enemy.Classic ? "Classic" : "Model")} {(record.FoundModels.Contains(enemy.Enemy.Id) ? "· Found here" : "")}");
            }
            int hidden = group.Count(entry => entry.Discovery == BestiaryDiscovery.Undiscovered);
            if (hidden > 0) lines.Add($"{hidden} undiscovered");
        }
        lines.Add("\n" + Section("Associated events"));
        foreach (var kind in biome.Events) lines.Add($"{CampaignEvents.Info(kind).Name} — {CampaignEvents.Info(kind).Description}");
        lines.Add("Expanded Endless worlds after III draw from all 36 event types; earlier generators retain their original pools.");
        _details.Text = string.Join("\n", lines);
    }

    private void PassiveDetails(Passive passive)
    {
        _detailHeading.Text = BestiaryCatalog.PassiveName(passive);
        _detailSubtitle.Text = "Enemy passive";
        var matching = _all.Enemies.Values.Where(progress => ModeMatches(progress.Enemy) &&
            VisiblePassives(progress).Contains(passive)).ToArray();
        var lines = new List<string> { Section("Effect") };
        lines.AddRange(PassiveRules(passive));
        lines.Add("\n" + Section($"Discovered enemies · {matching.Length}"));
        foreach (var entry in matching)
        {
            bool observed = entry.Variants.Values.Any(v => v.Passive == passive);
            lines.Add($"{entry.Enemy.Name} · {entry.Enemy.Category} · {(observed ? "Observed" : "Eligible")}");
        }
        lines.Add("\n" + Section("Battle record"));
        lines.Add($"Encountered: {_filtered.PassiveEncounters.GetValueOrDefault(passive):N0}  ·  Defeated: {_filtered.PassiveVictories.GetValueOrDefault(passive):N0}");
        _details.Text = string.Join("\n", lines);
    }
}
