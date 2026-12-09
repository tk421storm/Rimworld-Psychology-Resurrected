using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Psychology.Harmony;

// The "X started a social fight with Y" message gets a sentence on how the two usually get on, from their personality
// compatibility (RomanceUtility.Compatibility, -1 to 1, 0 = a typical pair): "Normally they get along so well!" down to
// "They loathe each other." Typical pairs (-0.2 to 0.2, about 44% of pairs) get nothing, so the line stands out when it
// shows; each extreme band (beyond +/-0.5) is about 7% of pairs. Covers every social fight, since vanilla insults,
// Psychology's conversation fights and fights over caught dates all go through StartSocialFight. Skipped when either
// pawn has no psyche. A further sentence says when either sees the other as a rival (by relevance).
//
// Vanilla sends the message from inside StartSocialFight, so the prefix there notes the pair and the prefix on
// Messages.Message adds the sentence to the next message while the pair is noted; the finalizer clears it again even
// if something throws. This avoids a transpiler on StartSocialFight.
[HarmonyPatch(typeof(Pawn_InteractionsTracker), nameof(Pawn_InteractionsTracker.StartSocialFight))]
public static class SocialFightMessage_StartSocialFight
{
    private static readonly AccessTools.FieldRef<Pawn_InteractionsTracker, Pawn> PawnField =
        AccessTools.FieldRefAccess<Pawn_InteractionsTracker, Pawn>("pawn");

    internal static Pawn fighter;
    internal static Pawn opponent;

    [HarmonyPrefix]
    public static void NotePair(Pawn_InteractionsTracker __instance, Pawn otherPawn)
    {
        fighter = PawnField(__instance);
        opponent = otherPawn;
    }

    [HarmonyFinalizer]
    public static Exception ClearPair(Exception __exception)
    {
        fighter = null;
        opponent = null;
        return __exception;
    }

    // The key for how well the pair usually gets on, or null for a typical pair.
    public static string CompatibilityKey(Pawn pawn, Pawn other)
    {
        if (!PsycheHelper.PsychologyEnabled(pawn) || !PsycheHelper.PsychologyEnabled(other))
        {
            return null;
        }
        float compatibility = RomanceUtility.Compatibility(pawn, other);
        if (compatibility >= 0.5f)
        {
            return "SocialFightCompatVeryHigh";
        }
        if (compatibility >= 0.2f)
        {
            return "SocialFightCompatHigh";
        }
        if (compatibility <= -0.5f)
        {
            return "SocialFightCompatVeryLow";
        }
        if (compatibility <= -0.2f)
        {
            return "SocialFightCompatLow";
        }
        return null;
    }
}

// The overload StartSocialFight uses: Message(string, LookTargets, MessageTypeDef, bool historical = true).
[HarmonyPatch(typeof(Messages), nameof(Messages.Message), new Type[] { typeof(string), typeof(LookTargets), typeof(MessageTypeDef), typeof(bool) })]
public static class SocialFightMessage_Message
{
    [HarmonyPrefix]
    public static void AddCompatibility(ref string text)
    {
        Pawn pawn = SocialFightMessage_StartSocialFight.fighter;
        Pawn other = SocialFightMessage_StartSocialFight.opponent;
        if (pawn == null || other == null)
        {
            return;
        }
        // Only the first message while the pair is noted.
        SocialFightMessage_StartSocialFight.fighter = null;
        SocialFightMessage_StartSocialFight.opponent = null;
        string key = SocialFightMessage_StartSocialFight.CompatibilityKey(pawn, other);
        if (key != null)
        {
            text = key.Translate(text.Named("MESSAGE"), pawn.Named("PAWN1"), other.Named("PAWN2"));
        }
        // Then the rivalry (RelevanceUtility.IsKnownRival): mutual, or who sees whom as a rival.
        bool pawnRival = RelevanceUtility.IsKnownRival(pawn, other);
        bool otherRival = RelevanceUtility.IsKnownRival(other, pawn);
        if (pawnRival && otherRival)
        {
            text = "SocialFightRivalsMutual".Translate(text.Named("MESSAGE"), pawn.Named("PAWN1"), other.Named("PAWN2"));
        }
        else if (pawnRival || otherRival)
        {
            Pawn seer = pawnRival ? pawn : other;
            Pawn seen = pawnRival ? other : pawn;
            text = "SocialFightRivalOneSided".Translate(text.Named("MESSAGE"), seer.Named("PAWN1"), seen.Named("PAWN2"));
        }
    }
}

// Rivals (RelevanceUtility.IsKnownRival, either way) are RivalFightChanceFactor (x3) as likely to start a social fight
// from an interaction that can start one (insults, slights, Psychology's conversations), on top of vanilla's opinion
// factor. Nothing while relevance is off.
[HarmonyPatch(typeof(Pawn_InteractionsTracker), nameof(Pawn_InteractionsTracker.SocialFightChance))]
public static class SocialFightChance_Rivals
{
    private static readonly AccessTools.FieldRef<Pawn_InteractionsTracker, Pawn> PawnField =
        AccessTools.FieldRefAccess<Pawn_InteractionsTracker, Pawn>("pawn");

    [HarmonyPostfix]
    public static void Postfix(Pawn_InteractionsTracker __instance, Pawn initiator, ref float __result)
    {
        if (__result <= 0f || initiator == null)
        {
            return;
        }
        Pawn pawn = PawnField(__instance);
        if (RelevanceUtility.IsKnownRival(pawn, initiator) || RelevanceUtility.IsKnownRival(initiator, pawn))
        {
            __result = UnityEngine.Mathf.Clamp01(__result * RelevanceUtility.RivalFightChanceFactor);
        }
    }
}
