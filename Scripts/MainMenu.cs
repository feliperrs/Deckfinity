using Godot;

public partial class MainMenu : CenterContainer
{
    public override void _Ready()
    {
        var playButton = GetNode<Button>("Layout/PlayButton");
        var quitButton = GetNode<Button>("Layout/QuitButton");

        playButton.Pressed += OnPlayPressed;
        quitButton.Pressed += OnQuitPressed;
        playButton.GrabFocus();
    }

    private void OnPlayPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
