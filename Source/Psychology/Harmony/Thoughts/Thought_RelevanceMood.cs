using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Psychology.Harmony;

// Mood memories about another humanlike pawn feel as much as that pawn matters: the mood effect is multiplied by
// RelevanceUtility.MoodFactor, from the current relevance, so it follows relevance as it fades (grief for a dead child
// eases as their relevance falls by 1 a day). Opinion is untouched: only mood. Scaled thoughts stay in the mood list,
// at 0 if need be, and their tooltip ends with "Adjusted by relevance: <flavor line> (<percent>)" so the player can see
// why. Thought_Memory.MoodOffset is the one every memory goes through (subclasses call it via base).
[HarmonyPatch(typeof(Thought_Memory), nameof(Thought_Memory.MoodOffset))]
public static class Thought_Memory_RelevanceMoodOffset
{
    [HarmonyPostfix]
    public static void Postfix(Thought_Memory __instance, ref float __result)
    {
        if (__result != 0f && RelevanceUtility.MoodFactor(__instance, out float factor, out _))
        {
            __result *= factor;
        }
    }
}

[HarmonyPatch(typeof(Thought), nameof(Thought.Description), MethodType.Getter)]
public static class Thought_RelevanceMoodDescription
{
    [HarmonyPostfix]
    public static void Postfix(Thought __instance, ref string __result)
    {
        if (!(__instance is Thought_Memory memory) || !RelevanceUtility.MoodFactor(memory, out float factor, out float relevance))
        {
            return;
        }
        string flavor = RelevanceUtility.FlavorKey(memory.pawn, memory.otherPawn, Mathf.RoundToInt(relevance)).Translate();
        __result += "\n\n" + "PsychologyRelevanceMoodNote".Translate(flavor.Named("FLAVOR"), factor.ToStringPercent().Named("PERCENT"));
    }
}
