# Bugfix tracker archive

Closed items moved out of the tracker (https://claude.ai/artifact/MxYCi35UNaQG4ZR78XhD2J) on 2026-11-16.
Each is either done (shipped in the commit shown, and written up in the README) or won't fix. The tracker now
holds only unbuilt or untested work.

## Setup and release (7)

### #0.1 Pick the test target

Done (tracker id `p0-1`)

**Where:** Steam currently has RimWorld 1.7.4977 installed; testing 1.6 needs the 1.6 beta branch.

**Plan:** Suggested: fix and test on 1.7 first (the patches that rewrite game code may hit different code there), then confirm on 1.6.

**Notes:** 1.7

### #0.2 Record a baseline log

Won't fix (tracker id `p0-2`)

**Where:** Dev-mode test colony, Harmony debug log on

**Plan:** Save Player.log and the Harmony patch log from the unmodified b4d1036 build so every fix can be compared against them.

**Notes:** 1.7 writes Logs/Player.log under LocalLow/Ludeon Studios/RimWorld by Ludeon Studios (timestamped, ERROR/WARN tags); harmony.log.txt lands beside it when HARMONY_DEBUG=1 is set. Needs a clean mod list: the last 1.7 run loaded three Psychology copies (this repo, Psychology15, Workshop 2016263135) and Core defs failed to resolve. Baseline can use the current bugfix build (d053153), since the only change so far affects other mods.

2026-10-20: superseded by Source/build-test.ps1 (a22b603). Each test build saves a decompiled DLL diff, read together with Player.log after the test.

### #0.3 Working rules: one commit per fix, DLL diff each time

Done (tracker id `p0-3`)

**Where:** New `bugfix` branch off `port-1.6-1.7`

**Plan:** Rebuild 1.6 and 1.7 after every fix; decompile and diff the 1.6 DLL so only the intended methods change.

**Notes:** Branch `bugfix` created off port-1.6-1.7 (at b4d1036).

2026-10-20: in practice: one commit per fix on `bugfix`, build-test.ps1 diff for each in-game test.

### #0.4 Removed features (this update requires a new save)

Done, commit `b9f8d49, e33c0ba` (tracker id `p0-4`)

**Where:** Changelog / Workshop description

**Plan:** Features removed as out of scope or duplicated by vanilla systems. Old saves log one-time 'could not find' errors for the removed classes/defs and the think tree renumbering; vanilla drops those entries.

**Notes:** 1. MAYORS AND ELECTIONS (b9f8d49, #37). Reason: out of scope for a psychology mod; better done as ideoligion roles. Removed: yearly elections (incident, game condition, candidates/platforms, voting gathering), the Mayor hediff and 'Mayor' title, constituent visits to the mayor (LordJob_VisitMayor, meetings, complaint/support thoughts), the mayoral office table and Office room role, WonElection / MayorNoOffice / MayorNoBedroom thoughts, the Vote and Meeting duties, personality-node platform issues, and the Elections settings (enable elections, mayor age, hours between mayor visits).

2. FUNERALS (e33c0ba). Reason: Ideology has its own funeral ritual, and Psychology's funerals had not been able to happen since 1.5 (their only trigger, a Building_Grave patch, was disabled). Removed: funeral planning (PlannedFuneral hediff), the funeral gathering (LordJob_Joinable_Funeral, LordToil_Funeral, Funeral duty), the AttendedFuneral thought and funeral letters/messages, and CompPsychology's 'already buried' state. The disabled Bleeding Heart 'filled a grave' patch is kept for a later re-hook.

### #11 Funerals never happen

Won't fix, commit `e33c0ba` (tracker id `p2-11`)

**Where:** `Psychology/Harmony/Misc/Building_Grave.cs:16`, `Psychology/Main/Funerals/Hediff_Funeral.cs:14`

**Plan:** Re-hook to the current burial notification. While there: the IsInvited check uses Lerp, and `dead` isn't saved.

**Notes:** Obsolete: Psychology's funeral system was removed (Ideology's funeral ritual covers it). See 0.4 Removed features.

### #37 Remove the mayor/election system

Done, commit `b9f8d49` (tracker id `p1-37`)

**Where:** `Psychology/Main/Elections/` (deleted), `PsychologyGameComponent.cs`, settings, defs, translations

**Plan:** Out of scope for the mod; should be an ideoligion role if anything. Removed all code, defs, patches, textures and translations.

**Notes:** Old saves log one-time 'could not find' errors for the Mayor hediff, mayor/election thoughts and OfficeTableMapComponent; vanilla drops them and the next save is clean. Test: load a pre-removal save and confirm only those errors.

### #62 Rename to Psychology Resurrected: same Workshop item or a new one?

Done (tracker id `rel-rename`)

**Where:** `About/About.xml`, `About/PublishedFileId.txt`, `About/Preview.png`

**Plan:** About.xml still says 'Psychology (unofficial) v1.6-1.7 DEV', author Linq, packageId Community.Psychology.UnofficialUpdate, and the 1.3/1.4 description; PublishedFileId.txt points at che_lovek's Workshop item 2016263135, which we can't update. Recommended: new packageId (e.g. tk421storm.PsychologyResurrected), list the old packageId under incompatibleWith, delete PublishedFileId.txt so the first upload creates a new item, and rewrite name/author/description from the README. Saves aren't the cost here: the feature removals already need a new save. Alternative: keep the packageId so existing mod lists pick it up, at the risk of two mods with the same packageId when someone has both.

**Notes:** Decided 2026-11-09: publish as a new Workshop item (About/PublishedFileId.txt removed so the upload creates one).

## Bugs (41)

### #2 Elections can crash if a candidate dies mid-campaign

Won't fix, commit `f195ceb` (tracker id `p1-02`)

**Where:** `Psychology/Main/Elections/GameCondition_Election.cs:133`

**Plan:** Removes from `candidates` while looping over it; loop over a copy.

**Notes:** Fixed in f195ceb, then the whole election system was removed in b9f8d49 (mayor/election removal).

### #3 Error when a mechanoid tends a pawn

Done, commit `70ae273` (tracker id `p1-03`)

**Where:** `Psychology/Harmony/OtherUtilities/TendUtility.cs:13`

**Plan:** `doctor.needs.mood` is null for mech tenders; skip when the doctor has no mood.

**Notes:** Postfix now requires doctor?.needs?.mood != null. DLL diff clean. Awaiting in-game test.

### #4 Error for a race not registered in the species settings

Done, commit `47b0c2b` (tracker id `p1-04`)

**Where:** `Pawn_RelationsTracker.cs:137`, LovinChance, CalculateAgeFactor

**Plan:** Use `SpeciesHelper.GetOrMakeSpeciesSettingsFromThingDef` instead of reading `speciesDict[defName]` directly.

**Notes:** CalculateAgeFactor and AdjustedDrive now use GetOrMakeSpeciesSettingsFromThingDef. Awaiting in-game test. 2026-11-05: tested and approved in game.

### #5 LearnSexuality checks the wrong pawn

Done, commit `2c0f18e` (tracker id `p1-05`)

**Where:** `Psychology/Main/CompPsychology/Pawn_SexualityTracker.cs:143`

**Plan:** Checks PsychologyEnabled on this pawn but reads the other pawn's comp; check the other pawn.

**Notes:** Checks PsychologyEnabled(p). DLL diff clean. Awaiting in-game test.

### #6 Log spam on code that runs constantly

Done, commit `4ce58a8` (tracker id `p1-06`)

**Where:** `SpeciesHelper.cs:387`, `Pawn_SexualityTracker.cs:74`, `JobGiver_ArmSelf`, `JobGiver_GoHunting`, `JobGiver_MakeAdvance`

**Plan:** Remove the Log.Message/Log.Warning calls or limit them to dev mode.

**Notes:** Removed (not dev-gated) the RomanceLifestageAgeCheck/AdjustedDrive messages and the three JobGiver warnings. Awaiting in-game test.

### #7 All Sedentary pawns share one "last moved" record

Done, commit `3274776` (tracker id `p1-07`)

**Where:** `Psychology/Main/ThoughtWorkers/ThoughtWorker_Sedentary.cs:8`

**Plan:** One ThoughtWorker instance serves every pawn; keep the position and tick per pawn.

**Notes:** New PawnStateCache<T> helper (per pawn, cleared on game change, prunes dead/unspawned daily). First check per pawn now starts the timer instead of comparing with (0,0,0). Awaiting in-game test.

### #8 Psyche tab re-added and references re-resolved on every call

Done, commit `caad997` (tracker id `p1-08`)

**Where:** `Psychology/Main/Helpers/SpeciesHelper.cs:195`

**Plan:** Add the tab once (AddDistinct) and skip the full ResolveReferences.

**Notes:** AddDistinct on inspectorTabs + shared instance added to inspectorTabsResolved; no ResolveReferences. Pawnmorpher called this per transformation. Awaiting in-game test (Psyche tab on colonists, corpses).

### #9 Health card edits shared recipe data every time it's drawn

Done, commit `5015aed` (tracker id `p1-09`)

**Where:** `Psychology/Harmony/Recipes/Recipes.cs:13`

**Plan:** Mutates the race's cached AllRecipes and adds CureAnxiety unconditionally; do it once at startup.

**Notes:** Health card patch removed; SpeciesHelper also adds to AllRecipes cache. Behaviour change: unregistered races (animals, psyche-less) no longer get therapy operations on their health card. Awaiting in-game test (Operations tab on a colonist).

### #10 Ideoligion certainty tick patch (highest priority)

Done, commit `760d80f` (tracker id `p2-10`)

**Where:** `Psychology/Harmony/Pawn/Pawn_IdeoTracker.cs:29`

**Plan:** The every-250-ticks prefix plus the 60000→240 transpiler assume per-tick calls; 1.6+ uses IdeoTrackerTickInterval(delta). Measure certainty drift in-game first, then rewrite as a postfix scaled by delta, using the earlier attempts kept in the file.

**Notes:** Removed the TicksGame % 250 == 137 prefix and the 60000 -> 240 transpiler on IdeoTrackerTickInterval; kept the CertaintyChangePerDay postfix (personality drift). In 1.6 the gate left on-screen pawns correct, froze most pawns updating every N ticks (off-screen: 4 in 5 frozen) and ran the rest N (or 5) times too fast, vanilla's mood gain included; it also delayed RecacheIdeoComponents after reforms. Source committed; 1.6 DLL pending (game had it locked). Test: note certainty of on- and off-screen colonists, wait a day, compare with 'certainty change per day' in each pawn's ideoligion tooltip - all should match.

### #12 Marriage-proposal rejection thoughts are vanilla's

Done, commit `b56cb59` (tracker id `p2-12`)

**Where:** `Psychology/Harmony/RomanceAndFamily/InteractionWorker_MarriageProposal.cs:58`

**Plan:** The transpiler was disabled in 1.5; rewrite as a postfix that swaps in the personality-scaled thoughts.

**Notes:** Postfix on Interacted swaps vanilla's RejectedMyProposal/IRejectedTheirProposal for RomanceHelperMethods' scaled versions when no fiance relation exists afterwards. Before this, Psychology's removal of RejectedMyProposal's thoughtToMake meant the rejected pawn got no mood thought at all. Awaiting in-game test: a rejected proposal gives a personality-scaled 'rejected my proposal' opinion and mood thought (and the rejecter a mood thought), no errors.

### #13 Arrest patch disabled

Done, commit `c4c0a51` (tracker id `p2-13`)

**Where:** `Psychology/Harmony/Pawn/Pawn.cs:19`

**Plan:** Reimplement as a postfix on the 1.6+ arrest-chance calculation.

**Notes:** Postfix on Pawn.GetAcceptArrestChance; vanilla's automatic cases and kind factor kept. New setting 'Peaceful arrest base chance (%)', slider 0-50, default 2, copied into the stat's skill-need base so the info card matches. Examples at neutral opinion: Social 10 ~26%, Social 20 ~51%; x1.5 same faction, x0.2 in a mental state. Awaiting in-game test: the arrest float menu / chance reflects opinion and Social; changing the slider changes the stat on the arrester's info card.

### #14 Corpse desensitisation can never fire

Done, commit `d525e29` (tracker id `p2-14`)

**Where:** `Psychology/Harmony/Pawn/PawnObserver.cs:13`

**Plan:** Target the current GiveObservedThought(Pawn observer) signature; it also compares AteCorpse by mistake.

**Notes:** Since Ideology corpses give a history event (ObservedLayingCorpse/RottingCorpse), not a thought, and PawnObserver calls it in a local function, so the transpiler is replaced with a postfix on Corpse.GiveObservedHistoryEvent. Chance unchanged (1 in 1000 per pawn per ~5-hour slot). Hard to test naturally; can be checked by temporarily forcing the roll.

### #15 Patches that PatchAll silently skips

Done (tracker id `p2-15`)

**Where:** `Psychology/Harmony/Interaction/InteractionWorker_ConvertIdeoAttempt.cs:15`

**Plan:** Add the missing [HarmonyPostfix] attributes (conversion weight/chance). Conversion behaviour will change noticeably, so test.

**Notes:** The MapParent.Abandon half (remove mayor on abandon) went away with the mayor/election removal (b9f8d49). 2026-11-06 built (uncommitted, compiles 1.6/1.7): both patches on, 2^x factors (0.25x-4x, average 1x), uncapped with the ideoligion-fit factor (x16 ok per user). Weight (random attempts only): Outspoken+Judgmental+Moralistic+Trusting-2. Certainty (random, warden, Convert ability): Cool+Naive+Experimental-Nostalgic-1 (Experimental flipped to help conversion). Psyche checks on all, incl. the active MemesVsTraits patch. Convert tooltip: 'Persuasion and openness' line with initiator/recipient parts; old line relabelled 'Personality vs ideoligions'. Debug: '<pawn> tried to convert <pawn>: ...' per attempt.

### #16 Add-a-trait check is reversed

Done, commit `0e4490a` (tracker id `p3-16`)

**Where:** `Psychology/Main/Helpers/PsycheHelper.cs:374`

**Plan:** TryGainTraitDef returns early when the pawn does NOT have the trait; invert the condition.

**Notes:** Behaviour change: with Kinsey OFF, CorrectTraitsForPawnKinseyDisabled now really adds Bisexual/Gay/Asexual on load (it never could before). Made Asexual exclusive of Bisexual/Gay. A pawn already holding Asexual with sexDrive >= 0.1 can still gain Bi/Gay alongside it (unchanged). Awaiting in-game test with Kinsey off.

### #17 Antidepressants never halve the bad trait moods

Done, commit `30b3bef` (tracker id `p3-17`)

**Where:** `Psychology/Main/ThoughtWorkers/ThoughtWorker_AlwaysActivePsychology.cs:8`

**Plan:** Tests baseOpinionOffset on mood thoughts; test baseMoodEffect instead.

**Notes:** Checks baseMoodEffect < 0. Affects Pessimist, Depressive, Tortured Artist (patched in ThoughtPatches.xml). Awaiting in-game test: pawn with Antidepressants shows half the trait mood penalty.

### #18 Date cooldown mixes two game clocks

Done, commit `29645c7` (tracker id `p3-18`)

**Where:** `Psychology/Main/Conversations/Rendezvous/InteractionWorker_PlanDate.cs:35`

**Plan:** lastDateTick is stored as TicksAbs but compared with TicksGame; use one clock.

**Notes:** Compares with TicksAbs; cooldown is now 7 days after the planned date. Awaiting in-game test.

### #19 Conversation memory sort is thrown away

Done, commit `064c82e` (tracker id `p3-19`)

**Where:** `Psychology/Main/Conversations/Hediff_Conversation.cs:331`

**Plan:** The OrderByDescending result is discarded, so the kept memories are just the first ones found.

**Notes:** Sorted by |opinion|, everything past the 9th expires. Awaiting in-game test (hard to see directly; watch for errors once a pair has 10+ conversation memories).

### #21 Mayor visits off in a new colony until reload

Won't fix, commit `b9f8d49` (tracker id `p3-21`)

**Where:** `Psychology/PsychologyGameComponent.cs:40`

**Plan:** visitMayorChanceFactor is only set in LoadedGame(); also set it on a new game.

**Notes:** Obsolete: mayor/election system removed.

### #22 DrugFree treatment never ends a running binge

Done, commit `a3d6e9b` (tracker id `p3-22`)

**Where:** `Psychology/Main/Medical/Treatments/Hediff_DrugFree.cs:12`

**Plan:** The class isn't used by the HediffDef. Wire it up (hediffClass or a comp) and end the state with RecoverFromState(), not PostEnd().

**Notes:** Hediff_DrugFree is now DrugFree's hediffClass (HediffWithComps); checks MentalState_BingingDrug (covers modded drug binges) every 250 ticks and calls RecoverFromState. Old saves keep their DrugFree as plain HediffWithComps. Also: old code used wrong def names (BingingDrugMajor vs vanilla Binging_DrugMajor). Test: dev-force a drug binge on a DrugFree pawn - it ends within a few seconds.

### #23 Vote cell check is a placeholder

Won't fix, commit `b9f8d49` (tracker id `p3-23`)

**Where:** `Psychology/Main/Elections/JobGiver_Vote.cs:31`

**Plan:** Rejects cells with x <= z (about half of them); replace with a real standable/reachable check near the spot.

**Notes:** Obsolete: mayor/election system removed.

### #24 Romance check tests the initiator twice

Done, commit `5bd99d3` (tracker id `p3-24`)

**Where:** `Psychology/Harmony/RomanceAndFamily/InteractionWorker_RomanceAttempt.cs:326`

**Plan:** Should be initiator || recipient (PartnerFactor).

**Notes:** Recipient without a psyche now gives PartnerFactor 0 instead of throwing; whether it should fall through to vanilla instead is #30's decision. Awaiting in-game test.

### #27 Votes keyed by short name

Won't fix, commit `b9f8d49` (tracker id `p3-27`)

**Where:** `Psychology/Main/Elections/`

**Plan:** Two pawns with the same LabelShort would share votes; key by pawn instead.

**Notes:** Obsolete: mayor/election system removed.

### #32 Comfort gain 15x per tick

Done (tracker id `p4-32`)

**Where:** GainComfortFromCellIfPossible call in the sleep/rest patches

**Plan:** A per-tick action passes delta 15 (shipped in 1.6). Change it to 1?

**Notes:** 2026-11-09 built (uncommitted, compiles 1.6/1.7): JobDriver_DoLovinCasual rebuilt on vanilla's JobDriver_Lovin. Uses Toils_LayDown.LayDown (comfort per tick interval, proper lying posture, KeepLyingDown), delta-based ticks, sets canLovinTick via vanilla's GenerateRandomMinTicksToNextLovin (with our patch), vanilla pregnancy + gene-set check and message, null-safe cheating notice (no Ideology / no mood need). Router: hookups and affairs blocked when lovin' isn't possible or a pawn is on lovin' cooldown. Test: an affair/hookup lies down in bed, hearts, finishes with Got some lovin', no errors; no second hookup right after.

### #34 Individuality thought throws "Collection was modified"

Done, commit `fe13c87` (tracker id `p1-34`)

**Where:** `Psychology/Main/ThoughtWorkers/ThoughtWorker_Individuality.cs:44`

**Plan:** CurrentStateInternal calls p.needs.mood.thoughts.GetAllMoodThoughts() while vanilla is already enumerating the pawn's situational thoughts, so the list is rebuilt mid-enumeration. Read the expectation level with ExpectationsUtility.CurrentExpectationFor(p) instead of fetching all mood thoughts.

**Notes:** Uses ExpectationsUtility.CurrentExpectationFor (skipped for slaves, like vanilla). Awaiting in-game test.

### #35 Individuality lastTick dictionary never pruned

Done, commit `fe13c87` (tracker id `p1-35`)

**Where:** `Psychology/Main/ThoughtWorkers/ThoughtWorker_Individuality.cs:13`

**Plan:** lastTick is keyed by Pawn and entries are never removed, so dead/departed pawns are held for the whole session (and across loads, since the worker is a def singleton). Prune entries for destroyed/despawned pawns periodically, or key per-pawn state elsewhere.

**Notes:** Fixed with #34 via PawnStateCache. Low expectations now also clear the cached stage (it used to keep showing the last one until the next recheck).

### #36 ButtonPsyche.dds fails to load at startup

Done, commit `faad666` (tracker id `p1-36`)

**Where:** `Common/Textures/Buttons/ButtonPsyche.dds`

**Plan:** BC7-compressed texture whose dimensions aren't multiples of 4, so Unity throws "Failed to create texture because of invalid parameters". Re-export at a multiple-of-4 size (or ship a PNG instead).

**Notes:** Removed the 22x22 BC7 DDS; the identical 22x22 PNG is now what loads. Awaiting check: no 'Failed to create texture' at startup, Psyche button still shows.

### #38 Panic attack errors (thought + NRE)

Done, commit `d7003ed` (tracker id `p1-38`)

**Where:** `Psychology/Main/MentalStates/MentalState_PanicAttack.cs:46`, `Common/Defs/ThoughtDefs/Thoughts_Situation_Special.xml`

**Plan:** PanicAttack ThoughtDef wasn't a memory ('PanicAttack is not a memory thought'); MentalStateTick NRE on pawn.jobs.curJob.def and fell through after RecoverFromState; countdown ignored delta.

**Notes:** Seen 2x in the 2026-10-17 1.6 log (Pixie). Source d7003ed, DLLs 923a47c. Awaiting in-game test: trigger a panic attack (dev: Anxiety hediff / mental state) - thought appears, no errors, attack ends normally.

### #39 Failed treatment throws InvalidCastException

Done, commit `d76ac8b` (tracker id `p1-39`)

**Where:** `Psychology/Main/Medical/Treatments/Recipe_Treatment.cs:75`, `Common/Defs/ThoughtDefs/Thoughts_Memory_Misc.xml` (TreatmentFailed)

**Plan:** TreatmentFailed ThoughtDef had no thoughtClass, so the cast to Thought_TreatmentFailed failed whenever a treatment failed. Set thoughtClass; type-check instead of casting.

**Notes:** Seen 2026-10-17: Treat Depression on Philly (Tortured Artist, which is a listed depression treatment - showing up was correct). Source d76ac8b, DLLs ea03c01. Awaiting in-game test: a failed treatment gives '<illness> treatment failed' thought and blocks retry for 2 days.

### #40 Cure Anxiety success shows no message

Done, commit `78f8378` (tracker id `p1-40`)

**Where:** `Psychology/Main/Medical/Treatments/Recipe_CureAnxiety.cs:19`

**Plan:** Send 'X has successfully cured Y's anxiety' (new key MessageCuredAnxiety, English only; other languages fall back to English).

**Notes:** Source 78f8378, DLLs ea03c01. Awaiting in-game test: successful Cure Anxiety shows the message and removes Anxiety.

### #41 Conversation NRE when a pawn leaves the map

Done, commit `c9a2b03` (tracker id `p1-41`)

**Where:** `Psychology/Main/Conversations/Hediff_Conversation.cs:176`

**Plan:** Despawning nulls pawn.interactions; PostRemoved called CheckSocialFightStart on it. Only roll for a fight while both pawns are spawned.

**Notes:** Seen 2026-10-17 (Roan leaving map). Source c9a2b03, DLLs ea03c01. Awaiting in-game test: a visitor/caravan pawn leaves mid-conversation - no error, opinion thought still applied.

### #43 Psyche tab: dev-mode edit panel throws away the card cache every GUI pass

Done, commit `9e9dfa2` (tracker id `p3-43`)

**Where:** `Psychology/Main/GUI/EditPsycheUtility.cs` (end of DrawEditPsyche: `PsycheCardUtility.Ticker = -1;`)

**Plan:** Only invalidate the card when a slider or button actually changed a value (compare kinsey/drives/rawRating before and after, or set a 'dirty' flag in the slider/button branches).

**Notes:** Edit panel calls PsycheCardUtility.RequestRefresh() only when a slider/button changed a value. Awaiting in-game check: dev-mode Psyche tab feels light; edits still show immediately.

### #44 Psyche tab: cache lifetime counts GUI passes, not time

Done, commit `9e9dfa2` (tracker id `p3-44`)

**Where:** `Psychology/Main/GUI/PsycheCardUtility.cs` CheckIfCachedChanged (MaxTicks = 1000, Ticker--)

**Plan:** Refresh on a real-time or game-tick interval (e.g. once a second, or when TicksGame has moved 250+), plus when the pawn, display options, or the pawn's traits/skills change. Only call CalculateAdjustedRatings on refresh.

**Notes:** Refresh once a second of real time, or at once on pawn/display-option change or RequestRefresh (also used by Indoctrinate).

### #45 Psyche tab: Big Five radar rebuilt and re-translated every pass

Done, commit `9e9dfa2` (tracker id `p3-45`)

**Where:** `PsycheCardUtility.DrawBigFive`

**Plan:** Cache the translated/bolded axis letters and their CalcSize results (they only depend on language and font size), compute the radar geometry once per layout (rect change) instead of allocating new vertex/triangle lists each pass, and skip the line/polygon drawing on non-Repaint events.

**Notes:** Labels/sizes built once; rings, wedges and label rects on centre/radius change; filled polygon on refresh; lines only on Repaint.

### #46 Psyche tab: small per-pass recomputation

Done, commit `9e9dfa2` (tracker id `p3-46`)

**Where:** `ITab_Pawn_Psyche.FillTab`, `EditPsycheUtility.CalculateEditWidth`, `PsycheCardUtility.DrawPsycheCard` (sexuality panel)

**Plan:** Compute the edit panel width/title once per pawn (it's called twice per pass and does Name.ToStringFull + a Medium-font CalcHeight); build the Kinsey/drive label strings on cache refresh instead of each pass.

**Notes:** Edit width/title cached per pawn/name; Kinsey and drive labels built on refresh.

### #47 Psyche tab: word cloud layout cost on rebuild

Done, commit `9e9dfa2` (tracker id `p3-47`)

**Where:** `PsycheCardUtility.PersonalityWordCloud`

**Plan:** After #43/#44 it only runs on real refreshes; additionally cache each node's text size per font size and skip re-layout when the node order hasn't changed (ratings drift slowly), so a refresh only re-lays out when the ranking actually changes.

**Notes:** Partial (enough for now): the word cloud keeps its layout when the pawn, area and words are unchanged, so most refreshes skip the spiral search. Per-font text-size caching not done.

### #48 Hunting trip break logs 'did not have work settings initialized'

Done, commit `ceb060e` (tracker id `p1-48`)

**Where:** `Psychology/Main/MentalStates/Workers/MentalStateWorker_HuntingTrip.cs:16`

**Plan:** StateCanOccur asked workSettings.WorkIsActive(Hunting) for pawns that never work (visitors, traders, raiders). Require workSettings?.EverWork first.

**Notes:** Seen 2026-10-17 (Rose, during a random mental break check). Source ceb060e, DLLs in the rebuild after e33c0ba. Awaiting in-game test: visitors/traders on the map no longer log this error.

### #51 'Null key while loading dictionary ... knownSexualities' on load

Done, commit `266c023` (tracker id `p2-knownsex`)

**Where:** `Main/CompPsychology/Pawn_SexualityTracker.cs` ExposeData

**Plan:** Prune discarded pawns from knownSexualities before saving; load with logNullErrors: false (null keys are skipped anyway).

**Notes:** Pre-existing: remembered pawns get discarded by world pawn clean-up. Harmless besides the log. Both DLLs built.

### #52 Date start: NRE in JobGiver_SpendTimeTogether; sleepers never miss dates

Done, commit `6169a7a` (tracker id `p2-datestart`)

**Where:** `Main/Conversations/Rendezvous/JobGiver_SpendTimeTogether.cs`, `Hediff_PlannedDate.cs`

**Plan:** Null-safe friend.CurJob (null right after the date starts) plus lord toil / joy need guards. Check who's awake before stopping jobs; only stop jobs and pull pawns from other lords when the date actually starts.

**Notes:** Pre-existing. Found via the dev romance menu: forced date night with a sleeping pawn woke them and errored. Both DLLs built.

### #64 Check Workshop reports: anxiety too common, panic attacks end at once

Done (tracker id `bug-anxiety`)

**Where:** `Common/Defs/HediffGiverSetDefs/HediffGiverSets.xml`, `Hediff_Anxiety`, PTSD path, `MentalState_PanicAttack`

**Plan:** Workshop comments on the 1.6 release: 'everyone is getting anxiety even when living in a colony that looks like Vegas' (Sep 2025) and 'anxiety attacks just happen and stop at the same time' (Aug 2025). Check the anxiety giver rates and the PTSD-after-break chance against 1.6's break frequency; confirm #38 (d7003ed) fixed the instant-ending attacks.

**Notes:** Found the 'stop at once' cause (uncommitted): tended anxiety ended every panic attack at its first check (~4 s) with 'MTBEventOccurs with nevative mtb' — MentalState_PanicAttack read CurStage.mentalBreakMtbDays, which Anxiety's stages never set (-1), and vanilla returns true for a negative MTB. Now reads the stage's PanicAttack mentalStateGiver MTB (Hediff_Anxiety.PanicAttackMtbDays). Same bug had silently disabled the sleep/nightmare roll in Hediff_Anxiety.Tick; turned on (vanilla givers can't start a state in a sleeping pawn, so it covers sleep). Anxiety now saves cooldownIntervalTracker + lastAttackTick. With 'Print debug info' on, each attack logs reason (nightmare vs hediff), stage, severity, MTB, tended, days since last; end logs duration. Monitor frequency in game. Open: tending now barely shortens attacks (tended MTB 1-8 days vs the state's own 0.1-day recovery); 'anxiety too common' not yet checked. 2026-11-05: tested and approved in game.

### #77 Psychiatric treatment threw NullReferenceException for a patient without a comfort need

Done (tracker id `bug-treatment-comfort`)

**Where:** Recipe_Treatment.CheckTreatmentFail / ApplyOnPawn / GetPartsToApplyOn

**Plan:** CheckTreatmentFail read patient.needs.comfort.CurLevel; vanilla's Comfort need exists only for colonists and prisoners and is removed by the Ideology 'Comfort: ignored' precept, so treating e.g. a guest or a comfort-ignoring pawn threw and the operation never finished. Now a patient without the need counts their bed's Comfort stat (0.5 if not in a bed). Also guarded the failed-treatment memory and the retry check for pawns without a mood need.

**Notes:** Reported 2026-10-31 (pyromania treatment, surgeon Ela). Tested in game and approved by the user 2026-11-01.

### #79 'Stress trauma' letters for pawns off every map

Done (tracker id `bug-offmap-anxiety`)

**Where:** `Harmony/MentalState/MentalBreaker.cs`, `MentalStateWorker_PanicAttack`, `Hediff_Anxiety.Tick`

**Plan:** World pawns (not on any map, not in a caravan) still tick in vanilla and can have extreme mood breaks; Psychology's break postfix then rolled anxiety and always sent the 'Stress trauma' letter. Gate anxiety-from-breaks, panic attacks (worker StateCanOccur, covers the stages' vanilla givers) and Anxiety's sleep roll to Spawned or caravan members; letter only if PawnUtility.ShouldSendNotificationAbout.

**Notes:** 2026-11-06: user saw two 'Stress trauma' letters for pawns not on any loaded map. Built (uncommitted, compiles 1.6/1.7). Player caravans still count, since vanilla gives them mental breaks too.

## Compatibility (8)

### #1 Startup removes every mod's patches on 7 vanilla methods

Done, commit `d053153` (tracker id `p1-01`)

**Where:** `Psychology/Harmony/HarmonyInitialize.cs:14`

**Plan:** Recommended: drop the unpatching and let Harmony's normal coexistence apply. Alternative: unpatch only Psychology's own ID. See the background note above.

**Notes:** Decision: remove the unpatching entirely. All seven Unpatch calls removed; DLL diff shows only HarmonyInitialize changed. Builds for 1.6 and 1.7. Not yet tested in-game: if a specific mod clashes with Psychology's romance formulas, mark it incompatible in About.xml or add a targeted fix by its Harmony ID.

### #25 Humanoid Alien Races compat never applies

Done, commit `8850d60, 15268d4` (tracker id `p3-25`)

**Where:** `PsychologyAlienRace/AlienRace_Patches.cs:18`, `:59`

**Plan:** Patching code is in an instance constructor nothing calls; make it static. AlienRaceAgeCurvePostfix also needs `ref SimpleCurve __result`.

**Notes:** First fix (8850d60) broke startup with HAR active (patching SpeciesHelper from the Mod constructor ran its static constructor too early). 15268d4 moves both hooks to AlienRaceHooks (no static state); DLLs 23002f3. Verified 2026-10-17: clean startup, 'Psychology: applied Humanoid Alien Races patches', Ratkin and other HAR races registered. The remaining HAR NRE in ThingDef_AlienRace.ResolveReferences has no Psychology frames (a race mod's).

### #26 XML fixes

Done, commit `b6be9db, e4dfd05` (tracker id `p3-26`)

**Where:** `Psychology/Main/Helpers/CustomXMLPatchOperations.cs:117`, `Common/Patches/ThoughtPatches.xml`

**Plan:** Remove the RapportBuilt patch that errors at every startup; restore the HAR ideology patch dropped in 1.5; fix the PatchOperationConversationDurationDays error label.

**Notes:** RapportBuilt patch kept (exists in 1.6; succeeds quietly where missing); HAR+Ideology personality certainty patches restored to Common/Mods/HumanoidAlienRaces; error label fixed. DLLs cac33a7. Test with HAR + Ideology: no patch errors at startup.

### #53 Kinsey trait-conversion logged as error

Done, commit `5747715` (tracker id `p2-kinseytrait`)

**Where:** Harmony/Misc/TraitSet.cs GainTrait_KinseyEnabledPrefix

**Plan:** Converting Gay/Bisexual/Asexual added by other mods (HAR forced traits) is intended; Log.Error downgraded to PsychologyDebug.Log.

**Notes:** Seen with Crash Landing + Humanoid Alien Races pawn generation.

### #54 Intimacy mod: Psychology talks didn't raise the intimacy need

Done, commit `139828e, 9480203, 1275f0c` (tracker id `p2-intimacy`)

**Where:** Common/Mods/Intimacy/Patches/IntimacyPatches.xml, LoadFolders.xml, Main/Helpers/IntimacyCompat.cs, Main/Conversations/Hediff_Conversation.cs

**Plan:** When Intimacy is active: Conversation, HangOut, PlanDate, AskOutOnDate marked as intimate interactions (+0.01 each); HangOut (date) duty blocks Intimacy's lovin, allows its social activity. 2026-10-19: the markers alone did nothing, because Intimacy gains need only in a postfix on the base InteractionWorker.Interacted, and all four Psychology workers override Interacted. They now call base.Interacted first (9480203). Conversation length: Intimacy counts the Conversation only when it starts, so length didn't matter. Now when a talk ends (Hediff_Conversation.GiveIntimacyForLength) both pawns get up to +4% more via Intimacy's GainSocialIntimacy (reflection, IntimacyCompat; 70% social cap kept), on the opinion's length curve: short <1%, 0.5 h ~1.6%, epic 2.5 h ~3.7% (1275f0c).

**Notes:** Test 1 (139828e): bar still not rising after chitchat/conversations. Conversation: fixed as above. Chitchat doesn't override Interacted, so it should already give +1% (each pawn), but only up to Intimacy's 70% social cap, and default decay is 16%/day x SEX_IntimacyNeedRate, so roughly 10-15 chitchats a day can't keep up; the bar falls more slowly instead of rising. To verify: temporarily set Intimacy decay to 0 and watch a pawn below 70%. Not fixable by us: vanilla RomanceAttempt and MarriageProposal also override Interacted, so Intimacy's own markers on them never fire (and routed romance attempts give nothing either).

### #63 Turn on RimWorld 1.7 in About.xml

Done (tracker id `compat-17`)

**Where:** `About/About.xml` supportedVersions (1.7 is commented out with a TODO)

**Plan:** 1.7 DLLs are built with every rebuild, but About.xml only lists 1.6, so 1.7 shows the mod as outdated. Run one build-test.ps1 -Version 1.7 session (Psyche tab, a conversation, a date, the settings window), then uncomment 1.7.

**Notes:** 2026-11-09: About.xml already lists 1.6 and 1.7.

### #81 Way Better Romance: marked incompatible

Done (tracker id `compat-wbr`)

**Where:** Workshop 2877731755; Harmony/RomanceAndFamily/*, Kinsey (TraitSet.GainTrait), Main/LovinCasual, Main/Conversations/Rendezvous

**Plan:** Way Better Romance (divineDerivative.Romance) replaces the same systems as Psychology: orientation (its own traits + tab vs our Kinsey), attraction (SecondaryLovinChanceFactor), romance attempt (weight, factors, cheating, psychic bond), dates (JoyGiver_Date), hookups, marriage proposals, breakups, lovin' timing, family generation (ChanceOfBecomingChildOf etc.), growth moments. Its About.xml lists community.psychology.unofficialupdate as incompatible. Option A (RC): add divineDerivative.Romance to our incompatibleWith. Option B (later, medium-large): a 'WBR active' mode that turns off Kinsey and ~30 romance/family patches (Harmony Prepare() gates) plus our romance interactions (courtship, second dates, date nights, social romance, routing), keeping personality, conversations and the rest.

**Notes:** 2026-11-08: user chose option A. divineDerivative.Romance added to About.xml incompatibleWith; About description and README say so (uncommitted). Option B (a WBR mode) not planned.

### #82 Other popular romance and personality mods

Done (tracker id `compat-romance-survey`)

**Where:** Steam Workshop

**Plan:** Next candidates by Workshop subscribers (2026-11-08, 1.6): Less Stupid Romance Attempt (Continued) 64k, No Hopeless Romance 37k, Romance Tweaks 17k: small patches on the romance attempt chance, which Psychology replaces; subscribe, decompile, then either make our prefixes play nicely or mark incompatible. Rational Romance (Continued) 34k and Rational Romance 2 (Continued) 10k: full overhauls with orientation traits, like Way Better Romance; mark incompatible. Personality mods 1-2-3 Personalities M1 50k / M2 21k and Rimpsyche 29k: a second personality system, decide incompatible or coexist. Already handled: Romance on the Rim 225k, Intimacy 77k, Way Better Romance 52k (incompatible). Harmless: Wider Marriage Spot, Adoptive Relationships, Less Rebuff.

**Notes:** Decided 2026-11-09. Incompatible (About.xml incompatibleWith): Mlie.RationalRomance, Mlie.RationalRomance2, hahkethomemah.simplepersonalities (1-2-3 Personalities M1; M2 depends on it), Maux36.Rimpsyche. Compatible: NHR #83, LSRA #84, Romance Tweaks #85.

## Enhancements (24)

### #20 Lovin interval follows the age curve (was: age-curve rescaling has no effect)

Done, commit `bbdbcfc` (tracker id `p3-20`)

**Where:** `Psychology/Main/LovinCasual/RomanceUtility.cs:192`

**Plan:** Decision: time between lovins matches the lovin age curve, scaled by libido and a new 'Lovin frequency' setting. Removed RescaleCurve / CalculateMeanOfCurve / GetRescaledCurve.

**Notes:** VANILLA -> PSYCHOLOGY LOVIN SUMMARY

The curve: vanilla JobDriver_Lovin.LovinIntervalHoursFromAgeCurve, in hours: age 16-22 = 1.5, 30 = 4, 50 = 12, 75 = 36 (linear between). A HAR race can supply its own (lovinIntervalHoursFromAge, applied since #25).

Vanilla: chance-based wait = 12 h x 1/FlatHill(age) per pawn (flat 16-25, falls to 0.2 at 80) / attraction / opinion; after lovin, a cooldown of curve(age) hours.

Psychology before (shipped): wait = 0.5 x sqrt(m1 x m2) / 12 x sqrt(curve1) x sqrt(curve2) x (0.8/drive per pawn, Kinsey on) / attraction / opinion, where m = curve mean (computed as 5.62 because the last segment was skipped; RescaleCurve was a no-op). Cooldown fixed at 0.5 x m = 2.81 h. Ageless species: base 0 -> lovin at every check.

Psychology now: wait = (1 / Lovin frequency) x sqrt(curve1 x curve2) x (0.8/drive per pawn, Kinsey on) x pain/consciousness/genes / attraction / opinion. Curve hours = race curve at age, else vanilla curve at the human-equivalent age (age x 16 / species min lovin age); ageless species use the curve's prime value (1.5 h). Drive 0 = no lovin. Cooldown = curve hours x gene/hediff lovin factors / Lovin frequency, randomised, min 0.5 h (vanilla's rule, race-aware).

Examples (two humans, drive 0.8, Lovin frequency 1, before attraction/opinion):
Ages 20/20: vanilla 12 h | before 0.35 h | now 1.5 h (cooldown: vanilla 1.5, before 2.81, now 1.5)
Ages 25/25: vanilla 12 h | before 0.57 h | now 2.44 h (cooldown 2.44 / 2.81 / 2.44)
Ages 35/35: vanilla 16.4 h | before 1.4 h | now 6 h (cooldown 6 / 2.81 / 6)
Ages 50/50: vanilla 29.6 h | before 2.81 h | now 12 h (cooldown 12 / 2.81 / 12)
Ages 75/75: vanilla 161 h | before 8.4 h | now 36 h (cooldown 36 / 2.81 / 36)
Ages 25/50: vanilla 18.9 h | before 1.27 h | now 5.41 h
Half the sex drive (0.4) doubles that pawn's share: 25/25 with one partner at 0.4 = 4.9 h. Lovin frequency 2 halves every wait and cooldown.

Net: about 4.3x less frequent than the shipped build at every age, still 2.5-5x more frequent than vanilla; old pawns slow down much more than before. Lovin still only happens in bed, so real rates are lower than the waits suggest.

### #28 Cheating: one model for romance attempts and hookups (was: cheating logic inverted)

Done, commit `eb9b1b8` (tracker id `p4-28`)

**Where:** `Psychology/Main/LovinCasual/RomanceUtility.cs:367`

**Plan:** RomanceUtility.CheatChance(pawn, partner) = 'Cheating chance (%)' setting (slider 0-100, default 50) x opinion curve x personality, capped at 1. Opinion: normal pawns use Psychology's Romantic-shaped curve (0 at >= 50 - 40r, 1 at <= -50 + 25r, r = 2 x Romantic - 1); Lechers 70->15 same map, 100->50 apart. Personality: 2^((Experimental-0.5) - (Moralistic-0.5) - (Pure-0.5)), ~x0.35..x2.8. Codependent 0. Used by romance attempt selection weight (initiator with a partner; same ideo/Polygamous gates, Lechers included now) and by hookups (WillPawnContinue).

**Notes:** Vanilla has no ongoing affair: a successful romance attempt by/with a partnered pawn makes both leave their partners, who get CheatedOnMe. Old hookup check refused when Rand x 0.0005 < factor, so pawns only cheated on partners they liked (>= 30). Example at 50%: average pawn 0% at +50 opinion of partner, 25% at 0, 50% at -50. Recipient side (Psychology's PartnerFactor) unchanged. Source eb9b1b8; 1.6 DLL pending (game had it locked). Hookups themselves are still off (#29).

### #29.1 Romance stage 1: building blocks, memories, settings

Done, commit `bd9b7dd` (tracker id `p4-29-1`)

**Where:** `Main/LovinCasual/RomanceUtility.cs`, `PsychologySettings.cs`, `Thoughts_Memory_Social.xml`

**Plan:** RomanticIntent, Compatibility, GoodDateCount/GoodHookupCount, RomanceHistoryFactor, DateQuality, GainDateMemory/GainHookupMemory (sliding opinion, label by sign), BeautyFactor, TryFireRomanceAttempt. Settings: courtship chance, good/bad date opinion, romance after date base + per good date, spontaneous romance, fun/awful hookup opinion; save + show hookup rate and min hookup opinion (were neither).

**Notes:** Tested in game; closed 2026-11-09.

### #29.2 Romance stage 2: courtship dates + talking on dates

Done, commit `bd9b7dd, 926139a` (tracker id `p4-29-2`)

**Where:** `Main/Conversations/Rendezvous/*`

**Plan:** Rename InteractionWorker_PlanDate -> InteractionWorker_PlanDateNight; new InteractionWorker_AskOutOnDate; shared PlanDateFor(initiator, recipient, courtship); Hediff_PlannedDate courtship flag; letters 'date' vs 'date night'; LordToil_HangOut makes the pair talk at SuperActive rate.

**Notes:** InteractionDef defName stays PlanDate (only the worker class and texts changed), so saves and play logs keep working. Courtship cooldown 3 days, date night 7. Testing aids (926139a): 'DEV: Romance' gizmo on colonists in dev mode (force by intent, start planned date now, finish date now) and 'Print debug info' setting -> [Psychology] log lines. Awaiting in-game test. 2026-11-05: tested and approved in game.

### #29.3 Romance stage 3: end-of-date quality + romance roll

Done, commit `bd9b7dd` (tracker id `p4-29-3`)

**Where:** `LordJob_Date.cs`

**Plan:** DateQuality -> date memory both ways; courtship dates that went well roll base x mood x opinion x (1 + bonus x good dates) and fire TryFireRomanceAttempt.

**Notes:** DateQuality = 0.1 + 0.5 compat + 0.3 (2 mood - 1) + 0.2 opinion/100 + rand(+/-0.3). Romance attempt fired through the worker directly (with log, bubble and letter). Awaiting in-game test. 2026-11-05: tested and approved in game.

### #29.5 Romance stage 5: hookups on

Done (tracker id `p4-29-5`)

**Where:** `Joy_Romance.xml`, `Main/LovinCasual/*`

**Plan:** baseChance 1; propose = sex drive x BeautyFactor x gender attraction; accept = target sex drive x asker beauty x opinion x CheatChance if partnered; result = lovin mood + fun/awful hookup opinion (compatibility, drive match, random).

**Notes:** 2026-11-09: recreation path removed for good (JoyGiver_CasualHookup, JobDriver_LeadHookup, Comp_PartnerList, TryHookup JoyGiverDef, LeadHookup JobDef, TriedHookupWith InteractionDef; FindAttractivePawns/WillPawnContinue/IsHookupAppealing). Hookups only come from routed romance attempts. FindHookupBed moved to RomanceUtility (skips medical/prisoner/forbidden/occupied beds). Built (uncommitted, compiles 1.6/1.7): hookup memories HookupWentWell 'fun hookup' / HookupWentBadly 'awful hookup' (10 days, 3 per pawn, x0.75 stacking), quality = 0.1 + 0.4 compat + 0.3 drive match + 0.2 (2 attraction - 1) +/- 0.3, scaled by the date opinion sliders; fun hookups count with good dates in CourtshipHistory (romantic intent, ask weight, acceptance), not in romance-after-date or second dates. Debug line '<pawn> rates the hookup with <other>'. Still to do: hookup-rate slider (hookupRateMultiplier has no UI).

### #29.7 Dates: handle married and lover couples

Done (tracker id `p4-29-7`)

**Where:** `LordJob_Date.cs`, `InteractionWorker_PlanDateNight.cs`

**Plan:** Date night outcome for couples (currently a flat 'went on a date' +10), distinct for spouses vs lovers.

**Notes:** To decide: quality-scaled outcome like courtship? Lovers' good dates raising proposal odds (as good dates raise romance odds)? 2026-11-05: Built (uncommitted): date nights use DateQuality + GainDateMemory like courtship dates (good/bad date memory, sliding opinion), with DateNightWentWell/WentWellForOne/WentBadly messages. Not put in the date history. WentOnDate def kept only for old saves. Proposal odds from good date nights left for the marriage ideas.

### #29.9 Dates: no romance attempts during a date

Done (tracker id `p4-29-9`)

**Where:** `LordToil_HangOut.cs` / romance attempt selection weight

**Plan:** Block the random RomanceAttempt between the pair while on a date (the end-of-date roll decides romance).

**Notes:** To decide: for couples, redirect to lovin' (the date already sends lovers to bed now and then)? 2026-11-05: Built (uncommitted): new RomanceAttemptType.DateLovin. Partners on a date together get romance attempt weight 0.04 x sex drive x lovin frequency (was 0), one invitation per date (LordJob_Date.lovinAsked, saved). Gates: lovin possible (GetLovinMtbHours), both past canLovinTick, ideoligion allows lovin outside marriage unless married, a shared non-medical bed for two. Accept = (0.1 + 0.9 sex drive) x mood (0.5-1.2) x opinion (0.3 at -20 to 1 at +40). Yes -> vanilla Lovin job (thoughts, pregnancy, cooldown), partner walks to their slot. Courting pairs unchanged (end-of-date roll). Removed the old hourly LayDown nudge in JobGiver_SpendTimeTogether. Log: attempted to romance ... DateLovin.

### #30 Pawns without a psyche try romance but always fail

Done (tracker id `p4-30`)

**Where:** `Psychology/Harmony/RomanceAndFamily/InteractionWorker_RomanceAttempt.cs:200`

**Plan:** Selection weight 1, success 0. Use vanilla's success chance for them, or set the weight to 0?

**Notes:** 2026-11-06 built (uncommitted, compiles): pawns without a psyche (either side) now use vanilla romance throughout: selection weight, success chance, partner factor, opinion postfix skipped, and vanilla attraction (SecondaryLovinChanceFactor) instead of 0. The species age gate still applies. Also removed the Log.Error spam in ChildRelationUtility for Gay pawns without a psyche.

### #31 Proposal Kinsey factor does nothing

Done, commit `8f02981` (tracker id `p4-31`)

**Where:** `Psychology/Harmony/RomanceAndFamily/InteractionWorker_MarriageProposal.cs:16`

**Plan:** The romantic-drive factor is applied after __result is computed. Hook it up or delete it?

**Notes:** Decision: high romantic drive should raise acceptance. Shift = clamp(0.4 x (age-adjusted romantic drive - 0.7), +/-0.3) by relativistic addition (Kinsey on): neutral at a typical drive, ~+14 points at a 50% base for very high drive, ~-12 for very low.

### #42 Prisoner recruitment penalty: default 20, slider, rapport removal

Done, commit `aaeceb8` (tracker id `p1-42`)

**Where:** `Psychology/Main/Settings/PsychologySettings.cs`, `SettingsWindowUtility.cs`, `Psychology/Harmony/Interaction/InteractionWorker_RecruitAttempt.cs`

**Plan:** Default 40 -> 20, 0-40 slider (new FloatSliderEntry, values clamped on load), tooltip explains vanilla rapport. RapportBuilt memories removed on recruitment again at/above the default (looked up by name). Also added the 0.1-5 'Lovin frequency' slider (see #20).

**Notes:** Superseded by #49: the recruitment penalty is independent of rapport again (default back to 40, slider 0-40 kept), the rapport fade and the removal on recruitment were dropped in favour of compatibility-scaled rapport. Lovin frequency slider from this item stays.

### #49 Rapport scales with personality compatibility (new setting)

Done, commit `65e0a47` (tracker id `p1-49`)

**Where:** `Psychology/Main/Thought/Thought_RapportBuilt.cs`, `Pawn_PsycheTracker.PersonalityCompatibilityWith`, `Common/Patches/ThoughtPatches.xml`, settings

**Plan:** 'Adjust rapport based on compatibility' (default on): each warden chat's vanilla +2 is multiplied by 1 + 2 x compatibility (refreshed hourly), 'strained rapport' when negative; off = vanilla +2. 'Faction imprisoned me' is its own setting again (default 40, slider 0-40).

**Notes:** Compatibility = controversiality-weighted SaddleShapeFunction (same curve as conversations) over all nodes, centred on -0.033 and divided by 0.27 (3 sd) from a 20k-pair simulation with uniform ratings. Expected per-chat rapport: median pair about +2, best 1% about +5, bottom ~7% negative, bottom 1% about -1. Source committed; 1.6 DLL pending (game had it locked). Test: prisoner Social tab shows rapport per warden varying by pair; some pairs 'strained rapport' with negative opinion; toggling the setting off returns +2 per chat; recruitment still gives 'faction imprisoned me' -40.

### #50 Prisoner conversion talks use compatibility-scaled rapport

Done, commit `7bd0c51` (tracker id `p1-50`)

**Where:** `Psychology/Harmony/Interaction/Toils_Interpersonal.cs`

**Plan:** Vanilla conversion (JobDriver_ConvertPrisoner) uses 3 Chitchat talks before the attempt; recruitment uses BuildRapport. Prefix on Toils_Interpersonal.ConvinceRecruitee swaps Chitchat -> BuildRapport when 'Adjust rapport based on compatibility' is on.

**Notes:** Side effects to know: BuildRapport gives the warden 45 Social XP per talk (Chitchat gave 4), and the prisoner gains rapport opinion of the converting warden. Conversion strength itself is unchanged (vanilla certainty loss doesn't use opinion; Psychology already scales it by personality-ideo fit). DLLs 56c7462. Awaiting in-game test: set a prisoner to Convert; the log shows rapport talks ('told a story about...'), the prisoner's Social tab shows rapport/strained rapport with the warden, then the conversion attempt runs as before.

### #55 Route vanilla romance attempts through Psychology (date night / courtship / hookup / cheating)

Done, commit `fbe77c8` (tracker id `p2-romanceroute`)

**Where:** Main/LovinCasual/RomanceAttemptRouter.cs, Harmony/RomanceAndFamily/InteractionWorker_RomanceAttempt.cs, Interactions_Psychology.xml

**Plan:** Interacted prefix routes by RomanticIntent: partners -> plan date night; Courtship -> ask out (rolled now); Hookup -> hookup proposal answered on the spot, yes = DoLovinCasual in a bed for two; cheating (has a partner who'd mind, willing to hook up) -> affair hookup. Direct vanilla lovers roll for the end of a good date, player-ordered TryRomance, or no intent. Log entry gets a type sentence (RomanceAttempt* rule packs) before the result; debug line 'X attempted to romance Y: type (reason), result; calculations'. Selection weight is 0 when the route can't happen now.

**Notes:** Committed in fbe77c8; builds for 1.6 and 1.7. Awaiting in-game test (Player.log 'attempted to romance', social tab type sentences). Open design question: see #56. 2026-11-05: tested and approved in game.

### #56 Resolve vanilla RomanceAttempt vs Psychology AskOutOnDate (two sources of courtship)

Done (tracker id `p4-romancesource`)

**Where:** InteractionWorker_RomanceAttempt_SelectionWeightPatch, InteractionWorker_AskOutOnDate.RandomSelectionWeight

**Plan:** Pick one entry point. (1, recommended) RomanceAttempt is the only random entry: AskOutOnDate random weight 0 (worker kept for router + dev menu), and the courtship setting scales the romance weight when it routes to courtship. (2) Leave courtship to AskOutOnDate: vanilla weight 0 when intent is Courtship, so vanilla attempts only become hookups, affairs or direct attempts.

**Notes:** TRIGGERS. Both come from vanilla's random social roll (Pawn_InteractionsTracker): every ~60 ticks, if 320+ ticks since the last interaction, an MTB check (Normal 6600 ticks ~2.6 h, Quiet 22000, SuperActive 550, Off never); TryInteractRandomly shuffles same-faction pawns on the map, takes the FIRST that can be interacted with now (close, line of sight, not hostile, can receive), then picks ONE InteractionDef for that pair weighted by RandomSelectionWeight (Chitchat = 1 for scale). So the recipient is chosen before the interaction type.

VANILLA RomanceAttempt weight (our prefix replaces vanilla): 0 if tutorial/already partners, Codependent with a partner, too young/species, recipient in mental state (unless Experimental>=0.8 or Lecher), attraction <0.15, opinion < romance threshold (not Lechers), or the router can't act now. Else 1.15 x romance setting x attraction x opinion factor x cheat chance (if partnered) x known-sexuality x straight-woman x (2 Confident + Aggressive). No-psyche pawns get 1 and always fail. Other triggers outside the roll: player 'Romance' order (JobDefOf.TryRomance, stays direct), Histrionic JobGiver_MakeAdvance (0.5%/check, routed), end of a good courtship date (TryFireRomanceAttempt, direct), other mods (routed).

AskOutOnDate weight (random roll only, plus dev menu): 0 unless courtship setting >0, both colonists with psyche, safe to go out (no danger/blocking lord job, >=4 colonists, <half drafted, no bleeding), no date planned in last 3 days for either, both can attend gatherings, RomanticIntent == Courtship (attraction >=0.15, opinion >= romance threshold, romantic drive or an earlier good date), no 'turned down my date request' memory. Then courtship setting x attraction x opinion x romantic drive x (0.5+Confident) x (1+0.5 per good date) x cheat chance x colony size (colonists/8, max 1).

PROBLEM since #55: with Courtship intent both interactions ask the pawn out, so courtship weights add up, and the formulas disagree (vanilla has no romantic drive or colony size but has sexuality/gender factors; vanilla routes a willing cheater to an affair while AskOutOnDate asks them out). PlanDateNight doesn't overlap (vanilla weight is 0 for partners). 2026-11-05: Built (uncommitted), compiles 1.6/1.7: option 1. AskOutOnDate random weight is always 0 (worker kept for second-date asks and the dev menu); the romance attempt weight, when routed to Courtship, adds AskWeight, so the pair has one chance as large as the two were, behind the romance attempt gates + router BlockReason. Side effects: romance-attempt hard gates (Codependent with a partner, recipient in a mental state) now also block courtship; a willing cheater routed to an affair no longer gets the courtship share; random courtship asks no longer raise Intimacy (vanilla RomanceAttempt overrides Interacted).

### #57 Romance while socializing (relaxing socially, parties, dancing, billiards)

Done, commit `fbe77c8` (tracker id `p2-socialromance`)

**Where:** RomanceAttemptRouter.TrySocialRomance / RomanticNeed, Harmony/RomanceAndFamily/Pawn_InteractionsTracker_TryInteractRandomly.cs, setting socialRomanceChance

**Plan:** Prefix on Pawn_InteractionsTracker.TryInteractRandomly: when the current toil is SuperActive (SocialRelax, StandAndBeSociallyActive = Party/SocialMeeting/Psychology HangOut/Ideology party & ritual spectators, GotoAndBeSociallyActive, Dance, PlayBilliards) and not on a date, each random interaction has socialRomanceChance% (default 10) to become a romance look-around. Need: single or not cheating -> 1, else cheat chance. Candidates = pawns CanInteractNowWith + CanReceiveRandomInteraction, weighted by RomanceAttempt selection weight; picked one gets TryInteractWith(RomanceAttempt), routed by #55.

**Notes:** Committed in fbe77c8; builds 1.6 + 1.7. Debug lines: '<pawn> (<job>) looks for romance (<need>): candidates ... -> X', then the router's 'attempted to romance' line. Normal-mode social joy (horseshoes, chess, TV) not included: interactions there are 12x rarer and not 'socializing' jobs. Interacts with #56 (more courtship from vanilla attempts). 2026-11-05: tested and approved in game.

### #58 Dates: do activities together, one after another

Done (tracker id `p3-dateactivities`)

**Where:** Main/Conversations/Rendezvous/DateActivity.cs (def, worker base, running state), DateActivityWorkers.cs, JobGiver_SpendTimeTogether.cs, LordToil_HangOut.CurrentActivity, Harmony/Misc/JoyUtility.cs, Common/Defs/DateActivityDefs/DateActivities.xml

**Plan:** Was: the joy job is picked for one pawn only (any joy giver, incl. solo ones), the partner gets an exact copy (same chair/seat as targetB) which fails to reserve so they wander; after the first activity the joy<0.8 gate and 1-3 h timer leave both idle. Now: DateActivityDef (XML, workerClass + commonality) picks an activity both can join: shared games/TV (InteractBuilding with joyMaxParticipants>=2, partner gets own seat via TryGivePlayJob on the same building), social relax at the same gather spot, skygaze side by side, reading near each other, a walk (one GoForWalk, the other FollowClose). When one finishes, the other's job ends and a new activity is picked. Joy jobs don't end at full joy during a date.

**Notes:** Uncommitted; builds 1.6 + 1.7. Activities: DatePlayTogether (1), DateSocialRelax (0.8), DateWalk (0.7, leader GoForWalk + partner FollowClose r3), DateSkygaze (0.5, partner on an adjacent unroofed cell), DateRead (0.6, partner's book within 8 cells of the leader's so vanilla seats them near the same shelf), DateMusicAndDance (0.5, #61). Hang-outs (LordJob_HangOut) use the same toil, duty and job giver, so they get the same activities (verified 2026-10-25). Picking: weight x avg joy tolerance, last activity x0.25; nothing possible -> retry in 0.5 h (wander/socialize meanwhile). Either pawn finishing ends the other's job and a new activity starts. Activity jobs ignore joy time assignment; JoyTickCheckEnd prefix keeps joy jobs running at full joy while in a date/hang-out lord. Giver returns the current job during CheckForJobOverride so activities aren't cut short. 3 h safety cap per activity. 2026-10-25: a worker that throws in CanDo/Weight/TryStart is caught, logged once as an error and skipped. Debug lines: 'Date activity: picking for X and Y: options <def weight>...; can't do ...', 'X and Y start <def> (<game>); couldn't start ...', '... ended after N h', 'nothing ... can do together; couldn't start ...'. 2026-11-05: tested and approved in game.

### #59 Enhancement: 'show me what you love' date (one works on a passion, the other watches and learns)

Done (tracker id `p4-workwatchdate`)

**Where:** DateActivityWorkers.cs (DateActivityWorker_ShareWork), JobDriver_DateWorkwatch.cs, Thought_SawSkillOnDate.cs, DateActivities.xml, Jobs_Misc.xml, Thoughts_Memory_Social.xml

**Plan:** Built as DateShareWork: DateActivityWorker_ShareWork + JobDriver_DateWorkwatch. A pawn with a burning passion works in the home area on their own assigned work types (never Doctor, Warden, Hunting, Firefighter, Hauling, Cleaning; more skilled one works if both could) for 1-2 h; the other follows within 3 cells and learns 0.04 XP/tick within 12 cells in sight; both get a little Social joy. At the end the watcher gains SawSkillOnDate: '<worker> is good / really good / great at <skill>' (level <10 / 10-14 / 15+), opinion = level / 2 (0-10), 10 days, newest replaces older (Thought_SawSkillOnDate).

**Notes:** 2026-10-29: watching tested OK in game. SawSkillOnDate thought committed 2026-11-01, still in testing. 2026-11-05: tested and approved in game.

### #61 Music and dancing on a date

Done (tracker id `p4-instrumentdate`)

**Where:** DateActivityWorkers.cs (DateActivityWorker_MusicAndDance), JobDriver_DateDance.cs, DateActivity (Spot/SetSpot, endTick), Jobs_Misc.xml (DateDance), DateActivities.xml (DateMusicAndDance)

**Plan:** DateActivityWorker_MusicAndDance (DateMusicAndDance): nearest instrument; if free, the better Artistic pawn plays one piece while the other dances nearby; if already played by someone else, both dance side by side for 1-1.5 h (keep dancing if the music stops). JobDriver_DateDance subclasses vanilla JobDriver_Dance (reuses its sway/hop offset), works without Ideology, faces the partner sometimes, gives Social joy.

**Notes:** Built 2026-10-25, uncommitted, compiles for 1.6 and 1.7; awaiting in-game test. Debug log lines: 'Date activity: X plays ...' / '... dance to ...'. 2026-11-05: tested and approved in game.

### #68 Courtship asks lead with attraction; date start/outcome messages

Done (tracker id `enh-courtship-msgs`)

**Where:** PsychologySettings (romanceOpinionThreshold default -5), InteractionWorker_AskOutOnDate.AskWeight, Hediff_PlannedDate, LordJob_Date, RendezvousUtility.DateMessage, Keyed Misc_Gameplay.xml / Mod_Settings.xml

**Plan:** 'Minimum romance opinion' default 5 -> -5 and it gates both courtship and romance attempts (no separate courtship setting, per the user). Ask weight opinion factor softened to 0.6-1 so attraction leads. One pending date per pawn was already enforced (lastDateTick = planned day blocks both pawns). Top-left messages: date started; date night enjoyed; courtship went well / well for one / badly; cut short with reason; cancelled with reason; missed (asleep); planned date called off. Also: a date no longer ends instantly for a pawn with old scars or missing parts (health compared to health at the start, not 100%).

**Notes:** Built 2026-10-21, uncommitted, mixed into the #58 working tree. Acceptance chance unchanged (still uses the recipient's opinion from -20 to 80). 2026-10-25: hang-outs had the same instant-end bug (any health below 100%); they now use the same start-health check, shared as RendezvousUtility.HurtSince. Hang-outs still end silently (no messages, by choice). 2026-11-05: tested and approved in game.

### #70 Game date history (persistent record of courtship dates)

Done (tracker id `enh-date-history`)

**Where:** PsychologyGameComponent (RecordDate, DateHistoryOf, ClearDateHistory), DateRecord.cs, LordJob_Date.FinishedCourtship, MarriageCeremonyUtility_MarriedPatch postfix, RomanceDebugUtility (DEV: Romance > print date history / print date memories)

**Plan:** Every finished courtship date adds a DateRecord per pawn (partner, quality, tick) to a saved list in PsychologyGameComponent; never expires; a pawn's own records are cleared when they marry (postfix on MarriageCeremonyUtility.Married); records of discarded pawns are dropped on save. DEV: Romance menu: 'Print date history (the game's record)' and 'Print date memories (everyone on this map)', both always logged.

**Notes:** Built 2026-10-25, uncommitted. Date nights not recorded (no quality). GoodDateCount still uses memories on purpose. 2026-11-05: tested and approved in game.

### #72 Family drive, couples choose their pregnancy approach, Matriarch/Patriarch and Child-free traits

Done (tracker id `enh-family-drive`)

**Where:** Pawn_SexualityTracker (familyDrive, pregnancyApproachChoices), Main/Family/FamilyUtility.cs, PsychologyGameComponent 12-hour tick, Pawn_RelationsTracker_PregnancyApproachPatch, SocialCardUtility_DrawPregnancyApproachPatch, PsycheCardUtility + EditPsycheUtility (family drive row/slider), ThoughtWorker_FamilySize.cs, Traits_Singular.xml (Matriarch, ChildFree), Thoughts_Situation_Traits.xml, WITabs.xml / Misc_Gameplay.xml keys, setting pawnsChoosePregnancyApproach, DEV: Romance menu

**Plan:** Family drive = raw seeded normal(0.55, 0.2) roll (saved; rolled on load for old saves) + personality (Romantic .3, Compassionate .2, Pure .15, Nostalgic .15, Independent -.25, Adventurous -.2, Ambitious -.1, times rating - 0.5), then Matriarch -> 0.8-1, Child-free -> 0-0.15. Pregnancy approach (Biotech) is per pawn, the same towards anyone: PersonalApproach = Avoid if child-free or approach drive < 0.3, TryForBaby if >= 0.7, else Normal, where approach drive (ApproachDrive) = family drive - 0.1 per young child (living, juvenile life stage, or on the way), 0.05 per child for a matriarch; the family drive itself (card, pregnancy attitude) isn't lowered. A pairing gets the more careful of the two (PairApproach: Avoid > Normal > TryForBaby). Applied by a postfix on Pawn_RelationsTracker.GetPregnancyApproachForPartner the first time anything reads a pair (covers lovers, hookups and other mods' pairings, e.g. a lovin' expansion that gives every viable partner an approach), and re-evaluated hourly for colonists' love partners plus every pawn in vanilla's pregnancyApproaches dict. The pawns' last choice is remembered per partner; if the current approach differs, the player changed it and it's left alone. Child-free always forces Avoid in the getter, even over the player or with the setting off. Traits (commonality 0.5, conflict each other): Matriarch/Patriarch mood +2/+4/+6/+8/+10 for 1-5+ children; Child-free +3 without children, -12 while any child is still a newborn/baby/child (DevelopmentalStage.Juvenile, under 13 for humans) or one is on the way, no thought once all their children are adults. A pregnancy counts as a child. Losing a child (MySonDied/MyDaughterDied -20, MySonLost/MyDaughterLost -20, Biotech Stillbirth -15, Miscarried -12, PartnerMiscarried -12): mood x1.5 for Matriarch, x0.5 for Child-free, via moodPowerFactor in a prefix on MemoryThoughtHandler.TryGainMemory(Thought_Memory, Pawn) (every gain path goes through it). Biotech pregnancy attitude ('new pregnancy' +6 happy / -3 unhappy in the first trimester; also picks 'pregnancy terminated' vs relief on termination): vanilla rolls 50/50; now the chance of happy = the mother's family drive (postfix on HediffComp_PregnantHuman.SetupPregnancyAttitude), and the Attitude getter forces unhappy for child-free and happy for matriarchs, so it also holds for pregnancies from before the trait. Dev menu: print family drives and every pairing's approach, and 'let couples choose now'.

**Notes:** Built 2026-10-25, uncommitted; builds 1.6 + 1.7. Re-evaluation pass every 12 hours (was hourly); first reads still apply at once via the getter postfix. Social tab: with a child-free pawn on either side the approach button is greyed out on Avoid, can't be changed, tooltip/message '<pawn> is child-free and doesn't want children.' (prefix on SocialCardUtility.DrawPregnancyApproach; member names checked in 1.6 and 1.7 refs). Psyche card shows a family drive row (No desire / Low / Medium / High / Extreme, thresholds .15/.35/.65/.85 on the adjusted value; raw and adjusted in dev mode) and the editor has a slider for the raw value, both with or without Kinsey. First run sets every pairing's approach, overwriting earlier player choices it can't know about. Later hooks to decide: date/compatibility, proposals, #71.

### #74 Growth moments: personality mildly shapes which traits are offered

Done (tracker id `enh-growth-traits`)

**Where:** `Source/Psychology/Harmony/Misc/GrowthMomentPatches.cs` (postfix on PawnGenerator.GenerateTraitsFor, growth letter only, reentrancy guard); PersonalityNodeDef.traitModifiers

**Plan:** Vanilla draws the options by commonality. Draw about 3x as many candidates through vanilla (so all its rules hold), then pick the offered ones weighted by affinity: for each node listing that trait and degree in traitModifiers, sum modifier x (adjusted rating - 0.5) x 2; weight = clamp(exp(0.7 x affinity), 0.6, 1.6). An Empathetic child is offered Kind ~1.5x as often and Psychopath ~0.6x; traits no node lists stay at 1x. Reuses the existing 31 linked traits, so no new data.

**Notes:** Built 2026-11-01, uncommitted, compiles on 1.6; awaiting in-game test. Existing trait links only, approved as-is; no new links and no strength setting. Fine if other mods overwrite our pick. 2026-11-05: tested and approved in game. Still uncommitted.

### #75 Growth moments: personality weights which passions are offered (medium)

Done (tracker id `enh-growth-passions`)

**Where:** `Source/Psychology/Harmony/Misc/GrowthMomentPatches.cs` (postfix on ChoiceLetter_GrowthMoment.PassionOptions, growth letter only), `PersonalityNodePassionAffinity.cs`, passionAffinities in `PersonalityNodes.xml`

**Plan:** Vanilla picks uniformly from skills that aren't disabled or already burning. Instead pick weighted without replacement: affinity = sum over nodes of affinity x (rating - 0.5) x 2; weight = clamp(exp(1.5 x affinity), 0.33, 3). Only 4 nodes link skills today (Creative, Intelligent, Logical, Polite), so add a new XML list. Draft: Shooting/Melee: Aggressive, Competitive, Confident; Construction: Organized, Independent; Mining: LaidBack, Independent; Cooking: Generous, Creative; Plants: LaidBack, Nostalgic, Pure; Animals: Compassionate, Empathetic; Crafting: Organized, Creative, Geeky; Artistic: Creative, Cultured, Emotional; Medicine: Compassionate, Thoughtful; Social: Extroverted, Friendly, Outspoken, Polite; Intellectual: Intelligent, Logical, Geeky. Negative links where obvious (e.g. Social: Extroverted low).

**Notes:** Built 2026-11-01, uncommitted, compiles on 1.6; awaiting in-game test. Table approved with Aggressive -0.2 on Social, Medicine and Animals. Generated children stay vanilla. Fine if other mods overwrite our pick. 2026-11-05: tested and approved in game. Still uncommitted.
