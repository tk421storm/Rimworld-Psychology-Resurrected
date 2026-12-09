using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Reflection.Emit;
using RimWorld;
using Verse;
using Verse.AI;
using HarmonyLib;

namespace Psychology.Harmony;

// After a social fight, once per fight (vanilla runs PostEnd for each fighter, a tick or so apart; the pair is noted so
// the second is skipped), unless either died:
//   - whoever ended noticeably healthier (5%+ more summary health) won. If the winner sees the loser as a rival
//     (RelevanceUtility.IsKnownRival) they get "beat up my rival" (RivalBeatUp), otherwise "won a social fight"; if the
//     loser sees the winner as a rival they get "got beaten up by my rival" (RivalBeatMe). A draw gives nothing.
//   - relevance +5 both ways (RelevanceUtility.SocialFightEnded), after the rival check.
// The transpiler also replaces the 0.5 constant in vanilla PostEnd (the 50/50 roll between a cathartic and an angering
// fight) with 1 - Aggressive, so the outcome depends on temperament.
[HarmonyPatch(typeof(MentalState_SocialFighting), nameof(MentalState_SocialFighting.PostEnd))]
public static class MentalState_SocialFighting_PostEndPatches
{
    private const float WinMargin = 0.05f;
    private const int SamePairTicks = 60;

    private static int lastLowId = -1;
    private static int lastHighId = -1;
    private static int lastTick = -1;

    [HarmonyPostfix]
    public static void WhoWon(MentalState_SocialFighting __instance, Pawn ___pawn, Pawn ___otherPawn)
    {
        if (___pawn == null || ___otherPawn == null || ___pawn.Dead || ___otherPawn.Dead)
        {
            return;
        }
        int low = System.Math.Min(___pawn.thingIDNumber, ___otherPawn.thingIDNumber);
        int high = System.Math.Max(___pawn.thingIDNumber, ___otherPawn.thingIDNumber);
        int now = Find.TickManager.TicksGame;
        if (low == lastLowId && high == lastHighId && now - lastTick <= SamePairTicks)
        {
            return;
        }
        lastLowId = low;
        lastHighId = high;
        lastTick = now;

        float damage = ___pawn.health.summaryHealth.SummaryHealthPercent - ___otherPawn.health.summaryHealth.SummaryHealthPercent;
        if (damage > WinMargin)
        {
            FightOutcome(___pawn, ___otherPawn);
        }
        else if (damage < -WinMargin)
        {
            FightOutcome(___otherPawn, ___pawn);
        }
        RelevanceUtility.SocialFightEnded(___pawn, ___otherPawn);
    }

    private static void FightOutcome(Pawn winner, Pawn loser)
    {
        MemoryThoughtHandler winnerMemories = winner.needs?.mood?.thoughts?.memories;
        if (winnerMemories != null)
        {
            bool rival = RelevanceUtility.IsKnownRival(winner, loser);
            winnerMemories.TryGainMemory(rival ? ThoughtDefOfPsychology.RivalBeatUp : ThoughtDefOfPsychology.WonFight, loser);
            PsychologyDebug.Log($"Social fight: {winner} beat {loser}{(rival ? " (their rival)" : "")}");
        }
        MemoryThoughtHandler loserMemories = loser.needs?.mood?.thoughts?.memories;
        if (loserMemories != null && RelevanceUtility.IsKnownRival(loser, winner))
        {
            loserMemories.TryGainMemory(ThoughtDefOfPsychology.RivalBeatMe, winner);
        }
    }

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> AddPersonalityHook(IEnumerable<CodeInstruction> instrs)
    {
        float num;
        bool success = false;
        foreach (CodeInstruction itr in instrs)
        {
            if (itr.opcode == OpCodes.Ldc_R4 && float.TryParse("" + itr.operand, out num) && num == 0.5f)
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(MentalState_SocialFighting), "pawn"));
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MentalState_SocialFighting_PostEndPatches), nameof(MentalState_SocialFighting_PostEndPatches.PersonalityChance), new Type[] { typeof(Pawn) }));
                success = true;
            }
            else
            {
                yield return itr;
            }
        }
        if (success != true)
        {
            Log.Error("Psychology: patch of MentalState_SocialFighting.PostEnd failed");
        }
    }

    public static float PersonalityChance(Pawn pawn)
    {
        if (PsycheHelper.PsychologyEnabled(pawn))
        {
            return 1f - PsycheHelper.Comp(pawn).Psyche.GetPersonalityRating(PersonalityNodeDefOf.Aggressive);
        }
        return 0.5f;
    }
}
