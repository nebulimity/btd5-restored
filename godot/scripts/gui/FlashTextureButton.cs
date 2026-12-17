using Godot;

public partial class FlashTextureButton : TextureButton
{
	public override void _Pressed()
	{
		MaxSound.Instance.Play(SoundId.Select);
	}

	public override void _GuiInput(InputEvent e)
	{
		if (Disabled && e is InputEventMouseButton mouseEvent && mouseEvent.ButtonIndex == MouseButton.Left && !mouseEvent.Pressed)
		{
			MaxSound.Instance.Play(SoundId.NonSelect);
		}
	}
}
