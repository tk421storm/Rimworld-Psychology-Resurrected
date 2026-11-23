// Decompiled with JetBrains decompiler
// Type: RimWorld.ThoughtUtility
// Assembly: Assembly-CSharp, Version=0.14.6054.28275, Culture=neutral, PublicKeyToken=null
// MVID: 1AEB3542-500E-442F-87BE-1A3452AE432F
// Assembly location: D:\Steam\steamapps\common\RimWorld\RimWorldWin_Data\Managed\Assembly-CSharp.dll

using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using HarmonyLib;

namespace Psychology.Harmony;

// Extra death/banishment thoughts on top of vanilla's:
//   - killing a hostile humanlike: "killed enemy" thought for the killer (the def decides who cares, e.g. Bloodlust)
//   - witnessing a death within 12 cells: Bleeding Heart thoughts (ally / non-ally), plus a 1-in-1000 daily-seeded
//     chance of becoming Desensitized for pawns without a strong trait either way
//   - Bleeding Heart thoughts for colonists dying elsewhere, innocent prisoners dying, and colonists/prisoners being
//     banished or abandoned to die
// The parameters must match vanilla's types exactly (List<ThoughtToAddToAll>, not ref List<ThoughtDef>): stricter Harmony
// builds refuse a mismatch, which aborted all of Psychology's patching on RimWorld 1.7 (GitHub issues #2, #4).
[HarmonyPatch(typeof(PawnDiedOrDownedThoughtsUtility), "AppendThoughts_ForHumanlike")]
public static class PawnDiedOrDownedThoughtUtility_AppendThoughtsPatch
{
    [HarmonyPostfix]
    public static void AppendPsychologyThoughts(Pawn victim, DamageInfo? dinfo, PawnDiedOrDownedThoughtsKind thoughtsKind, List<IndividualThoughtToAdd> outIndividualThoughts, List<ThoughtToAddToAll> outAllColonistsThoughts)
    {
        bool flag = dinfo.HasValue && dinfo.Value.Def.execution;
        bool flag2 = victim.IsPrisonerOfColony && !victim.guilt.IsGuilty && !victim.InAggroMentalState;
        bool flag3 = dinfo.HasValue && dinfo.Value.Def.ExternalViolenceFor(victim) && dinfo.Value.Instigator != null && dinfo.Value.Instigator is Pawn;
        if (flag3)
        {
            Pawn pawn = (Pawn)dinfo.Value.Instigator;
            if (!pawn.Dead && pawn.needs.mood != null && pawn.story != null && pawn != victim)
            {
                if (thoughtsKind == PawnDiedOrDownedThoughtsKind.Died && victim.HostileTo(pawn))
                {
                    if (victim.Faction != null && victim.Faction.HostileTo(pawn.Faction) && !flag2)
                    {
                        outIndividualThoughts.Add(new IndividualThoughtToAdd(ThoughtDefOfPsychology.KilledHumanlikeEnemy, pawn, victim, 1f, 1f));
                    }
                }
            }
        }
        if (thoughtsKind == PawnDiedOrDownedThoughtsKind.Died && victim.Spawned)
        {
            foreach (Pawn pawn2 in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive) {

                if (pawn2.RaceProps.Humanlike)
                {
                    if (pawn2 != victim && pawn2.needs.mood != null)
                    {
                        if (!flag && (pawn2.MentalStateDef != MentalStateDefOf.SocialFighting || ((MentalState_SocialFighting)pawn2.MentalState).otherPawn != victim))
                        {
                            if (pawn2.Position.InHorDistOf(victim.Position, 12f) && GenSight.LineOfSight(victim.Position, pawn2.Position, victim.Map, false) && pawn2.Awake() && pawn2.health.capacities.CapableOf(PawnCapacityDefOf.Sight))
                            {
                                if (pawn2.Faction == victim.Faction)
                                {
                                    outIndividualThoughts.Add(new IndividualThoughtToAdd(ThoughtDefOfPsychology.WitnessedDeathAllyBleedingHeart, pawn2, null, 1f, 1f));
                                }
                                else if (victim.Faction == null || (!victim.Faction.HostileTo(pawn2.Faction) || pawn2.story.traits.HasTrait(TraitDefOfPsychology.BleedingHeart)))
                                {
                                    outIndividualThoughts.Add(new IndividualThoughtToAdd(ThoughtDefOfPsychology.WitnessedDeathNonAllyBleedingHeart, pawn2, null, 1f, 1f));
                                }
                                if (!pawn2.story.traits.HasTrait(TraitDefOfPsychology.BleedingHeart) && !pawn2.story.traits.HasTrait(TraitDefOf.Psychopath) && !pawn2.story.traits.HasTrait(TraitDefOf.Bloodlust) && !pawn2.story.traits.HasTrait(TraitDefOfPsychology.Desensitized))
                                {
                                    if (((pawn2.GetHashCode() ^ (GenLocalDate.DayOfYear(pawn2) + GenLocalDate.Year(pawn2) + (int)(GenLocalDate.DayPercent(pawn2) * 5) * 60) * 391) % 1000) == 0)
                                    {
                                        pawn2.story.traits.GainTrait(new Trait(TraitDefOfPsychology.Desensitized));
                                        pawn2.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOfPsychology.RecentlyDesensitized, null);
                                    }
                                }
                            }
                            else if (victim.Faction == Faction.OfPlayer && victim.Faction == pawn2.Faction && victim.HostFaction != pawn2.Faction)
                            {
                                outIndividualThoughts.Add(new IndividualThoughtToAdd(ThoughtDefOfPsychology.KnowColonistDiedBleedingHeart, pawn2, null, 1f, 1f));
                            }
                            if (flag2 && pawn2.Faction == Faction.OfPlayer && !pawn2.IsPrisoner)
                            {
                                outIndividualThoughts.Add(new IndividualThoughtToAdd(ThoughtDefOfPsychology.KnowPrisonerDiedInnocentBleedingHeart, pawn2, null, 1f, 1f));
                            }
                        }
                    }
                }
            }
        }
        if (thoughtsKind == PawnDiedOrDownedThoughtsKind.Banished && victim.IsColonist)
        {
            foreach (Pawn pawn2 in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive) {
                if (pawn2.Faction == Faction.OfPlayer && pawn2.needs.mood != null)
                {
                    if (pawn2.story.traits.HasTrait(TraitDefOfPsychology.BleedingHeart))
                    {
                        outIndividualThoughts.Add(new IndividualThoughtToAdd(ThoughtDefOfPsychology.ColonistAbandonedBleedingHeart, pawn2, null, 1f, 1f));
                    }

                }
            }
        }
        if (thoughtsKind == PawnDiedOrDownedThoughtsKind.BanishedToDie)
        {
            if (victim.IsColonist)
            {
                outAllColonistsThoughts.Add(new ThoughtToAddToAll(ThoughtDefOfPsychology.ColonistAbandonedToDieBleedingHeart));
            }
            else if (victim.IsPrisonerOfColony)
            {
                outAllColonistsThoughts.Add(new ThoughtToAddToAll(ThoughtDefOfPsychology.PrisonerAbandonedToDieBleedingHeart));
            }
        }
    }
}
