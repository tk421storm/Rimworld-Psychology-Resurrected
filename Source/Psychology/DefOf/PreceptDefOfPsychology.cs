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

        // Kin unions (Common/Mods/Ideology/Defs/PreceptDefs/Precepts_KinUnions.xml, KinUnionPrecept)
        [MayRequireIdeology]
        public static PreceptDef Psychology_KinUnions_Abhorrent;
        [MayRequireIdeology]
        public static PreceptDef Psychology_KinUnions_CloseForbidden;
        [MayRequireIdeology]
        public static PreceptDef Psychology_KinUnions_DistantAccepted;
        [MayRequireIdeology]
        public static PreceptDef Psychology_KinUnions_DistantApproved;
        [MayRequireIdeology]
        public static PreceptDef Psychology_KinUnions_CloseApproved;
        [MayRequireIdeology]
        public static PreceptDef Psychology_KinUnions_CloseOnly;

        static PreceptDefOfPsychology()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(PreceptDefOfPsychology));
        }
    }
}
