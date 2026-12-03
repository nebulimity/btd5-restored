public class Weapon
{
	public bool Proxied { get; set; }

	public virtual void Execute(Tower tower, Entity source, Entity target, Vec2 offset = null)
	{
	}
}
