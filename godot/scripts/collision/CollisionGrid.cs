using System;
using System.Collections.Generic;

public class CollisionGrid : IProcessable
{
	public const double CellSize = 40;
	public const double GridOrigin = -60;
	public const int StageWidth = 700;
	public const int StageHeight = 520;

	private const double _globalTowerDetectRadius = 52;

	public readonly int Rows = 0;
	public readonly int Columns = 0;
	public readonly List<Bloon>[] Cells;
	public readonly List<Bloon>[][] AdjacencyData;

	private readonly List<Bloon> _sharedTargets = new List<Bloon>();
	private readonly List<Bloon> _bloonsInRange = new List<Bloon>();
	private readonly List<List<Bloon>> _cellsInRadius = new List<List<Bloon>>();
	private readonly List<Bloon> _globalTargets = new List<Bloon>();
	private readonly List<List<Bloon>> _projectileCells = new List<List<Bloon>>();

	private Vec2 _u = new Vec2();
	private Vec2 _v = new Vec2();
	private Vec2 _c = new Vec2();
	private Vec2 _testPosition = new Vec2();

	public CollisionGrid()
	{
		while (CellSize * Columns < StageWidth - (GridOrigin + GridOrigin))
		{
			Columns++;
		}
		while (CellSize * Rows < StageHeight - (GridOrigin + GridOrigin))
		{
			Rows++;
		}

		Cells = new List<Bloon>[Rows * Columns];
		for (int i = 0; i < Cells.Length; i++)
		{
			Cells[i] = new List<Bloon>();
		}

		AdjacencyData = new List<Bloon>[Rows * Columns][];

		for (int row = 0; row < Rows; row++)
		{
			for (int col = 0; col < Columns; col++)
			{
				List<List<Bloon>> neighbors = new List<List<Bloon>>();
				int rowAbove = row - 1;
				int rowBelow = row + 1;
				int colLeft = col - 1;
				int colRight = col + 1;
				bool hasAbove = rowAbove >= 0;
				bool hasBelow = rowBelow < Rows;
				bool hasLeft = colLeft >= 0;
				bool hasRight = colRight < Columns;

				if (hasAbove)
				{
					if (hasLeft)
					{
						neighbors.Add(Cells[colLeft + rowAbove * Columns]);
					}

					neighbors.Add(Cells[col + rowAbove * Columns]);

					if (hasRight)
					{
						neighbors.Add(Cells[colRight + rowAbove * Columns]);
					}
				}

				if (hasLeft)
				{
					neighbors.Add(Cells[colLeft + row * Columns]);
				}

				neighbors.Add(Cells[col + row * Columns]);

				if (hasRight)
				{
					neighbors.Add(Cells[colRight + row * Columns]);
				}

				if (hasBelow)
				{
					if (hasLeft)
					{
						neighbors.Add(Cells[colLeft + rowBelow * Columns]);
					}

					neighbors.Add(Cells[col + rowBelow * Columns]);

					if (hasRight)
					{
						neighbors.Add(Cells[colRight + rowBelow * Columns]);
					}
				}

				AdjacencyData[col + row * Columns] = neighbors.ToArray();
			}
		}
	}

	public void Clear()
	{
		foreach (var cell in Cells)
		{
			cell.Clear();
		}
	}

	public int GetCellIndex(double x, double y)
	{
		int col = (int)Math.Floor((x - GridOrigin) / CellSize);
		int row = (int)Math.Floor((y - GridOrigin) / CellSize);

		if (col < 0 || col >= Columns || row < 0 || row >= Rows)
		{
			return -1;
		}

		return row * Columns + col;
	}

	public IReadOnlyList<List<Bloon>> GetCellAndAdjacentCells(double x, double y)
	{
		int index = GetCellIndex(x, y);
		if (index != -1)
		{
			return AdjacencyData[index];
		}

		return Array.Empty<List<Bloon>>();
	}

	public void AddToCell(Bloon bloon, int cellIndex)
	{
		if (cellIndex != -1)
		{
			if (bloon.Type < BloonType.MOAB)
			{
				Cells[cellIndex].Add(bloon);
				bloon.SpansNeighbors = false;
			}
			else
			{
				foreach (var cell in AdjacencyData[cellIndex])
				{
					cell.Add(bloon);
				}

				bloon.SpansNeighbors = true;
			}
		}
	}

	public void RemoveFromCell(Bloon bloon, int cellIndex)
	{
		if (cellIndex != -1)
		{
			if (!bloon.SpansNeighbors)
			{
				int indexInCell = Cells[cellIndex].IndexOf(bloon);
				if (indexInCell != -1)
				{
					Cells[cellIndex].RemoveAt(indexInCell);
				}
				else if (Cells[cellIndex].Count > 0)
				{
					Cells[cellIndex].RemoveAt(Cells[cellIndex].Count - 1); // AS3: removes cell's last element when bloon isn't found (intentional)
				}
			}
			else
			{
				foreach (var cell in AdjacencyData[cellIndex])
				{
					int indexInCell = cell.IndexOf(bloon);
					if (indexInCell != -1)
					{
						cell.RemoveAt(indexInCell);
					}
				}
			}
		}
	}

	public void SwitchCells(Bloon bloon, int fromIndex, int toIndex)
	{
		RemoveFromCell(bloon, fromIndex);
		AddToCell(bloon, toIndex);
	}

	public List<List<Bloon>> GetCellsInRange(double x, double y, double radius, List<List<Bloon>> result)
	{
		result.Clear();

		if (radius > 999)
		{
			result.AddRange(Cells);
			return result;
		}

		int minRow = Math.Max((int)((y - radius - GridOrigin) / CellSize), 0);
		int maxRow = Math.Min((int)((y + radius - GridOrigin) / CellSize), Rows - 1);
		int minCol = Math.Max((int)((x - radius - GridOrigin) / CellSize), 0);
		int maxCol = Math.Min((int)((x + radius - GridOrigin) / CellSize), Columns - 1);

		for (int col = minCol; col <= maxCol; col++)
		{
			double cellLeft = col * CellSize + GridOrigin;
			double cellRight = cellLeft + CellSize;

			for (int row = minRow; row <= maxRow; row++)
			{
				double cellTop = row * CellSize + GridOrigin;
				double cellBottom = cellTop + CellSize;

				if ((x - radius < cellLeft && x + radius > cellRight && y - radius < cellTop && y + radius > cellBottom) || Intersection.CircleIntersectsRect(x, y, radius, cellLeft, cellTop, CellSize, CellSize))
				{
					result.Add(Cells[row * Columns + col]);
				}
			}
		}

		return result;
	}

	public void RegisterTower(Tower tower)
	{
		if (tower == null || tower.Def == null)
		{
			return;
		}

		tower.CollisionTestCells = GetCellsInRange(tower.X, tower.Y, tower.Def.RangeOfVisibility, tower.CollisionTestCells);
	}

	public void DeregisterTower(Tower tower)
	{
		tower.CollisionTestCells.Clear();
	}

	public void Process(double delta)
	{
		UpdateVisibility();
		ProcessProjectileCollisions(delta);
	}

	private void UpdateVisibility()
	{
		Level level = Main.Instance.Level;

		foreach (var bloon in level.AllBloons)
		{
			bloon.IsDetected = false;
		}

		foreach (var tower in level.AllTowers)
		{
			if ((Immunities.NoDetection & tower.TargetMask) != 0)
			{
				continue;
			}

			double detectRadius = tower.Def.RangeOfVisibility;

			if (IsGlobalRangeTower(tower))
			{
				if (ScalesDetectRadius(tower))
				{
					detectRadius = _globalTowerDetectRadius * (tower.Def.RangeOfVisibility / tower.BaseDef.RangeOfVisibility);
				}
				else
				{
					detectRadius = _globalTowerDetectRadius;
				}
			}

			List<Bloon> bloonsInRange = level.GetBloonsInRange(tower.X, tower.Y, detectRadius, _bloonsInRange);

			foreach (var bloon in bloonsInRange)
			{
				bloon.IsDetected = true;
			}
		}
	}

	public void UpdateTargets(Tower tower)
	{
		if (tower.Def != null && tower.Def.UsesSharedVision)
		{
			FindSharedTargets(tower);
		}
		else
		{
			FindTargets(tower);
		}
	}

	public void FindTargets(Tower tower)
	{
		tower.TargetsByPriority.Clear();

		if (Main.Instance.Level.AllBloons.Count == 0)
		{
			return;
		}

		Vec2 towerPosition = Pool<Vec2>.Get();
		towerPosition.X = tower.X;
		towerPosition.Y = tower.Y;

		foreach (var cell in tower.CollisionTestCells)
		{
			if (cell.Count > 0)
			{
				GetTargets(towerPosition, tower.Def.RangeOfVisibility, tower.TargetMask, tower.TargetsByPriority, cell);
			}
		}

		SortTargetsByPriority(tower.TargetPriority, tower.TargetsByPriority, towerPosition);
		Pool<Vec2>.Release(towerPosition);
	}

	public void FindSharedTargets(Tower tower)
	{
		List<Tower> towers = Main.Instance.Level.AllTowers;

		if (Main.Instance.Level.AllBloons.Count == 0)
		{
			return;
		}

		_sharedTargets.Clear();

		Vec2 position = Pool<Vec2>.Get();
		List<Bloon> targets = tower.TargetsByPriority;
		targets.Clear();

		foreach (var visionTower in towers)
		{
			position.X = visionTower.X;
			position.Y = visionTower.Y;

			if (ContributesVision(visionTower))
			{
				foreach (var cell in visionTower.CollisionTestCells)
				{
					if (cell.Count > 0)
					{
						Immunities mask = tower.TargetMask;
						if ((Immunities.NoDetection & visionTower.TargetMask) == 0 || (Immunities.NoDetection & tower.TargetMask) == 0)
						{
							mask &= ~Immunities.NoDetection;
						}

						GetTargets(position, visionTower.Def.RangeOfVisibility, mask, _sharedTargets, cell);
					}
				}
			}
			else if (IsGlobalRangeTower(visionTower))
			{
				Immunities mask = tower.TargetMask;
				if ((Immunities.NoDetection & visionTower.TargetMask) == 0 || (Immunities.NoDetection & tower.TargetMask) == 0)
				{
					mask &= ~Immunities.NoDetection;
				}

				List<Bloon> globalTargets = GetTargetsInRadius(position, _globalTowerDetectRadius, mask, visionTower.TargetPriority, _globalTargets);
				foreach (var bloon in globalTargets)
				{
					_sharedTargets.Add(bloon);
				}
			}
		}

		position.X = tower.X;
		position.Y = tower.Y;
		SortTargetsByPriority(tower.TargetPriority, _sharedTargets, position);

		foreach (var bloon in _sharedTargets)
		{
			targets.Add(bloon);
		}

		Pool<Vec2>.Release(position);
	}

	private void GetTargets(Vec2 position, double range, Immunities mask, List<Bloon> targets, List<Bloon> cell)
	{
		foreach (var bloon in cell)
		{
			if ((mask & bloon.Immunity) == 0)
			{
				if (bloon.Type != BloonType.Invalid)
				{
					if (!bloon.IsInTunnel)
					{
						if (range >= 1200)
						{
							targets.Add(bloon);
						}
						else
						{
							double dx = position.X - bloon.X;
							double dy = position.Y - bloon.Y;
							double distSquared = dx * dx + dy * dy;

							double reach = range + bloon.TargetAddon;
							double reachSquared = reach * reach;

							if (distSquared <= reachSquared)
							{
								targets.Add(bloon);
							}
						}
					}
				}
			}
		}
	}

	private void ProcessProjectileCollisions(double delta)
	{
		IReadOnlyList<List<Bloon>> cells;
		List<Projectile> projectiles = Main.Instance.Level.AllProjectiles;

		for (int p = 0; p < projectiles.Count; p++)
		{
			Projectile proj = projectiles[p];

			if (!(proj.Def == null || proj.Pierce <= 0 || proj.EffectMask == Immunities.All))
			{
				double radius = proj.Def.Radius;
				double speed = proj.Velocity.Magnitude;

				if (proj.IsStationary)
				{
					if (proj.CachedCells == null)
					{
						proj.CachedCells = GetCellsInRange(proj.X, proj.Y, radius, new List<List<Bloon>>());
					}

					cells = proj.CachedCells;
				}
				else if (radius < 11)
				{
					if (Main.Instance.Level.WaveIndex > 69) // haha
					{
						_projectileCells.Clear();

						int currentCellIndex = GetCellIndex(proj.X, proj.Y);
						if (currentCellIndex != -1)
						{
							_projectileCells.Add(Cells[currentCellIndex]);
						}

						int nextCellIndex = GetCellIndex(proj.X + proj.Velocity.X, proj.Y + proj.Velocity.Y);
						if (nextCellIndex != -1 && nextCellIndex != currentCellIndex)
						{
							_projectileCells.Add(Cells[nextCellIndex]);
						}

						cells = _projectileCells;
					}
					else
					{
						cells = GetCellAndAdjacentCells(proj.X, proj.Y);
					}
				}
				else
				{
					_projectileCells.Clear();
					cells = GetCellsInRange(proj.X, proj.Y, radius, _projectileCells);
				}

				for (int i = 0; i < cells.Count; i++)
				{
					for (int b = 0; b < cells[i].Count; b++)
					{
						Bloon bloon = cells[i][b];
						if (bloon.Type != BloonType.Invalid)
						{
							if (bloon.IsCamo)
							{
								if (proj.Owner.Def != null && !(bloon.IsDetected && proj.Owner.Def.UsesSharedVision))
								{
									if ((proj.EffectMask & bloon.Immunity) != 0)
									{
										continue;
									}
								}
							}
							else if ((proj.EffectMask & bloon.Immunity) != 0)
							{
								continue;
							}

							if (!bloon.IsInTunnel)
							{
								if (!bloon.HitPreviously(proj))
								{
									if (!(proj.ForcedTarget != null && proj.ForcedTarget.Type != BloonType.Invalid && proj.ForcedTarget != bloon))
									{
										_u.X = proj.X;
										_u.Y = proj.Y;
										_v.X = proj.Velocity.X * delta;
										_v.Y = proj.Velocity.Y * delta;
										_c.X = bloon.X;
										_c.Y = bloon.Y;

										if (Intersection.TestCircleCircle(_u, radius + speed, _c, bloon.Radius))
										{
											if (Intersection.TestCircleCircle(_u, radius, _c, bloon.Radius) || Intersection.TestCircleLine(_u, _v, _c, bloon.Radius))
											{
												bloon.HandleCollision(proj);
												proj.HandleCollision();

												if (proj.Pierce <= 0 || proj.Def == null)
												{
													break;
												}
											}
										}
									}
								}
							}
						}
					}

					if (proj.Pierce <= 0 || proj.Def == null)
					{
						break;
					}
				}
			}
		}
	}

	private void SortTargetsByPriority(Priority priority, List<Bloon> targets, Vec2 position)
	{
		switch (priority)
		{
			case Priority.First:
				FlashSort.Sort(targets, SortFirstToLast);
				break;
			case Priority.Last:
				FlashSort.Sort(targets, SortLastToFirst);
				break;
			case Priority.Close:
				_testPosition.X = position.X;
				_testPosition.Y = position.Y;
				FlashSort.Sort(targets, SortByCloseness);
				break;
			case Priority.Strong:
				FlashSort.Sort(targets, SortByStrength);
				break;
		}
	}

	public List<Bloon> GetTargetsInRadius(Vec2 position, double radius, Immunities mask, Priority priority, List<Bloon> result, List<Bloon> exclude = null)
	{
		result.Clear();

		List<List<Bloon>> cells = GetCellsInRange(position.X, position.Y, radius, _cellsInRadius);

		foreach (var cell in cells)
		{
			foreach (var bloon in cell)
			{
				if (bloon.Type != BloonType.Invalid)
				{
					if ((mask & bloon.Immunity) == 0)
					{
						if (!bloon.IsInTunnel)
						{
							if (exclude == null || !exclude.Contains(bloon))
							{
								result.Add(bloon);
							}
						}
					}
				}
			}
		}

		_v.X = position.X;
		_v.Y = position.Y;

		SortTargetsByPriority(priority, result, _v);

		return result;
	}

	public int D(Bloon a, Bloon b)
	{
		if (a.GetDistanceToEnd() < b.GetDistanceToEnd())
		{
			return 1;
		}

		return -1;
	}

	public int SortFirstToLast(Bloon a, Bloon b)
	{
		if (a.GetDistanceToEnd() < b.GetDistanceToEnd())
		{
			return 1;
		}

		return -1;
	}

	public int SortLastToFirst(Bloon a, Bloon b)
	{
		if (a.GetDistanceToStart() < b.GetDistanceToStart())
		{
			return 1;
		}

		return -1;
	}

	public int SortByCloseness(Bloon a, Bloon b)
	{
		double dx = _testPosition.X - a.X;
		double dy = _testPosition.Y - a.Y;
		double distSquaredA = dx * dx + dy * dy;

		dx = _testPosition.X - b.X;
		dy = _testPosition.Y - b.Y;
		double distSquaredB = dx * dx + dy * dy;

		if (distSquaredA > distSquaredB)
		{
			return -1;
		}

		return 1;
	}

	public int SortByStrength(Bloon a, Bloon b)
	{
		if (a.Type > b.Type)
		{
			return 1;
		}
		if (b.Type > a.Type)
		{
			return -1;
		}
		if (a.Health > b.Health)
		{
			return 1;
		}
		if (b.Health > a.Health)
		{
			return -1;
		}
		if (a.OverallProgress > b.OverallProgress)
		{
			return 1;
		}

		return -1;
	}

	private static bool ContributesVision(Tower tower)
	{
		return tower.RootId != "BananaFarm" && tower.RootId != "BloonberryBush" && tower.RootId != "BloonberryBushPro" && tower.RootId != "PortableLake" && tower.RootId != "PortableLakePro" && tower.RootId != "Pontoon" && tower.RootId != "PontoonPro" && tower.RootId != "BloonsdayDevice" && tower.RootId != "BloonsdayDevicePro" && tower.RootId != "DartlingGun" && tower.RootId != "SniperMonkey" && tower.RootId != "MortarTower" && tower.RootId != "MonkeyAce" && tower.Def.Id != "AircraftCarrier";
	}

	private static bool IsGlobalRangeTower(Tower tower)
	{
		return tower.RootId == "DartlingGun" || tower.RootId == "SniperMonkey" || tower.RootId == "MortarTower" || tower.RootId == "MonkeyAce" || tower.Def.Id == "AircraftCarrier";
	}

	private static bool ScalesDetectRadius(Tower tower)
	{
		return tower.RootId != "DartlingGun" && tower.RootId != "MortarTower" && tower.RootId != "SniperMonkey" && tower.RootId != "Meerkat" && tower.RootId != "MeerkatPro" && tower.Def.Id != "Spectre";
	}
}
