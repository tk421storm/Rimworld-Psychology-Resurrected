using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Psychology.Harmony;

// Relevance after vanilla lovin' (partners, and hookups, which use it): +5 for the pawn of their partner. Each of the
// pair runs their own JobDriver_Lovin, and vanilla's end-of-lovin' finish action (the one giving "got some lovin'")
// calls GenerateRandomMinTicksToNextLovin(pawn) once for that pawn, so this runs once per pawn per lovin'.
[HarmonyPatch(typeof(JobDriver_Lovin), "GenerateRandomMinTicksToNextLovin")]
public static class JobDriver_Lovin_Relevance
{
    [HarmonyPostfix]
    public static void Postfix(JobDriver_Lovin __instance, Pawn pawn)
    {
        RelevanceUtility.Gain(pawn, __instance.job?.GetTarget(TargetIndex.A).Pawn, RelevanceUtility.LovinGain);
    }
}
