public class Standard : Weapon, IHasReloadTime, IHasRange, IHasPower, IHasProjectile
{
	public double Range { get; set; }
	public double ReloadTime { get; set; }
	public double Power { get; set; }

	public ProjectileDef Projectile { get; set; }
}
