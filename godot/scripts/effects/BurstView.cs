using System;
using Godot;

public partial class BurstView : Sprite2D
{
	private double _lifetime = 1.0 / 30.0;
	private double _rotationCount = 10; // getFrames(assets.Burst, 10)

	public void Initialize(double x, double y, double rotation)
	{
		Texture = Main.Instance.AssetManager.Burst.Frames[0];
		Offset = Main.Instance.AssetManager.Burst.Offset;

		Position = new Vector2((float)x, (float)y);

		double step = 2 * Math.PI / _rotationCount;
		double slot = Math.Floor(rotation / step + 0.5);
		Rotation = (float)(slot * step);
	}

	public override void _Process(double delta)
	{
		_lifetime -= delta;
		if (_lifetime <= 0)
		{
			QueueFree();
		}
	}
}
