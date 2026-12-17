using Godot;

public partial class Game : CenterContainer
{
    private readonly Deck _deck = new();

    public override void _Ready()
    {
        var shuffleButton = GetNode<Button>("Layout/ShuffleButton");
        var backButton = GetNode<Button>("Layout/BackButton");
        shuffleButton.Pressed += OnShufflePressed;
        backButton.Pressed += OnBackPressed;
        shuffleButton.GrabFocus();
        UpdatePreview();
    }

    private void OnShufflePressed()
    {
        _deck.Shuffle();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        GetNode<Label>("Layout/Total").Text = $"Total Cards: {_deck.Cards.Count}";
        var names = new string[5];
        for (int i = 0; i < names.Length; i++)
        {
            Card card = _deck.Cards[i];
            names[i] = $"{card.Rank} of {card.Suit}";
        }
        GetNode<Label>("Layout/Details").Text = string.Join("\n", names);
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}
