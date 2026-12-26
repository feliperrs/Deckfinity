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
    private ItemList _list;
    private RichTextLabel _details;
    private TextureRect _portrait;
    private Texture2D _atlas;
    private readonly List<BestiaryProgress> _visibleEnemies = new();
    private readonly List<BestiaryBiomeProgress> _visibleBiomes = new();
    private readonly List<Passive> _visiblePassives = new();
    private static readonly string[] Categories = { "Normal", "Elite", "Boss" };

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(940, 510);
        AddThemeConstantOverride("separation", 5);
        var title = new Label { Text = "Bestiary", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 28);
        title.AddThemeFontOverride("font", UiTypography.Display);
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
            var button = new Button { Text = page.ToString(), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            button.Pressed += () => { _page = page; Refresh(); };
            pages.AddChild(button);
        }

        var filters = new HBoxContainer();
        AddChild(filters);
        _mode = Picker(filters, "All Modes", Enum.GetNames<CampaignMode>());
        _category = Picker(filters, "All Categories", Categories);
        _biome = Picker(filters, "All Biomes", BestiaryCatalog.Biomes.Select(b => b.Name));
        _discovery = Picker(filters, "All Discovery States", Enum.GetNames<BestiaryDiscovery>());
        var searchRow = new HBoxContainer();
        AddChild(searchRow);
        _passive = Picker(searchRow, "All Passives", Enum.GetValues<Passive>().Select(BestiaryCatalog.PassiveName));
        _search = new LineEdit { PlaceholderText = "Search discovered entries", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        searchRow.AddChild(_search);
        _search.TextChanged += _ => Refresh();

        _progress = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _progress.AddThemeFontSizeOverride("font_size", 13);
        AddChild(_progress);

        var content = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(content);
        _list = new ItemList { CustomMinimumSize = new Vector2(310, 300), SizeFlagsVertical = SizeFlags.ExpandFill };
        _list.ItemSelected += index => Select((int)index);
        content.AddChild(_list);

        var imagePanel = new PanelContainer { CustomMinimumSize = new Vector2(112, 126), SizeFlagsVertical = SizeFlags.ShrinkBegin };
        var panelStyle = new StyleBoxFlat { BgColor = new Color("26394d") };
        panelStyle.SetCornerRadiusAll(8);
        imagePanel.AddThemeStyleboxOverride("panel", panelStyle);
        _portrait = new TextureRect { CustomMinimumSize = new Vector2(106, 122), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        imagePanel.AddChild(_portrait);
        content.AddChild(imagePanel);
        _details = new RichTextLabel { CustomMinimumSize = new Vector2(485, 300), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill, ScrollActive = true, SelectionEnabled = true };
        content.AddChild(_details);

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

    private bool SearchMatches(string text) => text.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase);
    private bool DiscoveryMatches(BestiaryDiscovery discovery) => _discovery.Selected == 0 ||
        _discovery.Selected - 1 == (int)discovery;
    private bool ModeMatches(BestiaryEnemy entry) => _mode.Selected == 0 || entry.Supports((CampaignMode)(_mode.Selected - 1));
    private bool CategoryMatches(BestiaryEnemy entry) => _category.Selected == 0 || entry.Category == Categories[_category.Selected - 1];
    private bool BiomeMatches(BestiaryEnemy entry) => _biome.Selected == 0 || entry.Biomes.Contains(BestiaryCatalog.Biomes[_biome.Selected - 1].Name);
    private bool PassiveMatches(BestiaryProgress progress) => _passive.Selected == 0 ||
        progress.Enemy.Passives.Contains((Passive)(_passive.Selected - 1)) ||
        progress.Variants.Values.Any(v => v.Passive == (Passive)(_passive.Selected - 1));

    private void Refresh()
    {
        if (_list == null) return;
        _category.Disabled = _page != Page.Enemies;
        _biome.Disabled = _page == Page.Passives;
        _passive.Disabled = _page != Page.Enemies;
        _list.Clear(); _visibleEnemies.Clear(); _visibleBiomes.Clear(); _visiblePassives.Clear();
        bool biomes = _page == Page.Biomes;
        var imagePanel = _portrait.GetParent<PanelContainer>();
        imagePanel.Visible = _page != Page.Passives;
        imagePanel.CustomMinimumSize = biomes ? new Vector2(224, 132) : new Vector2(112, 126);
        _details.CustomMinimumSize = new Vector2(biomes ? 390 : 485, 300);
        _portrait.Texture = null;
        switch (_page)
        {
            case Page.Enemies: ShowEnemies(); break;
            case Page.Biomes: ShowBiomes(); break;
            case Page.Passives: ShowPassives(); break;
        }
        if (_list.ItemCount > 0)
        {
            _list.Select(0);
            Select(0);
        }
        else _details.Text = "No entries match the current filters.";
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
        _progress.Text = $"Discovered {ProgressText(eligible)}    |    Normal {ProgressText(eligible.Where(e => e.Enemy.Category == "Normal"))}    |    " +
            $"Elite {ProgressText(eligible.Where(e => e.Enemy.Category == "Elite"))}    |    Boss {ProgressText(eligible.Where(e => e.Enemy.Category == "Boss"))}";
        foreach (var progress in eligible.OrderBy(entry => entry.Enemy.Classic ? 0 : 1).ThenBy(entry => entry.Enemy.Group)
            .ThenBy(entry => Array.IndexOf(Categories, entry.Enemy.Category)).ThenBy(entry => entry.Enemy.Name))
        {
            var enemy = progress.Enemy;
            string name = progress.Discovery == BestiaryDiscovery.Undiscovered ? "Undiscovered" : enemy.Name;
            if (!CategoryMatches(enemy) || !BiomeMatches(enemy) || !PassiveMatches(progress) || !DiscoveryMatches(progress.Discovery) ||
                !SearchMatches($"{enemy.Category} {name} {progress.Discovery}")) continue;
            _visibleEnemies.Add(progress);
            string text = $"{name} · {enemy.Category} · {(enemy.Classic ? "Classic" : "Model")} · {progress.Discovery}";
            _list.AddItem(text);
            _list.SetItemTooltip(_list.ItemCount - 1, text);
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
            if (!DiscoveryMatches(PassiveDiscovery(passive)) || !SearchMatches(BestiaryCatalog.PassiveName(passive))) continue;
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
    }

    private void EnemyDetails(BestiaryProgress progress)
    {
        var enemy = progress.Enemy;
        _portrait.Texture = Game.EnemyPortrait(enemy.Name, enemy.Portrait, _atlas);
        _portrait.Modulate = progress.Discovery == BestiaryDiscovery.Undiscovered ? new Color("080d16") : Colors.White;
        if (progress.Discovery == BestiaryDiscovery.Undiscovered)
        {
            _details.Text = $"UNDISCOVERED\n\nCategory: {enemy.Category}\nSource: {(enemy.Classic ? "Classic campaign" : "Procedural / Endless")}\n\nEnter a battle with this enemy to discover its identity.";
            return;
        }
        var selected = _filtered.Enemies[enemy.Id];
        var lines = new List<string>
        {
            $"{enemy.Name.ToUpperInvariant()}  ·  {progress.Discovery}",
            $"Category: {enemy.Category}",
            "Discovery is shared across modes; the battle record follows the selected mode.",
            $"Source: {(enemy.Classic ? "Classic campaign" : "Procedural / Endless")}",
            $"Reference HP (Difficulty I): {HpRange(enemy, 1)}",
            $"Highest encountered HP: {(selected.HighestHp > 0 ? selected.HighestHp.ToString("N0") : "No detailed record")}",
            $"Encounters: {selected.Encounters:N0}"
        };
        var knownPassives = selected.Variants.Values.Select(variant => variant.Passive).Distinct().Order().ToArray();
        if (enemy.Classic && knownPassives.Length == 0) knownPassives = enemy.Passives;
        if (knownPassives.Length > 0)
        {
            lines.Add("\nPASSIVES");
            foreach (var passive in knownPassives)
                lines.Add($"{BestiaryCatalog.PassiveName(passive)} — {BestiaryCatalog.PassiveDescription(passive)}");
        }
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
            "\nBATTLE RECORD",
            $"Victories: {selected.Wins:N0}   |   Defeats: {selected.Losses:N0}   |   Win rate: {winRate}",
            $"Highest difficulty defeated: {(selected.HighestDifficultyWon > 0 ? CampaignDifficulty.Name(selected.HighestDifficultyWon) : "—")}",
            $"Largest recorded hit: {(selected.BestHit > 0 ? selected.BestHit.ToString("N0") : "—")}",
            $"Decks: {(selected.Decks.Count > 0 ? string.Join(", ", selected.Decks.Order().Select(deck => DeckCatalog.Info(deck).Name)) : "—")}",
            $"Modes encountered: {(selected.Modes.Count > 0 ? string.Join(", ", selected.Modes.Order()) : "—")}",
            $"Eligible biomes: {string.Join(", ", enemy.Biomes)}",
            "\nREFERENCE VICTORY REWARDS",
            ReferenceRewards(enemy),
            $"Maximum equipment rarity: {EquipmentCatalog.MaximumRarity(enemy.Group, enemy.Category == "Boss")}",
            $"Endless late-world rarity cap: {EquipmentCatalog.MaximumRarity(Campaign.WorldCount, enemy.Category == "Boss")}"
        });
        for (int tier = 1; tier <= CampaignDifficulty.MaxLevel; tier++)
            lines.Add($"{CampaignDifficulty.Name(tier)} · HP {HpRange(enemy, tier)} · Gear {EquipmentCatalog.DropChance(enemy.Category, tier)}% · Stone {StoneCatalog.DropChance(enemy.Category, tier)}%");
        if (!enemy.Classic) lines.Add("Procedural HP includes seeded variation. Endless HP scales further after world III.");
        lines.Add("\nOBSERVED VARIANTS");
        foreach (var variant in selected.Variants.Values.OrderBy(v => v.Biome).ThenBy(v => v.Name).ThenBy(v => v.Passive))
            lines.Add($"{variant.Name} · {variant.Biome} · {variant.Category}\n{BestiaryCatalog.PassiveName(variant.Passive)} | {variant.Encounters:N0} seen / {variant.Wins:N0} won / {variant.Losses:N0} lost | HP up to {variant.HighestHp:N0}");
        if (selected.Encounters > selected.DetailedEncounters)
        {
            lines.Add($"Earlier encounters without variant details: {selected.Encounters - selected.DetailedEncounters:N0}");
            foreach (string name in selected.HistoricalNames.Order()) lines.Add($"Recorded name: {name}");
        }
        _details.Text = string.Join("\n", lines);
    }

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

    private static string HpRange(BestiaryEnemy enemy, int tier)
    {
        int min = CampaignDifficulty.EnemyHp(enemy.MinimumHp, tier);
        int max = CampaignDifficulty.EnemyHp(enemy.MaximumHp, tier);
        return min == max ? min.ToString("N0") : $"{min:N0}–{max:N0}";
    }

    private void BiomeDetails(BestiaryBiomeProgress progress)
    {
        var biome = progress.Biome;
        _portrait.Texture = BattleScenery.Find(biome.Name);
        _portrait.Modulate = Colors.White;
        var record = _filtered.Biomes[biome.Name];
        var entries = biome.EnemyIds.Concat(progress.FoundModels).Distinct().Select(id => _all.Enemies[id]).Where(e => ModeMatches(e.Enemy)).ToArray();
        var lines = new List<string>
        {
            $"{biome.Name.ToUpperInvariant()} · {BiomeStatus(progress)}",
            $"Progression group: {biome.Group}",
            $"Visits: {record.Visits:N0}   |   Completed: {record.Completed:N0}",
            $"Highest recorded Endless world: {(record.BestEndlessWorld > 0 ? record.BestEndlessWorld.ToString() : "—")}",
            $"Highest recorded Endless world cleared: {(record.BestEndlessCleared > 0 ? record.BestEndlessCleared.ToString() : "—")}",
            $"Models discovered here: {record.FoundModels.Count}/{entries.Length}",
            "\nELIGIBLE ENEMIES"
        };
        foreach (string category in Categories)
        {
            lines.Add($"\n{category.ToUpperInvariant()}");
            foreach (var enemy in entries.Where(entry => entry.Enemy.Category == category))
            {
                string name = enemy.Discovery == BestiaryDiscovery.Undiscovered ? "Undiscovered" : enemy.Enemy.Name;
                lines.Add($"{name} · {(enemy.Enemy.Classic ? "Classic" : "Model")} {(record.FoundModels.Contains(enemy.Enemy.Id) ? "· Found here" : "")}");
            }
        }
        lines.Add("\nASSOCIATED EVENTS");
        foreach (var kind in biome.Events) lines.Add($"{CampaignEvents.Info(kind).Name} — {CampaignEvents.Info(kind).Description}");
        lines.Add("Expanded Endless worlds after III draw from all 36 event types; earlier generators retain their original pools.");
        _details.Text = string.Join("\n", lines);
    }

    private void PassiveDetails(Passive passive)
    {
        var matching = _all.Enemies.Values.Where(progress => ModeMatches(progress.Enemy) &&
            (progress.Enemy.Passives.Contains(passive) || progress.Variants.Values.Any(variant => variant.Passive == passive))).ToArray();
        var lines = new List<string>
        {
            BestiaryCatalog.PassiveName(passive).ToUpperInvariant(),
            BestiaryCatalog.PassiveDescription(passive),
            $"Encountered: {_filtered.PassiveEncounters.GetValueOrDefault(passive):N0}",
            $"Defeated: {_filtered.PassiveVictories.GetValueOrDefault(passive):N0}",
            $"Discovered eligible enemies: {matching.Count(e => e.Discovery != BestiaryDiscovery.Undiscovered)}/{matching.Length}",
            "\nENEMY CATALOG"
        };
        foreach (var entry in matching.Where(entry => entry.Discovery != BestiaryDiscovery.Undiscovered))
        {
            bool observed = entry.Variants.Values.Any(v => v.Passive == passive);
            lines.Add($"{entry.Enemy.Name} · {entry.Enemy.Category} · {(observed ? "Observed" : "Eligible")}");
        }
        int locked = matching.Count(entry => entry.Discovery == BestiaryDiscovery.Undiscovered);
        if (locked > 0) lines.Add($"{locked} undiscovered eligible entries.");
        _details.Text = string.Join("\n", lines);
    }
}
