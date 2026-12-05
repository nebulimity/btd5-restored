using Godot;

public partial class TowerView : Node2D
{
	private Tower _tower;
	private AssetManager.ClipFrames _clip;
	private Sprite2D _main;

	private int _lastFrameIndex;

	public void Bind(Tower tower)
	{
		_tower = tower;

		if (_main == null)
		{
			_main = new Sprite2D();
		}

		_clip = Main.Instance.AssetManager.GetTowerFrames(tower.Def.Display);
		_lastFrameIndex = tower.Clip.FrameIndex;

		Position = new Vector2((float)tower.X, (float)tower.Y);
		Rotation = (float)tower.Rotation;

		UpdateTexture();
		AddChild(_main);
	}

	public void UpdateTexture()
	{
		_main.Texture = _clip.Frames[_lastFrameIndex];
		_main.Offset = _clip.Offset;
	}

	public void Sync(double alpha)
	{
		if (_tower.SmoothRotation)
		{
			Rotation = Mathf.LerpAngle((float)_tower.SmoothRotationFrom, (float)_tower.Rotation, (float)alpha);
		}
		else
		{
			Rotation = (float)_tower.PrevRot;
		}

		if (_tower.Clip.FrameIndex != _lastFrameIndex)
		{
			_lastFrameIndex = _tower.Clip.FrameIndex;
			UpdateTexture();
		}
	}

	public void Unbind()
	{

	}

	public Texture2D CurrentTexture
	{
		get { return _main.Texture; }
	}
	public Vector2 CurrentOffset
	{
		get { return _main.Offset; }
	}
}
