using Godot;
using System;
using System.Collections.Generic;
using System.Linq;


public partial class StatisticsView : VBoxContainer
{
    public event Action Closed;
    private EquipmentInventory _profile;
    private OptionButton _mode, _deck, _difficulty, _result, _category;
    private LineEdit _search;
    private ItemList _list;
    private RichTextLabel _details;
    private Button _copySeed;
    private RunStatistics _selectedRun;
    private readonly List<StatisticRow> _shownRows = new();
    private readonly List<RunStatistics> _shownRuns = new();
    private StatisticsBook _aggregate;
    private bool _history;
    private readonly string[] _categories =
    {
        "General", "Economy", "Player", "Cards", "Artifacts", "Spells", "Forbidden Magic", "Constellations",
        "Blessings", "Enhancements", "Runes", "Essences", "Artifact essences", "Decks", "Deck skills",
        "Active skills", "Passive skills", "Equipment", "Equipment instances", "Equipment skills", "Stones",
        "Stone instances", "Poker hands", "Enemies", "Enemy models", "Enemy categories", "Enemy passives", "Biomes", "Events", "Packs"
    };

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(940, 510);
        AddThemeConstantOverride("separation", 5);
        var heading = new Label { Text = "Statistics & Run History", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 26);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        try { _profile = EquipmentStore.Load(); }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            AddChild(new Label { Text = "Could not load statistics. Return and try again." });
            AddBack();
            return;
        }
        var filters = new HBoxContainer();
        AddChild(filters);
        _mode = Picker(filters, "All Modes", Enum.GetNames<CampaignMode>());
        _deck = Picker(filters, "All Decks", DeckCatalog.Kinds.Select(kind => DeckCatalog.Info(kind).Name));
        _difficulty = Picker(filters, "All Difficulties", Enumerable.Range(1, CampaignDifficulty.MaxLevel).Select(CampaignDifficulty.Name));
        _result = Picker(filters, "All Results", Enum.GetNames<RunResult>());
        var tabs = new HBoxContainer();
        AddChild(tabs);
        var totals = new Button { Text = "Statistics", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var history = new Button { Text = "Run History", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        tabs.AddChild(totals); tabs.AddChild(history);
        totals.Pressed += () => { _history = false; Refresh(); };
        history.Pressed += () => { _history = true; Refresh(); };
        var searchRow = new HBoxContainer();
        AddChild(searchRow);
        _category = Picker(searchRow, "All Categories", _categories);
        _search = new LineEdit { PlaceholderText = "Search identity, seed or deck", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        searchRow.AddChild(_search);
        _search.TextChanged += _ => Refresh();
        var content = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(content);
        _list = new ItemList { CustomMinimumSize = new Vector2(355, 335), SizeFlagsVertical = SizeFlags.ExpandFill };
        _list.ItemSelected += index => ShowSelection((int)index);
        content.AddChild(_list);
        _details = new RichTextLabel { CustomMinimumSize = new Vector2(560, 335), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill, ScrollActive = true, SelectionEnabled = true };
        content.AddChild(_details);
        var buttons = new HBoxContainer();
        AddChild(buttons);
        _copySeed = new Button { Text = "Copy Seed", Disabled = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _copySeed.Pressed += () =>
        {
            if (_selectedRun?.Seed is Guid seed) DisplayServer.ClipboardSet(ProceduralCampaign.FormatSeed(seed, _selectedRun.SeedVersion));
        };
        buttons.AddChild(_copySeed);
        var back = new Button { Text = "Back", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        back.Pressed += () => Closed?.Invoke();
        buttons.AddChild(back);
        _mode.ItemSelected += _ => Refresh();
        _deck.ItemSelected += _ => Refresh();
        _difficulty.ItemSelected += _ => Refresh();
        _result.ItemSelected += _ => Refresh();
        _category.ItemSelected += _ => Refresh();
        Refresh();
    }

    private void AddBack()
    {
        var back = new Button { Text = "Back" };
        back.Pressed += () => Closed?.Invoke();
        AddChild(back);
    }

    private static OptionButton Picker(Control parent, string all, IEnumerable<string> options)
    {
        var picker = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        picker.AddItem(all);
        foreach (string option in options) picker.AddItem(option);
        parent.AddChild(picker);
        return picker;
    }

    private IEnumerable<RunStatistics> FilteredRuns() =>
        _profile.Statistics.Runs.Values.Where(run =>
            (_mode.Selected == 0 || (int)run.Mode == _mode.Selected - 1) &&
            (_deck.Selected == 0 || run.Deck == DeckCatalog.Kinds.ElementAt(_deck.Selected - 1)) &&
            (_difficulty.Selected == 0 || run.Difficulty == _difficulty.Selected) &&
            (_result.Selected == 0 || (int)run.Result == _result.Selected - 1));

    private bool Unfiltered => _mode.Selected == 0 && _deck.Selected == 0 && _difficulty.Selected == 0 && _result.Selected == 0;
    private bool SearchMatches(string text) => text.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase);

    private void Refresh()
    {
        if (_list == null) return;
        _selectedRun = null;
        _copySeed.Disabled = true;
        _list.Clear();
        _shownRows.Clear();
        _shownRuns.Clear();
        var runs = FilteredRuns().ToArray();
        _category.Disabled = _history;
        if (_history)
        {
            foreach (var run in runs.OrderByDescending(run => run.Started))
            {
                string name = $"{run.Started.ToLocalTime():MM/dd HH:mm} | {run.Mode} | {run.Deck} | {CampaignDifficulty.Name(run.Difficulty)} | {run.Result}";
                if (!SearchMatches(name + " " + (run.Seed is Guid seed ? ProceduralCampaign.FormatSeed(seed, run.SeedVersion) : "") + " " + run.Started)) continue;
                _shownRuns.Add(run);
                _list.AddItem(name);
            }
            _details.Text = _shownRuns.Count == 0 ? "No matching recorded runs." : "Select a run to view its history and seed.";
            return;
        }
        _aggregate = new StatisticsBook();
        foreach (var run in runs) _aggregate.Merge(run.Book, countRun: true);
        if (Unfiltered)
        {
            _aggregate.Merge(_profile.Statistics.Career);
            AddHistoricalProgression(_aggregate, _profile);
            var progressionCategories = new[] { "Player", "Decks", "Cards", "Artifacts", "Equipment", "Stones" };
            foreach (string category in progressionCategories)
            {
                var prestiges = _profile.Statistics.Career.Rows.Values.Where(row => row.Category == category)
                    .Aggregate(System.Numerics.BigInteger.Zero, (total, row) => total + row.Get("Prestiges"));
                _aggregate.Add("General", "Prestiges", category, prestiges);
            }
        }
        AddCatalog(_aggregate);
        foreach (var row in _aggregate.Rows.Values.OrderBy(row => row.Category).ThenBy(row => row.Identity))
        {
            if (_category.Selected != 0 && row.Category != _categories[_category.Selected - 1]) continue;
            if (!SearchMatches(row.Category + " " + row.Identity + " " + StatisticsIdentity.Display(row.Category, row.Identity))) continue;
            _shownRows.Add(row);
            _list.AddItem($"{row.Category} | {StatisticsIdentity.Display(row.Category, row.Identity)}");
        }
        var general = _aggregate.At("General", "Campaign");
        _details.Text = $"RECORDED RUNS ({runs.Length})\n\n" +
            $"Victories: {runs.Count(run => run.Result == RunResult.Victory)}\n" +
            $"Defeats: {runs.Count(run => run.Result == RunResult.Defeat)}\n" +
            $"Abandoned: {runs.Count(run => run.Result == RunResult.Abandoned)}\n" +
            $"Active: {runs.Count(run => run.Result == RunResult.Active)}\n" +
            $"Battles won: {general.Get("Battles won")}\n" +
            $"Normal enemies defeated: {_aggregate.At("Enemy categories", "Normal").Get("Defeated")}\n" +
            $"Elites defeated: {_aggregate.At("Enemy categories", "Elite").Get("Defeated")}\n" +
            $"Bosses defeated: {_aggregate.At("Enemy categories", "Boss").Get("Defeated")}\n" +
            $"Coins received: {_aggregate.At("Economy", "Campaign coins").Get("Received")}\n" +
            $"Total damage: {general.Get("Damage")}\n" +
            $"Best damage: {general.Get("Best damage")}\n" +
            $"Highest world: {runs.Select(run => run.WorldReached).DefaultIfEmpty(0).Max()}\n" +
            $"Highest recorded cleared difficulty: {DifficultyRecord(runs)}\n" +
            $"Play time: {Duration(runs.Sum(run => run.Seconds))}\n" +
            $"Partial historical runs: {runs.Count(run => run.Partial)}\n\n" +
            "Select any identity for individual metrics. Lifetime XP from older receipts appears with all filters cleared.";
    }

    private void ShowSelection(int index)
    {
        if (_history)
        {
            if (index < 0 || index >= _shownRuns.Count) return;
            var run = _selectedRun = _shownRuns[index];
            _copySeed.Disabled = !run.Seed.HasValue;
            _details.Text = $"{run.Mode} | {run.Deck} | Difficulty {CampaignDifficulty.Name(run.Difficulty)}\n" +
                $"Result: {run.Result}\nStarted: {run.Started.ToLocalTime():g}\n" +
                $"Last recorded: {run.Updated.ToLocalTime():g}\nWorld reached: {run.WorldReached}\n" +
                $"Duration: {Duration(run.Seconds)}\nSeed: {(run.Seed is Guid seed ? ProceduralCampaign.FormatSeed(seed, run.SeedVersion) : "Classic")}\n" +
                (run.Partial ? "Partial tracking: run began before statistics were available.\n" : "") +
                "\n" + FormatRow(run.General) + "\n\n" +
                string.Join("\n\n", run.Book.Rows.Values.Where(row => row.Category != "General").OrderBy(row => row.Category).ThenBy(row => row.Identity).Select(FormatRow));
            return;
        }
        if (index < 0 || index >= _shownRows.Count) return;
        var row = _shownRows[index];
        var matching = FilteredRuns().Where(run => run.Book.Rows.TryGetValue(StatisticsBook.Key(row.Category, row.Identity), out var observed)
            && (observed.Get("Used") > 0 || observed.Get("Played") > 0 || observed.Get("Activations") > 0)).ToArray();
        var bestHand = row.Values.Where(pair => pair.Key.StartsWith("Hand: ")).OrderByDescending(pair => pair.Value.Value).FirstOrDefault();
        _details.Text = FormatRow(row) +
            (bestHand.Key != null ? $"\n\nMost frequent hand: {bestHand.Key[6..]} ({bestHand.Value.Value})" : "") +
            $"\n\nTracked runs used: {matching.Length}\nVictorious runs: {matching.Count(run => run.Result == RunResult.Victory)}\nDefeated runs: {matching.Count(run => run.Result == RunResult.Defeat)}";
        if (row.Category == "Decks")
        {
            var records = FilteredRuns().Where(run => run.Deck.ToString() == row.Identity &&
                (_difficulty.Selected == 0 || run.Difficulty == _difficulty.Selected)).ToArray();
            _details.Text += $"\nBest world: {records.Select(run => run.WorldReached).DefaultIfEmpty(0).Max()}\n" +
                $"Best battles won: {records.Select(run => run.General.Get("Battles won")).DefaultIfEmpty(0).Max()}\n" +
                $"Best damage: {records.Select(run => run.General.Get("Best damage")).DefaultIfEmpty(0).Max()}\n" +
                $"Most coins received: {records.Select(run => run.Book.At("Economy", "Campaign coins").Get("Received")).DefaultIfEmpty(0).Max()}\n";
            var completed = records.Where(run => run.Result == RunResult.Victory && !run.Partial).ToArray();
            if (_mode.Selected == 0 || _mode.Selected == (int)CampaignMode.Endless + 1)
            {
                var historical = _profile.EndlessRecords.Where(entry => entry.Deck.ToString() == row.Identity &&
                    (_difficulty.Selected == 0 || entry.Difficulty == _difficulty.Selected)).MaxBy(entry => entry.BattlesWon);
                if (historical != null) _details.Text += $"Historical Endless best: World {historical.WorldReached} | {historical.BattlesWon} battles\n";
            }
            _details.Text += completed.Length == 0 ? "Fastest campaign: —" : $"Fastest campaign: {Duration(completed.Min(run => run.Seconds))}";
        }
    }

    private static string FormatRow(StatisticRow row) => $"{row.Category.ToUpperInvariant()} | {StatisticsIdentity.Display(row.Category, row.Identity)}\n" +
        (row.Values.Count == 0 ? "No recorded activity." : string.Join("\n", row.Values.OrderBy(pair => pair.Key).Select(pair => FormatMetric(pair.Key, pair.Value.Value))));

    private static string FormatMetric(string name, System.Numerics.BigInteger value)
    {
        bool fractional = name.Contains("hundredths", StringComparison.Ordinal) || name.Contains("basis points", StringComparison.Ordinal);
        if (!fractional) return $"{name}: {value:N0}";
        string label = name.Replace(" hundredths", "").Replace("basis points", "percentage points");
        var whole = System.Numerics.BigInteger.DivRem(value, 100, out var remainder);
        string fraction = remainder.IsZero ? "" : "." + ((int)remainder).ToString("00").TrimEnd('0');
        return $"{label}: {whole:N0}{fraction}";
    }

    private static string DifficultyRecord(IEnumerable<RunStatistics> runs)
    {
        int tier = runs.Where(run => run.Result == RunResult.Victory || run.Mode == CampaignMode.Endless && run.General.Get("Battles won") >= Campaign.BattleCount)
            .Select(run => run.Difficulty).DefaultIfEmpty(0).Max();
        return tier == 0 ? "—" : CampaignDifficulty.Name(tier);
    }

    private static string Duration(long seconds) => $"{seconds / 3600:00}h {seconds / 60 % 60:00}min {seconds % 60:00}s";

    private static void AddCatalog(StatisticsBook book)
    {
        foreach (var card in CardIdentity.Standard) book.At("Cards", StatisticsIdentity.Card(card));
        foreach (var artifact in Enum.GetValues<Artifact>()) book.At("Artifacts", artifact.ToString());
        foreach (var item in Enum.GetValues<Consumable>()) book.At(StatisticsIdentity.ConsumableCategory(item), item.ToString());
        foreach (var item in Enum.GetValues<ForbiddenMagic>()) book.At("Forbidden Magic", item.ToString());
        foreach (var item in Enum.GetValues<Blessing>()) book.At("Blessings", item.ToString());
        foreach (var item in Enum.GetValues<Enhancement>().Where(item => item != Enhancement.None)) book.At("Enhancements", item.ToString());
        foreach (var item in Enum.GetValues<Rune>().Where(item => item != Rune.None)) book.At("Runes", item.ToString());
        foreach (var item in Enum.GetValues<Essence>().Where(item => item != Essence.None)) book.At("Essences", item.ToString());
        foreach (var item in Enum.GetValues<ArtifactEssence>().Where(item => item != ArtifactEssence.None)) book.At("Artifact essences", item.ToString());
        foreach (var item in DeckCatalog.Kinds) book.At("Decks", item.ToString());
        foreach (var item in Enum.GetValues<ActiveSkill>()) book.At("Active skills", item.ToString());
        foreach (var branch in Enum.GetValues<PassiveSkillBranch>()) for (int i = 1; i <= 5; i++) book.At("Passive skills", $"{branch} {i}");
        foreach (var item in Enum.GetValues<StoneKind>()) book.At("Stones", item.ToString());
        foreach (var kind in Enum.GetValues<EquipmentKind>()) foreach (var rarity in Enum.GetValues<EquipmentRarity>()) book.At("Equipment", $"{kind} / {rarity}");
        foreach (var item in Enum.GetValues<Passive>()) book.At("Enemy passives", item.ToString());
        foreach (var name in ProceduralCampaign.BiomeNames) book.At("Biomes", name);
        foreach (var name in ProceduralCampaign.EnemyModelNames) book.At("Enemy models", name);
        foreach (var item in Enum.GetValues<CampaignEventKind>()) book.At("Events", item.ToString());
        foreach (var kind in Enum.GetValues<PackKind>()) foreach (var tier in Enum.GetValues<PackTier>()) book.At("Packs", $"{kind} / {tier}");
        foreach (var deck in DeckCatalog.Kinds) foreach (var branch in Enum.GetValues<DeckSkillBranch>())
            for (int rank = 1; rank <= 5; rank++) book.At("Deck skills", $"{deck} / {branch} {rank}");
        foreach (var kind in Enum.GetValues<EquipmentKind>()) foreach (var branch in Enum.GetValues<EquipmentSkillBranch>())
            for (int rank = 1; rank <= 5; rank++) book.At("Equipment skills", $"{kind} / {branch} {rank}");
        foreach (var category in new[] { "Normal", "Elite", "Boss" }) book.At("Enemy categories", category);
        for (int world = 1; world <= Campaign.WorldCount; world++)
        {
            book.At("Biomes", Campaign.WorldName(world));
            for (int node = 0; node < Campaign.NodesPerWorld; node++) book.At("Enemies", Campaign.EncounterAt(world, node).Opponent.Name);
        }
        foreach (var item in ConsumableCatalog.Constellations().Where(item => item.Tier() == 1)) book.At("Poker hands", item.Combination());
    }

    private static void AddHistoricalProgression(StatisticsBook book, EquipmentInventory profile)
    {
        void Xp(string category, string identity, int granted, int applied)
        {
            book.Add(category, identity, "Lifetime XP granted", granted);
            book.Add(category, identity, "Lifetime XP applied", applied);
            book.Add("General", "Experience", "Lifetime XP granted", granted);
            book.Add("General", "Experience", "Lifetime XP applied", applied);
        }
        foreach (var receipt in profile.PlayerExperienceClaims.Values) Xp("Player", "Player", receipt.GrantedExperience, receipt.AppliedExperience);
        foreach (var receipt in profile.DeckExperienceClaims.Values) Xp("Decks", receipt.After.Kind.ToString(), receipt.GrantedExperience, receipt.AppliedExperience);
        foreach (var receipt in profile.CardExperienceClaims.Values) foreach (var gain in receipt.Gains)
            Xp("Cards", StatisticsIdentity.Card(gain.After.Identity), gain.GrantedExperience(receipt.ExperiencePerCard), gain.AppliedExperience);
        foreach (var receipt in profile.ArtifactExperienceClaims.Values) foreach (var gain in receipt.Gains)
            Xp("Artifacts", gain.After.Identity.ToString(), receipt.ExperiencePerArtifact, gain.AppliedExperience);
        foreach (var receipt in profile.ExperienceClaims.Values) foreach (var gain in receipt.Gains)
        {
            Xp("Equipment", $"{gain.Kind} / {gain.Rarity}", receipt.ExperiencePerItem, gain.AppliedExperience);
            string identity = StatisticsIdentity.EquipmentInstance(gain.Kind, gain.Rarity, gain.ItemId);
            book.Add("Equipment instances", identity, "Lifetime XP granted", receipt.ExperiencePerItem);
            book.Add("Equipment instances", identity, "Lifetime XP applied", gain.AppliedExperience);
        }
        foreach (var receipt in profile.StoneExperienceClaims.Values) foreach (var gain in receipt.Gains)
        {
            Xp("Stones", gain.Kind.ToString(), receipt.ExperiencePerStone, gain.AppliedExperience);
            string identity = StatisticsIdentity.StoneInstance(gain.Kind, gain.StoneId);
            book.Add("Stone instances", identity, "Lifetime XP granted", receipt.ExperiencePerStone);
            book.Add("Stone instances", identity, "Lifetime XP applied", gain.AppliedExperience);
        }
        foreach (var item in profile.Items)
            book.At("Equipment instances", StatisticsIdentity.EquipmentInstance(item.Kind, item.Rarity, item.Id)).Maximum("Lifetime prestige", item.Prestige);
        foreach (var stone in profile.Stones)
            book.At("Stone instances", StatisticsIdentity.StoneInstance(stone.Kind, stone.Id)).Maximum("Lifetime prestige", stone.Prestige);
        foreach (var claim in profile.CampaignEventClaims.Values)
        {
            string identity = claim.Kind.ToString();
            book.Count("Events", identity, "Lifetime choices");
            book.Count("Events", identity, $"Lifetime choice {claim.Choice + 1}");
        }
        book.At("General", "Campaign").Maximum("Known campaign completions", profile.CompletedCampaigns.Count);
        book.At("Equipment", "All equipment").Maximum("Lifetime claimed IDs", profile.Claimed.Count);
        book.At("Stones", "All stones").Maximum("Lifetime claimed IDs", profile.ClaimedStones.Count);
        book.At("Player", "Player").Maximum("Lifetime prestige", profile.Player.Prestige);
        foreach (var deck in profile.Decks.Values) book.At("Decks", deck.Kind.ToString()).Maximum("Lifetime prestige", deck.Prestige);
        foreach (var card in profile.Cards) book.At("Cards", StatisticsIdentity.Card(card.Identity)).Maximum("Lifetime prestige", card.Prestige);
        foreach (var artifact in profile.ArtifactLevels) book.At("Artifacts", artifact.Identity.ToString()).Maximum("Lifetime prestige", artifact.Prestige);
    }
}
