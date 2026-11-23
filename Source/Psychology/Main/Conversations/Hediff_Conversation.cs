using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;
using UnityEngine;
using Verse.Grammar;
using System.Reflection;
using HarmonyLib;

namespace Psychology;

/// <summary>
/// "Holding conversation" hediff. Each participant gets one pointing at the other. While it exists the pawns are in a
/// conversation; when either copy is removed, the other is removed too and the outcome is applied:
///   - an opinion memory (a runtime Thought_MemorySocialDynamic) whose size depends on how much the two agree on the
///     topic, its controversiality, both personalities, how long they talked, and a seeded random factor
///   - possibly a social fight, if the outcome was negative and the initiator is Aggressive
///   - a play-log entry describing the talk (short/normal/long/epic phrasing from the Keyed Conversations strings)
///   - with Intimacy - Friends n' Lovers loaded, extra social intimacy for both pawns that grows with the length
/// </summary>
public class Hediff_Conversation : HediffWithComps
{
  public Pawn otherPawn;
  public PersonalityNodeDef topic;
  public string convoTopic;
  // True only on the initiator's copy: that copy writes the log entry and shows the goodbye bubble.
  public bool waveGoodbye;
  public bool startedFight = false;
  public PlayLogEntry_InteractionConversation convoLog;

  public override void PostMake()
  {
    base.PostMake();
    if (!PsycheHelper.PsychologyEnabled(this.pawn))
    {
      this.pawn.health.RemoveHediff(this);
    }
  }

  public override void ExposeData()
  {
    base.ExposeData();
    Scribe_References.Look(ref this.otherPawn, "otherPawn");
    Scribe_Defs.Look(ref this.topic, "topic");
    Scribe_Values.Look(ref this.waveGoodbye, "waveGoodbye");
    Scribe_Values.Look(ref this.convoTopic, "convoTopic", "something");
  }

  // Every 200 ticks: end the conversation if the partner is gone, can't talk, is downed/dead/berserk, or the two are more
  // than ~7 cells apart or out of line of sight; otherwise end it at random with a mean time that shrinks as it goes on
  // (3 h -> 2 h -> 1 h -> 0.5 h; doubled for each Chatty participant).
  public override void Tick()
  {
    base.Tick();
    if (this.pawn.IsHashIntervalTick(200))
    {
      if (this.otherPawn == null)
      {
        this.pawn.health.RemoveHediff(this);
        return;
      }
      if (!this.otherPawn.Spawned || !this.pawn.Spawned || !SocialInteractionUtility.CanReceiveInteraction(this.pawn) || !SocialInteractionUtility.CanReceiveInteraction(this.otherPawn))
      {
        this.pawn.health.RemoveHediff(this);
        return;
      }
      if (this.otherPawn.Dead || this.otherPawn.Downed || this.otherPawn.InAggroMentalState)
      {
        this.pawn.health.RemoveHediff(this);
        return;
      }
      if (this.pawn.Map != null && this.otherPawn.Map != null && ((this.pawn.Position - this.otherPawn.Position).LengthHorizontalSquared >= 54f || !GenSight.LineOfSight(this.pawn.Position, this.otherPawn.Position, this.pawn.Map, true)))
      {
        this.pawn.health.RemoveHediff(this);
        return;
      }
      if ((this.pawn.Position - this.otherPawn.Position).LengthHorizontalSquared >= 54f || !GenSight.LineOfSight(this.pawn.Position, this.otherPawn.Position, this.pawn.Map, true))
      {
        this.pawn.health.RemoveHediff(this);
        return;
      }
      /* When a conversation first starts, the mean time for it to last is 3 hours.
       * When it reaches half an hour, the mean time for it to continue is 2 hours.
       * When it reaches an hour, the mean time for it to continue is 1 hour.
       * When it surpasses 2 hours, it will on average last for half an hour more.
       * Conversations will thus usually not surpass 2 hours, and very rarely surpass 2 and a half hours, but are very likely to last up to an hour.
       */
      //float mtb = Mathf.Max(0f, 3f - this.ageTicks / GenDate.TicksPerHour);
      float mtb = 3f * PsychologySettings.convoMeanHours / PsychologySettings.convoMeanHoursDefault;

      if (this.ageTicks > 2f * GenDate.TicksPerHour)
      {
        mtb = 0.5f;
      }
      else if (this.ageTicks > GenDate.TicksPerHour)
      {
        mtb = 1f;
      }
      else if (this.ageTicks > 0.5f * GenDate.TicksPerHour)
      {
        mtb = 2f;
      }
      if (this.pawn.story.traits.HasTrait(TraitDefOfPsychology.Chatty))
      {
        mtb *= 2f;
      }
      if (this.otherPawn.story.traits.HasTrait(TraitDefOfPsychology.Chatty))
      {
        mtb *= 2f;
      }
      if (Rand.MTBEventOccurs(mtb, GenDate.TicksPerHour, 200))
      {
        this.pawn.health.RemoveHediff(this);
        return;
      }
      else if (Rand.Value < 0.2f && this.pawn.Map != null)
      {
        MoteMaker.MakeInteractionBubble(this.pawn, otherPawn, InteractionDefOfPsychology.EndConversation.interactionMote, InteractionDefOfPsychology.EndConversation.GetSymbol()); // TEST in 1.3
      }
    }
  }

  // Conversation over: remove the partner's copy, pick the talk description by length, create and apply the opinion
  // thought, maybe start a social fight, and (initiator side only) write the play-log entry.
  public override void PostRemoved()
  {

    base.PostRemoved();
    if (this.pawn == null && this.otherPawn == null)
    {
      Log.Warning("Hediff_Conversation.PostRemoved(), pawns were null");
      return;
    }
    if (this.pawn.Dead || this.otherPawn.Dead || !PsycheHelper.PsychologyEnabled(pawn) || !PsycheHelper.PsychologyEnabled(otherPawn))
    {
      Log.Warning("Hediff_Conversation.PostRemoved(), psychology not enabled or pawn dead");
      return;
    }
    Hediff_Conversation otherConvo = otherPawn.health.hediffSet.hediffs.Find(h => h is Hediff_Conversation && ((Hediff_Conversation)h).otherPawn == this.pawn) as Hediff_Conversation;
    if (otherConvo != null)
    {
      this.otherPawn.health.RemoveHediff(otherConvo);
      this.startedFight = otherConvo.startedFight;
    }
    string talkDesc;
    if (this.ageTicks < 500)
    {
      int numShortTalks = int.Parse("NumberOfShortTalks".Translate());
      talkDesc = "ShortTalk" + Rand.RangeInclusive(1, numShortTalks);
    }
    else if (this.ageTicks < GenDate.TicksPerHour / 2)
    {
      int numNormalTalks = int.Parse("NumberOfNormalTalks".Translate());
      talkDesc = "NormalTalk" + Rand.RangeInclusive(1, numNormalTalks);
    }
    else if (this.ageTicks < GenDate.TicksPerHour * 2.5)
    {
      int numLongTalks = int.Parse("NumberOfLongTalks".Translate());
      talkDesc = "LongTalk" + Rand.RangeInclusive(1, numLongTalks);
    }
    else
    {
      int numEpicTalks = int.Parse("NumberOfEpicTalks".Translate());
      talkDesc = "EpicTalk" + Rand.RangeInclusive(1, numEpicTalks);
    }
    float opinionMod;
    ThoughtDef def = CreateSocialThought(out opinionMod);
    bool mattered = TryGainThought(def, Mathf.RoundToInt(opinionMod));
    if (this.waveGoodbye)
    {
      GiveIntimacyForLength();
    }
    InteractionDef endConversation = new InteractionDef();
    // The released 1.4-1.6 builds use 0.1 * ... / 2 (i.e. a quarter of the 0.2 base that was in source).
    endConversation.socialFightBaseChance = 0.1f * PsycheHelper.Comp(pawn).Psyche.GetPersonalityRating(PersonalityNodeDefOf.Aggressive) * PopulationModifier / 2f * Mathf.InverseLerp(0f, -80f, opinionMod);
    endConversation.defName = "EndConversation";
    endConversation.label = def.label;
    List<RulePackDef> socialFightPacks = new List<RulePackDef>();
    // A conversation also ends when either pawn despawns (e.g. leaves the map), and despawning clears pawn.interactions,
    // so only roll for a fight while both are still spawned.
    bool canFight = this.pawn.Spawned && this.otherPawn.Spawned && this.pawn.interactions != null;
    if (otherConvo != null && (startedFight || (mattered && canFight && this.pawn.interactions.CheckSocialFightStart(endConversation, otherPawn))))
    {
      if (startedFight)
      {
        socialFightPacks.Add(RulePackDefOfPsychology.Sentence_SocialFightConvoRecipientStarted);
      }
      else
      {
        socialFightPacks.Add(RulePackDefOfPsychology.Sentence_SocialFightConvoInitiatorStarted);
      }
      this.startedFight = true;
      if (!this.waveGoodbye && otherConvo.convoLog != null && !otherConvo.startedFight)
      {
        //The main conversation hediff was the other conversation, and didn't start a fight, so we have to add the extra sentence in after the fact.
        Traverse.Create(otherConvo.convoLog).Field("extraSentencePacks").GetValue<List<RulePackDef>>().AddRange(socialFightPacks);
      }
    }
    if (this.waveGoodbye && this.pawn.Map != null)
    {
      RulePack goodbyeText = new RulePack();
      FieldInfo RuleStrings = typeof(RulePack).GetField("rulesStrings", BindingFlags.Instance | BindingFlags.NonPublic);
      List<string> text = new List<string>(1);
      text.Add("r_logentry->" + talkDesc.Translate(convoTopic, pawn.Named("INITIATOR"), otherPawn.Named("RECIPIENT")));
      RuleStrings.SetValue(goodbyeText, text);
      endConversation.logRulesInitiator = goodbyeText;
      FieldInfo Symbol = typeof(InteractionDef).GetField("symbol", BindingFlags.Instance | BindingFlags.NonPublic);
      Symbol.SetValue(endConversation, Symbol.GetValue(InteractionDefOfPsychology.EndConversation));
      PlayLogEntry_InteractionConversation log = new PlayLogEntry_InteractionConversation(endConversation, pawn, this.otherPawn, socialFightPacks);
      Find.PlayLog.Add(log);
      convoLog = log;
      MoteMaker.MakeInteractionBubble(this.pawn, this.otherPawn, InteractionDefOf.Chitchat.interactionMote, InteractionDefOf.Chitchat.GetSymbol()); // 1.3
    }
  }

  // Share of a conversation's score from the pair's compatibility; the rest is agreement on the talk's topic.
  private const float CompatibilityWeight = 0.6f;

  /// <summary>
  /// Builds a one-off ThoughtDef holding the opinion change from this conversation:
  ///   opinion = max opinion change x P x L(t) x clamp(score, -1, 1), score = 0.6 x C + 0.4 x A
  ///   - C: the pair's personality compatibility (Pawn_PsycheTracker.PersonalityCompatibilityWith, -1 to 1, 0 = a
  ///     typical pair). It decides where the pair's opinion from conversations settles over many talks.
  ///   - A: agreement on this talk's topic, SaddleShapeFunction(my rating, their rating) in [-1, 1]. Close ratings agree,
  ///     opposite ratings disagree; the more controversial the topic, the faster agreement turns into disagreement. It
  ///     varies talk to talk, so a well-matched pair can still have a sour talk and the reverse.
  ///   - P: a personality multiplier from Judgmental, Passionate (other), and depending on the sign of the score
  ///     Friendly/Trusting/Cool (positive) or Friendly/Aggressive/Polite (negative). Codependent pawns are extra
  ///     sensitive to their lover. About 1 for an average pair.
  ///   - L(t) = 0.4 + 0.6 x (1 - e^-t), t the talk's length over the "conversation time scale" setting: a short chat
  ///     counts 45%, an hour about 78% (default scale), a long talk nearly all of it.
  ///   Negative results are scaled down in colonies with fewer than 8 colonists (PopulationModifier).
  ///
  /// Why compatibility and not just the topic: within one pair, agreement swings a lot from topic to topic (standard
  /// deviation about 0.5), while pairs differ on average by much less (about 0.09). With topic agreement alone, the
  /// remembered talks are mostly the luck of which topics came up: in a simulation of random pairs, 10 talks tracked
  /// compatibility with a correlation of only 0.46 (0.66 after 30 talks), and 1 in 6 clearly matched or clearly
  /// mismatched pairs ended up on the wrong side of zero. With 0.6 x C + 0.4 x A it is 0.96, and the topic still gives
  /// each talk its own flavour. (The old formula also added a random term and a length bonus regardless of agreement,
  /// so nearly every talk was +/-10 to 25 whatever the pair.)
  ///
  /// Scale: TryGainThought keeps a pair's 10 most recent talks, so their total is about
  ///   10 talks x max opinion change x average L (about 0.79 at the default lengths) x average score per point of C
  ///   (0.6 + 0.4 x 0.27 = about 0.71, since a pair's average topic agreement is about 0.27 x C - 0.03).
  /// With the default max opinion change of 18 that is about 100 x C: a perfectly matched pair that talks often ends
  /// up around +100 from conversations, a C of 0.5 around +50, a C of -0.5 around -50. Pairs who have talked fewer
  /// than 10 times get proportionally less, and P moves individual pawns up or down a little.
  /// </summary>
  private ThoughtDef CreateSocialThought(out float opinionMod)
  {
    //We create a dynamic def to hold this thought so that the game won't worry about it being used anywhere else.
    ThoughtDef def = new ThoughtDef();
    def.defName = this.pawn.GetHashCode() + "Conversation" + topic.defName;
    def.label = topic.defName;
    def.durationDays = PsychologySettings.conversationDuration;
    def.nullifyingTraits = new List<TraitDef>();
    def.nullifyingTraits.Add(TraitDefOf.Psychopath);
    def.thoughtClass = typeof(Thought_MemorySocialDynamic);
    ThoughtStage stage = new ThoughtStage();

    // NEW PSYCHOLOGY FORMULA
    float opin1 = Mathf.Clamp01(PsycheHelper.Comp(pawn).Psyche.GetPersonalityRating(topic));
    float opin2 = Mathf.Clamp01(PsycheHelper.Comp(otherPawn).Psyche.GetPersonalityRating(topic));

    float controversiality = topic.controversiality;
    // Agreement on the topic, -1 to +1. Its expected value is positive for low controversiality (less than 1), and negative otherwise
    float topicAgreement = PsycheHelper.SaddleShapeFunction(opin1, opin2, 1f - 0.5f * controversiality, 4f * controversiality * controversiality);
    float compatibility = PsycheHelper.Comp(pawn).Psyche.PersonalityCompatibilityWith(otherPawn);
    float score = CompatibilityWeight * compatibility + (1f - CompatibilityWeight) * topicAgreement;

    Pawn_PsycheTracker pawnPT = PsycheHelper.Comp(pawn).Psyche;
    float pawnJudgmental = -0.5f + pawnPT.GetPersonalityRating(PersonalityNodeDefOf.Judgmental);
    float pawnFriendly = -0.5f + pawnPT.GetPersonalityRating(PersonalityNodeDefOf.Friendly);
    float pawnTrusting = -0.5f + pawnPT.GetPersonalityRating(PersonalityNodeDefOf.Trusting);
    float pawnAggressive = -0.5f + pawnPT.GetPersonalityRating(PersonalityNodeDefOf.Aggressive);

    Pawn_PsycheTracker otherPawnPT = PsycheHelper.Comp(otherPawn).Psyche;
    float otherPawnPassionate = -0.5f + otherPawnPT.GetPersonalityRating(PersonalityNodeDefOf.Passionate);
    float otherPawnFriendly = -0.5f + otherPawnPT.GetPersonalityRating(PersonalityNodeDefOf.Friendly);
    float otherPawnCool = -0.5f + otherPawnPT.GetPersonalityRating(PersonalityNodeDefOf.Cool);
    float otherPawnPolite = -0.5f + otherPawnPT.GetPersonalityRating(PersonalityNodeDefOf.Polite);

    // Initialize personalityModifier, which can be positive or negative. Represents % increase or decrease in opinionMod
    float personalityModifier = 0f;
    // All opinions are enhanced by how judgmental the pawn is
    personalityModifier += pawnJudgmental;
    // All conversations are affected by how passionate the other pawn is
    personalityModifier += 0.5f * otherPawnPassionate;

    bool positive = score > 0f;
    // Positive opinions
    if (positive)
    {
      // Positive opinions are enhanced by how Friendly the pawn is
      personalityModifier += pawnFriendly;
      // Positive opinions are enhanced by how Trusting the pawn is
      personalityModifier += pawnTrusting;
      // Positive opinions are enhanced by how Freindly the other pawn is
      personalityModifier += otherPawnFriendly;
      // Positive opinions are enhanced by how Cool the other pawn is
      personalityModifier += otherPawnCool;
      if (LovePartnerRelationUtility.LovePartnerRelationExists(this.pawn, this.otherPawn) && this.pawn.story.traits.HasTrait(TraitDefOfPsychology.Codependent))
      {
        //If it's a positive thought about their lover, Codependent pawns are always more affected by it.
        personalityModifier += 0.5f;
      }
    }
    // Negative opinions
    else
    {
      // Negative opinions are damped by how Friendly the pawn is
      personalityModifier -= pawnFriendly;
      // Negative opinions are enhanced by how Aggressive the pawn is
      personalityModifier += pawnAggressive;
      // Negative opinions are damped by how Friendly the other pawn is
      personalityModifier -= otherPawnFriendly;
      // Negative opinions are damped by how Polite the other pawn is
      personalityModifier -= otherPawnPolite;
    }

    // Controls how much personality affects the opinion. Should be a positive number.
    personalityModifier *= 0.5f * PsychologySettings.convoPersonalityEffectMultiplier;

    // Multiply by 1 + personalityModifier for positive personalityModifier
    // Divide by 1 - personalityModifier for negative personalityModifier. This ensures opinionMod will always remain positive.
    // For example, if personalityModifier = -2, i.e. a 200% decrease, opinionMod will be 1/3 of its original value. Note that a 200% increase of 1/3 is 1.
    float personalityMultiplier = personalityModifier > 0f ? 1f + personalityModifier : 1f / (1f - personalityModifier);

    float t = ((float)ageTicks) / ((float)GenDate.TicksPerHour) / PsychologySettings.convoTimeScaleHours;
    float length = 0.4f + 0.6f * Func(t);
    float y = PsychologySettings.convoMaxOpinionChange * length * Mathf.Min(1f, personalityMultiplier * Mathf.Abs(score));

    // In low-population colonies, pawns will put aside their differences. At least 1 either way, so a talk always counts.
    opinionMod = positive ? Mathf.Max(1f, Mathf.Round(y)) : -Mathf.Max(1f, Mathf.Round(y * PopulationModifier));
    if (PsychologyDebug.Enabled)
      PsychologyDebug.Log($"Conversation {pawn} -> {otherPawn} about {topic.defName}, {t * PsychologySettings.convoTimeScaleHours:0.00} h: {CompatibilityWeight:0.0} x compatibility {compatibility:0.00} + {1f - CompatibilityWeight:0.0} x topic {topicAgreement:0.00} = {score:0.00}, x personality {personalityMultiplier:0.00} x length {length:0.00} -> {opinionMod:+0;-0}");

    stage.label = "ConversationStage".Translate() + " " + convoTopic;
    stage.baseOpinionOffset = opinionMod;
    def.stages.Add(stage);
    return def;
  }

  // Saturating curve 1 - e^-x: 0 at 0, approaches 1 for large x.
  public static float Func(float x)
  {
    return 1f - Mathf.Exp(-x);
  }

  // Most intimacy a conversation can add when it ends, on top of Intimacy's flat +1% when it starts (same as nuzzling).
  public const float MaxIntimacyForLength = 0.04f;

  // Intimacy - Friends n' Lovers only counts the Conversation interaction when it starts, so on its own a long talk is
  // worth no more than a short one. When the talk ends (initiator's copy only, so it's given once), both pawns get up to
  // MaxIntimacyForLength more, on the same length curve as the opinion: with the default 1 h time scale, a short talk
  // adds under 1%, half an hour about 1.6%, an epic 2.5 h talk about 3.7%.
  private void GiveIntimacyForLength()
  {
    if (!IntimacyCompat.Active)
    {
      return;
    }
    float t = ((float)ageTicks) / ((float)GenDate.TicksPerHour) / PsychologySettings.convoTimeScaleHours;
    float amount = MaxIntimacyForLength * Func(t);
    IntimacyCompat.GainSocialIntimacy(this.pawn, amount);
    IntimacyCompat.GainSocialIntimacy(this.otherPawn, amount);
    PsychologyDebug.Log($"{this.pawn} and {this.otherPawn} talked for {ageTicks / (float)GenDate.TicksPerHour:0.00} h: +{amount:P1} intimacy each");
  }

  // Keeps the 10 most recent conversation memories per pair: once full, the oldest are expired to make room, so the
  // pair's total is a moving average of their recent talks (keeping the strongest instead picked out the extremes).
  // Always adds the new memory and returns true.
  private bool TryGainThought(ThoughtDef def, int opinionOffset)
  {
    const int maxConvoOpinions = 10;
    PsycheHelper.Comp(pawn).Psyche.TotalThoughtOpinion(this.otherPawn, out IEnumerable<Thought_MemorySocialDynamic> convoMemories);
    // Skip memories already expired below but not yet cleaned up by the memory handler.
    List<Thought_MemorySocialDynamic> removedMemories = convoMemories.Where(m => m.age < m.DurationTicks)
      .OrderBy(m => m.age).Skip(maxConvoOpinions - 1).ToList();
    this.pawn.needs.mood.thoughts.memories.TryGainMemory(def, this.otherPawn);

    foreach (Thought_MemorySocialDynamic m in removedMemories)
    {
      // Remove these memories by making them old
      m.age = m.DurationTicks + 300;
    }
    return true;
  }

  // 0..1: in small colonies (under 8 free colonists) pawns put aside their differences, so negative outcomes and fight
  // chances are scaled down.
  public float PopulationModifier
  {
    get
    {
      if (this.pawn.IsColonist && this.pawn.Map != null)
      {
        return Mathf.Clamp01(this.pawn.Map.mapPawns.FreeColonistsCount / 8f);
      }
      return 1f;
    }
  }

}
