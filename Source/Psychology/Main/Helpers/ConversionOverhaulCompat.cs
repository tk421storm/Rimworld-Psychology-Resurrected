using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Psychology;

/// <summary>
/// Soft hook into Conversion Overhaul (BlackPhoenix.ConversionOverhaul, 1.7). It sets Pawn_IdeoTracker.CertaintyChangePerDay
/// to 0 for the pawns it tracks and runs its own certainty model, so Psychology's personality drift (added to that rate
/// by Pawn_IdeoTracker_CertaintyChangePerDay_Patch) would be lost. For those pawns the drift is instead given each hour
/// through vanilla's OffsetCertainty, which Conversion Overhaul intercepts (replacing vanilla's method, so no certainty
/// mote) and feeds into its model as a gain or loss for the pawn's main ideoligion. Everyone else keeps the normal path.
/// Found by reflection, so nothing happens when Conversion Overhaul isn't loaded; if its tracking check or its
/// OffsetCertainty patch can't be found, the normal path is used for everyone.
/// </summary>
public static class ConversionOverhaulCompat
{
  private const string PackageId = "BlackPhoenix.ConversionOverhaul";
  private const string Namespace = "BlackPhoenix.ConversionOverhaul";

  private static bool initialized;
  private static Func<bool> active;
  private static Func<Pawn, object> initializedComp;

  public static bool Loaded
  {
    get
    {
      if (!initialized)
      {
        initialized = true;
        Setup();
      }
      return initializedComp != null;
    }
  }

  private static void Setup()
  {
    if (!ModsConfig.IsActive(PackageId))
    {
      return;
    }
    try
    {
      Type beliefUtility = AccessTools.TypeByName(Namespace + ".BeliefUtility");
      MethodInfo activeGetter = beliefUtility == null ? null : AccessTools.PropertyGetter(beliefUtility, "Active");
      MethodInfo compMethod = beliefUtility == null ? null : AccessTools.Method(beliefUtility, "InitializedComp", new[] { typeof(Pawn) });
      if (activeGetter == null || compMethod == null)
      {
        Log.Warning("Psychology: Conversion Overhaul is loaded but its BeliefUtility wasn't found; personality certainty drift uses the normal path.");
        return;
      }
      // Only route through OffsetCertainty if Conversion Overhaul really replaces it; otherwise vanilla's method would
      // run and show a certainty mote every hour.
      MethodInfo offset = AccessTools.Method(typeof(Pawn_IdeoTracker), nameof(Pawn_IdeoTracker.OffsetCertainty), new[] { typeof(float) });
      Patches patches = offset == null ? null : HarmonyLib.Harmony.GetPatchInfo(offset);
      if (patches == null || !patches.Prefixes.Any(p => p.PatchMethod?.DeclaringType?.Namespace == Namespace))
      {
        Log.Warning("Psychology: Conversion Overhaul's OffsetCertainty patch wasn't found; personality certainty drift uses the normal path.");
        return;
      }
      active = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), activeGetter);
      initializedComp = p => compMethod.Invoke(null, new object[] { p });
    }
    catch (Exception e)
    {
      Log.Warning("Psychology: couldn't hook into Conversion Overhaul (" + e.Message + "); personality certainty drift uses the normal path.");
      active = null;
      initializedComp = null;
    }
  }

  // Conversion Overhaul is running its certainty model for this pawn.
  public static bool Tracks(Pawn pawn)
  {
    if (!Loaded || pawn == null)
    {
      return false;
    }
    try
    {
      return active() && initializedComp(pawn) != null;
    }
    catch (Exception e)
    {
      Log.ErrorOnce("Psychology: Conversion Overhaul tracking check failed, using the normal path: " + e, 0x5E1C0A);
      initializedComp = null;
      return false;
    }
  }

  // Hourly: one hour of personality drift for each pawn Conversion Overhaul tracks, with vanilla's daily tick conditions
  // (not in a mental state or deathresting, has an ideoligion).
  public static void HourlyDrift()
  {
    if (!Loaded || !ModsConfig.IdeologyActive || Find.IdeoManager.classicMode)
    {
      return;
    }
    PsychologyGameComponent comp = PsycheHelper.GameComp;
    foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)
    {
      if (pawn.ideo?.Ideo == null || pawn.InMentalState || pawn.Deathresting || !PsycheHelper.PsychologyEnabled(pawn) || !Tracks(pawn))
      {
        continue;
      }
      float perHour = comp.CertaintyChange(pawn, true) / GenDate.HoursPerDay;
      if (perHour != 0f)
      {
        pawn.ideo.OffsetCertainty(perHour);
      }
    }
  }
}
