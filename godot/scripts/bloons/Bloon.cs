using System;
using System.Collections.Generic;

public enum BloonType
{
	Invalid = -1,
	Red = 0,
	Blue = 1,
	Green = 2,
	Yellow = 3,
	Pink = 4,
	Black = 5,
	White = 6,
	Lead = 7,
	Zebra = 8,
	Rainbow = 9,
	Ceramic = 10,
	MOAB = 11,
	BFB = 12,
	Boss = 13
}

[Flags]
public enum Immunities
{
	None = 0,
	NoDetection = 1,
	Ice = 2,
	Glue = 4,
	Splosion = 8,
	Wind = 16,
	Lead = 32,
	MOAB = 64,
	BFB = 128,
	ZOMG = 256,
	All = 65535
}

public class Bloon : Entity
{
	public const int BloonCount = 14;

	public static int BurstsThisProcess;

	public static readonly BloonType[] AllBloonTypes = [BloonType.Red, BloonType.Blue, BloonType.Green, BloonType.Yellow, BloonType.Pink, BloonType.Black, BloonType.White, BloonType.Lead, BloonType.Zebra, BloonType.Rainbow, BloonType.Ceramic, BloonType.MOAB, BloonType.BFB, BloonType.Boss];

	public static bool WeakMoabs;

	public const double BaseSpeed = 70;
	public static double DifficultySpeedModifier;
	private const double MaxDeltaRotation = 0.12;

	private static readonly int[] MaxHealthByType = [1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 10, 200, 700, 4000];
	public static readonly double[] SpeedMultiplierByType = [1, 1.4, 1.8, 3.2, 3.5, 1.8, 2, 1, 1.8, 2.2, 2.5, 1, 0.25, 0.18];
	private static readonly Immunities[] BaseImmunitiesByType = [Immunities.None, Immunities.None, Immunities.None, Immunities.None, Immunities.None, Immunities.Splosion, Immunities.Ice, Immunities.Lead, Immunities.Ice | Immunities.Splosion, Immunities.None, Immunities.None, Immunities.Glue | Immunities.Ice | Immunities.MOAB, Immunities.Glue | Immunities.Ice | Immunities.BFB, Immunities.Glue | Immunities.Ice | Immunities.ZOMG];
	public static readonly int[] RBEByType = [1, 2, 3, 4, 5, 11, 11, 23, 23, 47, 104, 616, 3164, 16656];
	private static readonly int[] ChildCountByType = [1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 4, 4, 4];
	public static readonly double[] TargetRangeAddonsByType = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 60, 110, 140];
	private static readonly double[] RadiusByType = [14.5, 16, 18, 20, 21, 11.5, 11.5, 18.5, 18, 21.5, 21, 37, 56.5, 63];
	private static readonly double[] RegenRadiusByType = [19, 19, 19, 19, 19, 19, 19, 19, 19, 18.5, 19];

	private static readonly SoundId[] PopSounds = [SoundId.Pop1, SoundId.Pop2, SoundId.Pop3, SoundId.Pop4];

	// sounds and stuff

	public const int WindLayer = 3;
	public const int MoabLayer = 1200;

	public static uint Counter = 0;
	public static double CashMultiplier = 1; // AS3: §&q§

	public static readonly int[] LeafCountByType = [1, 1, 1, 1, 1, 2, 2, 4, 4, 8, 16, 64, 256, 1024]; // AS3: §8!,§
	public static int NextNegativeSpawnIndex; // AS3: §60§

	public bool Sabotaged;
	public static bool Sabotage;
	public double SpawnTime;

	private Tile _tile;
	public Tile Tile
	{
		get { return _tile; }
		set { _tile = value; }
	}

	public double TileProgress;
	public double ProgressStep;
	public double OverallProgress;

	public BloonType Type = BloonType.Invalid;

	public int MaxHealth;
	public int Health;
	public int RBE;
	public Immunities Immunity;
	public bool IsMoving = true;
	public bool IsCamo;
	public bool IsRegen;

	public BloonType RegenCeiling;
	private double _regenCountdown;
	private double _regenInterval = 3;

	public double Radius;
	public int CollisionCellIndex = -1;
	public bool SpansNeighbors;
	public double TargetAddon;

	// effects: iced, glued, stunned
	public bool Iced;

	private bool[] _cashAwarded = new bool[BloonCount];

	public bool WasWhite;

	public uint Id = uint.MaxValue;
	public uint LifetimeId = uint.MaxValue;
	public List<uint> ParentIds = new List<uint>();

	public int SpawnOrderIndex;
	private bool HasRegrown; // AS3; §0!5§
	public bool GivesNoCash; // AS3: § O§
	public bool IsDetected; // AS3: §%!D§
	public int SpawnIndex; // AS3: §2>§

	private Vec2 _lastPosition = new Vec2();
	public double PrevX; // view only
	public double PrevY; // view only
	public double PrevRot; // view only

	public void Initialize(BloonType type, Tile tile, double tileProgress, bool regen = false, bool camo = false, double spawnTime = 0)
	{
		Id = Counter++;
		LifetimeId = Id;
		GivesNoCash = false;
		SpawnTime = spawnTime;
		OverallProgress = 0;
		Sabotaged = Sabotage;
		HasRegrown = false;
		WasWhite = false;
		_tile = tile;
		CollisionCellIndex = Main.Instance.Level.CollisionGrid.GetCellIndex(X, Y);
		TileProgress = tileProgress;
		ParentIds.Clear();

		IsCamo = camo && type < BloonType.MOAB;
		IsRegen = regen && type < BloonType.MOAB;
		ResetStatusEffects();
		RegenCeiling = type;
		SetType(type);

		tile.UpdateBloonPosition(this);
		Vec2 start = tile.Waypoints[0];
		Vec2 next = tile.Waypoints[1];
		Rotation = Math.Atan2(next.Y - start.Y, next.X - start.X);

		PrevX = X;
		PrevY = Y;
		PrevRot = Rotation;

		Array.Clear(_cashAwarded);

		IsDetected = false;
	}

	public void SetType(BloonType newType)
	{
		if (IsRegen)
		{
			if (Type == RegenCeiling)
			{
				_regenCountdown = _regenInterval;
			}
		}

		Type = newType;
		Health = MaxHealth = MaxHealthByType[(int)newType];
		ProgressStep = BaseSpeed * (SpeedMultiplierByType[(int)newType] + DifficultySpeedModifier);

		if (Main.Instance.Level.WaveIndex >= 85 && newType == BloonType.Ceramic)
		{
			Health = 38;
		}

		if (newType >= BloonType.MOAB)
		{
			int roundsIntoFreeplay = Main.Instance.Level.WaveIndex - 85;
			if (roundsIntoFreeplay >= 0)
			{
				if (roundsIntoFreeplay > 30)
				{
					Health = MaxHealth = (int)(Health * (1.5 + (roundsIntoFreeplay - 30) * 0.05 + 30 * 0.02));
				}
				else
				{
					Health = MaxHealth = (int)(Health * (1.5 + roundsIntoFreeplay * 0.02));
				}
			}
		}

		if (newType >= BloonType.MOAB && WeakMoabs)
		{
			Health /= 2;
		}

		RBE = RBEByType[(int)newType];
		Radius = IsRegen ? RegenRadiusByType[(int)newType] : RadiusByType[(int)newType];
		TargetAddon = TargetRangeAddonsByType[(int)newType];

		if (newType == BloonType.White)
		{
			WasWhite = true;
		}

		CalculateImmunity();
	}

	private void CalculateImmunity()
	{
		if (Type == BloonType.Invalid)
		{
			return;
		}

		Immunity = BaseImmunitiesByType[(int)Type];
		if (IsCamo)
		{
			Immunity |= Immunities.NoDetection;
		}
		// TODO
		// if (GlueCountdown != 0)
		// {
		// 	Immunity |= Immunities.Glue;
		// }
	}

	public void ResetStatusEffects()
	{
		ResetIce();
	}

	public void ResetIce()
	{
		Iced = false;
	}

	public void CompletePath()
	{
		Destroy();
		Main.Instance.Level.LoseLives(RBE);
		// dispatchEvent attack
	}

	public override void Process(double delta)
	{
		if (_tile == null || Type == BloonType.Invalid)
		{
			return;
		}

		double speedScale = Math.Max(6.6 * ((Main.Instance.Level.WaveIndex - 85) / (200.0 - 85)), 1);

		if (Sabotaged)
		{
			speedScale *= 0.5;
		}
		// if (ArticWindCountdown > 0)
		// if (Stunned)
		// if (Iced)
		// if (Glued)
		// if (Burning)

		_lastPosition.X = X;
		_lastPosition.Y = Y;

		if (_tile == null || Type == BloonType.Invalid)
		{
			return;
		}

		if (IsMoving)
		{
			TileProgress += ProgressStep * delta * speedScale; // * PermafrostSpeedScale;
			OverallProgress += ProgressStep * delta * speedScale; // * PermafrostSpeedScale;
			_tile.UpdateBloonPosition(this);

			if (_tile == null || Type == BloonType.Invalid)
			{
				return;
			}
		}

		if (Type >= BloonType.MOAB && _lastPosition.X != X || _lastPosition.Y != Y) // all bloons rotate when Y changes (intentional)
		{
			double targetRotation = Math.Atan2(Y - _lastPosition.Y, X - _lastPosition.X);
			while (targetRotation - Rotation > Math.PI)
			{
				targetRotation -= 2 * Math.PI;
			}
			while (targetRotation - Rotation <= -Math.PI)
			{
				targetRotation += 2 * Math.PI;
			}
			if (targetRotation > Rotation)
			{
				Rotation = Math.Min(targetRotation, Rotation + MaxDeltaRotation);
			}
			else if (targetRotation < Rotation)
			{
				Rotation = Math.Max(targetRotation, Rotation - MaxDeltaRotation);
			}
		}

		int currentCellIndex = Main.Instance.Level.CollisionGrid.GetCellIndex(X, Y);
		if (CollisionCellIndex != currentCellIndex)
		{
			Main.Instance.Level.CollisionGrid.SwitchCells(this, CollisionCellIndex, currentCellIndex);
			CollisionCellIndex = currentCellIndex;
		}

		if (IsRegen)
		{
			if (!Iced)
			{
				_regenCountdown -= delta;
				if (_regenCountdown <= 0)
				{
					_regenCountdown += _regenInterval;
					Regenerate();
				}
			}
		}

		//base.Process(delta);
	}

	public bool HitPreviously(Projectile proj)
	{
		if (proj.Def.CanMultiEffect)
		{
			return false;
		}
		if (proj.HitBloons.Contains(Id))
		{
			return true;
		}

		foreach (var parentId in ParentIds)
		{
			if (proj.HitBloons.Contains(parentId))
			{
				return true;
			}
		}

		return false;
	}

	public void HandleCollision(Projectile proj)
	{
		Tower owner = proj.Owner;
		DamageEffectDef damageEffect = proj.Def.DamageEffect;

		double cashScale = proj.Def.PopCashScale;

		StunEffectDef stunEffect = proj.Def.StunEffect;
		IceEffectDef iceEffect = null;
		GlueEffectDef glueEffect = null;
		BurnEffectDef burnEffect = null;
		WindEffectDef windEffect = null;

		bool canDamageType = false;
		bool iceAllowsDamage = false;
		// bool canBurn = false;

		if (Type < BloonType.MOAB)
		{
			iceEffect = proj.Def.IceEffect;
			glueEffect = proj.Def.GlueEffect;
			burnEffect = proj.Def.BurnEffect;
			windEffect = proj.Def.WindEffect;
		}

		if (damageEffect != null)
		{
			canDamageType = damageEffect.CantBreak == null || damageEffect.CantBreak.IndexOf(Type) == -1;
			iceAllowsDamage = Iced == false || damageEffect.CanBreakIce;

			if (canDamageType && iceAllowsDamage)
			{
				proj.HitBloons.Add(Id);
			}
			else if (Iced)
			{
				// FrozenHitSound.Play();
				proj.Pierce = 0;
			}
			else if (Type == BloonType.Lead)
			{
				// LeadHitSound.Play();
				proj.Pierce = 0;
			}
		}
		else
		{
			proj.HitBloons.Add(Id);
		}

		if (proj.Def.RemoveCamo)
		{
			IsCamo = false;
			CalculateImmunity();
		}
		if (proj.Def.RemoveRegen && IsRegen)
		{
			IsRegen = false;
		}

		// if (iceEffect != null)
		// if (glueEffect != null)
		// if (burnEffect != null)
		// if (windEffect != null)

		if (damageEffect != null)
		{
			if (canDamageType && iceAllowsDamage)
			{
				double damage = damageEffect.Damage;

				if (Type >= BloonType.MOAB)
				{
					damage *= damageEffect.BlimpScale;
				}
				if (Type == BloonType.Ceramic)
				{
					damage *= damageEffect.CeramicScale;
				}

				if (damageEffect.Kill && Type < BloonType.MOAB)
				{
					Kill(cashScale, owner, damageEffect.ShowPop);
				}
				else if (damageEffect.PeelLayer && Type < BloonType.MOAB)
				{
					Degrade(1, cashScale, owner, damageEffect.ShowPop);
				}
				else
				{
					Damage((int)damage, cashScale, owner, damageEffect.ShowPop);
				}
			}
		}

		// if (stunEffect != null)
		// if (iceEffect != null)
	}

	public void Damage(int amount, double cashScale, Tower tower, bool showPop = true)
	{
		int layersPopped = 0;
		int health = Health;

		while (amount > 0 && (int)Type - layersPopped >= (int)BloonType.Ceramic)
		{
			health--;
			amount--;

			if (health == 0)
			{
				layersPopped++;
				health = MaxHealthByType[(int)Type - layersPopped];

				if (Type >= BloonType.MOAB && WeakMoabs)
				{
					health /= 2;
				}
			}
		}

		layersPopped += amount;
		if (layersPopped != 0)
		{
			Degrade(layersPopped, cashScale, tower, showPop);
		}
		else
		{
			if (Type == BloonType.Ceramic)
			{
				// CeramicHitSound.Play();
			}
			else if (Type >= BloonType.MOAB)
			{
				// MoabHitSounds[Math.Floor(MoabHitSounds.Count * Math.Random())].Play(25);
			}

			Health = health;
		}
	}

	public void Kill(double cashScale, Tower tower, bool showPop = true)
	{
		Degrade((int)Type + 1, cashScale, tower, showPop);
	}

	public void Degrade(int layers, double cashScale, Tower tower, bool showPop = true)
	{
		if (Type == BloonType.Invalid)
		{
			return;
		}
		if (Type == BloonType.Boss && Main.Instance.Level.Mode != GameMode.Sandbox)
		{
			// Bro what
		}

		layers = layers > (int)Type + 1 ? (int)Type + 1 : layers;

		if (showPop && BurstsThisProcess < 15)
		{
			Main.Instance.Level.PlaySound(PopSounds[(int)(Random.Shared.NextDouble() * 4)]);
			BurstsThisProcess++;
			double rotation = Random.Shared.NextDouble() * 6.28;
			Main.Instance.Level.SpawnBurst(X, Y, rotation);
		}

		if (Type == BloonType.Boss)
		{
			// ZomgDestroySound.Play();
		}
		else if (Type == BloonType.BFB)
		{
			// BFBDestroySound.PLay();
		}
		else if (Type == BloonType.MOAB)
		{
			// MoabDestroySound.Play();
		}

		int bloonCount = 1;
		bool wasZebra = false;

		BloonType newType = Type;

		double cash = 0;
		double xp = 0;

		int waveIndex = Main.Instance.Level.WaveIndex;
		int popCount = 0;
		int popEventCount = 1;

		while (layers > 0)
		{
			if (_cashAwarded[(int)newType] == false && !GivesNoCash)
			{
				_cashAwarded[(int)newType] = true;

				if (waveIndex >= 85 && newType == BloonType.Ceramic)
				{
					cash += cashScale * bloonCount * CashMultiplier * 95;
					xp += bloonCount * 95;
				}
				else
				{
					cash += cashScale * bloonCount * CashMultiplier;
					xp += bloonCount;
				}
			}

			popCount += bloonCount;
			BloonType poppedType = newType;

			if (poppedType == BloonType.Red)
			{
				Destroy();
				PostDegrade(tower, cash, popCount, xp);
				// eventDispatcher.dispatchEvent(new BloonEvent(BloonEvent.FINAL_POP,this,1,param3));
				return;
			}

			if (waveIndex < 85)
			{
				bloonCount *= ChildCountByType[(int)newType];
			}
			else if (newType >= BloonType.MOAB)
			{
				bloonCount *= ChildCountByType[(int)newType];
			}

			wasZebra = newType == BloonType.Zebra;

			if (newType == BloonType.White || newType == BloonType.Lead || newType == BloonType.Zebra)
			{
				newType -= 2;
			}
			else
			{
				newType--;
			}

			layers--;

			// if (!GlueSoak)
			// if (Iced)
			// if (!StunInherited && Stunned)

			for (int i = 0; i < popEventCount; i++)
			{
				// eventDispatcher.dispatchEvent(new BloonEvent(BloonEvent.POP,this,_loc15_,param3));
			}

			popEventCount *= ChildCountByType[(int)poppedType];
		}

		SetType(newType);

		if (--bloonCount > 0)
		{
			CreateChildren(bloonCount, wasZebra);
		}

		PostDegrade(tower, cash, popCount, xp);
		ParentIds.Add(Id);
		Id = Counter++;
	}

	public double GetPopValue()
	{
		return RBEByType[(int)Type] * CashMultiplier;
	}

	public void PostDegrade(Tower tower, double cash, int popCount, double xp)
	{
		if (cash > 0)
		{
			Main.Instance.Level.AddCash(cash);
		}
		if (tower != null)
		{
			tower.AddPops(popCount);
		}
		if (xp > 0 && Main.Instance.Level.Mode != GameMode.Sandbox)
		{
			// Main.instance.profile.xp += Profile.scaleXP((Main.instance.level.waveIndex.value >= 70 ? 0.3 : 1) * param4);
		}
	}

	public override void Destroy()
	{
		Type = BloonType.Invalid;
		Main.Instance.Level.RemoveBloon(this);
	}

	public void CreateChildren(int count, bool splitZebra)
	{
		for (int i = 0; i < count; i++)
		{
			double progressOffset = (i + 1) * Math.Min(60.0 / count, 20);

			Bloon child = Pool<Bloon>.Get();
			child.SpawnIndex = SpawnIndex + LeafCountByType[(int)Type] * i;

			if (HasRegrown || child.SpawnIndex < 0)
			{
				child.SpawnIndex = NextNegativeSpawnIndex = NextNegativeSpawnIndex - 10;
			}

			if (splitZebra)
			{
				child.Initialize(Type - (1 - i % 2), Tile, TileProgress - progressOffset, IsRegen, IsCamo, SpawnTime);
			}
			else
			{
				child.Initialize(Type, Tile, TileProgress - progressOffset, IsRegen, IsCamo, SpawnTime);
			}

			if (HasRegrown || GivesNoCash)
			{
				child.GivesNoCash = true;
			}

			Main.Instance.Level.AddBloon(child);
			child.ParentIds.Add(Id);

			foreach (var id in ParentIds)
			{
				child.ParentIds.Add(id);
			}

			child.Iced = Iced;
			child.OverallProgress = OverallProgress - progressOffset;

			child.RegenCeiling = RegenCeiling;
			child._regenInterval = _regenInterval;
			child._regenCountdown = _regenInterval;
			child.WasWhite = WasWhite;
			child.Rotation = Rotation;

			child.CalculateImmunity();
		}
	}

	public void Regenerate()
	{
		if (Type < RegenCeiling)
		{
			if (Type == BloonType.Pink && WasWhite || Type == BloonType.White)
			{
				Type++;
			}
			else if (Type == BloonType.Black)
			{
				if (RegenCeiling == BloonType.Lead)
				{
					++Type;
				}
				else
				{
					Type += 2;
				}
			}

			SetType(++Type);
			_cashAwarded[(int)Type] = true;
			HasRegrown = true;
		}
	}

	public bool IsInTunnel
	{
		get
		{
			if (Tile == null)
			{
				return false;
			}
			if (Type >= BloonType.MOAB)
			{
				return false;
			}

			if (Tile.TransitionType == TransitionType.Underpass)
			{
				return true;
			}
			if (Tile.TransitionType == TransitionType.Teleport)
			{
				return true;
			}

			return false;
		}
	}

	public double GetDistanceToEnd()
	{
		return (_tile.PrecalculatedDistanceToEnd == -1 ? _tile.GetDistanceToEnd() : _tile.PrecalculatedDistanceToEnd) - TileProgress;
	}

	public double GetDistanceToStart()
	{
		return (_tile.PrecalculatedDistanceToStart == -1 ? _tile.GetDistanceToStart() : _tile.PrecalculatedDistanceToStart) - _tile.TileLength + TileProgress;
	}
}
