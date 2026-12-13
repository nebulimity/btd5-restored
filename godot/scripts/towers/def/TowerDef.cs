using System.Collections.Generic;

public enum TerrainChange : uint
{
	No = 0,
	Water = 1,
	Land = 2
}

public class TowerDef
{
	public string Id { get; set; }
	public string Label { get; set; }
	public string DetailSmall { get; set; }

	public string OccupiedSpace { get; set; }
	public double RangeOfVisibility { get; set; }
	public List<Weapon> Weapons { get; set; }
	public List<Vec2> WeaponOffsets { get; set; }
	public string Display { get; set; }

	public List<Immunities> TargetMask { get; set; } = new List<Immunities>([Immunities.NoDetection]);

	public TowerBehaviorDef Behavior { get; set; }

	public bool IsBoat { get; set; }
	public bool IsLand { get; set; } = true;
	public bool CanPriorityTarget { get; set; } = true;
	public bool CanPlaceOnTrack { get; set; }
	public bool RequiresTarget { get; set; } = true; // AS3: §#C§
	public bool UsesSharedVision { get; set; } // AS3: §9C§

	public TerrainChange ChangesTerrain { get; set; }
	public bool IsPlatform { get; set; }

	public bool Rotates { get; set; } = true;
	public string SubmergedDisplay { get; set; } // AS3: §`N§
}
