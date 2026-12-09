using Verse;

namespace Psychology;

/// <summary>
/// On a ThoughtDef: how relevance scales its mood effect (RelevanceUtility.MoodFactor). Without it a mood memory about
/// another pawn is scaled from 0: minimum + (1 - minimum) x relevance / 100.
///   minimum 0.5: something the other pawn did with or to them (kind words, lovin', a hug, a date), which counts for
///                something even from a stranger.
///   exempt:      the mood is about the act, not the person (killed an enemy, a colonist died, released a prisoner).
/// Added by Common/Patches/RelevanceMood.xml; other mods' thoughts can be added the same way.
/// </summary>
public class RelevanceMoodExtension : DefModExtension
{
    public float minimum = 0f;
    public bool exempt = false;
}
