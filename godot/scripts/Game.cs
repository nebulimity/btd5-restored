using Godot;
using System;

public partial class Game : Node2D
{
	public Level Level;

	private double _accumulator;
	private double _lastMultiplier = 1;
	const double TickLength = 1.0 / 30.0;
	private double _alpha;

	[Export] private BloonLayer _bloonLayer;
	[Export] private TowerLayer _towerLayer;
	[Export] private ProjectileLayer _projectileLayer;
	[Export] private BurstLayer _burstLayer;
	[Export] private InGameMenu _inGameMenu;

	public override void _Ready()
	{
		Level = new Level();
		Main.Instance.Level = Level;
		Level.Initialize();

		LevelDef levelDef = LevelDef.Load("MonkeyLane");
		TerrainSet terrainSet = TerrainLoader.LoadTerrainSet(levelDef);
		Level.InitializeLevel(levelDef, GameMode.Easy, terrainSet);
		PackedScene mapScene = GD.Load<PackedScene>(levelDef.Scene);
		Node2D map = mapScene.Instantiate<Node2D>();
		AddChild(map);

		_bloonLayer.Initialize(Level);
		_towerLayer.Initialize(Level);
		_projectileLayer.Initialize(Level);
		_burstLayer.Initialize(Level);
		_inGameMenu.Initialize(Level);

		MaxSound.Instance.Initialize(Level);
	}

	public override void _Process(double delta)
	{
		if (_lastMultiplier != Level.UpdateMultiplier)
		{
			_accumulator *= _lastMultiplier / Level.UpdateMultiplier; // prevent a stutter when toggling fast forward
			_lastMultiplier = Level.UpdateMultiplier;
		}

		_accumulator += Math.Min(delta, TickLength);
		double stepInterval = TickLength / Level.UpdateMultiplier;

		while (_accumulator >= stepInterval)
		{
			Level.Process(TickLength);
			_accumulator -= stepInterval;
		}

		_alpha = _accumulator / stepInterval;
		_bloonLayer.SyncAll(_alpha);
		_towerLayer.SyncAll(_alpha);
		_projectileLayer.SyncAll(_alpha);
		_inGameMenu.TowerHighlight.Sync(_towerLayer.GetView(_inGameMenu.TowerHighlight.Tower));
	}

	public override void _ExitTree()
	{
		MaxSound.Instance.Detach();

		Main.Instance.Level = null;
	}
}
