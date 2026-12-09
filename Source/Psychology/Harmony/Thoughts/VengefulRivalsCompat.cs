using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Psychology.Harmony;

// Vanilla Traits Expanded's Vengeful trait, with rivals by relevance (RelevanceUtility.IsRival). Both patches only
// apply when Vanilla Traits Expanded is loaded.
//   - "My rivals are alive" (-20 while a rival lives in the player faction) counts only rivals as Psychology defines
//     them: someone they dislike and know (relevance 60+), not anyone below -20 opinion, such as a newcomer.
//   - "My rival X died" / "my rival X lost" (vanilla, +10 for anyone) is doubled for Vengeful pawns. Vanilla Traits
//     Expanded doubles "killed my rival" instead, which only changes opinion, so its doubling never showed.
[HarmonyPatch]
public static class VengefulRivalsCompat_RivalsAreAlive
{
    private static MethodBase target;

    [HarmonyPrepare]
    public static bool Prepare()
    {
        target = AccessTools.Method(AccessTools.TypeByName("VanillaTraitsExpanded.ThoughtWorker_MyRivalsAreAlive"), "RivalsAreAlive", new[] { typeof(Pawn) });
        return target != null;
    }

    [HarmonyTargetMethod]
    public static MethodBase TargetMethod() => target;

    [HarmonyPrefix]
    public static bool Prefix(Pawn p, ref bool __result)
    {
        if (!RelevanceUtility.Enabled)
        {
            return true;
        }
        __result = false;
        foreach (Pawn other in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction)
        {
            if (other.RaceProps.IsFlesh && !other.Dead && !other.Destroyed && RelevanceUtility.IsRival(p, other))
            {
                __result = true;
                break;
            }
        }
        return false;
    }
}

[HarmonyPatch(typeof(Thought_Memory), nameof(Thought_Memory.MoodOffset))]
public static class VengefulRivalsCompat_RivalDied
{
    private static TraitDef vengeful;

    [HarmonyPrepare]
    public static bool Prepare()
    {
        return AccessTools.TypeByName("VanillaTraitsExpanded.ThoughtWorker_MyRivalsAreAlive") != null;
    }

    [HarmonyPostfix]
    public static void Postfix(Thought_Memory __instance, ref float __result)
    {
        if (__result == 0f || (__instance.def != ThoughtDefOf.PawnWithBadOpinionDied && __instance.def != ThoughtDefOf.PawnWithBadOpinionLost))
        {
            return;
        }
        vengeful ??= DefDatabase<TraitDef>.GetNamedSilentFail("VTE_Vengeful");
        if (vengeful != null && __instance.pawn?.story?.traits?.HasTrait(vengeful) == true)
        {
            __result *= 2f;
        }
    }
}
