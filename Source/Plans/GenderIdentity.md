# Gender identity roadmap (tracker #87)

Status: planned, not built (2026-11-16). All player-facing English text is drafted for outside review in
"Psychology Gender Identity: English Text for Review" (https://claude.ai/artifact/GCi3ZDJLYBgmkvmMRFAvTy); fold the
reviewer's changes back before building or translating. Identity: Dysphoria's rewording ships only with its author's
agreement.

## Terms

- **Sex** - biological sex. `pawn.Sex` is the current one (vanilla `pawn.gender`, which surgery or a biosculptor can
  flip). `sexAtBirth` (stored by us) is the sex assigned at birth.
- **Gender** - our spectrum. `pawn.GenderIdentity`: 0 = matches sex assigned at birth, 3 = non-binary, 6 = fully the
  other gender. `pawn.GenderPosition`: the same as a position from -1 (man) to +1 (woman).
- Vanilla's `pawn.gender` field can't be renamed or repurposed (vanilla and every other mod read it as sex, and an
  instance field always beats an extension member). C# 14 extension properties compile for our net48 build (tested),
  so `Sex`, `GenderIdentity` and `GenderPosition` are extension properties. All 20 raw `.gender` reads in Psychology
  move to them; `build-test.ps1` fails on any new raw `.gender` outside the extension file.

## Phase 0 - per-save switch

- Stored in `PsychologyGameComponent`. New games take the mod-settings default (on); saves from before this update
  load with it off; the player can flip it in mod settings during a game.
- Off = complete bypass behind one check (`GenderIdentityUtility.Active`): every pawn reads as identity 0, no thoughts,
  growth-moment text or name prompts, inert precepts (defs can't be unloaded; their descriptions say so), essentialist
  trait not generated and inert, no pronoun changes, no Identity: Dysphoria conversion or answers, Psyche row hidden.
- Turning it on in a running game:
  1. Confirmation dialog with a dropdown for the player's primary ideoligion's view (all acceptable default / match
     biological sex / all non-binary). Text: "Other factions will decide their views on gender from their
     ideoligions' precepts and how they formed. You can choose your own ideoligion's view here:"
  2. Every other ideoligion gets its view by the same method as new-game generation (Phase 4).
  3. Every adult and child rolls a true gender identity (Phase 1) and the gender essentialist trait is handed out at
     its normal random rate (Phase 5). Adults are realized at once; children are staged by age (Phase 2).
  4. Pawn names are left alone.
  5. Other trans mods' data is converted (Phase 7).
- Turning it off writes Identity: Dysphoria's traits back from our data so it keeps working on its own.

## Phase 1 - model

- True identity rolled at birth (or generation) on `Pawn_SexualityTracker`, next to Kinsey; `sexAtBirth` stored with it.
- Default: 90% at 0, the other 10% spread evenly over 1-6 (1.67% each). Settings: the deviation %, custom weights.
- Psyche card row under Kinsey ("Still forming" for children), edit-mode slider; tooltip shows sex assigned at birth.
- Dysphoria sensitivity (x0 body-content, x1, x3 body-sensitive) stored for pawns whose identity differs: rolled
  30% / 40% / 30%.

## Phase 2 - childhood realization

- Stages at growth moments 7, 10, 13 and the 16th birthday (birthday fallback without Biotech growth moments). The
  realized value steps toward the true value; effects on others, romance and pronouns follow the realized value.
- True value 0: nothing. Otherwise a growth-moment letter line ("light" for identity 1-2, "strong" for 3-6) and a
  childhood thought until the next stage (-1 to -5 by stage and deviation).
- Age 16 realization letter: "[PAWN] has learned more about {REFLEXIVE}, and has come to know [PAWN_pronoun] {IS} ..."
  ({REFLEXIVE} = himself/herself/themself, {IS} = is/are), plus optional "I know who I am" (+5 for 5 days).

## Phase 2b - names

- Born with a vanilla name from the sex-at-birth pool.
- At each stage a pawn with true identity 1-6 has a chance (rising with deviation and stage) to want a new name. Letter
  with vanilla `Dialog_NamePawn` (initial-name override): the suggestion comes from the other gender's pool with
  probability identity/6 (3 = either pool, 6 = always the other), via the pawn's culture/xenotype name maker for that
  gender (`PawnBioAndNameGenerator.GenerateFullPawnName` takes a gender); Randomize uses the same rule. Can repeat.
- Accept or choose another: "a name that fits" +5 mood for 60 days. Keep the old name: "denied my name" -5 for 60 days.

## Phase 3 - perception and attraction

- An observer sees a target's identity position, or the sex-assigned-at-birth position if the observer rejects
  fluidity (gender essentialist trait, or a match-biological-sex ideoligion), unless the observer is Open-Minded
  (always identity). The observer's own position is always their identity.
- Orientation today (`Pawn_RelationsTracker.cs:88`): same gender `K/3`, other gender `2 - K/3`, both capped at 1.
- New: closeness `s = 1 - |pObserver - pTarget| / (1 + |pObserver|)`, then `factor = Other + (Same - Other) * s`.
  The divisor is the farthest anyone can be from the observer: 2 for a man or woman (so nothing changes for binary
  observers) and 1 for a non-binary observer at 0. Without it a non-binary Kinsey 0 pawn would be capped at half
  attraction to everyone; with it men and women read as fully "other" to them and non-binary pawns as fully "same".

| Observer | Target | s | Factor |
| --- | --- | --- | --- |
| Straight man (K0) | Woman | 0 | 1 |
| Straight man (K0) | Trans woman, seen as a woman | 0 | 1 |
| Straight man (K0), gender essentialist | Same trans woman, seen as male | 1 | 0 |
| Straight man (K0) | Non-binary (position 0) | 0.5 | 0.5 |
| Straight man (K0) | Assigned female, identity 1 (position 0.67) | 0.17 | 0.83 |
| Gay man (K6) | Non-binary | 0.5 | 0.5 |
| Bisexual (K3) | Anyone | any | 1 |
| Straight trans woman (K0, identity 6) | Man | 0 | 1 |
| Non-binary (K0) | Man or woman | 0 | 1 |
| Non-binary (K0) | Non-binary | 1 | 0 |

- The same position drives: looks/personality weighting (`.cs:141`, lerp x1.6/x0.6 by own position; non-binary x1.1
  each), age-gap shift (`.cs:213`, continuous), romance-attempt factors (`InteractionWorker_RomanceAttempt.cs:150-164`),
  `AttractedToGender` for other mods (Male/Female -> -1/+1), and with Kinsey off (vanilla Gay/Bisexual traits)
  "same gender" = s >= 0.5.
- Biology (pregnancy, conception roll, fertility) uses current `Sex`. Psyche's gender-based personality modifiers stay
  on sex for now (set aside: little research to lean on).

## Phase 4 - precept "gender identity"

| Level | Members see | Thoughts |
| --- | --- | --- |
| match biological sex | sex assigned at birth | differing members "can't be myself" (-2 to -8); opinion "lives as another gender" (-5 to -20) |
| all acceptable (default; also the behaviour without Ideology) | identity | differing members "accepted for who I am" +4 |
| all non-binary | identity (normal attraction curve) | non-binary members (2-4) "free of gender boxes" +6; men and women "expected to be non-binary" -3; opinion "lives beyond gender" +5 of non-binary pawns, "stuck in gender binary" -2 of cis pawns |

- Boosts apply whether or not Identity: Dysphoria is installed.
- Disagreement: Open-Minded vs either extreme (-4); gender essentialist vs all acceptable (-3) and all non-binary (-6).
- **Generation** (new games, and every non-player ideoligion when the switch is turned on): the same two steps vanilla
  uses per issue (`IdeoFoundation.RandomizePrecepts`): first among our levels associated with one of the ideoligion's
  memes, else among all levels the faction allows (`CanAddForFaction`), weighted by `defaultSelectionWeight`.
  Starting values to tune:

| Level | defaultSelectionWeight | associatedMemes | conflictingMemes |
| --- | --- | --- | --- |
| all acceptable | 1.0 | Individualist, Transhumanist | - |
| match biological sex | 0.5 | MaleSupremacy, FemaleSupremacy, FleshPurity | Transhumanist |
| all non-binary | 0.3 | Transhumanist, Collectivist | MaleSupremacy, FemaleSupremacy |

## Phase 5 - traits

- New **gender essentialist**: random, exclusive with Open-Minded, not generated on pawns whose identity differs. Sees
  sex assigned at birth; opinion "lives as another gender" (-5 to -20) of differing pawns.
- **Open-Minded**: accepts every pawn's identity; description gains one sentence.

## Phase 6 - pronouns

- Each pawn's pronouns follow their own ideoligion: all acceptable (or no Ideology) -> identity 0-2 sex assigned at
  birth, 4-6 the other gender, 3 neutral; match biological sex -> sex assigned at birth; all non-binary -> neutral for
  everyone.
- Neutral pronouns are mod settings fields (default they/them/their, per language).
- Hooks: `GrammarResolverSimple` pawn symbols (pronoun, possessive, objective, genderNoun, gender switch) and
  `GrammarUtility.RulesForPawn`. Known limit: vanilla English reads "they is" in places; languages without a neutral
  form fall back to the leaning side.

## Phase 7 - conversion (old saves, or when the switch is turned on)

- `sexAtBirth` = current sex. Identity from other trans mods first, else rolled (Phase 1).
- Identity: Dysphoria traits: Trans Male/Female different from current sex -> identity 6; matching current sex -> 0
  (its own generation gives these to cis pawns); Androgyne -> 3; Body-content -> sensitivity x0; Body-sensitive -> x3.
  Then the five traits are removed. Simple Trans and others can be added here later.
- Stamped in the save so it runs once.

## Phase 8 - gender dysphoria thought

- With Identity: Dysphoria: its own body dysphoria thought (stages -5/-8/-14/-25, from femininity/masculinity vs
  identity, multiplied by sensitivity) is the signal, reworded; players act on it with surgery, hormones and clothing.
  Ours is not used.
- Without it: our "gender dysphoria" thought at half Identity's mood, stage by identity (1-2 / 3-4 / 5-6 -> -3 / -4 /
  -7), body-sensitive one stage worse (up to -12), body-content none. The precept boosts offset it.

## Phase 9 - Identity: Dysphoria integration (optional, recommended)

- Framing: our precept is gender fluid vs fixed; theirs becomes changing your body to match your gender. They coexist.
- `loadAfter` cammy.identity.gender; an IfModActive patch folder sets their five traits' commonality to 0, rewords
  their issue ("gender-affirming care"), precepts, thoughts and dysphoria stages, and ships DefInjected for them in our
  8 languages.
- `TraitSet.HasTrait` postfix answers their five trait checks from our data: Trans Male/Female when identity is a
  man/woman that differs from sex assigned at birth or current sex; Androgyne for identity 2-4; Body-content /
  Body-sensitive from sensitivity. `GainTrait` intercept converts their traits given by editors instead of adding them.
- Their precept's opinion thoughts apply only to pawns who changed their body (current sex != sex assigned at birth,
  or their implant/top/shoulder surgery or hormone hediffs); self thoughts to pawns who want to or did change.
- StatPart on their `dysMultiplier`: our sensitivity x childhood realization stage.
- Psyche card shows their femininity/masculinity next to gender identity. Topic of Gender then sees our identities
  through its existing Identity adapter.
- For the author: `LoadFolders.xml` lacks v1.6/v1.7 entries, no 1.7 support, a public identity API would let us drop
  the HasTrait postfix; ask for their OK on the rewording (their "exalted" may become a cult view: "Sex is a cage...").

## Phase 10 - polish

- Settings UI, dev-menu actions (set identity, advance a stage, perception report), translations in all 8 languages,
  README and Workshop description (feature bullet + Identity: Dysphoria as recommended).
