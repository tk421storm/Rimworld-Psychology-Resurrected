using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Psychology;

/// <summary>
/// The "kin unions" issue (Ideology): what members think of romance and marriage between blood relatives. From strictest:
///   - Abhorrent: no romance, dates, hookups or proposals with any blood relative; members think much less of a pawn whose
///     lover is a relative (vanilla's "incestuous" opinion doubled, at least -20 even for distant kin) and are unsettled
///     while such a couple lives among them (-3 mood).
///   - Close kin forbidden: no romance or proposals with close kin (Tier.Close); everything else as vanilla.
///   - Distant kin accepted: close kin still forbidden; other relatives count as unrelated: no vanilla romance penalty
///     (x0.25 / x0.5) and no "incestuous" opinion of such couples.
///   - Distant kin approved: as accepted, and members are drawn to those relatives (x1.5 over a stranger) and glad of such
///     couples among them (+2 mood).
///   - Close kin approved (roleplay, never generated): no relative is off limits; any relative x1.5; no "incestuous"
///     opinion; +2 mood for any kin couple.
///   - Close kin only (roleplay, never generated): romance and marriage only with close kin (x1.5); everyone else,
///     including more distant relatives, is off limits; +2 mood for close-kin couples.
/// Each pawn follows their own ideoligion: an initiator's side of a romance attempt reads the initiator's precept, the
/// recipient's side the recipient's. Age rules (SpeciesHelper.RomanceEnabled and the romance age settings) are untouched.
/// Without the precept (no Ideology, or an ideoligion made before this existed) vanilla rules apply. Couples who already
/// exist are never split up.
///
/// One postfix on Pawn_RelationsTracker.SecondaryRomanceChanceFactor covers every romance path (vanilla and Psychology's
/// romance attempts, date asks, hookups, date moments all read it); proposals are gated separately; the opinion side is a
/// postfix on LovePartnerRelationUtility.IncestOpinionOffsetFor, which vanilla's "incestuous" thought reads.
/// </summary>
public static class KinUnionPrecept
{
  public enum Rule { None, Abhorrent, CloseForbidden, DistantAccepted, DistantApproved, CloseApproved, CloseOnly }

  // Close: parents, children, (half-)siblings and direct ancestors/descendants.
  // Near: uncles/aunts, nephews/nieces, cousins (vanilla romance x0.25). Distant: the rest (x0.5) and kin.
  public enum Tier { None, Distant, Near, Close }

  // Romance factor toward an approved relative, compared with a stranger.
  public const float ApprovedFactor = 1.5f;

  private static readonly HashSet<string> Lineal = new HashSet<string> { "Grandparent", "Grandchild", "GreatGrandparent", "GreatGrandchild" };

  public static Rule RuleFor(Ideo ideo)
  {
    if (ideo == null || !ModsConfig.IdeologyActive || PreceptDefOfPsychology.Psychology_KinUnions_CloseForbidden == null)
    {
      return Rule.None;
    }
    List<Precept> precepts = ideo.PreceptsListForReading;
    for (int i = 0; i < precepts.Count; i++)
    {
      PreceptDef def = precepts[i].def;
      if (def.issue == null || def.issue != PreceptDefOfPsychology.Psychology_KinUnions_CloseForbidden.issue)
      {
        continue;
      }
      if (def == PreceptDefOfPsychology.Psychology_KinUnions_Abhorrent) return Rule.Abhorrent;
      if (def == PreceptDefOfPsychology.Psychology_KinUnions_CloseForbidden) return Rule.CloseForbidden;
      if (def == PreceptDefOfPsychology.Psychology_KinUnions_DistantAccepted) return Rule.DistantAccepted;
      if (def == PreceptDefOfPsychology.Psychology_KinUnions_DistantApproved) return Rule.DistantApproved;
      if (def == PreceptDefOfPsychology.Psychology_KinUnions_CloseApproved) return Rule.CloseApproved;
      if (def == PreceptDefOfPsychology.Psychology_KinUnions_CloseOnly) return Rule.CloseOnly;
    }
    return Rule.None;
  }

  public static Tier TierOf(PawnRelationDef rel)
  {
    if (!rel.familyByBloodRelation)
    {
      return Tier.None;
    }
    if (rel.romanceChanceFactor <= 0.1f || Lineal.Contains(rel.defName))
    {
      return Tier.Close;
    }
    return rel.romanceChanceFactor <= 0.3f ? Tier.Near : Tier.Distant;
  }

  // The closest blood tie between a and b.
  public static Tier TierBetween(Pawn a, Pawn b)
  {
    Tier tier = Tier.None;
    if (a?.relations == null || b == null)
    {
      return tier;
    }
    foreach (PawnRelationDef rel in a.GetRelations(b))
    {
      Tier t = TierOf(rel);
      if (t > tier)
      {
        tier = t;
      }
    }
    return tier;
  }

  // True if a member under rule may not court or marry someone at tier (Tier.None: not related).
  public static bool Forbids(Rule rule, Tier tier)
  {
    switch (rule)
    {
      case Rule.Abhorrent:
        return tier != Tier.None;
      case Rule.CloseForbidden:
      case Rule.DistantAccepted:
      case Rule.DistantApproved:
        return tier == Tier.Close;
      case Rule.CloseOnly:
        return tier != Tier.Close;
      default:
        return false;
    }
  }

  // Relatives at tier count as unrelated (no vanilla romance penalty).
  public static bool Accepts(Rule rule, Tier tier)
  {
    if (tier == Tier.None || Forbids(rule, tier))
    {
      return false;
    }
    return rule == Rule.DistantAccepted || Approves(rule, tier);
  }

  // Members are drawn to relatives at tier and glad of such couples.
  public static bool Approves(Rule rule, Tier tier)
  {
    if (tier == Tier.None)
    {
      return false;
    }
    switch (rule)
    {
      case Rule.DistantApproved:
        return tier != Tier.Close;
      case Rule.CloseApproved:
        return true;
      case Rule.CloseOnly:
        return tier == Tier.Close;
      default:
        return false;
    }
  }

  // True if pawn's ideoligion rules out romance or marriage with other.
  public static bool ForbidsUnion(Pawn pawn, Pawn other)
  {
    Rule rule = RuleFor(pawn?.Ideo);
    return rule != Rule.None && Forbids(rule, TierBetween(pawn, other));
  }

  // Player-faction kin couples (each pawn with a living lover, fiancé(e) or spouse who is a blood relative, and the
  // closest tie), recomputed at most every 250 ticks; read by the community thoughts.
  private static readonly List<Pawn> unionPawns = new List<Pawn>();
  private static readonly List<Pawn> unionPartners = new List<Pawn>();
  private static readonly List<Tier> unionTiers = new List<Tier>();
  private static int unionTick = -99999;

  private static void RefreshUnions()
  {
    int now = Find.TickManager.TicksGame;
    if (now - unionTick < 250 && now >= unionTick)
    {
      return;
    }
    unionTick = now;
    unionPawns.Clear();
    unionPartners.Clear();
    unionTiers.Clear();
    foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction)
    {
      if (!pawn.RaceProps.Humanlike || pawn.relations == null)
      {
        continue;
      }
      List<DirectPawnRelation> rels = pawn.relations.DirectRelations;
      for (int i = 0; i < rels.Count; i++)
      {
        if (!LovePartnerRelationUtility.IsLovePartnerRelation(rels[i].def) || rels[i].otherPawn.Dead)
        {
          continue;
        }
        Tier tier = TierBetween(pawn, rels[i].otherPawn);
        if (tier != Tier.None)
        {
          unionPawns.Add(pawn);
          unionPartners.Add(rels[i].otherPawn);
          unionTiers.Add(tier);
        }
      }
    }
  }

  // True if a kin couple that p isn't part of lives among the player's pawns, and approved (by p's rule) or not.
  public static bool KinUnionAmongUs(Pawn p, Rule rule, bool approved)
  {
    RefreshUnions();
    for (int i = 0; i < unionPawns.Count; i++)
    {
      if (unionPawns[i] == p || unionPartners[i] == p)
      {
        continue;
      }
      if (approved ? Approves(rule, unionTiers[i]) : rule == Rule.Abhorrent)
      {
        return true;
      }
    }
    return false;
  }
}

// Romance factor: 0 for a forbidden pair (for "close kin only", anyone who isn't close kin); accepted relatives lose
// vanilla's relation penalty; approved relatives are x1.5 a stranger.
[HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.SecondaryRomanceChanceFactor))]
public static class Pawn_RelationsTracker_SecondaryRomanceChanceFactor_KinPatch
{
  [HarmonyPostfix]
  [HarmonyPriority(Priority.Last)]
  public static void KinUnions(Pawn ___pawn, Pawn otherPawn, ref float __result)
  {
    if (__result <= 0f || otherPawn == null)
    {
      return;
    }
    KinUnionPrecept.Rule rule = KinUnionPrecept.RuleFor(___pawn.Ideo);
    if (rule == KinUnionPrecept.Rule.None)
    {
      return;
    }
    KinUnionPrecept.Tier tier = KinUnionPrecept.Tier.None;
    float bloodFactor = 1f;
    foreach (PawnRelationDef rel in ___pawn.GetRelations(otherPawn))
    {
      KinUnionPrecept.Tier t = KinUnionPrecept.TierOf(rel);
      if (t == KinUnionPrecept.Tier.None)
      {
        continue;
      }
      if (t > tier)
      {
        tier = t;
      }
      if (rel.romanceChanceFactor > 0f)
      {
        bloodFactor *= rel.romanceChanceFactor;
      }
    }
    if (KinUnionPrecept.Forbids(rule, tier))
    {
      __result = 0f;
      return;
    }
    if (KinUnionPrecept.Accepts(rule, tier))
    {
      __result /= bloodFactor;
    }
    if (KinUnionPrecept.Approves(rule, tier))
    {
      __result *= KinUnionPrecept.ApprovedFactor;
    }
  }
}

// Marriage proposals: neither proposed nor accepted where the pawn's ideoligion forbids the union (an existing couple
// stays together, but won't marry).
[HarmonyPatch(typeof(InteractionWorker_MarriageProposal), nameof(InteractionWorker_MarriageProposal.RandomSelectionWeight))]
public static class InteractionWorker_MarriageProposal_RandomSelectionWeight_KinPatch
{
  [HarmonyPostfix]
  [HarmonyPriority(Priority.Last)]
  public static void KinUnions(Pawn initiator, Pawn recipient, ref float __result)
  {
    if (__result > 0f && KinUnionPrecept.ForbidsUnion(initiator, recipient))
    {
      __result = 0f;
    }
  }
}

[HarmonyPatch(typeof(InteractionWorker_MarriageProposal), nameof(InteractionWorker_MarriageProposal.AcceptanceChance))]
public static class InteractionWorker_MarriageProposal_AcceptanceChance_KinPatch
{
  [HarmonyPostfix]
  [HarmonyPriority(Priority.Last)]
  public static void KinUnions(Pawn initiator, Pawn recipient, ref float __result)
  {
    if (__result > 0f && KinUnionPrecept.ForbidsUnion(recipient, initiator))
    {
      __result = 0f;
    }
  }
}

// "Incestuous" (vanilla's opinion of a pawn whose love partner is a relative), as seen by the viewer's ideoligion:
// abhorrent doubles it and extends it to every relative (at least -20); the other precepts drop it for relatives they
// accept or approve of; close kin forbidden is vanilla.
[HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.IncestOpinionOffsetFor))]
public static class LovePartnerRelationUtility_IncestOpinionOffsetFor_KinPatch
{
  public const float AbhorrentMinimum = -20f;

  [HarmonyPostfix]
  public static void KinUnions(Pawn other, Pawn pawn, ref float __result)
  {
    KinUnionPrecept.Rule rule = KinUnionPrecept.RuleFor(pawn?.Ideo);
    if (rule == KinUnionPrecept.Rule.None || rule == KinUnionPrecept.Rule.CloseForbidden)
    {
      return;
    }
    float offset = 0f;
    List<DirectPawnRelation> rels = other.relations.DirectRelations;
    for (int i = 0; i < rels.Count; i++)
    {
      if (!LovePartnerRelationUtility.IsLovePartnerRelation(rels[i].def) || rels[i].otherPawn == pawn || rels[i].otherPawn.Dead)
      {
        continue;
      }
      foreach (PawnRelationDef rel in other.GetRelations(rels[i].otherPawn))
      {
        KinUnionPrecept.Tier tier = KinUnionPrecept.TierOf(rel);
        if (tier == KinUnionPrecept.Tier.None)
        {
          continue;
        }
        float o = rel.incestOpinionOffset;
        if (rule == KinUnionPrecept.Rule.Abhorrent)
        {
          o = Mathf.Min(2f * o, AbhorrentMinimum);
        }
        else if (KinUnionPrecept.Accepts(rule, tier))
        {
          o = 0f;
        }
        offset = Mathf.Min(offset, o);
      }
    }
    __result = offset;
  }
}

// Abhorrent: "kin union among us" (-3) while another player pawn is in a love relationship with a relative.
public class ThoughtWorker_Precept_KinUnionAmongUs : ThoughtWorker_Precept
{
  protected override ThoughtState ShouldHaveThought(Pawn p)
  {
    if (p.Faction == null || !p.Faction.IsPlayer)
    {
      return ThoughtState.Inactive;
    }
    return KinUnionPrecept.KinUnionAmongUs(p, KinUnionPrecept.RuleFor(p.Ideo), approved: false);
  }
}

// Approving precepts: "kin union among us" (+2) while another player pawn is with a relative the precept approves of.
public class ThoughtWorker_Precept_KinUnionAmongUsApproved : ThoughtWorker_Precept
{
  protected override ThoughtState ShouldHaveThought(Pawn p)
  {
    if (p.Faction == null || !p.Faction.IsPlayer)
    {
      return ThoughtState.Inactive;
    }
    return KinUnionPrecept.KinUnionAmongUs(p, KinUnionPrecept.RuleFor(p.Ideo), approved: true);
  }
}
