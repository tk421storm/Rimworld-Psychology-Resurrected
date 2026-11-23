using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Psychology;

/// <summary>
/// Put on a TraitDef (by XML patch, e.g. Vanilla Traits Expanded's "anxious"): pawns with the trait (at that degree)
/// live with Psychology's anxiety. Gaining the trait gives Anxiety at initialSeverity ("minor": occasional panic
/// attacks), which treatment can bring down like break-induced anxiety. If it's cured while the trait remains, it comes
/// back at returnSeverity ("managed") within a day (TraitAnxiety.DailyCheck), which also covers pawns who had the trait
/// before this existed.
/// </summary>
public class TraitAnxietyExtension : DefModExtension
{
  public int degree = 0;
  public float initialSeverity = 0.3f;
  public float returnSeverity = 0.1f;
}

public static class TraitAnxiety
{
  // The extension for this trait if the pawn has it at the right degree, else null.
  private static TraitAnxietyExtension ExtensionFor(Trait trait)
  {
    TraitAnxietyExtension ext = trait.def.GetModExtension<TraitAnxietyExtension>();
    return ext != null && ext.degree == trait.Degree ? ext : null;
  }

  // Gives Anxiety at severity unless the pawn already has it. True if given.
  private static bool TryGive(Pawn pawn, float severity, string why)
  {
    if (pawn?.health?.hediffSet == null || pawn.Dead || !pawn.RaceProps.Humanlike || pawn.health.hediffSet.HasHediff(HediffDefOfPsychology.Anxiety))
    {
      return false;
    }
    BodyPartRecord brain = pawn.health.hediffSet.GetBrain();
    if (brain == null)
    {
      return false;
    }
    Hediff anxiety = HediffMaker.MakeHediff(HediffDefOfPsychology.Anxiety, pawn, brain);
    anxiety.Severity = severity;
    pawn.health.AddHediff(anxiety, brain);
    PsychologyDebug.Log($"{pawn} gets anxiety at {severity:0.00}: {why}");
    return true;
  }

  public static void Notify_TraitGained(Pawn pawn, Trait trait)
  {
    TraitAnxietyExtension ext = ExtensionFor(trait);
    if (ext != null)
    {
      TryGive(pawn, ext.initialSeverity, $"gained the {trait.LabelCap} trait");
    }
  }

  // Once a day (PsychologyGameComponent): pawns on maps or in caravans whose anxiety trait has no anxiety (cured, or
  // the trait came before this existed) get it back at the trait's returnSeverity.
  public static void DailyCheck()
  {
    List<Pawn> pawns = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive;
    for (int i = 0; i < pawns.Count; i++)
    {
      Pawn pawn = pawns[i];
      if (pawn.story?.traits == null || !pawn.RaceProps.Humanlike)
      {
        continue;
      }
      List<Trait> traits = pawn.story.traits.allTraits;
      for (int t = 0; t < traits.Count; t++)
      {
        TraitAnxietyExtension ext = ExtensionFor(traits[t]);
        if (ext != null && !traits[t].Suppressed)
        {
          TryGive(pawn, ext.returnSeverity, $"{traits[t].LabelCap} trait without anxiety (cured, or from before)");
          break;
        }
      }
    }
  }
}

[HarmonyPatch(typeof(TraitSet), nameof(TraitSet.GainTrait))]
public static class TraitSet_GainTrait_AnxietyPatch
{
  [HarmonyPostfix]
  public static void GiveAnxiety(Trait trait, Pawn ___pawn)
  {
    TraitAnxiety.Notify_TraitGained(___pawn, trait);
  }
}
