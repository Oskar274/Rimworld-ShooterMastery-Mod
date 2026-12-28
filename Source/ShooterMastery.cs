using CombatExtended;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ShooterMastery;

[StaticConstructorOnStartup]
public static class Startup
{
    static Startup()
    {
        new Harmony("oskar.shootermastery.ce").PatchAll(typeof(Startup).Assembly);
    }
}

[DefOf]
public static class MasteryStatDefOf
{
    public static StatDef ShooterMastery_AimTime;
    public static StatDef ShooterMastery_MobileReload;

    static MasteryStatDefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(MasteryStatDefOf));
    }
}

/// <summary>
/// Combat Extended adds 30-240 ticks to every aimed shot, depending only on distance.
/// It calls RecalculateWarmupTicks right after starting that extra stance, while _isAiming is set,
/// so this is the point where the shooter's skill can shorten it. The ordinary warmup is already
/// covered by the AimingDelayFactor stat.
/// </summary>
[HarmonyPatch(typeof(Verb_ShootCE), nameof(Verb_ShootCE.RecalculateWarmupTicks))]
public static class Verb_ShootCE_RecalculateWarmupTicks_Patch
{
    public static void Postfix(Verb_ShootCE __instance, bool ____isAiming)
    {
        // Turrets, manned ones included, keep their own aiming time.
        if (!____isAiming || __instance.CasterPawn is not Pawn pawn)
        {
            return;
        }
        if (pawn.stances?.curStance is Stance_Warmup warmup)
        {
            float factor = pawn.GetStatValue(MasteryStatDefOf.ShooterMastery_AimTime);
            warmup.ticksLeft = Mathf.Max(1, Mathf.RoundToInt(warmup.ticksLeft * factor));
        }
    }
}
