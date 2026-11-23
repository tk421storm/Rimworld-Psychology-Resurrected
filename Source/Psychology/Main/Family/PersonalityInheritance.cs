using System.Linq;
using RimWorld;
using Verse;

namespace Psychology;

/// <summary>
/// Newborns inherit their parents' personality (Pawn_PsycheTracker.InheritFrom): an equal mix of mother and father,
/// shifted 20% toward the baby's own roll. Applied once at birth (PregnancyUtility.ApplyBirthOutcome, natural births
/// and growth vats alike), from the genetic mother and the father; a surrogate who only carried the baby passes nothing
/// on. Children born before this, and pawns generated as children, keep their random roll.
/// </summary>
public static class PersonalityInheritance
{
  public static void OnBorn(Pawn baby, Pawn geneticMother, Pawn father)
  {
    if (baby == null || baby.Dead || !PsycheHelper.PsychologyEnabled(baby))
    {
      return;
    }
    Pawn_PsycheTracker psyche = PsycheHelper.Comp(baby).Psyche;
    if (!psyche.InheritFrom(geneticMother, father))
    {
      PsychologyDebug.Log($"{baby} born: no parent with a psyche, personality stays random");
      return;
    }
    if (PsychologyDebug.Enabled)
    {
      PsychologyDebug.Log($"{baby} born to {geneticMother?.ToString() ?? "no mother"} and {father?.ToString() ?? "no father"}: inherited personality (raw ratings, mother / father -> baby):\n"
        + string.Join("\n", psyche.PersonalityNodes.OrderBy(n => n.def.defName).Select(n =>
            $"  {n.def.defName}: {RawOf(geneticMother, n.def)} / {RawOf(father, n.def)} -> {n.rawRating:0.00}")));
    }
  }

  private static string RawOf(Pawn parent, PersonalityNodeDef def)
  {
    return parent != null && PsycheHelper.PsychologyEnabled(parent) ? PsycheHelper.Comp(parent).Psyche.GetPersonalityNodeOfDef(def).rawRating.ToString("0.00") : "-";
  }
}
