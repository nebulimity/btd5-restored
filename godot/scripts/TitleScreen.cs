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
		Transition.Instance.ChangeScene("res://scenes/game.tscn");
	}
}
