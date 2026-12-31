using System.Collections.Generic;
using System;

public class Circular : Standard
{
    public int count { get; set; }

    public override void Execute(Tower tower, Entity source, Entity target, Vec2 offset = null)
    {
        double step = 2 * Math.PI / count; //_loc5_
        int stepCount = 0; //_loc6_

        Projectile proj = null; // _loc7_

        while (stepCount < count)
        {
            proj = Pool<Projectile>.Get();
            proj.Initialize(Projectile);

            proj.Owner = tower;
            proj.X = source.X;
            proj.Y = source.Y;
            proj.Lifespan = Range / Power;
            proj.Velocity.X = Power;
            proj.Velocity.Y = 0;
            proj.Velocity.RotateBy(tower.Rotation + step * stepCount);
            proj.Rotation = proj.Velocity.Rotation;
            Main.Instance.Level.AddProjectile(proj);
            stepCount++;
        }
    }
}
