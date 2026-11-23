using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Psychology;

/// <summary>
/// A small moment on a date (flirt, compliment, shared laugh, awkward silence) that nudges how the date goes: each
/// moves a pawn's rating of the date (LordJob_Date.AddMoment, added to RomanceUtility.DateQuality when the date ends)
/// by Effect, the total capped at +/-LordJob_Date.MaxMoments. Never picked by the normal social roll (weight 0): on a
/// date, LordToil_HangOut picks one of these for MomentShare of the pair's talks, by DateWeight. Courtship dates and
/// date nights alike. Each moment's weight comes from the initiator's personality and the pair, so a confident, attracted
/// pawn flirts, a warm one compliments, a compatible pair laughs together, and a mismatched or shy pair falls silent.
/// </summary>
public abstract class InteractionWorker_DateMoment : InteractionWorker
{
  // Share of a date's talks that are date moments; the rest are the usual pool (chitchat, deep talk, conversations).
  public const float MomentShare = 0.25f;

  // Change to the rating of whoever the moment affects.
  protected const float Effect = 0.05f;

  public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
  {
    return 0f;
  }

  // Weight among date moments, 0 if this one can't happen; both pawns have a psyche (DateMomentWeight checks).
  protected abstract float Weight(Pawn initiator, Pawn recipient, Pawn_PsycheTracker psyche);

  // Whose rating changes, and by how much.
  protected abstract IEnumerable<(Pawn pawn, float change)> Effects(Pawn initiator, Pawn recipient);

  public float DateWeight(Pawn initiator, Pawn recipient)
  {
    if (!PsycheHelper.PsychologyEnabled(initiator) || !PsycheHelper.PsychologyEnabled(recipient))
    {
      return 0f;
    }
    return Mathf.Max(0f, Weight(initiator, recipient, PsycheHelper.Comp(initiator).Psyche));
  }

  public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
  {
    base.Interacted(initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets);
    LordJob_Date date = RomanceAttemptRouter.DateTogether(initiator, recipient);
    if (date == null)
    {
      return;
    }
    foreach ((Pawn pawn, float change) in Effects(initiator, recipient))
    {
      float total = date.AddMoment(pawn, change);
      PsychologyDebug.Log($"Date moment: {interaction.defName} {initiator} -> {recipient}, {pawn.LabelShort}'s date rating {change:+0.00;-0.00} ({total:+0.00;-0.00} so far)");
    }
  }

  // Picks a date moment for the pair by DateWeight, or null if none can happen (then they talk as usual).
  public static InteractionDef PickMoment(Pawn initiator, Pawn recipient)
  {
    return DefDatabase<InteractionDef>.AllDefsListForReading
      .Where(d => d.Worker is InteractionWorker_DateMoment && initiator.interactions.CanInteractNowWith(recipient, d))
      .TryRandomElementByWeight(d => ((InteractionWorker_DateMoment)d.Worker).DateWeight(initiator, recipient), out InteractionDef moment) ? moment : null;
  }

  // 0 to 1 around 0.5 for a personality rating, as a 0.5 to 1.5 factor.
  protected static float Factor(float rating)
  {
    return 0.5f + rating;
  }
}

// Flirt: the recipient enjoys it (+). Weight 2 x attraction x romantic drive x boldness (Confident and Extroverted, 0.5 to 1.5).
public class InteractionWorker_DateFlirt : InteractionWorker_DateMoment
{
  protected override float Weight(Pawn initiator, Pawn recipient, Pawn_PsycheTracker psyche)
  {
    float attraction = Mathf.Clamp01(initiator.relations.SecondaryRomanceChanceFactor(recipient));
    float drive = Mathf.Clamp(PsycheHelper.Comp(initiator).Sexuality.AdjustedRomanticDrive, 0f, 1.5f);
    float boldness = Factor((psyche.GetPersonalityRating(PersonalityNodeDefOf.Confident) + psyche.GetPersonalityRating(PersonalityNodeDefOf.Extroverted)) / 2f);
    return 2f * attraction * drive * boldness;
  }

  protected override IEnumerable<(Pawn pawn, float change)> Effects(Pawn initiator, Pawn recipient)
  {
    yield return (recipient, Effect);
  }
}

// Compliment: the recipient enjoys it (+). Weight 2 x warmth (average of Polite, Friendly and Empathetic).
public class InteractionWorker_DateCompliment : InteractionWorker_DateMoment
{
  protected override float Weight(Pawn initiator, Pawn recipient, Pawn_PsycheTracker psyche)
  {
    return 2f * (psyche.GetPersonalityRating(PersonalityNodeDefOf.Polite) + psyche.GetPersonalityRating(PersonalityNodeDefOf.Friendly)
      + psyche.GetPersonalityRating(PersonalityNodeDefOf.Empathetic)) / 3f;
  }

  protected override IEnumerable<(Pawn pawn, float change)> Effects(Pawn initiator, Pawn recipient)
  {
    yield return (recipient, Effect);
  }
}

// Shared laugh: the recipient enjoys it (+). Only for a compatible pair: weight 4 x compatibility x playfulness
// (Upbeat and Extroverted, 0.5 to 1.5).
public class InteractionWorker_DateLaugh : InteractionWorker_DateMoment
{
  protected override float Weight(Pawn initiator, Pawn recipient, Pawn_PsycheTracker psyche)
  {
    float compatibility = RomanceUtility.Compatibility(initiator, recipient);
    float playfulness = Factor((psyche.GetPersonalityRating(PersonalityNodeDefOf.Upbeat) + psyche.GetPersonalityRating(PersonalityNodeDefOf.Extroverted)) / 2f);
    return 4f * Mathf.Max(0f, compatibility) * playfulness;
  }

  protected override IEnumerable<(Pawn pawn, float change)> Effects(Pawn initiator, Pawn recipient)
  {
    yield return (recipient, Effect);
  }
}

// Awkward silence: spoils it a little for both (-). Weight 4 x incompatibility, plus shyness (1 - Extroverted) x
// awkwardness (1 at Social 0, none at 20).
public class InteractionWorker_DateAwkwardSilence : InteractionWorker_DateMoment
{
  protected override float Weight(Pawn initiator, Pawn recipient, Pawn_PsycheTracker psyche)
  {
    float compatibility = RomanceUtility.Compatibility(initiator, recipient);
    float shyness = 1f - psyche.GetPersonalityRating(PersonalityNodeDefOf.Extroverted);
    float awkwardness = 1f - (initiator.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 5) / 20f;
    return 4f * Mathf.Max(0f, -compatibility) + shyness * awkwardness;
  }

  protected override IEnumerable<(Pawn pawn, float change)> Effects(Pawn initiator, Pawn recipient)
  {
    yield return (initiator, -Effect);
    yield return (recipient, -Effect);
  }
}
