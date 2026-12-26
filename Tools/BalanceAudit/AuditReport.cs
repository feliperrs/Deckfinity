using System.Globalization;
using System.Text;

internal static class AuditReport
{
    private static readonly string[] CoreMetrics =
    {
        "Runs recorded", "Runs with battle use", "Battles used", "Battles won", "Battles lost",
        "Starting copies", "Shop offers seen", "Pack choices seen", "Purchased", "Acquired / applied",
        "Drawn", "Played", "Scored", "Discarded", "Used", "Activations", "Retriggers",
        "Hands equipped", "Score activations", "Magic mastery activations", "Damage in associated hands"
    };

    public static void Write(string directory, IEnumerable<BattleResult> battles,
        IEnumerable<(bool Advanced, StatisticsBook Book)> books, int runs, int seed, int difficulty, DeckKind deck)
    {
        Directory.CreateDirectory(directory);
        var rows = battles.OrderBy(row => row.Advanced).ThenBy(row => row.Sample).ThenBy(row => row.Battle).ToArray();
        var profiles = books.GroupBy(entry => entry.Advanced).OrderBy(group => group.Key).Select(group =>
        {
            var combined = new StatisticsBook();
            foreach (var entry in group)
            {
                combined.Merge(entry.Book, countRun: true);
                foreach (var row in entry.Book.Rows.Values.Where(row => row.Get("Battles used") > 0))
                    combined.Count(row.Category, row.Identity, "Runs with battle use");
            }
            IncludeCatalog(combined);
            return (Advanced: group.Key, Book: combined);
        }).ToArray();
        var additionalMetrics = profiles.SelectMany(profile => profile.Book.Rows.Values)
            .SelectMany(row => row.Values.Keys).Distinct().Except(CoreMetrics).Order(StringComparer.Ordinal);
        var metrics = CoreMetrics.Concat(additionalMetrics).ToArray();
        var displayNames = CardIdentity.Standard.Select(card => ("Cards", StatisticsIdentity.Card(card), card.Name))
            .Concat(Enum.GetValues<Artifact>().Select(artifact => ("Artifacts", artifact.ToString(), artifact.Info().Name)))
            .Concat(MagicCardIdentity.Catalog.Select(card => (card.Category, card.StatId, card.Name)))
            .ToDictionary(entry => (entry.Item1, entry.Item2), entry => entry.Item3);
        WriteCsv("usage.csv", new[] { "Profile", "Category", "Identity", "Display name" }.Concat(metrics),
            profiles.SelectMany(profile => profile.Book.Rows.Values.OrderBy(row => row.Category, StringComparer.Ordinal)
                .ThenBy(row => row.Identity, StringComparer.Ordinal).Select(row =>
                    new[] { Profile(profile.Advanced), row.Category, row.Identity,
                        displayNames.GetValueOrDefault((row.Category, row.Identity), row.Identity) }
                        .Concat(metrics.Select(metric => row.Get(metric).ToString(CultureInfo.InvariantCulture))))));

        WriteCsv("battles.csv", new[] { "Profile", "Sample", "Battle", "Enemy", "Won", "Plays",
            "Discard actions", "Damage as percent of HP", "Coins after reward", "Purchases", "Coins after shop" },
            rows.Select(row => new[] { Profile(row.Advanced), Number(row.Sample + 1), Number(row.Battle), row.Enemy,
                row.Won ? "1" : "0", Number(row.Plays), Number(row.Discards), Number(row.DamagePct),
                row.Won ? Number(row.Coins) : "", Number(row.Purchases), row.Won ? Number(row.AfterSpend) : "" }));

        var enemyResults = rows.GroupBy(row => (row.Advanced, row.Battle, row.Enemy));
        WriteCsv("enemies.csv", new[] { "Profile", "Battle", "Enemy", "Reached", "Won", "Win rate percent",
            "Median plays on win", "Median damage percent on loss" },
            enemyResults.Select(group => new[] { Profile(group.Key.Advanced), Number(group.Key.Battle), group.Key.Enemy,
                Number(group.Count()), Number(group.Count(row => row.Won)), Rate(group.Count(row => row.Won), group.Count()),
                Median(group.Where(row => row.Won).Select(row => row.Plays)),
                Median(group.Where(row => !row.Won).Select(row => row.DamagePct)) }));

        var summary = new StringBuilder()
            .AppendLine("# Deckfinity balance audit").AppendLine()
            .AppendLine($"Classic difficulty {difficulty} · {deck} · {runs} runs per profile · seed {seed}").AppendLine()
            .AppendLine("The seed pairs routes, events and the simulator's own draws across profiles. Shop rolls and some game effects use the game's independent randomness.")
            .AppendLine("Profiles are held fixed. The policy does not equip drops, execute UI-only battle or choice spells, or reroll. Damage associated with an item includes the full hand's damage and is not caused by that item alone.");
        foreach (var group in rows.GroupBy(row => row.Advanced))
        {
            var first = group.Where(row => row.Battle == 1 && row.Won).ToArray();
            int wins = group.Count(row => row.Battle == Campaign.BattleCount && row.Won);
            summary.AppendLine().AppendLine($"## {Profile(group.Key)}").AppendLine()
                .AppendLine($"Completed {wins}/{runs} ({Rate(wins, runs)}%).")
                .AppendLine(first.Length == 0 ? "First shop: no visits." :
                    $"First shop: median {Median(first.Select(row => row.Coins))} coins before event and shopping; {first.Count(row => row.Purchases > 0)}/{first.Length} visits included a purchase.")
                .AppendLine().AppendLine("| Battle | Reached | Won | Win rate | Median plays on win | Median damage on loss |")
                .AppendLine("|---|---:|---:|---:|---:|---:|");
            for (int battle = 1; battle <= Campaign.BattleCount; battle++)
            {
                var stage = group.Where(row => row.Battle == battle).ToArray();
                var victories = stage.Where(row => row.Won).ToArray();
                string lossDamage = Median(stage.Where(row => !row.Won).Select(row => row.DamagePct));
                string winRate = stage.Length == 0 ? "—" : Rate(victories.Length, stage.Length) + "%";
                summary.AppendLine($"| {battle} | {stage.Length} | {victories.Length} | {winRate} | " +
                    $"{Median(victories.Select(row => row.Plays))} | {(lossDamage == "—" ? lossDamage : lossDamage + "%")} |");
            }
        }
        summary.AppendLine().AppendLine("Use usage.csv for per-identity metrics. Catalog entries with no observations have zero counts. Use enemies.csv and battles.csv to drill into encounters.");
        File.WriteAllText(Path.Combine(directory, "summary.md"), summary.ToString());
        Console.WriteLine(summary.ToString());
        Console.WriteLine($"Reports: {Path.GetFullPath(directory)}");

        void WriteCsv(string name, IEnumerable<string> header, IEnumerable<IEnumerable<string>> data)
        {
            var lines = new[] { CsvLine(header) }.Concat(data.Select(CsvLine));
            File.WriteAllLines(Path.Combine(directory, name), lines, new UTF8Encoding(true));
        }
    }

    private static void IncludeCatalog(StatisticsBook book)
    {
        foreach (var card in CardIdentity.Standard) book.At("Cards", StatisticsIdentity.Card(card));
        foreach (var artifact in Enum.GetValues<Artifact>()) book.At("Artifacts", artifact.ToString());
        foreach (var identity in MagicCardIdentity.Catalog) book.At(identity.Category, identity.StatId);
        foreach (var deck in Enum.GetValues<DeckKind>()) book.At("Decks", deck.ToString());
        foreach (var kind in Enum.GetValues<EquipmentKind>())
            foreach (var rarity in Enum.GetValues<EquipmentRarity>())
                book.At("Equipment", $"{kind} / {rarity}");
        foreach (var stone in Enum.GetValues<StoneKind>()) book.At("Stones", stone.ToString());
        foreach (var enhancement in Enum.GetValues<Enhancement>().Where(value => value != Enhancement.None))
            book.At("Enhancements", enhancement.ToString());
        foreach (var rune in Enum.GetValues<Rune>().Where(value => value != Rune.None))
            book.At("Runes", rune.ToString());
        foreach (var essence in Enum.GetValues<Essence>().Where(value => value != Essence.None))
            book.At("Essences", essence.ToString());
        foreach (var essence in Enum.GetValues<ArtifactEssence>().Where(value => value != ArtifactEssence.None))
            book.At("Artifact essences", essence.ToString());
    }

    private static string Profile(bool advanced) => advanced ? "Advanced" : "Fresh";
    private static string CsvLine(IEnumerable<string> fields) =>
        string.Join(",", fields.Select(field => field.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + field.Replace("\"", "\"\"") + "\"" : field));
    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static string Rate(int won, int reached) => reached == 0 ? "—" :
        (100d * won / reached).ToString("0.0", CultureInfo.InvariantCulture);
    private static string Median(IEnumerable<int> values)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length == 0 ? "—" :
            ((sorted[(sorted.Length - 1) / 2] + (double)sorted[sorted.Length / 2]) / 2)
                .ToString("0.#", CultureInfo.InvariantCulture);
    }
}
