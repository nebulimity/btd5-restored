using Godot;

public partial class TitleScreen : Node2D
{
	[Export] private TextureButton _playButton;

	public override void _Ready()
	{
		_playButton.Pressed += OnPlayButtonPressed;
		BGM.Instance.PlayTrack("res://assets/audio/music/jazz.ogg");
	}

	private void OnPlayButtonPressed()
	{
		GetTree().ChangeSceneToFile("res://scenes/game.tscn");
	}
}
