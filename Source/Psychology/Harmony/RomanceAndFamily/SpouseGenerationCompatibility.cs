using HarmonyLib;
using RimWorld;
using Verse;

namespace Psychology.Harmony;

// Pawns generated already married get personalities that fit: at least MinCompatibility each way (RomanceUtility.
// Compatibility, -1 to 1, 0 = a typical pair). The newly generated pawn's raw ratings are re-rolled with a new seed
// (Pawn_PsycheTracker.RandomizeRatings), up to MaxAttempts times; the best roll is kept if none gets there. The seeds
// are fixed (1, 2, 3...), so the same pawn in the same world always ends up the same. The existing partner, who may be
// a colonist the player already knows, is never changed. Vanilla makes spouses at generation in two places:
//   - PawnRelationWorker_Spouse.CreateRelation: the generated pawn is the spouse of an existing pawn.
//   - PawnRelationWorker_Sibling.CreateRelation: the generated pawn's missing parents are generated and (85%, not gay)
//     married to each other. The newly generated parent is re-rolled (the mother if both are new).
public static class SpouseGenerationCompatibility
{
    public const float MinCompatibility = 0.2f;
    public const int MaxAttempts = 100;

    public static float MutualCompatibility(Pawn a, Pawn b)
    {
        float ab = RomanceUtility.Compatibility(a, b);
        float ba = RomanceUtility.Compatibility(b, a);
        return ab < ba ? ab : ba;
    }

    public static void EnsureCompatible(Pawn reroll, Pawn partner)
    {
        if (reroll == null || partner == null || !PsycheHelper.PsychologyEnabled(reroll) || !PsycheHelper.PsychologyEnabled(partner))
        {
            return;
        }
        Pawn_PsycheTracker psyche = PsycheHelper.Comp(reroll).Psyche;
        float compatibility = MutualCompatibility(reroll, partner);
        if (compatibility >= MinCompatibility)
        {
            return;
        }
        float start = compatibility;
        int bestSeed = 0;
        float best = compatibility;
        int attempt = 1;
        for (; attempt <= MaxAttempts; attempt++)
        {
            psyche.RandomizeRatings(attempt);
            compatibility = MutualCompatibility(reroll, partner);
            if (compatibility >= MinCompatibility)
            {
                break;
            }
            if (compatibility > best)
            {
                best = compatibility;
                bestSeed = attempt;
            }
        }
        if (attempt > MaxAttempts)
        {
            psyche.RandomizeRatings(bestSeed);
            compatibility = best;
        }
        PsychologyDebug.Log($"Generated spouses {reroll} and {partner}: compatibility {start:0.00} -> {compatibility:0.00} after {(attempt > MaxAttempts ? MaxAttempts : attempt)} re-roll(s) of {reroll}");
    }
}

[HarmonyPatch(typeof(PawnRelationWorker_Spouse), nameof(PawnRelationWorker_Spouse.CreateRelation))]
public static class PawnRelationWorker_Spouse_CompatibilityPatch
{
    [HarmonyPostfix]
    public static void Postfix(Pawn generated, Pawn other)
    {
        SpouseGenerationCompatibility.EnsureCompatible(generated, other);
    }
}

[HarmonyPatch(typeof(PawnRelationWorker_Sibling), nameof(PawnRelationWorker_Sibling.CreateRelation))]
public static class PawnRelationWorker_Sibling_CompatibilityPatch
{
    // Which of other's parents existed before: bit 1 mother, bit 2 father.
    [HarmonyPrefix]
    public static void Prefix(Pawn other, out int __state)
    {
        __state = (other.GetMother() != null ? 1 : 0) | (other.GetFather() != null ? 2 : 0);
    }

    [HarmonyPostfix]
    public static void Postfix(Pawn other, int __state)
    {
        if (__state == 3)
        {
            return;
        }
        Pawn mother = other.GetMother();
        Pawn father = other.GetFather();
        if (mother == null || father == null || !father.relations.DirectRelationExists(PawnRelationDefOf.Spouse, mother))
        {
            return;
        }
        if ((__state & 1) == 0)
        {
            SpouseGenerationCompatibility.EnsureCompatible(mother, father);
        }
        else
        {
            SpouseGenerationCompatibility.EnsureCompatible(father, mother);
        }
    }
}
