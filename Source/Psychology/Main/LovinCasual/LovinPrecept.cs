using RimWorld;
using UnityEngine;
using Verse;

namespace Psychology;

/// <summary>
/// How a pawn's lovin' precept bears on lovin' outside marriage (hookups, affairs, lovin' on a date with a lover).
/// Vanilla's spouse-only precepts don't forbid it: they only forbid sharing a bed and give a mood penalty afterwards
/// (Mild -5, Moderate -15, Strict -30). Psychology reads that penalty, so modded precepts work the same way:
///   - abhorrent (ForbiddenMood or worse, i.e. Strict, or Horrible) or marked unwilling by a mod: no lovin' outside marriage;
///   - milder penalties hold the pawn back (RestraintFactor): more for a harsher penalty and a more certain believer,
///     less for a higher sex drive.
/// Spouses are never held back here.
/// </summary>
public static class LovinPrecept
{
  public const float ForbiddenMood = -20f;

  // Mood the pawn's ideoligion gives them for lovin' with a non-spouse (the harshest if several apply); 0 if none.
  public static float NonSpouseLovinMood(Pawn p)
  {
    Ideo ideo = p.Ideo;
    if (ideo == null)
    {
      return 0f;
    }
    float worst = 0f;
    foreach (Precept precept in ideo.PreceptsListForReading)
    {
      foreach (PreceptComp comp in precept.def.comps)
      {
        if (comp is PreceptComp_SelfTookMemoryThought took && (took.eventDef == HistoryEventDefOf.GotLovin_NonSpouse || took.eventDef == HistoryEventDefOf.GotLovin)
            && took.thought?.stages != null && took.thought.stages.Count > 0)
        {
          worst = Mathf.Min(worst, took.thought.stages[0].baseMoodEffect);
        }
      }
    }
    return worst;
  }

  private static bool Married(Pawn p, Pawn partner)
  {
    return partner != null && p.relations.DirectRelationExists(PawnRelationDefOf.Spouse, partner);
  }

  // True if p's ideoligion rules out lovin' with partner (null: with anyone they aren't married to).
  public static bool ForbidsLovinWith(Pawn p, Pawn partner)
  {
    if (Married(p, partner))
    {
      return false;
    }
    return !new HistoryEvent(HistoryEventDefOf.GotLovin_NonSpouse, p.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo()
      || NonSpouseLovinMood(p) <= ForbiddenMood;
  }

  // Multiplier (0-1) on p seeking or accepting lovin' with partner under a precept that disapproves but doesn't forbid
  // it: 1 - severity x certainty x drive, where severity = penalty / 20 (Mild 0.25, Moderate 0.75), certainty is the
  // pawn's in their ideoligion, and drive = 1.6 - 0.6 x sex drive (1 at a sex drive of 1, 0.64 at the 1.6 maximum,
  // 1.3 at 0.5). E.g. Moderate, fully certain, sex drive 1: x0.25; with a sex drive of 1.6: x0.52. Mild: x0.75.
  public static float RestraintFactor(Pawn p, Pawn partner, out string details)
  {
    float mood = NonSpouseLovinMood(p);
    if (mood >= 0f || Married(p, partner) || !PsycheHelper.PsychologyEnabled(p))
    {
      details = null;
      return 1f;
    }
    float severity = -mood / 20f;
    float certainty = p.ideo?.Certainty ?? 1f;
    float sexDrive = Mathf.Clamp(PsycheHelper.Comp(p).Sexuality.AdjustedSexDrive, 0f, 1.6f);
    float drive = 1.6f - 0.6f * sexDrive;
    float factor = 1f - Mathf.Clamp01(severity * certainty * drive);
    details = $"precept restraint {factor:0.00} (lovin' mood {mood:0}, certainty {certainty:0.00}, sex drive {sexDrive:0.00})";
    return factor;
  }
}

// "Longing for lovin'": added to vanilla's strict spouse-only lovin' precept (Common/Mods/Ideology/Patches/LovinPrecept.xml).
// Unmarried members with a high sex drive can't have lovin' with anyone, so they long for it: the weaker stage from a
// high drive, the stronger from an extreme one (the same bands as the psyche card's sex drive labels). Only with the
// Kinsey system on, since sex drive isn't shown without it; asexual pawns never reach these drives.
public class ThoughtWorker_Precept_LongingForLovin : ThoughtWorker_Precept
{
  public const float HighFrom = 0.90f;
  public const float ExtremeFrom = 1.30f;

  protected override ThoughtState ShouldHaveThought(Pawn p)
  {
    if (!PsychologySettings.enableKinsey || !PsycheHelper.PsychologyEnabled(p) || p.GetSpouseCount(false) > 0)
    {
      return ThoughtState.Inactive;
    }
    float drive = PsycheHelper.Comp(p).Sexuality.AdjustedSexDrive;
    return drive > ExtremeFrom ? ThoughtState.ActiveAtStage(1) : drive > HighFrom ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
  }
}
