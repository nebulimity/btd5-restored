using System.Collections.Generic;

public class DamageEffectDef
{
    public int Damage { get; set; }

    public List<BloonType> CantBreak { get; set; }
    public bool CanBreakIce { get; set; } = true;

    public double BlimpScale { get; set; } = 1;
    public double CeramicScale { get; set; } = 1;

    public bool ShowPop { get; set; } = true;
    public bool PeelLayer { get; set; }
    public bool Kill { get; set; }
}
