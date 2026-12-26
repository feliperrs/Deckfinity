using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

public record RunSave(ScoreChallenge Challenge, ChallengeState State, [property: System.Text.Json.Serialization.JsonConverter(typeof(PrestigeJsonConverter))] System.Numerics.BigInteger Score,
    int Plays, int Discards, Card[] Deck, Card[] Hand, int[] Selected,
    Card[] Played = null, Card[] Discarded = null, BattleHand[] BattleHands = null,
    int RecycledPlayed = 0, int RecycledDiscarded = 0, int CampaignVersion = 0)
{
    private const int CurrentCampaignVersion = 31;
    private static string SavePath => ProjectSettings.GlobalizePath("user://run.json");
    public static bool Exists => File.Exists(SavePath);

    public static RunSave Load() => ReadJson(File.ReadAllText(SavePath));

    internal static RunSave ReadJson(string json)
    {
        var run = JsonSerializer.Deserialize<RunSave>(json);
        if (run?.Challenge == null || run.Hand == null || run.Deck == null || run.Selected == null
            || !CampaignDifficulty.IsValid(run.Challenge.Difficulty)
            || (run.CampaignVersion < 22 && run.Challenge.Difficulty != 1)
            || run.CampaignVersion is < 0 or > CurrentCampaignVersion
            || run.Score.Sign < 0
            || run.Challenge.Number < 1 || (!run.Challenge.IsEndless && run.Challenge.Number >
                (run.CampaignVersion == 0 ? 3 : run.Challenge.Count))
            || run.State is not (ChallengeState.Playing or ChallengeState.ChallengeCleared or ChallengeState.Shopping or ChallengeState.Map)
            || (run.CampaignVersion < 2 && run.State == ChallengeState.Map)
            || (run.State == ChallengeState.Shopping && !run.Challenge.HasNextBattle)
            || run.Selected.Any(i => i < 0 || i >= run.Hand.Length)
            || run.Hand.Concat(run.Deck).Concat(run.Played ?? Array.Empty<Card>())
                .Concat(run.Discarded ?? Array.Empty<Card>()).Any(c => c == null || !Enum.IsDefined(c.Rank) ||
                    !Enum.IsDefined(c.Suit) || (c.OriginalSuit.HasValue && !Enum.IsDefined(c.OriginalSuit.Value)) || !c.Enhancements.IsValid() || !Enum.IsDefined(c.Rune)
                    || !Enum.IsDefined(c.Essence)))
            throw new InvalidDataException("Invalid run data.");
        if (run.CampaignVersion < 2)
            run.Challenge.MigrateLegacyCampaign(run.CampaignVersion, run.State);
        if (run.CampaignVersion < 3)
            run.Challenge.PreserveLegacyEncounters();
        if (run.CampaignVersion < 4)
            run.Challenge.PreservePreBalanceEncounters();
        if (run.CampaignVersion < 5)
            run.Challenge.AssignLegacyRunId(json);
        if (run.Challenge.RunId == Guid.Empty || run.Challenge.Equipment == null || !run.Challenge.Equipment.IsValid())
            throw new InvalidDataException("Invalid equipment loadout.");
        if (run.Challenge.ActiveDeck == null || !run.Challenge.ActiveDeck.IsValid())
            throw new InvalidDataException("Invalid deck progression.");
        if (run.CampaignVersion < 29) run.Challenge.MigratePlayedCards();
        if (!run.Challenge.HasValidCardProgress())
            throw new InvalidDataException("Invalid card progression.");
        if (!run.Challenge.HasValidArtifactProgress())
            throw new InvalidDataException("Invalid Artifact progression.");
        if (!run.Challenge.HasValidMagicProgress())
            throw new InvalidDataException("Invalid magic card progression.");
        if (run.Challenge.ActiveSkills == null || !run.Challenge.ActiveSkills.IsValid())
            throw new InvalidDataException("Invalid active skill state.");
        if (!run.Challenge.PassiveSkills.IsValid())
            throw new InvalidDataException("Invalid passive skill ranks.");
        if (run.Challenge.ActivePlayer == null || !run.Challenge.ActivePlayer.IsValid())
            throw new InvalidDataException("Invalid player progression.");
        if (run.Challenge.Statistics is RunStatistics stats &&
            (!stats.IsValid() || stats.Result != RunResult.Active || stats.RunId != run.Challenge.RunId || stats.Mode != run.Challenge.Mode ||
            stats.Deck != run.Challenge.ActiveDeck.Kind || stats.Difficulty != run.Challenge.Difficulty || stats.Seed != run.Challenge.CampaignSeed || stats.SeedVersion != run.Challenge.GeneratorVersion ||
            stats.LastStartedBattle > run.Challenge.Number || stats.LastResolvedBattle > run.Challenge.Number || stats.LastXpBattle > run.Challenge.Number))
            throw new InvalidDataException("Invalid run statistics.");
        if (!run.Challenge.HasValidCampaign(run.CampaignVersion))
            throw new InvalidDataException("Invalid procedural campaign.");
        if (!run.Challenge.HasValidRoute(run.State))
            throw new InvalidDataException("Invalid campaign route.");
        if (run.CampaignVersion < 21) run.Challenge.MigrateEvents();
        if (!run.Challenge.HasValidEventVersion(run.CampaignVersion) || !run.Challenge.HasValidEvents(run.State)) throw new InvalidDataException("Invalid campaign events.");
        if (run.Challenge.RunCards == null || run.Challenge.RunCards.Any(card => !card.IsValid()))
            throw new InvalidDataException("Invalid playing card.");
        if (!Enum.IsDefined(run.Challenge.WorldBlessing) ||
            !run.Challenge.HasValidArtifacts() ||
            run.Challenge.Consumables.Count > run.Challenge.ConsumableSlots)
            throw new InvalidDataException("Invalid blessing or inventory capacity.");
        if (run.Challenge.RerollPrice < run.Challenge.StartingRerollPrice)
            throw new InvalidDataException("Invalid reroll price.");
        if (run.Challenge.CurrentShop is Shop shop)
        {
            // Earlier Ultimate packs could have two unconfirmed highlights.
            if (shop.Opening is { Claimed: 0, Selected.Count: 2 } old)
                old.Selected.RemoveAt(1);
            if (!run.Challenge.ValidPacks() || (shop.Opening != null && run.State != ChallengeState.Shopping))
                throw new InvalidDataException("Invalid pack data.");
            // The tabbed shop in v0.0.33 had no saved individual offers.
            if (shop.Offers is { Length: 0 })
                shop.Roll(run.Challenge);
            if (shop.Offers == null || shop.Offers.Length != run.Challenge.OfferSlots ||
                shop.Offers.Any(o => o == null || !o.IsValid() || (o.Magic != null && !run.Challenge.MagicUnlocked) ||
                    (o.Playing != null && !run.Challenge.PlayingCardsUnlocked) ||
                    (!o.Sold && o.Artifact is Artifact item && run.Challenge.Artifacts.Contains(item))) ||
                (run.Challenge.MarketSpells is bool spells && shop.Offers[^1].Consumable?.IsSpell() != spells) ||
                shop.Offers.Select(o => o.BaseOffer()).Distinct().Count() != run.Challenge.OfferSlots)
                throw new InvalidDataException("Invalid shop offers.");
        }
        return run with { CampaignVersion = CurrentCampaignVersion };
    }

    public void Write()
    {
        string temporary = SavePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this with { CampaignVersion = CurrentCampaignVersion }));
        File.Move(temporary, SavePath, true);
    }

    public static void Clear() => File.Delete(SavePath);
}
