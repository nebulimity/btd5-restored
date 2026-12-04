using System.Collections.Generic;

public class Single : Standard
{
	public bool Rotate { get; set; } = true;
	private readonly Vec2 _tempRotation = new Vec2();

	public List<Vec2> OffsetSequence { get; set; } = new List<Vec2>(); // AS3: §8d§
	private int _offsetSequenceIndex; // AS3: §!H§

	public void ResetOffsetSequence() // AS3: §]<§
	{
		_offsetSequenceIndex = 0;
	}

	public override void Execute(Tower tower, Entity source, Entity target, Vec2 offset = null)
	{
		int sequenceIndex;
		Vec2 sequenceOffset;

		Projectile projectile = Pool<Projectile>.Get();
		projectile.Initialize(Projectile);
		projectile.Owner = tower;
		projectile.X = source.X;
		projectile.Y = source.Y;

		_tempRotation.X = 0;
		_tempRotation.Y = 0;

		if (OffsetSequence.Count != 0)
		{
			sequenceIndex = _offsetSequenceIndex % OffsetSequence.Count;
			sequenceOffset = OffsetSequence[sequenceIndex];

			_tempRotation.X = sequenceOffset.X;
			_tempRotation.Y = sequenceOffset.Y;

			++_offsetSequenceIndex;
		}

		if (Rotate && target != null)
		{
			projectile.Velocity.X = target.X - projectile.X;
			projectile.Velocity.Y = target.Y - projectile.Y;

			tower.Rotation = projectile.Velocity.Rotation;
		}

		if (offset != null)
		{
			_tempRotation.X += offset.X;
			_tempRotation.Y += offset.Y;
			_tempRotation.RotateBy(source.Rotation);

			projectile.X += _tempRotation.X;
			projectile.Y += _tempRotation.Y;
		}

		projectile.Lifespan = Range / Power;

		if (target != null)
		{
			projectile.Velocity.X = target.X - projectile.X;
			projectile.Velocity.Y = target.Y - projectile.Y;
			projectile.Velocity.Magnitude = Power;
		}
		else
		{
			projectile.Velocity.X = Power;
			projectile.Velocity.Y = 0;
			projectile.Velocity.Rotation = source.Rotation;
		}

		projectile.Rotation = projectile.Velocity.Rotation;
		projectile.Target = target as Bloon;

		Main.Instance.Level.AddProjectile(projectile);
	}
}
