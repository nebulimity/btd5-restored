using Godot;

public partial class ProjectileView : Sprite2D
{
	private Projectile _projectile;

	public void Bind(Projectile proj)
	{
		_projectile = proj;

		AssetManager.ClipFrames clip = Main.Instance.AssetManager.GetProjectileFrames(proj.Def.Display);

		Texture = clip.Frames[0];
		Position = new Vector2((float)proj.X, (float)proj.Y);
		Offset = clip.Offset;
		Rotation = (float)proj.Rotation;
		Visible = true;
	}

	public void Sync(double alpha)
	{
		double x = _projectile.PrevX + (_projectile.X - _projectile.PrevX) * alpha;
		double y = _projectile.PrevY + (_projectile.Y - _projectile.PrevY) * alpha;

		Position = new Vector2((float)x, (float)y);
		Rotation = Mathf.LerpAngle((float)_projectile.PrevRot, (float)_projectile.Rotation, (float)alpha);
	}

	public void Unbind()
	{
		_projectile = null;
		Visible = false;
	}
}
