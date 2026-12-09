using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Psychology;

/// <summary>
/// How much each other pawn matters to this pawn, 0-100 (RelevanceUtility). Only colonists, prisoners and slaves build
/// one. A pawn missing from the list counts as 0 and an entry that falls to 0 is removed, so the list holds only the
/// people this pawn has actually spent time around. Stored as floats because the proximity gain is fractional.
/// </summary>
public class Pawn_RelevanceTracker : IExposable
{
    public const float Max = 100f;

    private Pawn pawn;
    private Dictionary<Pawn, float> values = new Dictionary<Pawn, float>();
    private List<Pawn> tmpKeys;
    private List<float> tmpValues;

    public Pawn_RelevanceTracker(Pawn pawn)
    {
        this.pawn = pawn;
    }

    public int Count => values.Count;

    public IEnumerable<KeyValuePair<Pawn, float>> Entries => values;

    public float Get(Pawn other)
    {
        return other != null && values.TryGetValue(other, out float value) ? value : 0f;
    }

    public void Add(Pawn other, float amount)
    {
        if (other == null || other == pawn)
        {
            return;
        }
        float value = Get(other) + amount;
        if (value <= 0f)
        {
            values.Remove(other);
        }
        else
        {
            values[other] = value > Max ? Max : value;
        }
    }

    // Raises other's entry to at least floor (a minimum from family or a role); never lowers it.
    public void RaiseTo(Pawn other, float floor)
    {
        if (other == null || other == pawn || floor <= 0f || Get(other) >= floor)
        {
            return;
        }
        values[other] = floor > Max ? Max : floor;
    }

    // Daily fade: -amount on every entry; entries at 0 are removed.
    public void DecayAll(float amount)
    {
        foreach (Pawn other in values.Keys.ToList())
        {
            Add(other, -amount);
        }
    }

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            // A discarded pawn isn't saved, so a reference to it couldn't be loaded.
            foreach (Pawn other in values.Keys.Where(p => p == null || p.Discarded).ToList())
            {
                values.Remove(other);
            }
        }
        Scribe_Collections.Look(ref values, "values", LookMode.Reference, LookMode.Value, ref tmpKeys, ref tmpValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            values ??= new Dictionary<Pawn, float>();
            values.RemoveAll(kv => kv.Key == null);
        }
    }
}
