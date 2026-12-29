using System.Collections.Generic;
using System;

public class Circular : Standard
{
    private const double STEP = 2.0*Math.PI / 8.0;

    public int count;

	public override void Execute(Tower tower, Entity source, Entity target, Vec2 offset = null)
	{

		int sequenceIndex;
		Vec2 sequenceOffset;
        for (int i = 0; i < count; i++) {
            Projectile projectile = Pool<Projectile>.Get();
            projectile.Initialize(Projectile);
            projectile.Owner = tower;
            projectile.X = source.X;
            projectile.Y = source.Y;

            projectile.Lifespan = Range / Power;

            projectile.Velocity.X = Power;
            projectile.Velocity.Y = 0;
            projectile.Velocity.Rotation = i*STEP;

            projectile.Rotation = projectile.Velocity.Rotation;
            projectile.Target = target as Bloon;

            Main.Instance.Level.AddProjectile(projectile);
        }
	}
}
