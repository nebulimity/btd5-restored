using System.Collections.Generic;

public class ProjectileDef
{
	public string Display { get; set; }
	public List<string> LayeredDisplay { get; set; }

	public int Pierce { get; set; }
	public double Radius { get; set; }

	public bool CanMultiEffect { get; set; }
	public List<Immunities> EffectMask { get; set; } = new() { Immunities.NoDetection };

	public DamageEffectDef DamageEffect { get; set; }
	public IceEffectDef IceEffect { get; set; }
	public GlueEffectDef GlueEffect { get; set; }
	public StunEffectDef StunEffect { get; set; }
	public WindEffectDef WindEffect { get; set; }
	public BurnEffectDef BurnEffect { get; set; }

	public ProjectileBehaviorDef Behavior { get; set; }

	public double PopCashScale { get; set; } = 1;

	public bool RemoveCamo { get; set; }
	public bool RemoveRegen { get; set; }
	public bool AdditiveBlend { get; set; }

	public double ZOffset { get; set; }
}
