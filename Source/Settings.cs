using RimWorld;
using UnityEngine;
using Verse;

namespace ShooterMastery;

public class ShooterMasterySettings : ModSettings
{
    public const float MinSpeed = 0.5f;
    public const float MaxSpeed = 2f;

    public static bool mobileReload = true;

    /// <summary>Multiplies the on-the-move reload speed that Shooting skill gives.</summary>
    public static float mobileReloadSpeed = 1f;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref mobileReload, "mobileReload", true);
        Scribe_Values.Look(ref mobileReloadSpeed, "mobileReloadSpeed", 1f);
        mobileReloadSpeed = Mathf.Clamp(mobileReloadSpeed, MinSpeed, MaxSpeed);
    }
}

public class ShooterMasteryMod : Mod
{
    public ShooterMasteryMod(ModContentPack content) : base(content)
    {
        GetSettings<ShooterMasterySettings>();
    }

    public override string SettingsCategory() => "ShooterMastery_Settings".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.CheckboxLabeled("ShooterMastery_MobileReload".Translate(), ref ShooterMasterySettings.mobileReload,
                                "ShooterMastery_MobileReloadTip".Translate());
        if (ShooterMasterySettings.mobileReload)
        {
            listing.Gap();
            float speed = listing.SliderLabeled(
                              "ShooterMastery_MobileReloadSpeed".Translate(ShooterMasterySettings.mobileReloadSpeed.ToStringPercent()),
                              ShooterMasterySettings.mobileReloadSpeed, ShooterMasterySettings.MinSpeed, ShooterMasterySettings.MaxSpeed,
                              tooltip: "ShooterMastery_MobileReloadSpeedTip".Translate());
            ShooterMasterySettings.mobileReloadSpeed = Mathf.Round(speed * 20f) / 20f;
            listing.Label("ShooterMastery_MobileReloadPreview".Translate(Slowdown(15), Slowdown(20)));
        }
        listing.End();
    }

    /// <summary>How many times longer reloading takes on the move at a Shooting level, for display.</summary>
    private static string Slowdown(int level)
    {
        var need = (SkillNeed_Direct)MasteryStatDefOf.ShooterMastery_MobileReload.skillNeedFactors[0];
        float speed = Mathf.Min(1f, need.valuesPerLevel[level] * ShooterMasterySettings.mobileReloadSpeed);
        return (1f / speed).ToString("0.0#");
    }
}

/// <summary>Applies the player's setting to the reload speed on the move, so the stat shows the real value.</summary>
public class StatPart_MobileReloadSetting : StatPart
{
    private static float Factor => ShooterMasterySettings.mobileReload ? ShooterMasterySettings.mobileReloadSpeed : 0f;

    public override void TransformValue(StatRequest req, ref float val)
    {
        val *= Factor;
    }

    public override string ExplanationPart(StatRequest req)
    {
        return Factor == 1f ? null : "ShooterMastery_FromSettings".Translate() + ": x" + Factor.ToStringPercent();
    }
}
