using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Psychology.Harmony;

// Dev mode: the social tab row tooltip ends with vanilla's "(debug) Compatibility" (age gap plus a random per-pair number,
// about -2 to +2), which Psychology doesn't use for its pawns. When both pawns have a psyche, that line shows Psychology's
// personality compatibility instead (RomanceUtility.Compatibility, -1 to 1, 0 = a typical pair), the number dates,
// hookups and rapport use. Otherwise vanilla's line stays.
[HarmonyPatch(typeof(SocialCardUtility), "GetPawnRowTooltip")]
public static class SocialCardUtility_PawnRowTooltip
{
    private static readonly FieldInfo OtherPawnField =
        AccessTools.Field(AccessTools.Inner(typeof(SocialCardUtility), "CachedSocialTabEntry"), "otherPawn");

    private static readonly Regex VanillaLine = new Regex(@"\(debug\) Compatibility: [^\r\n]*");

    [HarmonyPostfix]
    public static void ReplaceCompatibility(object entry, Pawn selPawnForSocialInfo, ref string __result)
    {
        if (!Prefs.DevMode || __result == null || OtherPawnField == null)
        {
            return;
        }
        Pawn other = OtherPawnField.GetValue(entry) as Pawn;
        if (other == null || !PsycheHelper.PsychologyEnabled(selPawnForSocialInfo) || !PsycheHelper.PsychologyEnabled(other))
        {
            return;
        }
        string line = $"(debug) Compatibility (Psychology, -1 to 1): {RomanceUtility.Compatibility(selPawnForSocialInfo, other):F2}";
        __result = VanillaLine.Replace(__result, line, 1);
    }
}
