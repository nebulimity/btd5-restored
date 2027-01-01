using System.Collections.Generic;
using System;

public class Instant : Standard
{

    private Vec2 tempAngle = new Vec2();

    public override void Execute(Tower tower, Entity source, Entity target, Vec2 offset = null)
    {
        Bloon tempBloon = null; // _loc9_
        Bloon chosenBloon = null; // _loc5_
        int targetsCount = tower.TargetsByPriority.Count - 1; // _loc6_

        while (targetsCount >= 0)
        {
            tempBloon = tower.TargetsByPriority[targetsCount];
            if (tempBloon.Type != BloonType.Invalid)
            {
                chosenBloon = tempBloon;
                break;
            }
            targetsCount--;
        }

        if (chosenBloon == null)
        {
            tower.Clip.GotoAndStop(0);
            return;
        }

        Projectile proj = Pool<Projectile>.Get(); // _loc7_
        proj.Initialize(Projectile);
        proj.Owner = tower;

        // skipping _loc8_ because it is just a type cast
        chosenBloon.HandleCollision(proj);
        proj.Destroy();

        this.tempAngle.X = chosenBloon.X - tower.X;
        this.tempAngle.Y = chosenBloon.Y - tower.Y;
        tower.Rotation = tempAngle.Rotation;
    }
}
