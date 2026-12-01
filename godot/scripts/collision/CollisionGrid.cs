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

	private List<Bloon> _sharedTargets = new List<Bloon>();
	private readonly List<Bloon> _bloonsInRange = new List<Bloon>();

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
		// ProcessProjectileCollisions(delta);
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
