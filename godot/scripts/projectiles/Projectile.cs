using System.Collections.Generic;

public class Projectile : Entity
{
	public static int NextId;
	public int Id;
	public ProjectileDef Def;

	public Vec2 Velocity = new Vec2();

	public bool IsStationary; // AS3: §,u§
	public List<List<Bloon>> CachedCells; // AS3: §+o§

	public int Pierce;
	public Tower Owner;
	public Bloon Target;

	public GameTimer LifespanTimer = new GameTimer(1);

	public Immunities EffectMask;

	public bool DestroyOnEnd = true;
	public Bloon ForcedTarget; // AS3: §8!C§
	public HashSet<uint> HitBloons = new HashSet<uint>();

	public double PrevX; // view only
	public double PrevY; // view only
	public double PrevRot; // view only

	public void Initialize(ProjectileDef def)
	{
		HitBloons.Clear();
		Id = NextId++;
		Def = def;
		Owner = null;
		Pierce = def.Pierce;
		IsStationary = false;
		ForcedTarget = null;

		SetEffectMask();
	}

	public void SetEffectMask()
	{
		EffectMask = 0;
		if (Def.EffectMask != null)
		{
			foreach (var effectMask in Def.EffectMask)
			{
				EffectMask |= effectMask;
			}
		}
	}

	public override void Destroy()
	{
		if (Def == null)
		{
			return;
		}

		// TODO

		Def = null;
		Velocity.X = 0;
		Velocity.Y = 0;
		Pierce = 0;
		Owner = null;
		Target = null;
		LifespanTimer.Completed -= OnLifespanOver;
		LifespanTimer.Stop(); // as3 doesn't do this but it's good to clean it up manually
		EffectMask = Immunities.None;
		HitBloons.Clear();
		Main.Instance.Level.RemoveProjectile(this);

		base.Destroy();
	}

	public double Lifespan
	{
		set
		{
			LifespanTimer.Delay = value;
			LifespanTimer.Reset();
			LifespanTimer.Completed -= OnLifespanOver;
			LifespanTimer.Completed += OnLifespanOver;
		}
	}

	private void OnLifespanOver(GameTimer timer)
	{
		LifespanTimer.Completed -= OnLifespanOver;

		if (Def == null)
		{
			Destroy();
			return;
		}

		if (Def.Behavior != null && Def.Behavior.LifespanOver != null)
		{
			Def.Behavior.LifespanOver.Execute(this);
		}
		else
		{
			Destroy();
		}
	}

	public override void Process(double delta)
	{
		if (Def == null)
		{
			return;
		}

		if (Def.Behavior != null && Def.Behavior.Process != null)
		{
			Def.Behavior.Process.Execute(this, delta);
		}
		else
		{
			X += Velocity.X * delta;
			Y += Velocity.Y * delta;
		}

		if (Def == null)
		{
			return;
		}

		int padding = 50;
		if (X < -padding || X > Main.Instance.BufferWidth + padding || Y < -padding || Y > Main.Instance.BufferHeight + padding)
		{
			Destroy();
		}
	}

	public void HandleCollision()
	{
		if (Def == null)
		{
			return;
		}

		if (!(Def.IceEffect != null && Def.IceEffect.ArcticWind != 0))
		{
			--Pierce;
		}

		if (Def.Behavior != null && Def.Behavior.Collision != null)
		{
			Def.Behavior.Collision.Execute(this);

			if (Def.Behavior.Collision.Next != null)
			{
				Def.Behavior.Collision.Next.Execute(this);
			}
		}

		if (Pierce <= 0 && DestroyOnEnd)
		{
			Destroy();
		}
	}
}
