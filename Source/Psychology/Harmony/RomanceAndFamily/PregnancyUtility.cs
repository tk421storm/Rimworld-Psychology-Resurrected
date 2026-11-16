using RimWorld;
using Verse;
using HarmonyLib;

namespace Psychology.Harmony;

// Biotech: right before a pregnancy roll, the pair's approach is brought up to date (FamilyUtility.UpdatePregnancyApproach),
// so a change since the last 12-hourly pass (a new pregnancy or child, a trait, their ideology) counts straight away.
// In vanilla only the lovin' conception roll calls this (JobDriver_Lovin, and our hookups through it); other mods'
// pregnancies get it too if they use it. A pair the player has set by hand is left alone, as in the 12-hourly pass.
// With debug logging on, every roll logs the pair's approach (FamilyUtility.LogRollApproach), changed or not.
[HarmonyPatch(typeof(PregnancyUtility), nameof(PregnancyUtility.PregnancyChanceForPartners))]
public static class PregnancyUtility_PregnancyChanceForPartnersPatch
{
    [HarmonyPrefix]
    public static void RefreshApproach(Pawn woman, Pawn man)
    {
        if (!ModsConfig.BiotechActive || woman?.relations == null || man?.relations == null || woman == man)
        {
            return;
        }
        FamilyUtility.UpdatePregnancyApproach(woman, man);
        FamilyUtility.LogRollApproach(woman, man);
    }
}
