using Godot;

public partial class TowerHighlight : GlowGroup
{
	public Tower Tower { get; private set; }
	private Sprite2D _main;

	public override void _Ready()
	{
		_main = new Sprite2D();
		AddChild(_main);

		base._Ready();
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

		UpdateMargins();
	}
}
