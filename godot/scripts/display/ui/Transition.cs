using Godot;

public partial class Transition : CanvasLayer
{
	public static Transition Instance { get; private set; }

	[Export] private AnimationPlayer _animationPlayer;
	[Export] private Node2D _text;

	private string _target;

	public override void _Ready()
	{
		Instance = this;
	}

	public void ChangeScene(string path, bool textWhileClosing = true)
	{
		if (_target != null)
		{
			return;
		}

		_target = path;
		_animationPlayer.Play("close");
		_text.Visible = textWhileClosing;
	}

	private void OnAnimationFinished(StringName animName)
	{
		if (animName == "close")
		{
			_text.Visible = true;
			GetTree().ChangeSceneToFile(_target);
			_animationPlayer.Play("open");
		}
		else if (animName == "open")
		{
			_target = null;
		}
	}
}
