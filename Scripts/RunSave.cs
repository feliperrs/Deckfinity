using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

public record RunSave(ScoreChallenge Challenge, ChallengeState State, int Score,
    int Plays, int Discards, Card[] Deck, Card[] Hand, int[] Selected,
    Card[] Played = null, Card[] Discarded = null, BattleHand[] BattleHands = null)
{
    private static string SavePath => ProjectSettings.GlobalizePath("user://run.json");
    public static bool Exists => File.Exists(SavePath);

    public static RunSave Load()
    {
        var run = JsonSerializer.Deserialize<RunSave>(File.ReadAllText(SavePath));
        if (run?.Challenge == null || run.Hand == null || run.Deck == null || run.Selected == null
            || run.Challenge.Number < 1 || run.Challenge.Number > run.Challenge.Count
            || run.State is not (ChallengeState.Playing or ChallengeState.ChallengeCleared or ChallengeState.Shopping)
            || (run.State != ChallengeState.Playing && run.Challenge.CurrentShop == null)
            || run.Selected.Any(i => i < 0 || i >= run.Hand.Length)
            || run.Hand.Concat(run.Deck).Concat(run.Played ?? Array.Empty<Card>())
                .Concat(run.Discarded ?? Array.Empty<Card>()).Any(c => c == null || !Enum.IsDefined(c.Rank) || !Enum.IsDefined(c.Suit)))
            throw new InvalidDataException("Invalid run data.");
        return run;
    }

    public void Write()
    {
        string temporary = SavePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this));
        File.Move(temporary, SavePath, true);
    }

    public static void Clear() => File.Delete(SavePath);
}
