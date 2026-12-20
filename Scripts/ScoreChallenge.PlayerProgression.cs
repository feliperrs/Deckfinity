using System;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public PlayerProgress ActivePlayer { get; private set; } = new();

    public void SetPlayerProgress(PlayerProgress player)
    {
        if (player == null || !player.IsValid()) throw new ArgumentException("Invalid player progression.");
        ActivePlayer = player;
    }
}
