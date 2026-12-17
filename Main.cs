using Godot;

public partial class Main : Node
{
    private readonly Label _title = new();
    private readonly Button _playButton = new();
    private readonly Button _quitButton = new();
    private readonly Button _backButton = new();

    public override void _Ready()
    {
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var menu = new VBoxContainer();
        menu.AddThemeConstantOverride("separation", 16);
        center.AddChild(menu);

        _title.AddThemeFontSizeOverride("font_size", 48);
        _title.HorizontalAlignment = HorizontalAlignment.Center;
        menu.AddChild(_title);

        _playButton.Text = "Play";
        _quitButton.Text = "Quit";
        _backButton.Text = "Back";

        foreach (var button in new[] { _playButton, _quitButton, _backButton })
        {
            button.CustomMinimumSize = new Vector2(160, 44);
            button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            menu.AddChild(button);
        }

        _playButton.Pressed += ShowGame;
        _quitButton.Pressed += OnQuitPressed;
        _backButton.Pressed += ShowMenu;
        ShowMenu();
    }

    private void ShowMenu()
    {
        _title.Text = "Deckfinity";
        _playButton.Visible = true;
        _quitButton.Visible = true;
        _backButton.Visible = false;
        _playButton.GrabFocus();
    }

    private void ShowGame()
    {
        _title.Text = "Game Started";
        _playButton.Visible = false;
        _quitButton.Visible = false;
        _backButton.Visible = true;
        _backButton.GrabFocus();
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
