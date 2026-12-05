using Godot;
using System.Collections.Generic;

public partial class ProjectileLayer : Node2D
{
	private Level _level;
	private Dictionary<Projectile, ProjectileView> _views = new Dictionary<Projectile, ProjectileView>();

	public void Initialize(Level level)
	{
		_level = level;

		level.ProjectileAdded += OnProjectileAdded;
		level.ProjectileRemoved += OnProjectileRemoved;
	}

	public void SyncAll(double alpha)
	{
		foreach (var view in _views.Values)
		{
			view.Sync(alpha);
		}
	}

	private void OnProjectileAdded(Projectile proj)
	{
		ProjectileView view = new ProjectileView();
		AddChild(view);
		view.Bind(proj);

		_views.Add(proj, view);
	}

	private void OnProjectileRemoved(Projectile proj)
	{
		if (_views.TryGetValue(proj, out ProjectileView view))
		{
			_views.Remove(proj);
			view.Unbind();
			view.QueueFree();
		}
	}

	public override void _ExitTree()
	{
		_level.ProjectileAdded -= OnProjectileAdded;
		_level.ProjectileRemoved -= OnProjectileRemoved;
	}
}
