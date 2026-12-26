using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

public sealed partial class EquipmentInventory
{
    public const int Capacity = 100;
    [JsonInclude] public List<EquipmentItem> Items { get; private set; } = new();
    [JsonInclude] public Dictionary<EquipmentSlot, Guid> Equipped { get; private set; } = new();
    [JsonInclude] public HashSet<Guid> Claimed { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, EquipmentExperienceReceipt> ExperienceClaims { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, StoneExperienceReceipt> StoneExperienceClaims { get; private set; } = new();
    [JsonInclude] public Dictionary<DeckKind, DeckProgress> Decks { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, DeckExperienceReceipt> DeckExperienceClaims { get; private set; } = new();
    [JsonInclude] public List<CardProgress> Cards { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, CardExperienceReceipt> CardExperienceClaims { get; private set; } = new();
    [JsonInclude] public List<ArtifactProgress> ArtifactLevels { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, ArtifactExperienceReceipt> ArtifactExperienceClaims { get; private set; } = new();
    [JsonInclude] public List<EquipmentStone> Stones { get; private set; } = new();
    [JsonInclude] public HashSet<Guid> ClaimedStones { get; private set; } = new();
    [JsonInclude] public List<StoneAttachment> StoneAttachments { get; private set; } = new();
    [JsonInclude] public int Credits { get; private set; }
    [JsonInclude] public PlayerActiveSkills PlayerSkills { get; private set; } = new();
    [JsonInclude] public PlayerPassiveSkills PlayerPassives { get; private set; } = new();
    [JsonInclude] public PlayerProgress Player { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, PlayerExperienceReceipt> PlayerExperienceClaims { get; private set; } = new();
    [JsonInclude] public HashSet<DeckKind> UnlockedDecks { get; private set; } = new() { DeckKind.Standard };
    [JsonInclude] public HashSet<Guid> EliteVictoryClaims { get; private set; } = new();
    [JsonInclude] public int HighestDifficultyUnlocked { get; private set; } = 1;
    [JsonInclude] public Dictionary<Guid, int> DifficultyCompletions { get; private set; } = new();
    [JsonInclude] public HashSet<Guid> CompletedCampaigns { get; private set; } = new();
    [JsonInclude] public StatisticsProfile Statistics { get; private set; } = new();
    [JsonInclude] public List<EndlessRecord> EndlessRecords { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, CampaignEventResolution> CampaignEventClaims { get; private set; } = new();

    public EquipmentItem Find(Guid id) => Items.FirstOrDefault(item => item.Id == id);
    public EquipmentItem At(EquipmentSlot slot) => Equipped.TryGetValue(slot, out var id) ? Find(id) : null;
    public EquipmentSlot? SlotOf(Guid id) => Equipped.Where(pair => pair.Value == id)
        .Select(pair => (EquipmentSlot?)pair.Key).FirstOrDefault();

    public EquipmentLoadout Snapshot() => new(Equipped.Select(pair =>
        new EquippedItem(pair.Key, Find(pair.Value), SocketsFor(pair.Value))));

    public EquipmentStone FindStone(Guid id) => Stones.FirstOrDefault(stone => stone.Id == id);
    public StoneAttachment AttachmentOf(Guid stoneId) => StoneAttachments.FirstOrDefault(attachment => attachment.StoneId == stoneId);
    public SocketedStone[] SocketsFor(Guid equipmentId) => StoneAttachments.Where(attachment => attachment.EquipmentId == equipmentId)
        .OrderBy(attachment => attachment.Index).Select(attachment => new SocketedStone(attachment.Index, FindStone(attachment.StoneId))).ToArray();

    public bool IsValid() => Items != null && Equipped != null && Claimed != null && ExperienceClaims != null &&
        StoneExperienceClaims != null && Credits >= 0 &&
        Items.Count <= Capacity && Items.All(item => item != null && item.IsValid() && Claimed.Contains(item.Id)) &&
        Items.Select(item => item.Id).Distinct().Count() == Items.Count &&
        !Claimed.Contains(Guid.Empty) && HasValidStones() && Snapshot().IsValid() &&
        ExperienceClaims.All(pair => pair.Key != Guid.Empty && pair.Value != null && pair.Value.IsValid()) &&
        StoneExperienceClaims.All(pair => pair.Key != Guid.Empty && pair.Value != null && pair.Value.IsValid()) &&
        Decks != null && Decks.All(pair => pair.Value != null && pair.Value.Kind == pair.Key && pair.Value.IsValid()) &&
        DeckExperienceClaims != null && DeckExperienceClaims.All(pair => pair.Key != Guid.Empty && pair.Value != null && pair.Value.IsValid()) &&
        CardProgression.ValidCollection(Cards) && CardExperienceClaims != null &&
        CardExperienceClaims.All(pair => pair.Key != Guid.Empty && pair.Value != null && pair.Value.IsValid()) &&
        ArtifactProgression.ValidCollection(ArtifactLevels) && ArtifactExperienceClaims != null &&
        ArtifactExperienceClaims.All(pair => pair.Key != Guid.Empty && pair.Value != null && pair.Value.IsValid()) &&
        PlayerSkills != null && PlayerSkills.IsValid() && PlayerPassives != null && PlayerPassives.IsValid() &&
        Player != null && Player.IsValid() && PlayerSkills.LevelPoints == Player.SkillPointsPerTree && PlayerPassives.LevelPoints == Player.SkillPointsPerTree &&
        PlayerExperienceClaims != null && PlayerExperienceClaims.All(pair => pair.Key != Guid.Empty && pair.Value != null && pair.Value.IsValid()) &&
        UnlockedDecks != null && UnlockedDecks.Contains(DeckKind.Standard) && UnlockedDecks.All(kind => Enum.IsDefined(kind)) &&
        Decks.Keys.All(UnlockedDecks.Contains) && EliteVictoryClaims != null && !EliteVictoryClaims.Contains(Guid.Empty) &&
        CompletedCampaigns != null && !CompletedCampaigns.Contains(Guid.Empty) &&
        CampaignDifficulty.IsValid(HighestDifficultyUnlocked) && DifficultyCompletions != null &&
        DifficultyCompletions.All(pair => CompletedCampaigns.Contains(pair.Key) && CampaignDifficulty.IsValid(pair.Value) &&
            HighestDifficultyUnlocked >= Math.Min(CampaignDifficulty.MaxLevel, pair.Value + 1)) &&
        Statistics != null && Statistics.IsValid() && ValidMagicProgress() &&
        EndlessRecords != null && EndlessRecords.All(record => record != null && record.IsValid() &&
            IsDeckUnlocked(record.Deck) && IsDifficultyUnlocked(record.Difficulty)) &&
        EndlessRecords.Select(record => (record.Deck, record.Difficulty)).Distinct().Count() == EndlessRecords.Count &&
        CampaignEventClaims != null &&
        CampaignEventClaims.All(pair => pair.Value != null && pair.Key == pair.Value.Id && pair.Value.IsValid() &&
            (pair.Value.Outcome.Equipment == null || Claimed.Contains(pair.Value.Outcome.Equipment.Id)) &&
            (pair.Value.Outcome.Stone == null || ClaimedStones.Contains(pair.Value.Outcome.Stone.Id)));

    public bool CanClaimCampaignEvent(CampaignEventResolution resolution)
    {
        if (resolution == null || !resolution.IsValid()) return false;
        if (CampaignEventClaims.TryGetValue(resolution.Id, out var existing)) return existing == resolution;
        var outcome = resolution.Outcome;
        return (outcome.Equipment == null || Items.Count < Capacity && !Claimed.Contains(outcome.Equipment.Id) && !ClaimedStones.Contains(outcome.Equipment.Id)) &&
            (outcome.Stone == null || Stones.Count < StoneCatalog.Capacity && !ClaimedStones.Contains(outcome.Stone.Id) && !Claimed.Contains(outcome.Stone.Id));
    }

    public bool TryClaimCampaignEvent(CampaignEventResolution resolution)
    {
        if (!CanClaimCampaignEvent(resolution) || CampaignEventClaims.ContainsKey(resolution.Id)) return false;
        if (resolution.Outcome.Equipment is EquipmentItem item && !TryGrant(item)) return false;
        if (resolution.Outcome.Stone is EquipmentStone stone && !TryGrantStone(stone)) return false;
        CampaignEventClaims.Add(resolution.Id, resolution);
        return true;
    }

    public bool IsDeckUnlocked(DeckKind kind) => UnlockedDecks.Contains(kind);

    public bool RecordDeckUnlockVictory(Guid receiptId, Guid runId, string category, bool campaignCompleted)
    {
        if (receiptId == Guid.Empty || runId == Guid.Empty) return false;
        bool elite = category == "Elite" && EliteVictoryClaims.Add(receiptId);
        bool completed = campaignCompleted && category == "Boss" && CompletedCampaigns.Add(runId);
        return elite || completed;
    }

    public bool IsEndlessUnlocked() => CompletedCampaigns.Count > 0 || HighestDifficultyUnlocked >= 2 ||
        PlayerExperienceClaims.Values.Any(receipt => receipt.GrantedExperience == 800);

    public EndlessRecord EndlessBest(DeckKind deck, int difficulty) =>
        EndlessRecords.FirstOrDefault(record => record.Deck == deck && record.Difficulty == difficulty);

    public bool TryRecordEndlessVictory(DeckKind deck, int difficulty, int battlesWon, Guid seed, int generatorVersion = ProceduralCampaign.LegacyVersion)
    {
        var candidate = new EndlessRecord(deck, difficulty, battlesWon, seed, generatorVersion);
        if (!candidate.IsValid() || !IsEndlessUnlocked() || !IsDeckUnlocked(deck) || !IsDifficultyUnlocked(difficulty))
            return false;
        int index = EndlessRecords.FindIndex(record => record.Deck == deck && record.Difficulty == difficulty);
        if (index >= 0)
        {
            if (EndlessRecords[index].BattlesWon >= battlesWon) return false;
            EndlessRecords[index] = candidate;
        }
        else EndlessRecords.Add(candidate);
        return true;
    }

    public bool IsDifficultyUnlocked(int level) => CampaignDifficulty.IsValid(level) && level <= HighestDifficultyUnlocked;

    public bool RefreshDifficultyUnlocks()
    {
        if (HighestDifficultyUnlocked != 1 ||
            (CompletedCampaigns.Count == 0 && !PlayerExperienceClaims.Values.Any(receipt => receipt.GrantedExperience == 800)))
            return false;
        HighestDifficultyUnlocked = 2;
        return true;
    }

    public bool TryRecordDifficultyCompletion(Guid runId, int level)
    {
        if (!IsDifficultyUnlocked(level) || !CompletedCampaigns.Contains(runId) || DifficultyCompletions.ContainsKey(runId))
            return false;
        DifficultyCompletions.Add(runId, level);
        HighestDifficultyUnlocked = Math.Max(HighestDifficultyUnlocked, Math.Min(CampaignDifficulty.MaxLevel, level + 1));
        return true;
    }

    public bool RefreshDeckUnlocks()
    {
        int count = UnlockedDecks.Count;
        foreach (var kind in DeckCatalog.Kinds)
            if (DeckCatalog.MeetsRequirement(this, kind)) UnlockedDecks.Add(kind);
        return UnlockedDecks.Count != count;
    }

    public bool TryAwardPlayerExperience(Guid receiptId, int experience)
    {
        if (receiptId == Guid.Empty || experience <= 0 || PlayerExperienceClaims.ContainsKey(receiptId)) return false;
        var before = Player;
        Player = PlayerProgression.AddExperience(before, experience, out int applied);
        PlayerSkills.SetLevelPoints(Player.SkillPointsPerTree);
        PlayerPassives.SetLevelPoints(Player.SkillPointsPerTree);
        PlayerExperienceClaims.Add(receiptId, new PlayerExperienceReceipt(before, Player, experience, applied));
        return true;
    }

    public bool TryPrestigePlayer()
    {
        if (!Player.IsValid() || Player.Level != PlayerProgression.MaxLevel) return false;
        Player = PlayerProgression.Prestige(Player);
        Statistics.Career.Count("Player", "Player", "Prestiges");
        return true;
    }

    public bool TryResetPassiveSkills()
    {
        if (PlayerPassives.Ranks.Spent == 0 || Credits < PassiveSkillTree.ResetPrice) return false;
        PlayerPassives.Reset();
        Credits -= PassiveSkillTree.ResetPrice;
        Statistics.Career.Add("Economy", "Equipment credits", "Spent", PassiveSkillTree.ResetPrice);
        return true;
    }

    public bool TryAwardPassiveSkillPoint(Guid receiptId, string category) => category is "Elite" or "Boss" && PlayerPassives.TryAward(receiptId);

    public bool TryResetActiveSkills()
    {
        if (PlayerSkills.Spent == 0 || Credits < ActiveSkillTree.ResetPrice) return false;
        PlayerSkills.Reset();
        Credits -= ActiveSkillTree.ResetPrice;
        Statistics.Career.Add("Economy", "Equipment credits", "Spent", ActiveSkillTree.ResetPrice);
        return true;
    }

    public bool TryAwardActiveSkillPoint(Guid receiptId, string category) => category == "Boss" && PlayerSkills.TryAward(receiptId);

    public ArtifactProgress ArtifactAt(Artifact identity) => ArtifactLevels.Find(artifact => artifact.Identity == identity) ?? new ArtifactProgress(identity);

    public bool TryPrestigeArtifact(Artifact identity)
    {
        int index = ArtifactLevels.FindIndex(artifact => artifact.Identity == identity);
        if (index < 0 || ArtifactLevels[index].Level != ArtifactProgression.MaxLevel) return false;
        ArtifactLevels[index] = ArtifactProgression.Prestige(ArtifactLevels[index]);
        Statistics.Career.Count("Artifacts", identity.ToString(), "Prestiges");
        return true;
    }

    public bool TryAwardArtifactExperience(Guid receiptId, IEnumerable<Artifact> equippedArtifacts, int experience)
    {
        if (receiptId == Guid.Empty || equippedArtifacts == null || experience <= 0 || ArtifactExperienceClaims.ContainsKey(receiptId)) return false;
        var identities = equippedArtifacts.Distinct().ToArray();
        if (identities.Any(identity => !Enum.IsDefined(identity))) return false;
        var gains = new List<ArtifactExperienceGain>();
        foreach (var identity in identities)
        {
            var before = ArtifactAt(identity);
            var after = ArtifactProgression.AddExperience(before, experience, out int applied);
            int index = ArtifactLevels.FindIndex(artifact => artifact.Identity == identity);
            if (index < 0) ArtifactLevels.Add(after);
            else ArtifactLevels[index] = after;
            gains.Add(new ArtifactExperienceGain(before, after, applied));
        }
        ArtifactExperienceClaims.Add(receiptId, new ArtifactExperienceReceipt(experience, gains));
        return true;
    }

    public CardProgress CardAt(CardIdentity identity) => Cards.Find(card => card.Identity == identity) ?? new CardProgress(identity);

    public bool TryPrestigeCard(CardIdentity identity)
    {
        int index = Cards.FindIndex(card => card.Identity == identity);
        if (index < 0 || Cards[index].Level != CardProgression.MaxLevel) return false;
        Cards[index] = CardProgression.Prestige(Cards[index]);
        Statistics.Career.Count("Cards", StatisticsIdentity.Card(identity), "Prestiges");
        return true;
    }

    public bool TryAwardCardExperience(Guid receiptId, IEnumerable<CardIdentity> scoringCards, int experience,
        IEnumerable<CardIdentity> playedCards = null)
    {
        if (receiptId == Guid.Empty || scoringCards == null || experience <= 0 || CardExperienceClaims.ContainsKey(receiptId)) return false;
        var scoring = scoringCards.ToHashSet();
        var identities = scoring.Union(playedCards ?? Enumerable.Empty<CardIdentity>()).ToArray();
        if (identities.Any(identity => !identity.IsValid())) return false;
        var gains = new List<CardExperienceGain>();
        foreach (var identity in identities)
        {
            var before = CardAt(identity);
            bool playedOnly = !scoring.Contains(identity);
            int grant = playedOnly ? CardProgression.PlayedExperience(experience) : experience;
            var after = CardProgression.AddExperience(before, grant, out int applied);
            int index = Cards.FindIndex(card => card.Identity == identity);
            if (index < 0) Cards.Add(after);
            else Cards[index] = after;
            gains.Add(new CardExperienceGain(before, after, applied, playedOnly));
        }
        CardExperienceClaims.Add(receiptId, new CardExperienceReceipt(experience, gains));
        return true;
    }

    public DeckProgress DeckAt(DeckKind kind) => Decks.TryGetValue(kind, out var deck) ? deck : new DeckProgress(kind);

    public bool TryLearnDeckSkill(DeckKind kind, DeckSkillBranch branch)
    {
        if (!IsDeckUnlocked(kind)) return false;
        var deck = DeckAt(kind);
        if (!DeckSkillTree.CanLearn(deck, branch)) return false;
        Decks[kind] = deck with { Skills = deck.Skills.WithRank(branch, DeckSkillTree.NextCost(deck, branch)) };
        Statistics.Career.Count("Deck skills", $"{kind} / {branch} {Decks[kind].Skills.Rank(branch)}", "Learned");
        return true;
    }

    public bool TryResetDeckSkills(DeckKind kind)
    {
        if (!IsDeckUnlocked(kind)) return false;
        var deck = DeckAt(kind);
        if (!deck.IsValid() || deck.Skills.Spent == 0 || Credits < DeckSkillTree.ResetPrice) return false;
        Decks[kind] = deck with { Skills = default };
        Credits -= DeckSkillTree.ResetPrice;
        Statistics.Career.Add("Economy", "Equipment credits", "Spent", DeckSkillTree.ResetPrice);
        return true;
    }

    public bool TryPrestigeDeck(DeckKind kind)
    {
        if (!IsDeckUnlocked(kind)) return false;
        var deck = DeckAt(kind);
        if (!deck.IsValid() || deck.Level != DeckProgression.MaxLevel) return false;
        Decks[kind] = DeckProgression.Prestige(deck);
        Statistics.Career.Count("Decks", kind.ToString(), "Prestiges");
        return true;
    }

    public bool TryAwardDeckExperience(Guid receiptId, DeckKind kind, int experience)
    {
        if (receiptId == Guid.Empty || !IsDeckUnlocked(kind) || experience <= 0 || DeckExperienceClaims.ContainsKey(receiptId))
            return false;
        var before = DeckAt(kind);
        var after = DeckProgression.AddExperience(before, experience, out int applied);
        Decks[kind] = after;
        DeckExperienceClaims.Add(receiptId, new DeckExperienceReceipt(before, after, experience, applied));
        return true;
    }

    private bool HasValidStones() => Stones != null && ClaimedStones != null && StoneAttachments != null &&
        Stones.Count <= StoneCatalog.Capacity &&
        Stones.All(stone => stone != null && stone.IsValid() && ClaimedStones.Contains(stone.Id)) &&
        Stones.Select(stone => stone.Id).Distinct().Count() == Stones.Count &&
        !ClaimedStones.Contains(Guid.Empty) && !ClaimedStones.Overlaps(Claimed) &&
        StoneAttachments.All(attachment => attachment != null && Find(attachment.EquipmentId) != null && FindStone(attachment.StoneId) != null) &&
        StoneAttachments.Select(attachment => attachment.StoneId).Distinct().Count() == StoneAttachments.Count &&
        Items.All(item => StoneCatalog.ValidSockets(item, SocketsFor(item.Id)));

    public bool TryGrantStone(EquipmentStone stone)
    {
        if (stone == null || !stone.IsValid() || Stones.Count >= StoneCatalog.Capacity ||
            ClaimedStones.Contains(stone.Id) || Claimed.Contains(stone.Id)) return false;
        Stones.Add(stone);
        Statistics.Career.Count("Stones", stone.Kind.ToString(), "Acquired");
        Statistics.Career.Count("Stone instances", StatisticsIdentity.StoneInstance(stone.Kind, stone.Id), "Acquired");
        ClaimedStones.Add(stone.Id);
        return true;
    }

    public bool TryPurchaseStone(EquipmentStone stone)
    {
        if (Credits < StoneCatalog.Price || !TryGrantStone(stone)) return false;
        Credits -= StoneCatalog.Price;
        Statistics.Career.Count("Stones", stone.Kind.ToString(), "Purchased");
        Statistics.Career.Add("Economy", "Equipment credits", "Spent", StoneCatalog.Price);
        return true;
    }

    public bool TrySellStone(Guid stoneId)
    {
        var stone = FindStone(stoneId);
        if (stone == null || AttachmentOf(stoneId) != null || Credits > int.MaxValue - StoneCatalog.Resale) return false;
        Stones.Remove(stone);
        Credits += StoneCatalog.Resale;
        Statistics.Career.Count("Stones", stone.Kind.ToString(), "Sold");
        Statistics.Career.Count("Stone instances", StatisticsIdentity.StoneInstance(stone.Kind, stone.Id), "Sold");
        Statistics.Career.Add("Economy", "Equipment credits", "Received", StoneCatalog.Resale);
        return true;
    }

    public bool CanSocketStone(Guid equipmentId, int index, Guid stoneId)
    {
        var equipment = Find(equipmentId);
        var stone = FindStone(stoneId);
        return equipment != null && stone != null && Credits >= StoneCatalog.SocketPrice &&
            index >= 0 && index < StoneCatalog.UnlockedSockets(equipment) &&
            StoneCatalog.Fits(stone.Kind, equipment.Kind) && AttachmentOf(stoneId) == null &&
            SocketsFor(equipmentId).All(socket => socket.Index == index || socket.Stone.Kind != stone.Kind);
    }

    public bool TrySocketStone(Guid equipmentId, int index, Guid stoneId)
    {
        if (!CanSocketStone(equipmentId, index, stoneId)) return false;
        TryRemoveStone(equipmentId, index);
        StoneAttachments.Add(new StoneAttachment(equipmentId, index, stoneId));
        Credits -= StoneCatalog.SocketPrice;
        Statistics.Career.Count("Stones", FindStone(stoneId).Kind.ToString(), "Inserted");
        Statistics.Career.Add("Economy", "Equipment credits", "Spent", StoneCatalog.SocketPrice);
        return true;
    }

    public bool TryRemoveStone(Guid equipmentId, int index)
    {
        var attachment = StoneAttachments.FirstOrDefault(entry => entry.EquipmentId == equipmentId && entry.Index == index);
        if (attachment == null) return false;
        Statistics.Career.Count("Stones", FindStone(attachment.StoneId).Kind.ToString(), "Removed");
        StoneAttachments.Remove(attachment);
        return true;
    }

    public bool TryAwardExperience(Guid receiptId, EquipmentLoadout battleLoadout, int experience)
    {
        if (receiptId == Guid.Empty || ExperienceClaims.ContainsKey(receiptId) ||
            battleLoadout == null || !battleLoadout.IsValid() || experience <= 0) return false;

        var gains = new List<EquipmentExperienceGain>();
        foreach (var equipped in battleLoadout.Entries)
        {
            int index = Items.FindIndex(item => item.Id == equipped.Item.Id);
            if (index < 0) continue; // An item sold while a saved battle was paused is no longer owned.
            var before = Items[index];
            var after = EquipmentProgression.AddExperience(before, experience, out int applied);
            Items[index] = after;
            gains.Add(new EquipmentExperienceGain(before.Id, before.Kind, before.Rarity, equipped.Slot,
                before.Level, after.Level, after.Experience, applied, before.Prestige));
        }
        ExperienceClaims.Add(receiptId, new EquipmentExperienceReceipt(experience, gains));
        return true;
    }

    public bool TryAwardStoneExperience(Guid receiptId, EquipmentLoadout battleLoadout, int experience)
    {
        if (receiptId == Guid.Empty || StoneExperienceClaims.ContainsKey(receiptId) ||
            battleLoadout == null || !battleLoadout.IsValid() || experience <= 0) return false;

        var gains = new List<StoneExperienceGain>();
        foreach (var equipped in battleLoadout.Entries)
            foreach (var socket in equipped.Stones ?? Array.Empty<SocketedStone>())
            {
                int index = Stones.FindIndex(stone => stone.Id == socket.Stone.Id);
                if (index < 0) continue;
                var before = Stones[index];
                var after = StoneProgression.AddExperience(before, experience, out int applied);
                Stones[index] = after;
                gains.Add(new StoneExperienceGain(before.Id, before.Kind, equipped.Slot, socket.Index,
                    before.Prestige, before.Level, after.Level, after.Experience, applied));
            }
        StoneExperienceClaims.Add(receiptId, new StoneExperienceReceipt(experience, gains));
        return true;
    }

    public bool TryPrestigeStone(Guid stoneId)
    {
        int index = Stones.FindIndex(stone => stone.Id == stoneId);
        if (index < 0 || Stones[index].Level != StoneProgression.MaxLevel) return false;
        Stones[index] = StoneProgression.Prestige(Stones[index]);
        Statistics.Career.Count("Stones", Stones[index].Kind.ToString(), "Prestiges");
        Statistics.Career.Count("Stone instances", StatisticsIdentity.StoneInstance(Stones[index].Kind, Stones[index].Id), "Prestiges");
        return true;
    }

    public bool TryLearnEquipmentSkill(Guid id, EquipmentSkillBranch branch)
    {
        int index = Items.FindIndex(item => item.Id == id);
        if (index < 0 || !Enum.IsDefined(branch)) return false;
        var item = Items[index];
        int next = EquipmentSkillTree.NextCost(item, branch);
        if (next > EquipmentSkillTree.MaxRank || EquipmentSkillTree.AvailablePoints(item) < next) return false;
        Items[index] = item with { Skills = item.Skills.WithRank(branch, next) };
        Statistics.Career.Count("Equipment skills", $"{item.Kind} / {branch} {next}", "Learned");
        return true;
    }

    public bool TryResetEquipmentSkills(Guid id)
    {
        int index = Items.FindIndex(item => item.Id == id);
        if (index < 0 || Items[index].Skills.Spent == 0 || Credits < EquipmentSkillTree.ResetPrice) return false;
        Items[index] = Items[index] with { Skills = default };
        Credits -= EquipmentSkillTree.ResetPrice;
        Statistics.Career.Add("Economy", "Equipment credits", "Spent", EquipmentSkillTree.ResetPrice);
        return true;
    }

    public bool TryPrestigeEquipment(Guid id)
    {
        int index = Items.FindIndex(item => item.Id == id);
        if (index < 0 || Items[index].Level != EquipmentProgression.MaxLevel) return false;
        Items[index] = EquipmentProgression.Prestige(Items[index]);
        Statistics.Career.Count("Equipment", StatisticsIdentity.Equipment(Items[index]), "Prestiges");
        Statistics.Career.Count("Equipment instances", StatisticsIdentity.EquipmentInstance(Items[index].Kind, Items[index].Rarity, Items[index].Id), "Prestiges");
        return true;
    }

    public bool TryGrant(EquipmentItem item)
    {
        if (item == null || !item.IsValid() || Items.Count >= Capacity || Claimed.Contains(item.Id) || ClaimedStones.Contains(item.Id)) return false;
        Items.Add(item);
        Statistics.Career.Count("Equipment", StatisticsIdentity.Equipment(item), "Acquired");
        Statistics.Career.Count("Equipment instances", StatisticsIdentity.EquipmentInstance(item.Kind, item.Rarity, item.Id), "Acquired");
        Claimed.Add(item.Id);
        return true;
    }

    public bool TryPurchase(EquipmentItem item)
    {
        if (item == null || !item.IsValid() || Credits < EquipmentCatalog.Price(item.Rarity) || !TryGrant(item))
            return false;
        Credits -= EquipmentCatalog.Price(item.Rarity);
        Statistics.Career.Count("Equipment", StatisticsIdentity.Equipment(item), "Purchased");
        Statistics.Career.Add("Economy", "Equipment credits", "Spent", EquipmentCatalog.Price(item.Rarity));
        return true;
    }

    public bool TryEquip(Guid id, EquipmentSlot slot)
    {
        var item = Find(id);
        if (item == null || !Enum.IsDefined(slot) || !EquipmentCatalog.Fits(item.Kind, slot)) return false;
        if (SlotOf(id) == slot) return true;
        if (SlotOf(id) is EquipmentSlot previous) Equipped.Remove(previous);
        Equipped[slot] = id;
        Statistics.Career.Count("Equipment", StatisticsIdentity.Equipment(item), "Equipped");
        return true;
    }

    public bool TryUnequip(EquipmentSlot slot)
    {
        var item = At(slot);
        if (item == null || !Equipped.Remove(slot)) return false;
        Statistics.Career.Count("Equipment", StatisticsIdentity.Equipment(item), "Unequipped");
        return true;
    }

    public bool TrySell(Guid id)
    {
        var item = Find(id);
        if (item == null) return false;
        int resale = EquipmentCatalog.Resale(item.Rarity);
        if (Credits > int.MaxValue - resale) return false;
        if (SlotOf(id) is EquipmentSlot slot) Equipped.Remove(slot);
        foreach (var socket in SocketsFor(id))
            Statistics.Career.Count("Stones", socket.Stone.Kind.ToString(), "Removed");
        StoneAttachments.RemoveAll(attachment => attachment.EquipmentId == id);
        Items.Remove(item);
        Credits += resale;
        Statistics.Career.Count("Equipment", StatisticsIdentity.Equipment(item), "Sold");
        Statistics.Career.Count("Equipment instances", StatisticsIdentity.EquipmentInstance(item.Kind, item.Rarity, item.Id), "Sold");
        Statistics.Career.Add("Economy", "Equipment credits", "Received", resale);
        // Retain the claim ID after sale so a saved encounter cannot award a duplicate.
        return true;
    }
}

public static class EquipmentStore
{
    private static readonly object Gate = new();
    private static string ProfilePath => ProjectSettings.GlobalizePath("user://equipment.json");

    public static EquipmentInventory Load()
    {
        lock (Gate) return LoadFrom(ProfilePath);
    }

    public static bool Update(Func<EquipmentInventory, bool> change, out EquipmentInventory inventory)
    {
        lock (Gate)
        {
            inventory = LoadFrom(ProfilePath);
            var learned = inventory.PlayerSkills.Learned.ToHashSet();
            var passiveRanks = inventory.PlayerPassives.Ranks;
            bool changed = change(inventory);
            if (changed)
            {
                foreach (var skill in inventory.PlayerSkills.Learned.Except(learned))
                    inventory.Statistics.Career.Count("Active skills", skill.ToString(), "Learned");
                foreach (var branch in Enum.GetValues<PassiveSkillBranch>())
                    for (int rank = passiveRanks.Rank(branch) + 1; rank <= inventory.PlayerPassives.Ranks.Rank(branch); rank++)
                        inventory.Statistics.Career.Count("Passive skills", $"{branch} {rank}", "Learned");
            }
            bool unlocked = inventory.RefreshDeckUnlocks();
            bool difficultyUnlocked = inventory.RefreshDifficultyUnlocks();
            if (!changed && !unlocked && !difficultyUnlocked) return false;
            SaveTo(ProfilePath, inventory);
            return changed;
        }
    }

    public static EquipmentInventory LoadFrom(string path)
    {
        if (!File.Exists(path)) return new EquipmentInventory();
        var inventory = JsonSerializer.Deserialize<EquipmentInventory>(File.ReadAllText(path));
        if (inventory == null || !inventory.IsValid()) throw new InvalidDataException("Invalid equipment inventory.");
        return inventory;
    }

    public static void SaveTo(string path, EquipmentInventory inventory)
    {
        if (!inventory.IsValid()) throw new InvalidDataException("Invalid equipment inventory.");
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(inventory));
        File.Move(temporary, path, true);
    }
}
