using System;
using System.Collections.Generic;

public enum Priority
{
    First = 0,
    Last = 1,
    Strong = 2,
    Close = 3
}

public class Tower : Entity
{
    public TowerDef Def;
    public TowerDef BaseDef;

    public string RootId;

    public const uint LocalOwner = 0; // AS3: §3V§

    public uint Id;
    public uint Owner;

    public OccupiedSpace OccupiedSpace;

    public double SpentOn;
    public bool CanSell = true;
    public int PopCount;

    public Immunities TargetMask;
    public Priority TargetPriority;
    public List<Bloon> TargetsByPriority = new List<Bloon>();
    public Bloon CurrentTarget;

    public Clip Clip = new Clip();
    public List<Clip> AddonClips = new List<Clip>();

    private List<GameTimer> _reloadTimers;

    public bool InThrowAnimation;

    public List<List<Bloon>> CollisionTestCells = new List<List<Bloon>>();

    public bool Pause;

    private bool _loop;
    private int _throwSequence;
    private bool _ambient;
    private bool _hasThrowLabel; // AS3: §'+§

    public List<Tower> ChildTowers;

    private bool _isSubmerged; // AS3: §2b§
    private bool _alternatesSubGuns; // AS3: §4!2§
    private int _subGunIndex; // AS3: §0n§
    private Clip _submergedClip; // AS3: §%!§
    private double _timeSinceRetarget; // AS3: §`!-§

    public double PrevRot; // view only
    public double SmoothRotationFrom; // view only
    public bool SmoothRotation; // view only
    private const double RotationSnapThreshold = 25 * Math.PI / 180; // view only
    private Level _level;

    public event Action Modified;

    public Tower() : base()
    {
        _level = Main.Instance.Level;
        _level.RoundStarted += RoundStart;
        _level.RoundEnded += RoundEnd;
    }

    public void Initialize(TowerDef def, bool updateBase = true, int seed = -1)
    {
        if (def == null)
        {
            return;
        }

        CurrentTarget = null;
        InThrowAnimation = false;
        _subGunIndex = 0;

        if (Rotation == 0 && def.Rotates)
        {
            Rotation = -Math.PI / 2;
        }

        Def = def;
        if (updateBase)
        {
            BaseDef = def;
        }

        OccupiedSpace = new OccupiedSpace(Main.Instance.Footprints[def.OccupiedSpace]) { X = X, Y = Y };

        Clip.Initialize(Def.Display);
        Clip.Stop();

        _submergedClip = null;
        if (!string.IsNullOrEmpty(Def.SubmergedDisplay))
        {
            _submergedClip = new Clip();
            _submergedClip.Initialize(Def.SubmergedDisplay);
            _submergedClip.Stop();

            if (IsSubmerged)
            {
                _submergedClip.Looping = true;
                _submergedClip.Play();
            }
        }

        if (Clip.HasLabel("Loop"))
        {
            _loop = true;
            Clip.LabelOver["Loop"] = new LabelOverCommand();
            Clip.LabelOver["Loop"].Command = LabelCommand.GotoAndPlay;
            Clip.LabelOver["Loop"].FrameLabelTo = "Loop";
        }
        else
        {
            _loop = false;
        }

        if (Clip.HasLabel("Ambient"))
        {
            _ambient = true;
            Clip.Play();
            Clip.Looping = true;
        }
        else
        {
            _ambient = false;
        }

        if (Clip.HasLabel("Throw1"))
        {
            _throwSequence = 1;
        }

        _hasThrowLabel = false;

        if (Clip.HasLabel("Throw"))
        {
            _hasThrowLabel = true;
        }

        // if (Def.DisplayAddons)

        if (Def.Display == "monkey_village" || Def.Display == "air_base" || Def.Display == "bloons_day_device" || Def.Display == "bloons_day_device_pro")
        {
            Clip.Play();
            Clip.Looping = true;
        }

        if (AddonClips.Count > 0)
        {
            AddonClips.Clear();
        }

        // if (Def.DisplayAddons != null)

        _reloadTimers = new List<GameTimer>();
        if (Def.Weapons != null)
        {
            foreach (var weapon in Def.Weapons)
            {
                IHasReloadTime hasReloadTime = weapon as IHasReloadTime;
                if (hasReloadTime != null)
                {
                    GameTimer timer = new GameTimer(hasReloadTime.ReloadTime);
                    _reloadTimers.Add(timer);
                }

                if (weapon is Single)
                {
                    (weapon as Single).ResetOffsetSequence();
                }
            }
        }

        TargetMask = 0;
        if (Def.TargetMask != null)
        {
            foreach (var maskFlag in Def.TargetMask)
            {
                TargetMask |= maskFlag;
            }
        }

        Modified?.Invoke();

        if (Def.Behavior != null)
        {
            if (Def.Behavior.RoundStart != null && _level.IsRoundInProgress)
            {
                Def.Behavior.RoundStart.Execute(this);
            }
            else
            {
                /* TODO: Add
                if (Def.Behavior.RoundStart != null && Def.Behavior.RoundStart is SwapForProjectile)
                {
                    Def.Behavior.RoundStart.Execute(this);
                }
                */
            }
        }
    }

    public bool IsSubmerged // AS3: §8!1§
    {
        get { return _isSubmerged; }
        set
        {
            _isSubmerged = value;
            if (_isSubmerged)
            {
                if (_submergedClip != null)
                {
                    _submergedClip.Looping = true;
                    _submergedClip.Play();
                }
            }
            else if (_submergedClip != null)
            {
                _submergedClip.Looping = false;
                _submergedClip.Stop();
            }
        }
    }

    private void RoundStart()
    {
        if (Scene == null)
        {
            return;
        }

        TowerBehaviorDef behavior = Def.Behavior; // _loc2_
        if (behavior != null && behavior.RoundStart != null && _level.AllTowers.IndexOf(this) != -1)
        {
            behavior.RoundStart.Execute(this);
        }

    }

    private void RoundEnd()
    {
        if (Scene == null)
        {
            return;
        }

        TowerBehaviorDef behavior = Def.Behavior; // _loc2_
        if (behavior != null && behavior.RoundOver != null && _level.AllTowers.IndexOf(this) != -1)
        {
            behavior.RoundOver.Execute(this);
        }
    }

    private void ReadyFire()
    {
        if (Def.Weapons == null)
        {
            return;
        }
        if ((Main.Instance.Level.AllBloons.Count > 0 || BaseDef.Id == "SpikeFactory" && Main.Instance.Level.IsRoundInProgress) == false)
        {
            return;
        }

        bool retargeted = false;

        for (int weaponIndex = 0; weaponIndex < Def.Weapons.Count; weaponIndex++)
        {
            Weapon weapon = Def.Weapons[weaponIndex];
            GameTimer reloadTimer = _reloadTimers[weaponIndex];

            if (!reloadTimer.Running)
            {
                if (!weapon.Proxied)
                {
                    if (!IsSubmerged)
                    {
                        if (retargeted == false && Def.RequiresTarget && (CurrentTarget == null || CurrentTarget.Type == BloonType.Invalid || _timeSinceRetarget > 0.5 || IsInRange(CurrentTarget) == false || CurrentTarget.IsInTunnel))
                        {
                            CurrentTarget = null;
                            Main.Instance.Level.CollisionGrid.UpdateTargets(this);

                            if (TargetsByPriority.Count > 0)
                            {
                                CurrentTarget = TargetsByPriority[TargetsByPriority.Count - 1];
                                retargeted = true;
                                _timeSinceRetarget = 0;
                            }
                        }

                        if (CurrentTarget != null || Def.RequiresTarget == false)
                        {
                            if (weaponIndex == 0)
                            {
                                if (_alternatesSubGuns)
                                {
                                    AddonClips[_subGunIndex].GotoAndPlay(0);
                                    _subGunIndex = _subGunIndex == 1 ? 0 : 1;
                                    Fire(weaponIndex);
                                }
                                else if (_hasThrowLabel)
                                {
                                    if (InThrowAnimation == true)
                                    {
                                        Fire(weaponIndex);
                                    }

                                    Clip.GotoAndPlay(0);
                                    InThrowAnimation = true;
                                }
                                else if (_throwSequence != 0)
                                {
                                    if (!Clip.HasLabel("Throw" + _throwSequence))
                                    {
                                        _throwSequence = 1;
                                    }

                                    Clip.GotoLabel("Throw" + _throwSequence);
                                    Clip.Play();
                                    ++_throwSequence;
                                    Fire(weaponIndex);
                                }
                                else if (_loop)
                                {
                                    if (Clip.CurrentLabel != "Loop")
                                    {
                                        Clip.GotoLabel("Loop");
                                        Clip.Play();
                                    }

                                    Fire(weaponIndex);
                                }
                                else
                                {
                                    Fire(weaponIndex);
                                }
                            }
                            else
                            {
                                Fire(weaponIndex);
                            }

                            reloadTimer.Reset();
                        }
                    }
                }
            }
        }
    }

    private void CheckFireFrame()
    {
        if (InThrowAnimation && Clip.CurrentLabel == "Throw")
        {
            InThrowAnimation = false;
            Fire(0);
        }
    }

    private void Fire(int weaponIndex)
    {
        double rotationBeforeFire = Rotation;

        Weapon weapon = Def.Weapons[weaponIndex];

        if (Def.WeaponOffsets != null && Def.WeaponOffsets.Count > weaponIndex && Def.WeaponOffsets[weaponIndex] != null && Def.Display != "laser_monkey" && Def.Display != "plasma_vision")
        {
            weapon.Execute(this, this, CurrentTarget, Def.WeaponOffsets[weaponIndex]);
        }
        else
        {
            weapon.Execute(this, this, CurrentTarget);
        }

        NoteRotationChange(rotationBeforeFire);

        // this.dispatchEvent(new Event(EVENT_FIRE));
    }

    public void NoteRotationChange(double rotationBefore)
    {
        if (Rotation != rotationBefore)
        {
            double turn = Math.IEEERemainder(Rotation - rotationBefore, 2 * Math.PI);

            if (Math.Abs(turn) > RotationSnapThreshold)
            {
                SmoothRotation = false; // snap
            }
            else if (!SmoothRotation)
            {
                SmoothRotationFrom = rotationBefore;
                SmoothRotation = true;
            }
        }
    }

    public override void Process(double delta)
    {
        if (Main.Instance.Level.IsGameOver)
        {
            return;
        }

        if (Pause)
        {
            Clip.Process();
            foreach (var clip in AddonClips)
            {
                clip.Process();
            }

            return;
        }

        _timeSinceRetarget += delta;

        if (_loop && (CurrentTarget == null && Def.RequiresTarget == true || Main.Instance.Level.AllBloons.Count == 0))
        {
            Clip.GotoAndStop(0);
        }

        ReadyFire();
        CheckFireFrame();

        if (Def.Behavior != null)
        {
            if (Def.Behavior.Process != null)
            {
                Def.Behavior.Process.Process(this, delta);
            }
            // if (Def.Behavior.ProcessExtraFirst != null)
            // if (Def.Behavior.ProcessExtraSecond != null)
        }

        Clip.Process();
        foreach (var clip in AddonClips)
        {
            clip.Process();
        }

        if (_submergedClip != null)
        {
            if (IsSubmerged)
            {
                _submergedClip.Process();
            }
        }
    }

    public bool IsInRange(Bloon bloon)
    {
        if (bloon == null)
        {
            return false;
        }

        double dx = X - bloon.X;
        double dy = Y - bloon.Y;
        double distSquared = dx * dx + dy * dy;

        double range = Def.RangeOfVisibility + bloon.TargetAddon;
        double rangeSquared = range * range;

        if (distSquared <= rangeSquared)
        {
            return true;
        }

        return false;
    }

    public void AddChildTower(Tower tower)
    {
        ChildTowers ??= new List<Tower>();
        ChildTowers.Add(tower);
        // TODO: ApplyPlatformEffects(tower); 
        CanSell = false;
    }

    public bool IfRemovedChildTower(Tower tower)
    {
        if (ChildTowers == null) return false;

        int index = ChildTowers.IndexOf(tower);
        if (index == -1) return false;

        ChildTowers.RemoveAt(index);
        // TODO: RemovePlatformEffects(tower); and the rest of AS3's ifRemovedChildTower after the splice
        return true;
    }

    public void AddPops(int popCount) // AS3: §]!&§
    {
        PopCount += popCount;
        Modified?.Invoke();
    }

    public override void Destroy()
    {
        _level.RoundStarted -= RoundStart;
        _level.RoundEnded -= RoundEnd;
        base.Destroy();
    }
}
