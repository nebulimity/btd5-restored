using Godot;

public partial class TowerButton : TextureButton
{
	private static readonly Texture2D _defaultTexture = GD.Load<Texture2D>("res://assets/ui/tower_buttons/default.svg");
	private static readonly Texture2D _invalidTexture = GD.Load<Texture2D>("res://assets/ui/tower_buttons/invalid.svg");
	private static readonly Texture2D _hoverTexture = GD.Load<Texture2D>("res://assets/ui/tower_buttons/outlined.svg");
	private static readonly Material _validMaterial = GD.Load<Material>("res://materials/tower_button/valid.tres");
	private static readonly Material _invalidMaterial = GD.Load<Material>("res://materials/tower_button/invalid.tres");

	[Export] private Sprite2D _icon;
	private bool _valid = true;

	public bool Valid
	{
		get { return _valid; }
		set
		{
			if (_valid == value) return;
			_valid = value;

			TextureNormal = _valid ? _defaultTexture : _invalidTexture;
			TextureHover = _valid ? _hoverTexture : null;
			_icon.Material = _valid ? _validMaterial : _invalidMaterial;
			MouseDefaultCursorShape = Valid ? CursorShape.PointingHand : CursorShape.Arrow;
		}
	}

	public override void _Pressed()
	{
		MaxSound.Instance.Play(_valid ? SoundId.Select : SoundId.NonSelect);
	}
}
