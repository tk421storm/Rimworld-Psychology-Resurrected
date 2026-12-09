using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Psychology;

/// <summary>
/// Relevance: how much another pawn matters to a pawn, 0-100, built from time spent around them. Shown on the social
/// tab; read by rivals and mood memories (below). To be tuned in game.
///
///   - Holders: colonists, prisoners and slaves of the player with a psyche. Each keeps a Pawn_RelevanceTracker on
///     CompPsychology. Anyone else has no list and reads as 100 (the neutral default for calculations).
///   - Minimums (Minimum): close family (parents, children, siblings, half-siblings), lovers, fiancé(e)s and spouses
///     never read below 100, and someone holding a role (leader, moral guide, specialists...) in the pawn's own
///     ideoligion (Ideology) never below 20. The daily pass raises the stored value to the minimum, so when the
///     relationship or role ends the minimum drops to 0 but the value stays and fades by the daily decay. Not for the dead.
///   - Proximity (every long tick, 2000 ticks): one spawned holder, in turn by thing ID, looks around. Every humanlike
///     pawn within 10 cells and in line of sight gains relevance on the holder's list, and the holder gains the same on
///     theirs if they're a holder too. The gain is N/30 for N holders in the rotation: each holder comes round 30/N
///     times a day, so someone always nearby gains about +1 a day from each side (+2 in all), whatever the colony size.
///   - Daily (spread over the day by thing ID): every holder's entries fade by 1, then +5 for everyone who owns a bed
///     in the same room as one of theirs (not medical beds). Entries that reach 0 are removed.
///   - A completed date (courtship or date night, not cut short or ruined): +5 both ways (DateCompleted).
///   - Lovin' (vanilla's, which partners and hookups use, and Psychology's casual lovin'): +5 for each pawn of the
///     other, given as each one's lovin' job ends (Gain).
///   - A social fight: +5 both ways when it ends (SocialFightEnded).
///   - Entries about dead or departed pawns fade like any other. A pawn who stops being a holder keeps their list,
///     unchanged, until they're one again.
///
/// What reads it:
///   - Rivals (IsRival): opinion below -20, like vanilla, but for a holder only someone at relevance 60 or more; a
///     disliked stranger is an acquaintance. Rivals are three times as likely to come to blows (SocialFightChance), the
///     fight message says so, and winning or losing a fight against a rival gives its own mood memory.
///   - Mood memories about another humanlike pawn are scaled by the current relevance (MoodFactor; see
///     Thought_RelevanceMood), so grief for a pawn they never met is nothing and grief fades as relevance does.
/// </summary>
public static class RelevanceUtility
{
    public const float DefaultRelevance = 100f;
    public const float SightRadius = 10f;
    public const float GainPerLongTickPerHolder = 1f / 30f;
    public const float DailyDecay = 1f;
    public const float BedroomGain = 5f;
    public const float DateGain = 5f;
    public const float LovinGain = 5f;
    public const float SocialFightGain = 5f;
    public const float RoleMinimum = 20f;
    // Vanilla's rival line (SocialCardUtility shows "Rival" below -20) and the relevance a rival needs.
    public const int RivalOpinion = -20;
    public const float RivalRelevance = 60f;
    public const float RivalFightChanceFactor = 3f;

    private static readonly List<Pawn> rotation = new List<Pawn>();

    public static bool Enabled => PsychologySettings.enableRelevance;

    // False for everyone while relevance is off (setting), so nothing is tracked or shown and Relevance reads 100.
    public static bool IsHolder(Pawn pawn)
    {
        return Enabled && pawn != null && !pawn.Dead && pawn.RaceProps.Humanlike
            && (pawn.IsColonist || pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony)
            && PsycheHelper.PsychologyEnabled(pawn);
    }

    public static Pawn_RelevanceTracker TrackerOf(Pawn pawn)
    {
        return PsycheHelper.PsychologyEnabled(pawn) ? PsycheHelper.Comp(pawn).Relevance : null;
    }

    // Close family, lovers, fiancé(e)s and spouses.
    public static bool IsAlwaysRelevant(Pawn pawn, Pawn other)
    {
        Pawn_RelationsTracker relations = pawn.relations;
        if (relations == null || other.relations == null)
        {
            return false;
        }
        return relations.DirectRelationExists(PawnRelationDefOf.Lover, other)
            || relations.DirectRelationExists(PawnRelationDefOf.Fiance, other)
            || relations.DirectRelationExists(PawnRelationDefOf.Spouse, other)
            || relations.DirectRelationExists(PawnRelationDefOf.Parent, other)
            || other.relations.DirectRelationExists(PawnRelationDefOf.Parent, pawn)
            || PawnRelationDefOf.Sibling.Worker.InRelation(pawn, other)
            || PawnRelationDefOf.HalfSibling.Worker.InRelation(pawn, other);
    }

    /// <summary>How much other matters to pawn, 0-100. 100 when pawn keeps no list.</summary>
    public static float Relevance(Pawn pawn, Pawn other)
    {
        if (pawn == null || other == null || pawn == other || !IsHolder(pawn))
        {
            return DefaultRelevance;
        }
        float value = TrackerOf(pawn)?.Get(other) ?? DefaultRelevance;
        float floor = Minimum(pawn, other);
        return value < floor ? floor : value;
    }

    // The least other can read for pawn right now: 100 for close family and partners, RoleMinimum for someone holding a
    // role in pawn's ideoligion, otherwise 0. Not for the dead, who fade like anyone else. The daily pass raises the
    // stored value to this, so when the relationship or role ends the value stays and then fades day by day.
    public static float Minimum(Pawn pawn, Pawn other)
    {
        if (other.Dead)
        {
            return 0f;
        }
        if (IsAlwaysRelevant(pawn, other))
        {
            return Pawn_RelevanceTracker.Max;
        }
        return HoldsRoleFor(pawn, other) ? RoleMinimum : 0f;
    }

    // The proximity pass for the next spawned holder after lastId (by thing ID, wrapping). Returns that holder's ID.
    public static int ProximityTick(int lastId)
    {
        if (!Enabled)
        {
            return lastId;
        }
        rotation.Clear();
        foreach (Map map in Find.Maps)
        {
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (IsHolder(pawn))
                {
                    rotation.Add(pawn);
                }
            }
        }
        if (rotation.Count == 0)
        {
            return lastId;
        }
        Pawn next = null;
        Pawn first = null;
        foreach (Pawn p in rotation)
        {
            if (first == null || p.thingIDNumber < first.thingIDNumber)
            {
                first = p;
            }
            if (p.thingIDNumber > lastId && (next == null || p.thingIDNumber < next.thingIDNumber))
            {
                next = p;
            }
        }
        Pawn holder = next ?? first;
        float gain = rotation.Count * GainPerLongTickPerHolder;
        Pawn_RelevanceTracker tracker = TrackerOf(holder);
        Map holderMap = holder.Map;
        IntVec3 position = holder.Position;
        int seen = 0;
        foreach (Pawn other in holderMap.mapPawns.AllPawnsSpawned)
        {
            if (other == holder || !other.RaceProps.Humanlike || other.Dead
                || (other.Position - position).LengthHorizontalSquared > SightRadius * SightRadius
                || !GenSight.LineOfSight(position, other.Position, holderMap))
            {
                continue;
            }
            tracker.Add(other, gain);
            if (IsHolder(other))
            {
                TrackerOf(other).Add(holder, gain);
            }
            seen++;
        }
        PsychologyDebug.Log($"Relevance: {holder} saw {seen} pawn(s), +{gain:0.##} each ({rotation.Count} in rotation)");
        rotation.Clear();
        return holder.thingIDNumber;
    }

    // Hourly: the daily pass for the holders whose turn it is this hour, so each holder gets it once a day.
    public static void HourlyTick(int hourOfDay)
    {
        if (!Enabled)
        {
            return;
        }
        foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)
        {
            if (pawn.thingIDNumber % GenDate.HoursPerDay == hourOfDay && IsHolder(pawn))
            {
                DailyUpdate(pawn);
            }
        }
    }

    public static void DailyUpdate(Pawn pawn)
    {
        Pawn_RelevanceTracker tracker = TrackerOf(pawn);
        tracker.DecayAll(DailyDecay);
        foreach (Pawn roommate in Roommates(pawn))
        {
            tracker.Add(roommate, BedroomGain);
        }
        foreach (Pawn other in WithMinimum(pawn))
        {
            tracker.RaiseTo(other, Minimum(pawn, other));
        }
    }

    // Everyone who may hold a minimum for pawn: their relatives and the role holders of their ideoligion.
    private static IEnumerable<Pawn> WithMinimum(Pawn pawn)
    {
        if (pawn.relations != null)
        {
            foreach (Pawn other in pawn.relations.RelatedPawns)
            {
                yield return other;
            }
        }
        if (ModsConfig.IdeologyActive && pawn.Ideo != null)
        {
            foreach (Precept_Role role in pawn.Ideo.RolesListForReading)
            {
                foreach (Pawn other in role.ChosenPawns())
                {
                    yield return other;
                }
            }
        }
    }

    // other holds a role in pawn's ideoligion.
    public static bool HoldsRoleFor(Pawn pawn, Pawn other)
    {
        return ModsConfig.IdeologyActive && pawn.Ideo != null && other.Ideo == pawn.Ideo && pawn.Ideo.GetRole(other) != null;
    }

    // One-way gain on pawn's list, if pawn keeps one.
    public static void Gain(Pawn pawn, Pawn other, float amount)
    {
        if (other != null && IsHolder(pawn))
        {
            TrackerOf(pawn).Add(other, amount);
        }
    }

    // A date (courtship or date night) that ran its full course: +DateGain both ways, for whichever of the pair keep a
    // list. Dates cut short or ruined give nothing.
    public static void DateCompleted(Pawn initiator, Pawn recipient)
    {
        if (IsHolder(initiator))
        {
            TrackerOf(initiator).Add(recipient, DateGain);
        }
        if (IsHolder(recipient))
        {
            TrackerOf(recipient).Add(initiator, DateGain);
        }
    }

    // A social fight that ended: +SocialFightGain both ways, for whichever of the pair keep a list.
    public static void SocialFightEnded(Pawn pawn, Pawn other)
    {
        Gain(pawn, other, SocialFightGain);
        Gain(other, pawn, SocialFightGain);
    }

    /// <summary>
    /// Whether pawn sees other as a rival: opinion below RivalOpinion (vanilla's line) and, for a pawn keeping a
    /// relevance list, relevance at least RivalRelevance. Pawns without a list (and everyone while relevance is off)
    /// follow vanilla's opinion-only rule; use IsKnownRival for Psychology's rival mechanics.
    /// </summary>
    public static bool IsRival(Pawn pawn, Pawn other)
    {
        if (pawn?.relations == null || other == null || pawn == other || !pawn.RaceProps.Humanlike || !other.RaceProps.Humanlike)
        {
            return false;
        }
        if (pawn.relations.OpinionOf(other) >= RivalOpinion)
        {
            return false;
        }
        return !IsHolder(pawn) || Relevance(pawn, other) >= RivalRelevance;
    }

    // A rival by relevance: only pawns keeping a list, and only while relevance is on. Drives the fight chance and the
    // rival fight memories.
    public static bool IsKnownRival(Pawn pawn, Pawn other)
    {
        return IsHolder(pawn) && IsRival(pawn, other);
    }

    // Opinions at or past +-50 colour the flavor line; anything between reads as neutral.
    public const int StrongOpinion = 50;

    // The flavor line's key, in the pawn's own voice, by relevance bracket (0-19 ... 80-100) and, past StrongOpinion, by
    // opinion. 0-19 is "Who?" whatever the opinion.
    public static string FlavorKey(Pawn pawn, Pawn other, int relevance)
    {
        int bracket = UnityEngine.Mathf.Clamp(relevance / 20, 0, 4);
        if (bracket == 0)
        {
            return "PsychologyRelevanceFlavor0";
        }
        int opinion = pawn.relations?.OpinionOf(other) ?? 0;
        string mood = opinion >= StrongOpinion ? "Positive" : opinion <= -StrongOpinion ? "Negative" : "Neutral";
        return "PsychologyRelevanceFlavor" + bracket + mood;
    }

    /// <summary>
    /// How much of a mood memory pawn feels, 0-1, from their current relevance of the memory's other pawn:
    /// minimum + (1 - minimum) x relevance / 100, where the thought's RelevanceMoodExtension sets the minimum (0 by
    /// default; 0.5 for something the other pawn did with or to them) or exempts it. Not scaled (returns false): relevance
    /// off, no other pawn or not a humanlike one, the pawn themself, a pawn keeping no list, a thought from an ideoligion
    /// precept (about the act, not the person), an exempt thought, or a thought with no mood effect.
    /// </summary>
    public static bool MoodFactor(Thought_Memory thought, out float factor, out float relevance)
    {
        factor = 1f;
        relevance = DefaultRelevance;
        Pawn pawn = thought.pawn;
        Pawn other = thought.otherPawn;
        if (!Enabled || other == null || pawn == null || other == pawn || other.RaceProps == null || !other.RaceProps.Humanlike
            || thought.sourcePrecept != null || !IsHolder(pawn))
        {
            return false;
        }
        RelevanceMoodExtension extension = thought.def.GetModExtension<RelevanceMoodExtension>();
        if (extension != null && extension.exempt)
        {
            return false;
        }
        ThoughtStage stage = thought.CurStage;
        if (stage == null || stage.baseMoodEffect == 0f)
        {
            return false;
        }
        float minimum = extension?.minimum ?? 0f;
        relevance = Relevance(pawn, other);
        factor = minimum + (1f - minimum) * relevance / Pawn_RelevanceTracker.Max;
        return true;
    }

    // Everyone else who owns a bed in the same room as one of pawn's beds (barracks, shared bedrooms, prison cells).
    public static IEnumerable<Pawn> Roommates(Pawn pawn)
    {
        Building_Bed bed = pawn.ownership?.OwnedBed;
        if (bed == null || !bed.Spawned || bed.Medical)
        {
            yield break;
        }
        Room room = bed.GetRoom();
        if (room == null || room.PsychologicallyOutdoors)
        {
            yield break;
        }
        HashSet<Pawn> found = new HashSet<Pawn>();
        foreach (Building_Bed other in room.ContainedBeds)
        {
            if (other.Medical)
            {
                continue;
            }
            foreach (Pawn owner in other.OwnersForReading)
            {
                if (owner != pawn && found.Add(owner))
                {
                    yield return owner;
                }
            }
        }
    }
}
