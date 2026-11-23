using HarmonyLib;
using RimWorld;
using Verse;

namespace Psychology;

// XML entry in PersonalityNodeDef.geneModifiers: like traitModifiers, a gene that pulls the node's rating toward 1
// (positive modifier) or 0 (negative), in (-1, 1); see Pawn_PsycheTracker.AdjustForCircumstance. Only active genes
// count (not ones overridden by another gene). List entries for Biotech or modded genes use MayRequire, so they're
// skipped without the mod.
public class PersonalityNodeGeneModifier
{
  public GeneDef gene;
  public float modifier;
}

// A pawn's genes changed (a xenogerm, an implanted gene, a gene removed): recompute their adjusted ratings now rather
// than on the next periodic recompute. Genes are read during that recompute, so nothing else runs per tick.
[HarmonyPatch(typeof(Pawn_GeneTracker), "Notify_GenesChanged")]
public static class Pawn_GeneTracker_NotifyGenesChangedPatch
{
  [HarmonyPostfix]
  public static void RecomputePsyche(Pawn_GeneTracker __instance)
  {
    Pawn pawn = __instance.pawn;
    if (pawn != null && PsycheHelper.PsychologyEnabled(pawn))
    {
      PsycheHelper.Comp(pawn).Psyche.AdjustedRatingTicker = -1;
    }
  }
}
