using System.Collections.Generic;
using CombatExtended;
using CombatExtended.AI;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using JobDriver_Reload = CombatExtended.JobDriver_Reload;

namespace ShooterMastery;

/// <summary>One unfinished reload of a pawn's equipped weapon.</summary>
public class PendingReload : IExposable
{
    public Pawn pawn;
    public ThingWithComps weapon;

    /// <summary>Finished share of the current load cycle, 0 to 1.</summary>
    public float progress;

    /// <summary>Last tick this reload made progress; stale entries are dropped.</summary>
    public int lastActiveTick;

    // Not saved, refreshed regularly.
    public float progressPerTick;
    public int nextRefreshTick;
    public Effecter progressBar;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "pawn");
        Scribe_References.Look(ref weapon, "weapon");
        Scribe_Values.Look(ref progress, "progress");
        Scribe_Values.Look(ref lastActiveTick, "lastActiveTick");
    }

    public void ClearProgressBar()
    {
        progressBar?.Cleanup();
        progressBar = null;
    }
}

/// <summary>
/// Reloading while standing stays Combat Extended's own job. This component keeps what is left of
/// a reload when the pawn moves and advances it at the pawn's slower on-the-move speed. When the
/// pawn stops, Combat Extended's job starts again from the progress kept here.
/// </summary>
public class MobileReloadTracker : GameComponent
{
    private const int RefreshInterval = 30;
    private const int ExpireTicks = 600;

    private List<PendingReload> reloads = new List<PendingReload>();

    public MobileReloadTracker(Game game)
    {
    }

    public static MobileReloadTracker Instance => Current.Game?.GetComponent<MobileReloadTracker>();

    public static float SpeedFor(Pawn pawn) => pawn.GetStatValue(MasteryStatDefOf.ShooterMastery_MobileReload);

    public PendingReload Find(Pawn pawn) => reloads.Find(r => r.pawn == pawn);

    public PendingReload Keep(Pawn pawn, ThingWithComps weapon, float progress)
    {
        Remove(Find(pawn));
        var reload = new PendingReload
        {
            pawn = pawn,
            weapon = weapon,
            progress = Mathf.Clamp01(progress),
            lastActiveTick = GenTicks.TicksGame
        };
        reloads.Add(reload);
        return reload;
    }

    /// <summary>Hands the kept progress over to a standing reload and forgets it.</summary>
    public float Take(Pawn pawn, Thing weapon)
    {
        PendingReload reload = Find(pawn);
        if (reload == null)
        {
            return 0f;
        }
        Remove(reload);
        return reload.weapon == weapon ? reload.progress : 0f;
    }

    private void Remove(PendingReload reload)
    {
        if (reload != null)
        {
            reload.ClearProgressBar();
            reloads.Remove(reload);
        }
    }

    public override void GameComponentTick()
    {
        // Backwards over a list that TryStartReload may shorten.
        for (int i = reloads.Count - 1; i >= 0; i--)
        {
            if (i < reloads.Count)
            {
                Tick(reloads[i]);
            }
        }
    }

    private void Tick(PendingReload reload)
    {
        Pawn pawn = reload.pawn;
        CompAmmoUser ammo = reload.weapon?.TryGetComp<CompAmmoUser>();
        if (ammo == null || pawn == null || pawn.Dead || pawn.Downed || pawn.InMentalState
                || pawn.equipment?.Primary != reload.weapon
                || GenTicks.TicksGame - reload.lastActiveTick > ExpireTicks)
        {
            Remove(reload);
            return;
        }
        if (!pawn.Spawned)
        {
            reload.ClearProgressBar();
            return;
        }

        if (!pawn.pather.Moving)
        {
            reload.ClearProgressBar();
            // Stopped where the player sent them: carry on at full speed right away. Everyone else
            // resumes when Combat Extended next asks them to reload.
            if (pawn.Drafted && pawn.CurJobDef == JobDefOf.Wait_Combat && !pawn.stances.FullBodyBusy)
            {
                ammo.TryStartReload();
            }
            return;
        }

        // Hands are busy shooting, stunned or carrying something.
        if (pawn.stances.FullBodyBusy || pawn.stances.curStance is Stance_Busy
                || pawn.carryTracker?.CarriedThing != null)
        {
            return;
        }

        if (GenTicks.TicksGame >= reload.nextRefreshTick)
        {
            reload.nextRefreshTick = GenTicks.TicksGame + RefreshInterval;
            reload.progressPerTick = SpeedFor(pawn) / StandingTicks(pawn, ammo);
            if (reload.progressPerTick <= 0f || (ammo.UseAmmo && !ammo.TryFindAmmoInInventory(out _)))
            {
                Remove(reload);
                return;
            }
        }

        reload.lastActiveTick = GenTicks.TicksGame;
        reload.progress += reload.progressPerTick;
        if (reload.progress < 1f)
        {
            UpdateProgressBar(reload);
        }
        else if (!FinishCycle(ammo))
        {
            Remove(reload);
        }
        else
        {
            reload.progress = 0f;
        }
    }

    /// <summary>Same duration as JobDriver_Reload.</summary>
    private static float StandingTicks(Pawn pawn, CompAmmoUser ammo)
    {
        ThingWithComps weapon = ammo.parent;
        float seconds = CE_Utility.GetPrimaryVerbPropsCE(weapon) is { useEquipmentStatValues: true }
                        ? weapon.GetStatValue(CE_StatDefOf.ReloadTime)
                        : ammo.Props.reloadTime;
        float ticks = seconds.SecondsToTicks() * weapon.GetStatValue(CE_StatDefOf.CE_RangedWeapon_ReloadFactor)
                      / pawn.GetStatValue(CE_StatDefOf.ReloadSpeed);
        return Mathf.Max(1f, Mathf.Ceil(ticks));
    }

    /// <summary>Loads the magazine or a single round, as JobDriver_Reload does.</summary>
    /// <returns>True if the weapon takes rounds one by one and needs another.</returns>
    private static bool FinishCycle(CompAmmoUser ammo)
    {
        Thing rounds = null;
        if (ammo.UseAmmo && !ammo.TryFindAmmoInInventory(out rounds))
        {
            return false;
        }
        bool wasEmpty = ammo.EmptyMagazine;
        ammo.LoadAmmo(rounds, true);
        if (wasEmpty)
        {
            ammo.DropCasing(ammo.Props.magazineSize);
        }
        if (ammo.Props.reloadOneAtATime)
        {
            return ammo.CurMagCount < ammo.MagSize && (!ammo.UseAmmo || ammo.TryFindAmmoInInventory(out _));
        }
        while (!ammo.FullMagazine && ammo.TryFindAmmoInInventory(out rounds))
        {
            ammo.LoadAmmo(rounds);
        }
        return false;
    }

    private static void UpdateProgressBar(PendingReload reload)
    {
        if (reload.pawn.Faction != Faction.OfPlayer)
        {
            return;
        }
        reload.progressBar ??= EffecterDefOf.ProgressBar.Spawn();
        reload.progressBar.EffectTick(reload.pawn, TargetInfo.Invalid);
        if (reload.progressBar.children[0] is SubEffecter_ProgressBar { mote: { } mote })
        {
            mote.progress = reload.progress;
            mote.offsetZ = -0.5f;
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref reloads, "reloads", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            reloads ??= new List<PendingReload>();
            reloads.RemoveAll(r => r?.pawn == null || r.weapon == null);
        }
    }
}

/// <summary>Being told to reload on the move no longer stops a skilled shooter.</summary>
[HarmonyPatch(typeof(CompAmmoUser), nameof(CompAmmoUser.TryStartReload))]
public static class CompAmmoUser_TryStartReload_Patch
{
    public static bool Prefix(CompAmmoUser __instance)
    {
        CompAmmoUser ammo = __instance;
        if (ammo.turret != null || ammo.Wielder is not Pawn pawn || !pawn.Spawned || pawn.pather?.Moving != true
                || pawn.equipment?.Primary != ammo.parent || pawn.InMentalState
                || pawn.jobs?.curDriver is IJobDriver_Tactical || pawn.stances.curStance is Stance_Busy
                || DebugSettings.godMode || !ammo.HasMagazine
                || MobileReloadTracker.Instance is not MobileReloadTracker tracker
                || MobileReloadTracker.SpeedFor(pawn) <= 0f)
        {
            return true;
        }
        if (tracker.Find(pawn)?.weapon == ammo.parent)
        {
            return false;
        }
        if (ammo.UseAmmo)
        {
            // Same preparation as the original. Without ammo the original decides what to do.
            ammo.TryUnload();
            if (!ammo.HasAmmo)
            {
                return true;
            }
        }
        if (ammo.FullMagazine)
        {
            return true;
        }
        if (ammo.ShouldThrowMote)
        {
            MoteMakerCE.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map,
                                  string.Format("CE_ReloadingMote".Translate(), ammo.parent.def.LabelCap));
        }
        tracker.Keep(pawn, ammo.parent, 0f);
        return false;
    }
}

/// <summary>Lets a standing reload start from kept progress and keep its own when interrupted.</summary>
[HarmonyPatch(typeof(JobDriver_Reload), nameof(JobDriver_Reload.MakeNewToils))]
public static class JobDriver_Reload_MakeNewToils_Patch
{
    public static void Postfix(JobDriver_Reload __instance, ref IEnumerable<Toil> __result)
    {
        __result = WithKeptProgress(__instance, __result);
    }

    private static IEnumerable<Toil> WithKeptProgress(JobDriver_Reload driver, IEnumerable<Toil> toils)
    {
        bool first = true;
        foreach (Toil toil in toils)
        {
            if (first && toil != null)
            {
                Hook(driver, toil);
            }
            first = false;
            yield return toil;
        }
    }

    // The first toil is the timed one.
    private static void Hook(JobDriver_Reload driver, Toil wait)
    {
        wait.AddPreInitAction(() =>
        {
            float progress = MobileReloadTracker.Instance?.Take(driver.pawn, driver.job.targetB.Thing) ?? 0f;
            if (progress > 0f)
            {
                driver.ticksLeftThisToil = Mathf.Max(1, Mathf.CeilToInt(wait.defaultDuration * (1f - progress)));
            }
        });
        wait.AddFinishAction(() =>
        {
            Pawn pawn = driver.pawn;
            if (driver.ticksLeftThisToil <= 0 || wait.defaultDuration <= 0 || pawn.Dead || pawn.Downed
                    || driver.job.targetB.Thing is not ThingWithComps weapon || pawn.equipment?.Primary != weapon
                    || MobileReloadTracker.SpeedFor(pawn) <= 0f)
            {
                return;
            }
            MobileReloadTracker.Instance?.Keep(pawn, weapon, 1f - (float)driver.ticksLeftThisToil / wait.defaultDuration);
        });
    }
}
