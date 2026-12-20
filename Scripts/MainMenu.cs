using Godot;

public partial class MainMenu : CenterContainer
{
    private VBoxContainer _confirmation;
    private Label _message;
    private EquipmentInventoryView _equipmentView;

    public override void _Ready()
    {
        _confirmation = GetNode<VBoxContainer>("Layout/Confirmation");
        _message = GetNode<Label>("Layout/Message");
        GetNode<Button>("Layout/PlayButton").Pressed += OnPlayPressed;
        GetNode<Button>("Layout/ContinueButton").Pressed += OpenGame;
        GetNode<Button>("Layout/CollectionButton").Pressed += () =>
            GetTree().ChangeSceneToFile("res://Scenes/ArtifactCollection.tscn");
        GetNode<Button>("Layout/EquipmentButton").Pressed += OpenEquipment;
        GetNode<Button>("Layout/EquipmentDemoButton").Pressed += () =>
            GetTree().ChangeSceneToFile("res://Scenes/EquipmentDemo.tscn");
        GetNode<Button>("Layout/QuitButton").Pressed += OnQuitPressed;
        _confirmation.GetNode<Button>("Cancel").Pressed += ShowMainMenu;
        _confirmation.GetNode<Button>("NewRun").Pressed += StartNewRun;
        ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        _confirmation.Hide();
        _message.Hide();
        var play = GetNode<Button>("Layout/PlayButton");
        var resume = GetNode<Button>("Layout/ContinueButton");
        play.Show();
        resume.Visible = RunSave.Exists;
        GetNode<Button>("Layout/CollectionButton").Show();
        GetNode<Button>("Layout/EquipmentButton").Show();
        GetNode<Button>("Layout/EquipmentDemoButton").Visible = OS.IsDebugBuild();
        GetNode<Button>("Layout/QuitButton").Show();
        (resume.Visible ? resume : play).GrabFocus();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_confirmation.Visible && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            ShowMainMenu();
        }
    }

    private void OnPlayPressed()
    {
        if (!RunSave.Exists)
        {
            OpenGame();
            return;
        }

        GetNode<Button>("Layout/PlayButton").Hide();
        GetNode<Button>("Layout/ContinueButton").Hide();
        GetNode<Button>("Layout/CollectionButton").Hide();
        GetNode<Button>("Layout/EquipmentButton").Hide();
        GetNode<Button>("Layout/EquipmentDemoButton").Hide();
        GetNode<Button>("Layout/QuitButton").Hide();
        _message.Text = "Start a new run? This will delete your saved run.";
        _message.Show();
        _confirmation.Show();
        _confirmation.GetNode<Button>("Cancel").GrabFocus();
    }

    private void StartNewRun()
    {
        try
        {
            RunSave.Clear();
        }
        catch (System.Exception error)
        {
            GD.PushError(error.Message);
            _message.Text = "Could not delete the saved run. Try again or cancel.";
            return;
        }
        OpenGame();
    }

    private void OpenGame()
    {
        GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
    }

    private void OpenEquipment()
    {
        if (_equipmentView != null) return;
        GetNode<Control>("Layout").Hide();
        _equipmentView = new EquipmentInventoryView { CustomMinimumSize = new Vector2(960, 540) };
        _equipmentView.Closed += () =>
        {
            _equipmentView.Hide();
            _equipmentView.QueueFree();
            _equipmentView = null;
            GetNode<Control>("Layout").Show();
            ShowMainMenu();
        };
        AddChild(_equipmentView);
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
