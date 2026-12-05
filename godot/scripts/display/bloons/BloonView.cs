using Godot;

public partial class BloonView : Sprite2D
{
	private Bloon _bloon;
	private BloonType _lastType;
	private bool _wasRegen;
	// private bool _wasCamo;
	// private int _lastDamageFrame;
	private int _lastLayer;

	public void Bind(Bloon bloon)
	{
		_bloon = bloon;
		_lastType = bloon.Type;
		_wasRegen = bloon.IsRegen;
		_lastLayer = bloon.Tile.Layer;

		Rotation = _lastType >= BloonType.MOAB ? (float)bloon.Rotation : 0;
		Visible = true;

		UpdateTexture();
		UpdateZIndex(_lastLayer);
	}

	private void UpdateTexture()
	{
		Texture = _wasRegen ? Main.Instance.AssetManager.RegenBloons.Frames[(int)_bloon.Type] : Main.Instance.AssetManager.NormalBloons.Frames[(int)_bloon.Type];
	}

	private void UpdateZIndex(int layer)
	{
		if (_lastType >= BloonType.MOAB)
		{
			ZIndex = Bloon.MoabLayer;
		}
		else
		{
			ZIndex = ZIndices.BloonOnLayer(layer);
		}
	}

	public void Sync(double alpha)
	{
		double x = _bloon.PrevX + (_bloon.X - _bloon.PrevX) * alpha;
		double y = _bloon.PrevY + (_bloon.Y - _bloon.PrevY) * alpha;
		int layer = _bloon.Tile.Layer;

		Position = new Vector2((float)x, (float)y);

		if (_lastType != _bloon.Type)
		{
			_lastType = _bloon.Type;

			UpdateTexture();
			UpdateZIndex(layer);

			if (_bloon.Type < BloonType.MOAB)
			{
				Rotation = 0;
			}
		}
		if (_wasRegen != _bloon.IsRegen)
		{
			_wasRegen = _bloon.IsRegen;
			UpdateTexture();
		}
		if (_lastLayer != layer)
		{
			_lastLayer = layer;
			UpdateZIndex(layer);
		}
		if (_bloon.Type >= BloonType.MOAB)
		{
			Rotation = Mathf.LerpAngle((float)_bloon.PrevRot, (float)_bloon.Rotation, (float)alpha);
		}
	}

	public void Unbind()
	{
		_bloon = null;
		Visible = false;
	}
}
