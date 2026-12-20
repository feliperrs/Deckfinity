using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public List<ArtifactProgress> ActiveArtifactProgress { get; private set; } = new();
    [JsonInclude] public HashSet<Artifact> VictoryArtifacts { get; private set; } = new();

    public void SetArtifactProgress(IEnumerable<ArtifactProgress> artifacts)
    {
        var snapshot = artifacts?.ToList();
        if (!ArtifactProgression.ValidCollection(snapshot)) throw new ArgumentException("Invalid Artifact progression snapshot.");
        ActiveArtifactProgress = snapshot;
    }

    public ArtifactProgress ProgressOf(Artifact artifact) => ActiveArtifactProgress.Find(progress => progress.Identity == artifact) ?? new ArtifactProgress(artifact);

    [JsonIgnore] public decimal ArtifactLevelMultiplier => Artifacts.Aggregate(0m,
        (total, artifact) => ScoreMath.Add(total, ProgressOf(artifact).MultiplierBonus));

    internal bool HasValidArtifactProgress() => ArtifactProgression.ValidCollection(ActiveArtifactProgress) && VictoryArtifacts != null &&
        VictoryArtifacts.Count <= ArtifactProgression.Catalog.Count && VictoryArtifacts.All(artifact => Enum.IsDefined(artifact)) &&
        (Reward != null || VictoryArtifacts.Count == 0);
}
