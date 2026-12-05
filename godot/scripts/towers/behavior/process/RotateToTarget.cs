public class RotateToTarget : TowerBehaviorProcess
{
	private readonly Vec2 _vec = new Vec2();

	public override void Process(Tower tower, double delta)
	{
		if (!tower.InThrowAnimation || tower.TargetsByPriority.Count <= 0)
		{
			return;
		}

		Entity target = tower.TargetsByPriority[tower.TargetsByPriority.Count - 1];
		_vec.X = target.X - tower.X;
		_vec.Y = target.Y - tower.Y;

		double before = tower.Rotation;
		tower.Rotation = _vec.Rotation;

		if (tower.Clip.FrameIndex == 0)
		{
			tower.SmoothRotation = false;
		}
		else
		{
			tower.NoteRotationChange(before);
		}
	}
}
