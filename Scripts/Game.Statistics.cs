using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    private long _statisticsRevision = -1;
    private ulong _statisticsTick;
    private ulong _statisticsRetry;

    private void StartStatisticsClock()
    {
        _statisticsRevision = -1;
        _statisticsTick = Time.GetTicksMsec();
    }

    public override void _Process(double delta)
    {
        if (_loadFailed || _animatingHand || _challenge.Statistics == null || _deck == null || _hand == null) return;
        if (Time.GetTicksMsec() < _statisticsRetry || (_challenge.Statistics.Result != RunResult.Active && _challenge.Statistics.Revision == _statisticsRevision)) return;
        if (_state == ChallengeState.Victory && _playerExperienceReceipt == null) return;
        bool due = Time.GetTicksMsec() - _statisticsTick >= 15000;
        if (_challenge.Statistics.Revision != _statisticsRevision || due) FlushStatistics();
    }

    private bool FlushStatistics(bool force = false, bool abandon = false)
    {
        var record = _challenge.Statistics;
        if (record == null || _loadFailed) return true;
        try
        {
            ulong now = Time.GetTicksMsec();
            long seconds = (long)((now - _statisticsTick) / 1000);
            if (seconds > 0)
            {
                record.AddSeconds(seconds);
                _statisticsTick += (ulong)seconds * 1000;
            }
            _challenge.TrackStatisticsInventory();
            if (abandon) record.Finish(RunResult.Abandoned);
            if (_state == ChallengeState.GameOver) record.Finish(RunResult.Defeat);
            if (_state == ChallengeState.Victory)
            {
                if (_playerExperienceReceipt == null) return false;
                record.Finish(RunResult.Victory);
            }
            if (!force && record.Revision == _statisticsRevision) return true;
            if (record.Result == RunResult.Active)
                WriteCurrentRun();
            var masteryGains = new List<MagicMasteryGain>();
            bool savedCheckpoint = EquipmentStore.Update(profile => profile.SaveRunStatistics(record, masteryGains), out var inventory);
            if (!inventory.Statistics.Runs.TryGetValue(record.RunId, out var saved) || saved.Revision < record.Revision)
                throw new InvalidOperationException("Statistics checkpoint was not persisted.");
            _statisticsRevision = record.Revision;
            if (savedCheckpoint) ShowMagicMasteryGains(masteryGains);
            if (record.Result != RunResult.Active && RunSave.Exists) RunSave.Clear();
            return true;
        }
        catch (Exception error)
        {
            GD.PushError($"Could not save statistics: {error.Message}");
            _statisticsRetry = Time.GetTicksMsec() + 5000;
            return false;
        }
    }

    private void RecordVictoryExperience()
    {
        var stats = _challenge.Statistics;
        if (stats?.BeginExperience(_challenge.Number) != true) return;
        void Xp(string category, string identity, int granted, int applied)
        {
            stats.Add(category, identity, "XP granted", granted);
            stats.Add(category, identity, "XP applied", applied);
            stats.Add("General", "Experience", "XP granted", granted);
            stats.Add("General", "Experience", "XP applied", applied);
        }
        Xp("Player", "Player", _playerExperienceReceipt.GrantedExperience, _playerExperienceReceipt.AppliedExperience);
        Xp("Decks", _deckExperienceReceipt.After.Kind.ToString(), _deckExperienceReceipt.GrantedExperience, _deckExperienceReceipt.AppliedExperience);
        foreach (var gain in _cardExperienceReceipt.Gains)
            Xp("Cards", StatisticsIdentity.Card(gain.After.Identity), gain.GrantedExperience(_cardExperienceReceipt.ExperiencePerCard), gain.AppliedExperience);
        foreach (var gain in _artifactExperienceReceipt.Gains)
            Xp("Artifacts", gain.After.Identity.ToString(), _artifactExperienceReceipt.ExperiencePerArtifact, gain.AppliedExperience);
        foreach (var gain in _experienceReceipt.Gains)
        {
            Xp("Equipment", $"{gain.Kind} / {gain.Rarity}", _experienceReceipt.ExperiencePerItem, gain.AppliedExperience);
            string identity = StatisticsIdentity.EquipmentInstance(gain.Kind, gain.Rarity, gain.ItemId);
            stats.Add("Equipment instances", identity, "XP granted", _experienceReceipt.ExperiencePerItem);
            stats.Add("Equipment instances", identity, "XP applied", gain.AppliedExperience);
        }
        foreach (var gain in _stoneExperienceReceipt.Gains)
        {
            Xp("Stones", gain.Kind.ToString(), _stoneExperienceReceipt.ExperiencePerStone, gain.AppliedExperience);
            string identity = StatisticsIdentity.StoneInstance(gain.Kind, gain.StoneId);
            stats.Add("Stone instances", identity, "XP granted", _stoneExperienceReceipt.ExperiencePerStone);
            stats.Add("Stone instances", identity, "XP applied", gain.AppliedExperience);
        }
    }
}
