using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Psychology;

/// <summary>
/// Relevance: how much another pawn matters to a pawn, 0-100, built from time spent around them. Only tracked for now
/// (shown on the social tab); nothing reads it yet. To be tuned in game.
///
///   - Holders: colonists, prisoners and slaves of the player with a psyche. Each keeps a Pawn_RelevanceTracker on
///     CompPsychology. Anyone else has no list and reads as 100 (the neutral default for calculations).
///   - Close family (parents, children, siblings, half-siblings), lovers, fiancé(e)s and spouses are always 100.
///   - Proximity (every long tick, 2000 ticks): one spawned holder, in turn by thing ID, looks around. Every humanlike
///     pawn within 10 cells and in line of sight gains relevance on the holder's list, and the holder gains the same on
///     theirs if they're a holder too. The gain is N/30 for N holders in the rotation: each holder comes round 30/N
///     times a day, so someone always nearby gains about +1 a day from each side (+2 in all), whatever the colony size.
///   - Daily (spread over the day by thing ID): every holder's entries fade by 1, then +5 for everyone who owns a bed
///     in the same room as one of theirs (not medical beds). Entries that reach 0 are removed.
///   - Entries about dead or departed pawns fade like any other. A pawn who stops being a holder keeps their list,
///     unchanged, until they're one again.
/// </summary>
public static class RelevanceUtility
{
    public const float DefaultRelevance = 100f;
    public const float SightRadius = 10f;
    public const float GainPerLongTickPerHolder = 1f / 30f;
    public const float DailyDecay = 1f;
    public const float BedroomGain = 5f;

    private static readonly List<Pawn> rotation = new List<Pawn>();

    public static bool IsHolder(Pawn pawn)
    {
        return pawn != null && !pawn.Dead && pawn.RaceProps.Humanlike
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
        if (IsAlwaysRelevant(pawn, other))
        {
            return Pawn_RelevanceTracker.Max;
        }
        return TrackerOf(pawn)?.Get(other) ?? DefaultRelevance;
    }

    // The proximity pass for the next spawned holder after lastId (by thing ID, wrapping). Returns that holder's ID.
    public static int ProximityTick(int lastId)
    {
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
