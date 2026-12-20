using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public int EventStartBattle { get; private set; } = 1;
    [JsonInclude] public PendingCampaignEvent PendingEvent { get; private set; }
    [JsonInclude] public List<CampaignEventResolution> EventHistory { get; private set; } = new();

    internal void MigrateEvents() => EventStartBattle = Route.Count + 1;

    public CampaignEventKind? EventAt(int world, int node)
    {
        int battle = (world - 1) * Campaign.BattlesPerWorld + Campaign.StageOf(node);
        return battle >= EventStartBattle ? CampaignEvents.EventAt(CampaignSeed ?? RunId, world, node, IsEndless) : null;
    }

    public bool TryChooseMapEncounter(int node)
    {
        if (PendingEvent != null || !AvailableEncounters().Contains(node)) return false;
        int battle = ChoiceBattle;
        if (EventAt(Campaign.WorldNumber(battle), node) is CampaignEventKind kind)
        {
            PendingEvent = new(battle, node, kind);
            return true;
        }
        return TryChooseEncounter(node);
    }

    public CampaignEventResolution EventChoice(int choice) => PendingEvent == null ? null :
        CampaignEvents.Resolve(RunId, PendingEvent.Battle, PendingEvent.Node, PendingEvent.Kind, choice, CampaignSeed, IsEndless);

    public bool CanApplyEvent(CampaignEventResolution resolution) => PendingEvent != null && resolution != null && resolution.IsValid() &&
        resolution.RunId == RunId && resolution.Seed == CampaignSeed && resolution.Endless == IsEndless && resolution.Battle == PendingEvent.Battle && resolution.Node == PendingEvent.Node &&
        resolution.Kind == PendingEvent.Kind && AvailableEncounters().Contains(resolution.Node) &&
        Coins >= EventCost(resolution) && (resolution.Outcome.Consumable == null || Consumables.Count < ConsumableSlots);

    private static int EventCost(CampaignEventResolution resolution) => resolution.Kind == CampaignEventKind.AbyssalGamble && resolution.Choice == 1
        ? 4 : Math.Max(0, -resolution.Outcome.Coins);

    public bool TryApplyEvent(CampaignEventResolution resolution)
    {
        if (!CanApplyEvent(resolution)) return false;
        AddCoins(resolution.Outcome.Coins);
        if (resolution.Outcome.Consumable is Consumable card) Consumables.Add(card);
        EventHistory.Add(resolution);
        PendingEvent = null;
        return TryChooseEncounter(resolution.Node);
    }

    public EventBattleBonus EventBonusFor(int battle) => EventHistory.Find(entry => entry.Battle == battle)?.Outcome.Bonus ?? default;
    [JsonIgnore] public EventBattleBonus CurrentEventBonus => EventBonusFor(Number);
    [JsonIgnore] public EventBattleBonus PreviewEventBonus => EventBonusFor(Reward != null && Route.Count > Number ? Number + 1 : Number);

    internal bool HasValidEvents(ChallengeState state) => EventStartBattle >= 1 && (IsEndless || EventStartBattle <= Count + 1) && EventHistory != null &&
        (IsEndless || EventHistory.Count <= Campaign.WorldCount * 2) && EventHistory.Select(entry => entry?.Battle).Distinct().Count() == EventHistory.Count &&
        EventHistory.All(entry => entry != null && entry.IsValid() && entry.RunId == RunId && entry.Seed == CampaignSeed && entry.Endless == IsEndless && entry.Battle >= EventStartBattle &&
            entry.Battle <= Route.Count && Route[entry.Battle - 1] == entry.Node) &&
        (PendingEvent == null || (state == ChallengeState.Map && PendingEvent.Battle == ChoiceBattle && AvailableEncounters().Contains(PendingEvent.Node) &&
            EventAt(Campaign.WorldNumber(PendingEvent.Battle), PendingEvent.Node) == PendingEvent.Kind));
}
