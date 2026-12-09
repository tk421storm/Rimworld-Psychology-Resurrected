using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Psychology.Harmony;

/// <summary>
/// Social tab, in game: a header row over the opinion list whose columns sort it (relation = vanilla's order, name,
/// opinion, relevance; click again to reverse), and, for pawns that keep a relevance list (RelevanceUtility.IsHolder), a
/// "Relevance" column after the opinion columns.
///
/// No transpiler: the relevance column is carved out of the pawn-name column by widening vanilla's "their opinion of me"
/// column (CalculateColumnsWidths postfix, so row heights and positions agree), and drawn into that widening by a
/// DrawHisOpinion postfix. Sorting re-sorts vanilla's cached entries after each recache. RimHUD opens this same vanilla
/// tab (ITab_Pawn_Social -> SocialCardUtility), so it gets the same columns.
/// </summary>
[StaticConstructorOnStartup]
public static class SocialCardUtility_Relevance
{
    public enum SortColumn { Default, Name, Opinion, Relevance }

    public static SortColumn sortColumn = SortColumn.Default;
    public static bool sortDescending = true;

    private const float HeaderHeight = 20f;
    private const float RelevanceMinWidth = 56f;
    private const float RelevanceWidthFraction = 0.1f;
    private const float SortIconSize = 12f;

    private static readonly Texture2D SortingIcon = ContentFinder<Texture2D>.Get("UI/Icons/Sorting");
    private static readonly Texture2D SortingDescendingIcon = ContentFinder<Texture2D>.Get("UI/Icons/SortingDescending");

    private static readonly Type EntryType = AccessTools.Inner(typeof(SocialCardUtility), "CachedSocialTabEntry");
    private static readonly FieldInfo OtherPawnField = AccessTools.Field(EntryType, "otherPawn");
    private static readonly FieldInfo OpinionField = AccessTools.Field(EntryType, "opinionOfOtherPawn");
    private static readonly FieldInfo CachedEntriesField = AccessTools.Field(typeof(SocialCardUtility), "cachedEntries");
    private static readonly FieldInfo CachedForPawnField = AccessTools.Field(typeof(SocialCardUtility), "cachedForPawn");
    private static readonly FieldInfo ListScrollViewHeightField = AccessTools.Field(typeof(SocialCardUtility), "listScrollViewHeight");
    private static readonly MethodInfo CanDrawTryRomanceMethod = AccessTools.Method(typeof(SocialCardUtility), "CanDrawTryRomance");
    private static readonly MethodInfo CalculateColumnsWidthsMethod = AccessTools.Method(typeof(SocialCardUtility), "CalculateColumnsWidths");

    // The pawn whose opinion list is being drawn, while it is (DrawRelationsAndOpinions), and whether it has the column.
    private static Pawn drawingFor;
    private static bool showRelevance;
    // The relevance column's width for the rows being drawn (set with the column widths).
    private static float relevanceWidth;

    private static float RelevanceWidth(float rowWidth)
    {
        return Mathf.Max(RelevanceMinWidth, (rowWidth - 10f) * RelevanceWidthFraction);
    }

    [HarmonyPatch(typeof(SocialCardUtility), "DrawRelationsAndOpinions")]
    public static class DrawRelationsAndOpinionsPatch
    {
        [HarmonyPrefix]
        public static void Prefix(ref Rect rect, Pawn selPawnForSocialInfo)
        {
            drawingFor = null;
            showRelevance = false;
            if (Current.ProgramState != ProgramState.Playing || selPawnForSocialInfo == null)
            {
                return;
            }
            drawingFor = selPawnForSocialInfo;
            showRelevance = RelevanceUtility.IsHolder(selPawnForSocialInfo);
            Rect headerRect = new Rect(rect.x, rect.y, rect.width, HeaderHeight);
            rect.yMin += HeaderHeight;
            DrawHeader(headerRect, rect, selPawnForSocialInfo);
        }

        [HarmonyPostfix]
        public static void Postfix()
        {
            drawingFor = null;
            showRelevance = false;
        }
    }

    [HarmonyPatch(typeof(SocialCardUtility), "CalculateColumnsWidths")]
    public static class CalculateColumnsWidthsPatch
    {
        [HarmonyPostfix]
        public static void Postfix(float rowWidth, ref float pawnLabelWidth, ref float hisOpinionWidth)
        {
            if (!showRelevance)
            {
                return;
            }
            relevanceWidth = RelevanceWidth(rowWidth);
            pawnLabelWidth -= relevanceWidth;
            hisOpinionWidth += relevanceWidth;
        }
    }

    [HarmonyPatch(typeof(SocialCardUtility), "DrawHisOpinion")]
    public static class DrawHisOpinionPatch
    {
        [HarmonyPostfix]
        public static void Postfix(object entry, Rect rect, Pawn selPawnForSocialInfo)
        {
            if (!showRelevance || selPawnForSocialInfo != drawingFor || !(OtherPawnField.GetValue(entry) is Pawn other) || !other.RaceProps.Humanlike)
            {
                return;
            }
            Rect cell = new Rect(rect.xMax - relevanceWidth, rect.y, relevanceWidth, rect.height);
            int relevance = Mathf.RoundToInt(RelevanceUtility.Relevance(selPawnForSocialInfo, other));
            GUI.color = Color.Lerp(Color.gray, Color.white, relevance / Pawn_RelevanceTracker.Max);
            Widgets.Label(cell, relevance.ToString());
            GUI.color = Color.white;
            TooltipHandler.TipRegion(cell, () => RelevanceTip(selPawnForSocialInfo, other, relevance), other.thingIDNumber * 17 + 5);
        }
    }

    // The flavor line in the pawn's own voice (RelevanceUtility.FlavorKey), then the explanation.
    private static string RelevanceTip(Pawn pawn, Pawn other, int relevance)
    {
        return "<i>" + RelevanceUtility.FlavorKey(pawn, other, relevance).Translate() + "</i>\n\n"
            + "PsychologyRelevanceTip".Translate(relevance, pawn.Named("PAWN"), other.Named("OTHER"));
    }

    // "Rival" (vanilla: no relation and opinion below -20) only for a rival by relevance (RelevanceUtility.IsRival); a
    // disliked pawn they barely know is an acquaintance. Relatives keep vanilla's relation label.
    [HarmonyPatch(typeof(SocialCardUtility), "GetRelationsString")]
    public static class GetRelationsStringPatch
    {
        [HarmonyPostfix]
        public static void Postfix(object entry, Pawn selPawnForSocialInfo, ref string __result)
        {
            if (__result == "Rival".Translate().ToString() && OtherPawnField.GetValue(entry) is Pawn other
                && !RelevanceUtility.IsRival(selPawnForSocialInfo, other))
            {
                __result = "Acquaintance".Translate();
            }
        }
    }

    [HarmonyPatch(typeof(SocialCardUtility), "Recache")]
    public static class RecachePatch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn selPawnForSocialInfo)
        {
            SortColumn column = sortColumn == SortColumn.Relevance && !RelevanceUtility.IsHolder(selPawnForSocialInfo) ? SortColumn.Default : sortColumn;
            if (column == SortColumn.Default || !(CachedEntriesField.GetValue(null) is IList entries) || entries.Count < 2)
            {
                return;
            }
            // Vanilla's order breaks ties.
            object[] sorted = new object[entries.Count];
            entries.CopyTo(sorted, 0);
            Dictionary<object, int> vanillaIndex = new Dictionary<object, int>();
            for (int i = 0; i < sorted.Length; i++)
            {
                vanillaIndex[sorted[i]] = i;
            }
            Array.Sort(sorted, (a, b) =>
            {
                int result = Compare(column, a, b, selPawnForSocialInfo);
                if (sortDescending)
                {
                    result = -result;
                }
                return result != 0 ? result : vanillaIndex[a].CompareTo(vanillaIndex[b]);
            });
            for (int i = 0; i < sorted.Length; i++)
            {
                entries[i] = sorted[i];
            }
        }
    }

    // Ascending order for the column.
    private static int Compare(SortColumn column, object a, object b, Pawn pawn)
    {
        Pawn pawnA = (Pawn)OtherPawnField.GetValue(a);
        Pawn pawnB = (Pawn)OtherPawnField.GetValue(b);
        switch (column)
        {
            case SortColumn.Name:
                return string.Compare(pawnA.LabelShort, pawnB.LabelShort, StringComparison.CurrentCultureIgnoreCase);
            case SortColumn.Opinion:
                return SortOpinion(pawnA, (int)OpinionField.GetValue(a), pawn).CompareTo(SortOpinion(pawnB, (int)OpinionField.GetValue(b), pawn));
            case SortColumn.Relevance:
                return SortRelevance(pawnA, pawn).CompareTo(SortRelevance(pawnB, pawn));
            default:
                return 0;
        }
    }

    // Animals have no opinion or relevance; they sort below everyone either way.
    private static float SortOpinion(Pawn other, int opinion, Pawn pawn)
    {
        return other.RaceProps.Humanlike && pawn.RaceProps.Humanlike ? opinion : (sortDescending ? float.MinValue : float.MaxValue);
    }

    private static float SortRelevance(Pawn other, Pawn pawn)
    {
        return other.RaceProps.Humanlike ? RelevanceUtility.Relevance(pawn, other) : (sortDescending ? float.MinValue : float.MaxValue);
    }

    private static void DrawHeader(Rect headerRect, Rect listRect, Pawn pawn)
    {
        // The row width vanilla will use: less the scrollbar when the list scrolls.
        float buttonSpace = (bool)CanDrawTryRomanceMethod.Invoke(null, new object[] { pawn }) ? 38f : 0f;
        float rowWidth = listRect.width;
        if ((float)ListScrollViewHeightField.GetValue(null) > listRect.height - buttonSpace)
        {
            rowWidth -= 16f;
        }
        object[] args = { rowWidth, 0f, 0f, 0f, 0f, 0f };
        CalculateColumnsWidthsMethod.Invoke(null, args);
        float relationsWidth = (float)args[1];
        float pawnLabelWidth = (float)args[2];
        float myOpinionWidth = (float)args[3];
        float hisOpinionWidth = (float)args[4];
        float columnWidth = showRelevance ? RelevanceWidth(rowWidth) : 0f;

        float x = headerRect.x + 5f;
        HeaderCell(new Rect(x, headerRect.y, relationsWidth, HeaderHeight), "PsychologySocialColumnRelation", SortColumn.Default);
        x += relationsWidth;
        HeaderCell(new Rect(x, headerRect.y, pawnLabelWidth, HeaderHeight), "PsychologySocialColumnName", SortColumn.Name);
        x += pawnLabelWidth;
        HeaderCell(new Rect(x, headerRect.y, myOpinionWidth + hisOpinionWidth - columnWidth, HeaderHeight), "PsychologySocialColumnOpinion", SortColumn.Opinion);
        x += myOpinionWidth + hisOpinionWidth - columnWidth;
        if (showRelevance)
        {
            HeaderCell(new Rect(x, headerRect.y, columnWidth, HeaderHeight), "PsychologySocialColumnRelevance", SortColumn.Relevance);
        }
        GUI.color = new Color(1f, 1f, 1f, 0.2f);
        Widgets.DrawLineHorizontal(headerRect.x, headerRect.yMax - 1f, rowWidth);
        GUI.color = Color.white;
    }

    private static void HeaderCell(Rect rect, string labelKey, SortColumn column)
    {
        bool selected = sortColumn == column;
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = selected ? Color.white : Color.gray;
        Rect labelRect = rect;
        if (column != SortColumn.Default)
        {
            labelRect.xMax -= SortIconSize + 2f;
        }
        Widgets.Label(labelRect, labelKey.Translate().Truncate(labelRect.width));
        if (selected && column != SortColumn.Default)
        {
            Rect iconRect = new Rect(rect.xMax - SortIconSize - 2f, rect.y + (rect.height - SortIconSize) / 2f, SortIconSize, SortIconSize);
            GUI.DrawTexture(iconRect, sortDescending ? SortingDescendingIcon : SortingIcon);
        }
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
        Widgets.DrawHighlightIfMouseover(rect);
        if (Widgets.ButtonInvisible(rect))
        {
            if (selected && column != SortColumn.Default)
            {
                sortDescending = !sortDescending;
            }
            else
            {
                sortColumn = column;
                // Names read A-Z first; numbers highest first.
                sortDescending = column != SortColumn.Name;
            }
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            // Recache (and so re-sort) on the next draw.
            CachedForPawnField.SetValue(null, null);
        }
    }
}
