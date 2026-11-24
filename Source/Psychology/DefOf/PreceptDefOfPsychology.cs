using RimWorld;
using Verse;

namespace Psychology
{
    // [DefOf] binds these at startup; without it (as before 2026-11-24) Lovin_FreeApproved stayed null and the
    // "free lovin' approved" checks for cheating dates and hookups never applied.
    [DefOf]
    public static class PreceptDefOfPsychology
    {
        [MayRequireIdeology]
        public static PreceptDef Lovin_FreeApproved;


        static PreceptDefOfPsychology()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(PreceptDefOfPsychology));
        }
    }
}
