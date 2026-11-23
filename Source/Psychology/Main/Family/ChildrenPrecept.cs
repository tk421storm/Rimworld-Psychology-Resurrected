using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Grammar;

namespace Psychology;

/// <summary>
/// The "children" precept (Ideology + Biotech; defs in Common/Mods/IdeologyBiotech): who a member may have children
/// with. Each pawn's pregnancy approach with a partner goes through FamilyUtility.IdeoApproach, which turns it to
/// avoid when the pawn's ideoligion doesn't allow children with that partner (Allows). A pair takes the more careful of
/// the two, so the stricter ideoligion wins. Members always follow it; avoiding still leaves a small chance, and a
/// conception the precept doesn't allow raises history events (OnConceived) that the precept's comps turn into
/// thoughts for the parents and opinions of them. "progenitor only" adds a single-holder role (Precept_Progenitor):
/// its holder and their partners keep their own approach, everyone else avoids.
/// </summary>
public static class ChildrenPrecept
{
  public enum Rule { Free, PartnersOnly, SpousesOnly, ProgenitorOnly, Forbidden }

  // Arg name for the other parent on the conception events, so they don't judge their own co-parent.
  public const string PartnerArg = "PARTNER";

  private static bool resolved;
  private static PreceptDef partnersOnly, spousesOnly, progenitorOnly, forbidden, progenitorRole;
  private static HistoryEventDef conceived, conceivedNonPartner, conceivedNonSpouse, conceivedNotProgenitor, progenitorChildBorn;

  // The defs only load with Ideology and Biotech both active, so they're looked up by name rather than through a DefOf.
  private static void Resolve()
  {
    if (resolved)
    {
      return;
    }
    resolved = true;
    partnersOnly = DefDatabase<PreceptDef>.GetNamedSilentFail("Psychology_Children_PartnersOnly");
    spousesOnly = DefDatabase<PreceptDef>.GetNamedSilentFail("Psychology_Children_SpousesOnly");
    progenitorOnly = DefDatabase<PreceptDef>.GetNamedSilentFail("Psychology_Children_ProgenitorOnly");
    forbidden = DefDatabase<PreceptDef>.GetNamedSilentFail("Psychology_Children_Forbidden");
    progenitorRole = DefDatabase<PreceptDef>.GetNamedSilentFail("Psychology_IdeoRole_Progenitor");
    conceived = DefDatabase<HistoryEventDef>.GetNamedSilentFail("Psychology_ConceivedChild");
    conceivedNonPartner = DefDatabase<HistoryEventDef>.GetNamedSilentFail("Psychology_ConceivedChild_NonPartner");
    conceivedNonSpouse = DefDatabase<HistoryEventDef>.GetNamedSilentFail("Psychology_ConceivedChild_NonSpouse");
    conceivedNotProgenitor = DefDatabase<HistoryEventDef>.GetNamedSilentFail("Psychology_ConceivedChild_NotProgenitor");
    progenitorChildBorn = DefDatabase<HistoryEventDef>.GetNamedSilentFail("Psychology_ProgenitorChildBorn");
  }

  public static bool Loaded
  {
    get
    {
      Resolve();
      return progenitorOnly != null;
    }
  }

  public static PreceptDef ProgenitorOnlyDef
  {
    get
    {
      Resolve();
      return progenitorOnly;
    }
  }

  public static PreceptDef ProgenitorRoleDef
  {
    get
    {
      Resolve();
      return progenitorRole;
    }
  }

  public static Rule RuleFor(Ideo ideo)
  {
    if (ideo == null || !Loaded)
    {
      return Rule.Free;
    }
    if (ideo.HasPrecept(forbidden))
    {
      return Rule.Forbidden;
    }
    if (ideo.HasPrecept(progenitorOnly))
    {
      return Rule.ProgenitorOnly;
    }
    if (ideo.HasPrecept(spousesOnly))
    {
      return Rule.SpousesOnly;
    }
    return ideo.HasPrecept(partnersOnly) ? Rule.PartnersOnly : Rule.Free;
  }

  public static Precept_RoleSingle ProgenitorRole(Ideo ideo)
  {
    if (ideo == null || ProgenitorRoleDef == null)
    {
      return null;
    }
    return ideo.RolesListForReading.FirstOrDefault(r => r.def == progenitorRole) as Precept_RoleSingle;
  }

  public static Pawn Progenitor(Ideo ideo) => ProgenitorRole(ideo)?.ChosenPawnSingle();

  public static bool IsPartner(Pawn a, Pawn b) => LovePartnerRelationUtility.LovePartnerRelationExists(a, b);

  public static bool IsSpouse(Pawn a, Pawn b) => a.relations?.DirectRelationExists(PawnRelationDefOf.Spouse, b) == true;

  // The progenitor of this ideoligion is one of the pair, and they're partners.
  public static bool ProgenitorPair(Ideo ideo, Pawn a, Pawn b)
  {
    Pawn holder = Progenitor(ideo);
    return holder != null && (holder == a || holder == b) && IsPartner(a, b);
  }

  public static bool Allows(Rule rule, Pawn pawn, Pawn partner)
  {
    switch (rule)
    {
      case Rule.PartnersOnly:
        return IsPartner(pawn, partner);
      case Rule.SpousesOnly:
        return IsSpouse(pawn, partner);
      case Rule.ProgenitorOnly:
        return ProgenitorPair(pawn.Ideo, pawn, partner);
      case Rule.Forbidden:
        return false;
      default:
        return true;
    }
  }

  public static string Label(Rule rule)
  {
    switch (rule)
    {
      case Rule.PartnersOnly: return "partners only";
      case Rule.SpousesOnly: return "spouses only";
      case Rule.ProgenitorOnly: return "progenitor only";
      case Rule.Forbidden: return "forbidden";
      default: return "free";
    }
  }

  // ---- Romance and marriage ----
  // A member who wants children but whose ideoligion only allows them with a partner ("partners only", "spouses only",
  // or the progenitor under "progenitor only") looks for a partner, and under "spouses only" for a wedding. Strength
  // 0..1 rises from an average family drive (0.5) to 1. Child-free pawns, pawns who can't have children and members of
  // "free" or "forbidden" ideoligions get nothing. Pawns who already have a partner get no push towards someone new.

  // Full-strength factors: romance attempts and asking out, accepting a romance or date, proposing (x (1.5 -
  // Independent): an independent pawn drags their feet on the wedding), and the shift on accepting a proposal.
  public const float SeekBonus = 0.5f;
  public const float OpenBonus = 0.25f;
  public const float ProposeBonus = 2f;
  public const float AcceptProposalShift = 0.3f;

  public static float FamilyMotive(Pawn pawn, out Rule rule)
  {
    rule = Rule.Free;
    if (!ModsConfig.IdeologyActive || !ModsConfig.BiotechActive || pawn?.Ideo == null || !Loaded)
    {
      return 0f;
    }
    rule = RuleFor(pawn.Ideo);
    bool applies = rule == Rule.PartnersOnly || rule == Rule.SpousesOnly || (rule == Rule.ProgenitorOnly && Progenitor(pawn.Ideo) == pawn);
    if (!applies || !Find.Storyteller.difficulty.ChildrenAllowed || !PsycheHelper.PsychologyEnabled(pawn)
        || FamilyUtility.IsChildFree(pawn) || pawn.DevelopmentalStage.Juvenile())
    {
      return 0f;
    }
    float strength = UnityEngine.Mathf.InverseLerp(0.5f, 1f, FamilyUtility.FamilyDrive(pawn));
    if (strength <= 0f || pawn.GetStatValue(StatDefOf.Fertility) <= 0f)
    {
      return 0f;
    }
    return strength;
  }

  // Romance attempts, asking out and a courtship date turning into romance, for a pawn without a partner.
  public static float SeekFactor(Pawn pawn, out string detail)
  {
    return Factor(pawn, SeekBonus, out detail);
  }

  // Saying yes to a romance attempt or a date, for a pawn without a partner.
  public static float OpenFactor(Pawn pawn, out string detail)
  {
    return Factor(pawn, OpenBonus, out detail);
  }

  private static float Factor(Pawn pawn, float bonus, out string detail)
  {
    detail = "";
    float strength = FamilyMotive(pawn, out Rule rule);
    if (strength <= 0f || LovePartnerRelationUtility.HasAnyLovePartner(pawn))
    {
      return 1f;
    }
    float factor = 1f + bonus * strength;
    detail = $" x family ({Label(rule)}) {factor:0.00}";
    return factor;
  }

  // Proposing to a lover, under "spouses only".
  public static float ProposalFactor(Pawn pawn)
  {
    float strength = FamilyMotive(pawn, out Rule rule);
    if (strength <= 0f || rule != Rule.SpousesOnly)
    {
      return 1f;
    }
    float independent = PsycheHelper.Comp(pawn).Psyche.GetPersonalityRating(PersonalityNodeDefOf.Independent);
    return 1f + ProposeBonus * strength * (1.5f - independent);
  }

  // Shift on accepting a proposal (in the -1..1 space of the acceptance patch), under "spouses only".
  public static float ProposalAcceptShift(Pawn pawn)
  {
    float strength = FamilyMotive(pawn, out Rule rule);
    return rule == Rule.SpousesOnly ? AcceptProposalShift * strength : 0f;
  }

  // ---- Conception and birth ----

  private static Pawn pendingWoman, pendingMan;
  private static int pendingTick = -1;

  // From the PregnancyChanceForPartners prefix: this pair is about to roll for a pregnancy (lovin', or another mod's
  // roll through the same method). A pregnancy added to the woman by the man in the same tick is that conception.
  public static void Notify_Roll(Pawn woman, Pawn man)
  {
    pendingWoman = woman;
    pendingMan = man;
    pendingTick = Find.TickManager.TicksGame;
  }

  // From the Hediff_Pregnant.PostAdd postfix. Embryo implants and growth vats never roll, so they're not counted.
  public static void Notify_PregnancyAdded(Pawn mother, Pawn father)
  {
    if (mother == null || father == null || mother != pendingWoman || father != pendingMan || Find.TickManager.TicksGame != pendingTick)
    {
      return;
    }
    pendingWoman = pendingMan = null;
    pendingTick = -1;
    OnConceived(mother, father);
  }

  // Each parent is the doer of the events that apply: their own ideoligion's precept gives them the "conceived" thought,
  // and other pawns' precepts give opinions of them (not the co-parent, see PreceptComp_KnowsMemoryThoughtNotPartner).
  public static void OnConceived(Pawn mother, Pawn father)
  {
    if (!Loaded || !ModsConfig.IdeologyActive)
    {
      return;
    }
    bool partners = IsPartner(mother, father);
    bool spouses = IsSpouse(mother, father);
    foreach ((Pawn doer, Pawn other) in new[] { (mother, father), (father, mother) })
    {
      if (doer.Dead || !doer.RaceProps.Humanlike)
      {
        continue;
      }
      bool progenitorPair = ProgenitorPair(doer.Ideo, mother, father);
      PsychologyDebug.Log($"Conception: {doer} with {other}; {doer.LabelShort}'s ideoligion: {Label(RuleFor(doer.Ideo))} (partners {partners}, spouses {spouses}, progenitor pair {progenitorPair})");
      Record(conceived, doer, other);
      if (!partners)
      {
        Record(conceivedNonPartner, doer, other);
      }
      if (!spouses)
      {
        Record(conceivedNonSpouse, doer, other);
      }
      if (!progenitorPair)
      {
        Record(conceivedNotProgenitor, doer, other);
      }
    }
  }

  private static void Record(HistoryEventDef def, Pawn doer, Pawn other)
  {
    if (def != null)
    {
      Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, doer.Named(HistoryEventArgsNames.Doer), other.Named(PartnerArg)));
    }
  }

  // From the ApplyBirthOutcome postfix: a living child of a progenitor is celebrated by their fellow members.
  public static void OnBorn(Pawn baby, params Pawn[] parents)
  {
    if (!Loaded || baby == null || baby.Dead)
    {
      return;
    }
    foreach (Pawn parent in parents.Where(p => p != null).Distinct())
    {
      if (parent.Ideo != null && RuleFor(parent.Ideo) == Rule.ProgenitorOnly && Progenitor(parent.Ideo) == parent && progenitorChildBorn != null)
      {
        PsychologyDebug.Log($"Progenitor's child born: {baby}, child of {parent}");
        Find.HistoryEventsManager.RecordEvent(new HistoryEvent(progenitorChildBorn, parent.Named(HistoryEventArgsNames.Doer)));
        return;
      }
    }
  }

  // From the Ideo.RemovePrecept postfix: the progenitor role comes with "progenitor only" (alsoAdds) and goes with it.
  public static void Notify_PreceptRemoved(Ideo ideo, Precept removed)
  {
    if (!Loaded || removed?.def != progenitorOnly || ideo.HasPrecept(progenitorOnly))
    {
      return;
    }
    Precept_RoleSingle role = ProgenitorRole(ideo);
    if (role != null)
    {
      ideo.RemovePrecept(role);
    }
  }

  // Text helper for thoughts that name the role ({ROLE_label}, {ROLE_labelDef}, ...).
  public static string WithRole(string text, Ideo ideo)
  {
    Precept_RoleSingle role = ProgenitorRole(ideo);
    if (role != null)
    {
      return text.Formatted(role.Named("ROLE"));
    }
    string fallback = ProgenitorRoleDef?.label ?? "progenitor";
    return text.Formatted(fallback.Named("ROLE"));
  }
}

// The progenitor role. Its default names follow the ideoligion's supreme gender (female, male, or neither), through the
// "supremeGender" constant in the Psychology_NamerRoleProgenitor rule pack. The role is held by one pawn.
public class Precept_Progenitor : Precept_RoleSingle
{
  public override string GenerateNameRaw()
  {
    GrammarRequest request = new GrammarRequest
    {
      Includes = { def.nameMaker }
    };
    AddIdeoRulesTo(ref request);
    request.Constants["supremeGender"] = ideo?.SupremeGender.ToString() ?? "None";
    return GenText.CapitalizeAsTitle(GrammarResolver.Resolve("r_roleName", request, null, forceLog: false, null, null, null, capitalizeFirstSentence: false));
  }
}

// Progenitor requirement: an adult who can have children and isn't child-free.
public class RoleRequirement_CanHaveChildren : RoleRequirement
{
  public override bool Met(Pawn p, Precept_Role role)
  {
    return !p.DevelopmentalStage.Juvenile() && !FamilyUtility.IsChildFree(p) && p.GetStatValue(StatDefOf.Fertility) > 0f;
  }
}

// Vanilla's "knows" opinion thought, except the doer's co-parent (the PARTNER arg) doesn't judge them for it.
public class PreceptComp_KnowsMemoryThoughtNotPartner : PreceptComp_KnowsMemoryThought
{
  public override void Notify_MemberWitnessedAction(HistoryEvent ev, Precept precept, Pawn member)
  {
    if (ev.args.TryGetArg(ChildrenPrecept.PartnerArg, out Pawn partner) && partner == member)
    {
      return;
    }
    base.Notify_MemberWitnessedAction(ev, precept, member);
  }
}

// Memory thoughts whose text names the progenitor role ({ROLE_labelDef}).
public class Thought_MemoryProgenitor : Thought_Memory
{
  public override string LabelCap => ChildrenPrecept.WithRole(base.LabelCap, sourcePrecept?.ideo ?? pawn.Ideo).CapitalizeFirst();

  public override string Description => ChildrenPrecept.WithRole(base.Description, sourcePrecept?.ideo ?? pawn.Ideo).CapitalizeFirst();
}

public class Thought_MemorySocialProgenitor : Thought_MemorySocial
{
  public override string LabelCap => ChildrenPrecept.WithRole(base.LabelCap, sourcePrecept?.ideo ?? pawn.Ideo).CapitalizeFirst();
}

public class Thought_SituationalProgenitor : Thought_Situational
{
  public override string LabelCap => ChildrenPrecept.WithRole(base.LabelCap, pawn.Ideo).CapitalizeFirst();

  public override string Description => ChildrenPrecept.WithRole(base.Description, pawn.Ideo).CapitalizeFirst();
}

// The progenitor's own feeling about the role: chosen to carry our future (high family drive) or an unwanted calling
// (low family drive, or child-free).
public class ThoughtWorker_Precept_ProgenitorHolder : ThoughtWorker_Precept
{
  protected override ThoughtState ShouldHaveThought(Pawn p)
  {
    if (!PsycheHelper.PsychologyEnabled(p) || ChildrenPrecept.Progenitor(p.Ideo) != p)
    {
      return ThoughtState.Inactive;
    }
    if (FamilyUtility.IsChildFree(p))
    {
      return ThoughtState.ActiveAtStage(1);
    }
    float drive = FamilyUtility.FamilyDrive(p);
    return drive >= FamilyUtility.TryForBabyFrom ? ThoughtState.ActiveAtStage(0) : drive < FamilyUtility.AvoidBelow ? ThoughtState.ActiveAtStage(1) : ThoughtState.Inactive;
  }
}

// Members who want children (high approach drive) whose ideoligion doesn't let them have any: everyone under
// "forbidden", everyone but the progenitor and the progenitor's partners under "progenitor only".
public class ThoughtWorker_Precept_LongingForChildren : ThoughtWorker_Precept
{
  public const float StrongFrom = 0.85f;

  protected override ThoughtState ShouldHaveThought(Pawn p)
  {
    if (!ModsConfig.BiotechActive || !Find.Storyteller.difficulty.ChildrenAllowed || !PsycheHelper.PsychologyEnabled(p) || FamilyUtility.IsChildFree(p))
    {
      return ThoughtState.Inactive;
    }
    ChildrenPrecept.Rule rule = ChildrenPrecept.RuleFor(p.Ideo);
    if (rule == ChildrenPrecept.Rule.ProgenitorOnly)
    {
      Pawn holder = ChildrenPrecept.Progenitor(p.Ideo);
      if (holder != null && (holder == p || ChildrenPrecept.IsPartner(p, holder)))
      {
        return ThoughtState.Inactive;
      }
    }
    else if (rule != ChildrenPrecept.Rule.Forbidden)
    {
      return ThoughtState.Inactive;
    }
    float drive = FamilyUtility.ApproachDrive(p);
    return drive >= StrongFrom ? ThoughtState.ActiveAtStage(1) : drive >= FamilyUtility.TryForBabyFrom ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
  }
}

// "progenitor only" with nobody in the role (after the first 10 days, like vanilla's empty-role thought).
public class ThoughtWorker_Precept_NoProgenitor : ThoughtWorker_Precept
{
  protected override ThoughtState ShouldHaveThought(Pawn p)
  {
    if (p.IsSlave || GenDate.DaysPassed < 10)
    {
      return ThoughtState.Inactive;
    }
    Precept_RoleSingle role = ChildrenPrecept.ProgenitorRole(p.Ideo);
    return role != null && role.Active && role.ChosenPawnSingle() == null;
  }
}
