using RimWorld;
using Verse;
using HarmonyLib;

namespace Psychology.Harmony;

// Biotech: right before a pregnancy roll, the pair's approach is brought up to date (FamilyUtility.UpdatePregnancyApproach),
// so a change since the last 12-hourly pass (a new pregnancy or child, a trait, their ideology) counts straight away.
// In vanilla only the lovin' conception roll calls this (JobDriver_Lovin, and our hookups through it); other mods'
// pregnancies get it too if they use it. A pair the player has set by hand is left alone, as in the 12-hourly pass.
// With debug logging on, every roll logs the pair's approach (FamilyUtility.LogRollApproach), changed or not.
// The pair is also noted for the "children" precept, so a pregnancy that follows in the same tick counts as their
// conception (ChildrenPrecept.Notify_Roll / Notify_PregnancyAdded).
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
        ChildrenPrecept.Notify_Roll(woman, man);
    }
}

// A pregnancy added right after a roll is a conception: the "children" precept's events and thoughts.
[HarmonyPatch(typeof(Hediff_Pregnant), nameof(Hediff_Pregnant.PostAdd))]
public static class Hediff_Pregnant_PostAddPatch
{
    [HarmonyPostfix]
    public static void Conceived(Hediff_Pregnant __instance)
    {
        ChildrenPrecept.Notify_PregnancyAdded(__instance.pawn, __instance.Father);
    }
}

// A newborn inherits their parents' personality (PersonalityInheritance), and a progenitor's living child is
// celebrated by their fellow members (the "progenitor only" precept).
[HarmonyPatch(typeof(PregnancyUtility), nameof(PregnancyUtility.ApplyBirthOutcome))]
public static class PregnancyUtility_ApplyBirthOutcomePatch
{
    [HarmonyPostfix]
    public static void ProgenitorChild(Thing __result, Pawn geneticMother, Thing birtherThing, Pawn father)
    {
        PersonalityInheritance.OnBorn(__result as Pawn, geneticMother, father);
        ChildrenPrecept.OnBorn(__result as Pawn, geneticMother, birtherThing as Pawn, father);
    }
}

// The progenitor role leaves with the "progenitor only" precept that added it.
[HarmonyPatch(typeof(Ideo), nameof(Ideo.RemovePrecept))]
public static class Ideo_RemovePreceptPatch
{
    [HarmonyPostfix]
    public static void RemoveProgenitorRole(Ideo __instance, Precept precept)
    {
        ChildrenPrecept.Notify_PreceptRemoved(__instance, precept);
    }
}
