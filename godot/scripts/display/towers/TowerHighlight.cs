using Godot;

public partial class TowerHighlight : CanvasGroup
{
	public Tower Tower { get; private set; }
	private Sprite2D _main;

	private Vector2 _blur;
	private int _quality;
	private Vector2 _lastScale;

	public override void _Ready()
	{
		_main = new Sprite2D();
		AddChild(_main);
		UpdateOutlineParams();
	}

	public void UpdateOutlineParams()
	{
		var material = (ShaderMaterial)Material;
		_blur = new Vector2((float)material.GetShaderParameter("blur_x"), (float)material.GetShaderParameter("blur_y"));
		_quality = (int)material.GetShaderParameter("quality");
		_lastScale = Vector2.Zero;

		UpdateMargins();
	}

	private void UpdateMargins()
	{
		Vector2 scale = GetViewportTransform().Scale.Abs();
		if (scale == _lastScale) return;
		_lastScale = scale;

		Vector2 reach = _quality * (_blur * scale * 0.5f + Vector2.One);
		FitMargin = Mathf.Ceil(Mathf.Max(reach.X, reach.Y));
		ClearMargin = FitMargin * 2f;
	}

	public void SetTower(Tower tower)
	{
		if (tower != null && tower == Tower && tower.Def != null)
		{
			return;
		}

		Tower = tower;

		if (tower == null || tower.Def == null)
		{
			Visible = false;
			return;
		}

		Visible = true;
	}

	public void Sync(TowerView view)
	{
		if (Tower == null || view == null)
		{
			return;
		}

		Position = view.Position;
		Rotation = view.Rotation;
		_main.Texture = view.CurrentTexture;
		_main.Offset = view.CurrentOffset;

		UpdateOutlineParams();
	}
}
