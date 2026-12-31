using System;
using System.Collections.Generic;

namespace JiaoMeiMei.Core
{
    /// <summary>
    /// 一局作业的纯逻辑状态机：计时、心情、连对、关键思路点、做题记录与结算。
    /// 不依赖 UnityEngine，可直接用 .NET 单元测试验证。
    /// </summary>
    public class GameSession
    {
        public readonly List<Question> Questions;
        public int Index { get; private set; }
        public GamePhase Phase { get; private set; }
        public double TotalElapsed { get; private set; }
        public double PenaltySeconds { get; private set; }
        public double CurrentQuestionElapsed { get; private set; }
        public double SinceLastInput { get; private set; }
        public bool Locked { get; private set; }
        // v1.4：失败判定状态
        public bool Failed { get; private set; }
        public FailReason FailReason { get; private set; }
        /// <summary>本轮已累计的“合计用时超出总时限（15:00）”的秒数（未超时为 0）。</summary>
        public double OvertimeSeconds { get { double o = EffectiveSeconds - GameConfig.MaxSeconds; return o > 0.0 ? o : 0.0; } }
        /// <summary>心情值 &lt; 1 已持续的秒数（心情恢复 ≥ 1 立即清零）。</summary>
        public double MoodLowSeconds { get; private set; }
        public int Mood { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int ScoldCount { get; private set; }
        public int TotalHintsUsed { get; private set; }
        public int OffTopicStreak { get; private set; }
        /// <summary>“小情绪”不耐烦等级：0 = 没闹情绪；1..4 = 越来越不耐烦（越大越难哄）。</summary>
        public int ImpatienceLevel { get; private set; }
        /// <summary>整局游戏里小焰闹过多少次不耐烦（含已平复的）。</summary>
        public int ImpatienceTriggers { get; private set; }
        public Emotion CurrentEmotion { get; private set; }
        public readonly List<QuestionRecord> Records = new List<QuestionRecord>();
        public int CurrentProgressMask { get; private set; }
        public int CurrentAttempts { get; private set; }
        public int CurrentHintsUsed { get; private set; }
        public int CurrentScoldCount { get; private set; }
        public string CurrentDraft { get; private set; }
        public string CurrentHintText { get; private set; }
        // v1.7：题内时间理解机制——妹妹待够时间后自己悟出关键点
        public double NextUnderstandAt { get; private set; }
        public int CurrentTimeUnderstoodCount { get; private set; }
        private UnderstandEvent _pendingUnderstand;

        public bool HasNextUnderstand
        {
            get { return Current != null && NextUnderstandAt < 1e11; }
        }

        /// <summary>距离妹妹自己悟出下一个关键点还剩多少秒（没有可悟的点时为 0）。</summary>
        public double SecondsUntilNextUnderstand
        {
            get
            {
                if (!HasNextUnderstand) return 0.0;
                double left = NextUnderstandAt - CurrentQuestionElapsed;
                return left > 0.0 ? left : 0.0;
            }
        }

        public GameSession(IList<Question> questions)
        {
            Questions = new List<Question>();
            if (questions != null)
            {
                for (int i = 0; i < questions.Count; i++)
                {
                    if (questions[i] != null) Questions.Add(questions[i]);
                }
            }
            if (Questions.Count == 0) Questions = QuestionBank.GetSet(QuestionBank.SetAIds);

            Index = 0;
            Phase = GamePhase.Playing;
            Mood = GameConfig.InitialMood;
            Combo = 0;
            ImpatienceLevel = 0;
            ImpatienceTriggers = 0;
            CurrentEmotion = Emotion.Calm;
            ResetCurrentQuestion();
        }

        public Question Current
        {
            get
            {
                if (Index < 0 || Index >= Questions.Count) return null;
                return Questions[Index];
            }
        }

        public int TotalQuestions { get { return Questions.Count; } }
        public int CorrectCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Records.Count; i++) if (Records[i].IsCorrect) c++;
                return c;
            }
        }

        public double EffectiveSeconds { get { return TotalElapsed + PenaltySeconds; } }
        public int CurrentProgressWeight { get { return LocalTutorAI.ComputeProgressWeight(Current, MaskToList(CurrentProgressMask)); } }
        public bool IsLastQuestion { get { return Index >= Questions.Count - 1; } }

        private void ResetCurrentQuestion()
        {
            CurrentProgressMask = 0;
            CurrentAttempts = 0;
            CurrentHintsUsed = 0;
            CurrentScoldCount = 0;
            CurrentQuestionElapsed = 0.0;
            SinceLastInput = 0.0;
            Locked = false;
            OffTopicStreak = 0;
            ImpatienceLevel = 0;
            CurrentHintText = "";
            NextUnderstandAt = GameConfig.UnderstandFirstSeconds;
            CurrentTimeUnderstoodCount = 0;
            _pendingUnderstand = null;
            CurrentDraft = Current != null ? Current.InitialDraft : "";
        }

        public void Tick(double deltaSeconds)
        {
            if (Phase != GamePhase.Playing || Locked) return;
            if (deltaSeconds <= 0.0) return;
            TotalElapsed += deltaSeconds;
            CurrentQuestionElapsed += deltaSeconds;
            SinceLastInput += deltaSeconds;

            // v1.4 失败判定 ①：合计用时（答题 + 提示加时）超出总时限 15:00 达 3 分钟以上 → 直接判负
            if (EffectiveSeconds > GameConfig.MaxSeconds + GameConfig.FailOvertimeSeconds + 1e-6)
            {
                Fail(FailReason.Overtime);
                return;
            }
            // v1.4 失败判定 ②：心情值 < 1 持续超过 1 分钟 → 直接判负（中途被哄回 ≥ 1 则重新计时）
            if (Mood < GameConfig.MoodFailThreshold)
            {
                MoodLowSeconds += deltaSeconds;
                if (MoodLowSeconds > GameConfig.MoodFailSeconds + 1e-6)
                {
                    Fail(FailReason.MoodDepleted);
                    return;
                }
            }
            else
            {
                MoodLowSeconds = 0.0;
            }

            // v1.7 时间理解机制：每题约 1.5 分钟后自己悟出第一个关键点，之后每 90 秒继续悟下一个
            CheckTimeUnderstanding();
        }

        /// <summary>
        /// v1.7：随时间逐渐理解知识点。到点后点亮“第一个尚未点亮的关键点”，
        /// 把这次“自己悟出来”的事件挂到 pending，供 UI 走 AI 反馈；不直接跳过题目。
        /// </summary>
        private void CheckTimeUnderstanding()
        {
            if (Phase != GamePhase.Playing || Failed || Locked || Current == null) return;
            if (!HasNextUnderstand) return;
            if (CurrentQuestionElapsed + 1e-6 < NextUnderstandAt) return;
            int threshold = CurrentSolveThreshold;
            if (CurrentProgressWeight >= threshold)
            {
                NextUnderstandAt = double.MaxValue;
                return;
            }
            int idx = LocalTutorAI.FirstMissingConcept(Current, CurrentProgressMask);
            if (idx < 0 || Current.Concepts == null || idx >= Current.Concepts.Length)
            {
                NextUnderstandAt = double.MaxValue;
                return;
            }

            var ev = new UnderstandEvent();
            ev.Triggered = true;
            ev.QuestionId = Current.Id ?? "";
            ev.ConceptIndex = idx;
            ev.ConceptName = Current.Concepts[idx].Name ?? "";
            ev.ConceptWeight = Math.Max(1, Current.Concepts[idx].Weight);
            ev.AtQuestionSeconds = CurrentQuestionElapsed;
            ev.MoodBefore = Mood;

            CurrentProgressMask |= (1 << idx);
            CurrentTimeUnderstoodCount++;
            ev.UnderstandCount = CurrentTimeUnderstoodCount;
            Mood = Clamp(Mood + GameConfig.UnderstandMoodGain, 0, 100);
            CurrentEmotion = Emotion.Thinking;
            ev.MoodAfter = Mood;
            ev.ReachedThreshold = CurrentProgressWeight >= threshold;

            CurrentDraft = Persona.Apply("小焰的草稿：\r\n“" + ev.ConceptName + "”……我自己琢磨出来一点了！\r\n再顺着这个往下想……");
            NextUnderstandAt = ev.ReachedThreshold ? double.MaxValue : NextUnderstandAt + GameConfig.UnderstandStepSeconds;
            _pendingUnderstand = ev;
        }

        /// <summary>取出一次“时间理解”事件（只能取一次；题目已切换/结束时自动丢弃）。</summary>
        public UnderstandEvent TakePendingUnderstandEvent()
        {
            UnderstandEvent ev = _pendingUnderstand;
            _pendingUnderstand = null;
            if (ev == null || !ev.Triggered) return null;
            if (Phase != GamePhase.Playing || Failed || Locked || Current == null) return null;
            if (!string.Equals(ev.QuestionId, Current.Id ?? "", StringComparison.Ordinal)) return null;
            return ev;
        }

        /// <summary>v1.4 手动触发失败（仅供测试/调试；正常由 Tick 触发）。</summary>
        public void FailNow(FailReason reason)
        {
            if (Phase != GamePhase.Playing || Failed || reason == FailReason.None) return;
            Fail(reason);
        }

        private void Fail(FailReason reason)
        {
            if (Failed || Phase != GamePhase.Playing) return;
            Failed = true;
            FailReason = reason;
            Locked = true;
            Phase = GamePhase.Finished;
            CurrentEmotion = Emotion.Sad;
            _pendingUnderstand = null;
        }

        /// <summary>某道题在“当前难度档位”下解出所需的关键思路权重。</summary>
        public int SolveThresholdFor(Question q)
        {
            return DifficultyRules.ThresholdFor(q, Persona.Difficulty);
        }

        public int CurrentSolveThreshold { get { return DifficultyRules.ThresholdFor(Current, Persona.Difficulty); } }

        /// <summary>下一次“不耐烦”触发所需的连续无有效输入秒数（按难度缩放：简单更耐心，地狱更急躁）。</summary>
        public double NextImpatienceAt
        {
            get
            {
                int lv = ImpatienceLevel;
                return GameConfig.ImpatienceThreshold(lv, Persona.Difficulty);
            }
        }

        /// <summary>
        /// 小情绪检查：玩家隔一会儿不理她、不给有效输入，小焰就会不耐烦。
        /// 每次触发都会扣一点心情并切到“不耐烦”情绪；玩家一有回应（ApplyDecision / RequestHint）就会平复。
        /// </summary>
        public ImpatienceEvent TryTriggerImpatience()
        {
            var ev = new ImpatienceEvent();
            if (Phase != GamePhase.Playing || Locked || Current == null) return ev;
            if (SinceLastInput + 1e-6 < NextImpatienceAt) return ev;

            int level = Math.Min(ImpatienceLevel + 1, GameConfig.ImpatientLevelCap);
            ev.Triggered = true;
            ev.Level = level;
            ev.WaitedSeconds = SinceLastInput;
            ev.MoodBefore = Mood;
            ImpatienceLevel++;
            ImpatienceTriggers++;
            Mood = Clamp(Mood - GameConfig.ImpatientPenalty(level), 0, 100);
            ev.MoodAfter = Mood;
            CurrentEmotion = Emotion.Impatient;
            return ev;
        }

        /// <summary>玩家一有回应，小焰的小情绪就平复了。</summary>
        public void SootheImpatience()
        {
            ImpatienceLevel = 0;
        }

        public void BeginThinking()
        {
            if (Phase != GamePhase.Playing || Locked) return;
            CurrentEmotion = Emotion.Thinking;
            SinceLastInput = 0.0;
        }

        public void SetEmotion(Emotion emotion)
        {
            if (Phase != GamePhase.Playing || Locked) return;
            CurrentEmotion = emotion;
        }

        public void AddMood(int delta)
        {
            Mood = Clamp(Mood + delta, 0, 100);
        }

        public TutorContext BuildContext(string lastMessage)
        {
            return new TutorContext
            {
                Question = Current,
                ProgressMask = CurrentProgressMask,
                Mood = Mood,
                OffTopicStreak = OffTopicStreak,
                Combo = Combo,
                Attempts = CurrentAttempts,
                CurrentProgressWeight = CurrentProgressWeight,
                LastPlayerMessage = lastMessage ?? ""
            };
        }

        public HintResult RequestHint()
        {
            var result = new HintResult();
            if (Phase != GamePhase.Playing || Locked)
            {
                result.Available = false;
                result.Message = "现在不能使用提示哦。";
                return result;
            }
            if (Current == null || Current.Hints == null || Current.Hints.Length == 0)
            {
                result.Available = false;
                result.Message = "这道题没有额外提示。";
                return result;
            }
            if (CurrentHintsUsed >= GameConfig.MaxHintsPerQuestion || CurrentHintsUsed >= Current.Hints.Length)
            {
                result.Available = false;
                result.Message = Persona.Apply("本题的提示已经看完啦，用自己的话讲给小焰听吧。");
                return result;
            }
            int hintIndex = CurrentHintsUsed;
            CurrentHintsUsed++;
            TotalHintsUsed++;
            PenaltySeconds += GameConfig.HintPenaltySeconds;
            SinceLastInput = 0.0;
            SootheImpatience();
            CurrentEmotion = Emotion.Thinking;
            CurrentHintText = Current.Hints[Math.Min(hintIndex, Current.Hints.Length - 1)];
            result.Available = true;
            result.Text = CurrentHintText;
            result.HintsUsed = CurrentHintsUsed;
            result.PenaltyAdded = GameConfig.HintPenaltySeconds;
            result.Message = "思路提示已出现，计时 +8 秒";
            return result;
        }

        /// <summary>AI 生成的小纸条提示写回本题（在 RequestHint 之后调用）。</summary>
        public void SetCurrentHintText(string text)
        {
            if (Phase != GamePhase.Playing || Locked) return;
            if (!string.IsNullOrEmpty(text)) CurrentHintText = text.Trim();
        }

        /// <summary>AI 写的草稿本内容（在 ApplyDecision 之后调用；留空则保留本地草稿）。</summary>
        public void SetCurrentDraft(string draft)
        {
            if (Current == null || string.IsNullOrEmpty(draft)) return;
            CurrentDraft = ComposeAiDraft(draft);
        }

        public TurnOutcome ApplyDecision(TutorDecision decision, string rawInput)
        {
            var outcome = new TurnOutcome();
            if (Phase != GamePhase.Playing || Locked || decision == null || Current == null)
            {
                outcome.Applied = false;
                return outcome;
            }

            Question q = Current;
            outcome.Applied = true;
            outcome.InnerVoice = decision.InnerVoice ?? "";
            outcome.MoodBefore = Mood;
            CurrentAttempts++;
            SinceLastInput = 0.0;
            SootheImpatience();

            int progressWeightBefore = CurrentProgressWeight;
            ApplyHitIndices(decision.HitIndices, outcome.NewlyHitIndices);
            // v1.7：如果小老师这句话刚好先讲到了妹妹正准备“自己悟出”的那个点，
            // 以玩家这句回应为准（进度已点亮），丢弃待播报的时间理解事件，避免重复台词。
            if (_pendingUnderstand != null && decision.HitIndices != null && decision.HitIndices.Contains(_pendingUnderstand.ConceptIndex))
            {
                _pendingUnderstand = null;
            }
            int progressWeightAfter = CurrentProgressWeight;

            switch (decision.Intent)
            {
                case TutorIntent.Scold:
                    Mood = Clamp(Mood + GameConfig.MoodScold, 0, 100);
                    ScoldCount++;
                    CurrentScoldCount++;
                    Combo = 0;
                    OffTopicStreak = 0;
                    CurrentEmotion = Mood < GameConfig.ScoldSadMood ? Emotion.Sad : Emotion.Pout;
                    outcome.Reply = SafeReply(decision.Reply, "哼！小老师，好好说话嘛……");
                    WriteDraft(decision);
                    break;

                case TutorIntent.Praise:
                    Mood = Clamp(Mood + DifficultyRules.MoodGain(GameConfig.MoodPraise, Persona.Difficulty), 0, 100);
                    OffTopicStreak = 0;
                    CurrentEmotion = NormalizeWarmEmotion(decision.Emotion, Mood < GameConfig.ShyMoodLine ? Emotion.Shy : Emotion.Happy);
                    outcome.Reply = SafeReply(decision.Reply, "嘿嘿，谢谢小老师！");
                    break;

                case TutorIntent.Encourage:
                    Mood = Clamp(Mood + DifficultyRules.MoodGain(GameConfig.MoodEncourage, Persona.Difficulty), 0, 100);
                    OffTopicStreak = 0;
                    CurrentEmotion = NormalizeWarmEmotion(decision.Emotion, Mood < GameConfig.ShyMoodLine ? Emotion.Shy : Emotion.Calm);
                    outcome.Reply = SafeReply(decision.Reply, "嗯！我不慌，慢慢来。");
                    break;

                case TutorIntent.OffTopic:
                    OffTopicStreak++;
                    Mood = Clamp(Mood + (OffTopicStreak >= 3 ? GameConfig.MoodOffTopicStreak : GameConfig.MoodOffTopic), 0, 100);
                    CurrentEmotion = (decision.Emotion == Emotion.Pout || OffTopicStreak >= 2) ? Emotion.Pout : Emotion.Confused;
                    outcome.Reply = SafeReply(decision.Reply, "诶？小老师，我们还是看回题目吧。");
                    break;

                case TutorIntent.GoodHint:
                case TutorIntent.Partial:
                    OffTopicStreak = 0;
                    bool reached = progressWeightAfter >= SolveThresholdFor(q);
                    if (reached)
                    {
                        Mood = Clamp(Mood + DifficultyRules.MoodGain(GameConfig.MoodCorrect, Persona.Difficulty), 0, 100);
                        Combo++;
                        if (Combo > MaxCombo) MaxCombo = Combo;
                        CurrentEmotion = Combo >= 2 ? Emotion.Proud : Emotion.Happy;
                        string reply = EnsureAnswer(SafeReply(decision.Reply, "我明白了！"), q.AnswerDisplay);
                        string draft = string.IsNullOrEmpty(decision.Draft) ? ComposeSolvedDraft(q) : ComposeAiDraft(decision.Draft);
                        decision.AutoSolvedByThreshold = true;
                        decision.Submit = true;
                        decision.SubmitCorrect = true;
                        decision.SubmitAnswer = q.AnswerDisplay;
                        outcome.AutoSolved = true;
                        outcome.IsCorrect = true;
                        outcome.Reply = reply;
                        outcome.ComboAfter = Combo;
                        outcome.Emotion = CurrentEmotion;
                        outcome.Record = FinishQuestion(true, q.AnswerDisplay, false, false, draft, "讲清思路");
                        outcome.FinishedQuestion = true;
                    }
                    else
                    {
                        Mood = Clamp(Mood + (progressWeightAfter > progressWeightBefore ? DifficultyRules.MoodGain(GameConfig.MoodPartial, Persona.Difficulty) : GameConfig.MoodPartialStall), 0, 100);
                        if (decision.Emotion == Emotion.Confused && progressWeightAfter > progressWeightBefore) CurrentEmotion = Emotion.Thinking;
                        else if (decision.Emotion == Emotion.Happy && progressWeightAfter > progressWeightBefore) CurrentEmotion = Emotion.Happy;
                        else CurrentEmotion = Emotion.Thinking;
                        outcome.Reply = SafeReply(decision.Reply, "嗯嗯，我记下啦！接下来呢？");
                        if (progressWeightAfter > progressWeightBefore)
                        {
                            AppendDraft(decision);
                        }
                        else if (!string.IsNullOrEmpty(decision.Draft))
                        {
                            CurrentDraft = ComposeAiDraft(decision.Draft);
                        }
                    }
                    break;

                case TutorIntent.SubmitCorrect:
                    bool directOnly = progressWeightAfter == 0;
                    Mood = Clamp(Mood + DifficultyRules.MoodGain(GameConfig.MoodCorrect, Persona.Difficulty), 0, 100);
                    Combo++;
                    if (Combo > MaxCombo) MaxCombo = Combo;
                    OffTopicStreak = 0;
                    CurrentEmotion = Combo >= 2 ? Emotion.Proud : Emotion.Happy;
                    string finalAnswer = string.IsNullOrEmpty(decision.SubmitAnswer) ? q.AnswerDisplay : decision.SubmitAnswer;
                    string replyCorrect = EnsureAnswer(SafeReply(decision.Reply, "我写下来啦！"), finalAnswer);
                    string solvedDraft = !string.IsNullOrEmpty(decision.Draft) ? ComposeAiDraft(decision.Draft)
                        : (directOnly ? ComposeDirectDraft(q, finalAnswer) : ComposeSolvedDraft(q));
                    outcome.IsCorrect = true;
                    outcome.Reply = replyCorrect;
                    outcome.ComboAfter = Combo;
                    outcome.Emotion = CurrentEmotion;
                    outcome.Record = FinishQuestion(true, finalAnswer, directOnly, false, solvedDraft,
                        directOnly ? "直接给答案" : "讲清思路");
                    outcome.FinishedQuestion = true;
                    break;

                case TutorIntent.SubmitWrong:
                    Mood = Clamp(Mood + GameConfig.MoodWrong, 0, 100);
                    Combo = 0;
                    OffTopicStreak = 0;
                    CurrentEmotion = Emotion.Sad;
                    string wrongAnswer = string.IsNullOrEmpty(decision.SubmitAnswer) ? (rawInput ?? "").Trim() : decision.SubmitAnswer;
                    if (string.IsNullOrEmpty(wrongAnswer)) wrongAnswer = "（没有写清楚）";
                    string replyWrong = SafeReply(decision.Reply, "呜……写错了，我有点难过。");
                    outcome.IsCorrect = false;
                    outcome.Reply = replyWrong;
                    outcome.ComboAfter = 0;
                    outcome.Emotion = Emotion.Sad;
                    outcome.Record = FinishQuestion(false, wrongAnswer, false, false,
                        string.IsNullOrEmpty(decision.Draft) ? Persona.Apply("小焰写下了：" + wrongAnswer + "……\r\n（答案不对，等会儿一起订正）") : ComposeAiDraft(decision.Draft),
                        "再想想");
                    outcome.FinishedQuestion = true;
                    break;

                default:
                    outcome.Reply = SafeReply(decision.Reply, "嗯？");
                    break;
            }

            outcome.MoodAfter = Mood;
            outcome.Emotion = CurrentEmotion;
            outcome.ComboAfter = Combo;
            if (outcome.Record != null)
            {
                outcome.Record.ScoldCount = CurrentScoldCount;
                outcome.Record.HintsUsed = CurrentHintsUsed;
                if (!outcome.IsCorrect && !outcome.Record.Skipped && CurrentScoldCount > 0)
                {
                    outcome.Record.GuidanceTag = "有点着急";
                }
            }
            return outcome;
        }

        public TurnOutcome ApplySkip(string replyOverride = null, Emotion? emotionOverride = null)
        {
            var outcome = new TurnOutcome();
            if (Phase != GamePhase.Playing || Locked || Current == null)
            {
                outcome.Applied = false;
                return outcome;
            }
            Question q = Current;
            outcome.Applied = true;
            outcome.IsSkip = true;
            outcome.MoodBefore = Mood;
            Mood = Clamp(Mood + GameConfig.MoodSkip, 0, 100);
            Combo = 0;
            ScoldCount += 0;
            OffTopicStreak = 0;
            SootheImpatience();
            CurrentEmotion = emotionOverride ?? Emotion.Sad;
            outcome.Reply = SafeReply(replyOverride, "呜……这题我先空着，下一题我一定认真听！");
            outcome.IsCorrect = false;
            outcome.FinishedQuestion = true;
            outcome.Emotion = CurrentEmotion;
            outcome.ComboAfter = 0;
            outcome.Record = FinishQuestion(false, "（空着没写）", false, true,
                Persona.Apply("小焰把这题空过去了……\r\n（不会的题可以先跳过，回头再订正）"), "先跳过");
            outcome.MoodAfter = Mood;
            return outcome;
        }

        public bool Advance()
        {
            if (Phase == GamePhase.Finished) return false;
            if (Index < Questions.Count - 1)
            {
                Index++;
                CurrentEmotion = Mood < 25 ? Emotion.Calm : Emotion.Calm;
                ResetCurrentQuestion();
                return true;
            }
            return false;
        }

        public SessionResult BuildResult()
        {
            SessionResult r = GameScorer.Calculate(Records, TotalElapsed, PenaltySeconds, MaxCombo, ScoldCount, TotalHintsUsed);
            r.Difficulty = Persona.Difficulty;
            r.OvertimeSeconds = OvertimeSeconds;
            r.MoodLowSeconds = MoodLowSeconds;
            if (Failed)
            {
                r.Failed = true;
                r.FailReason = FailReason;
                r.FinalEmotion = Emotion.Sad;
                r.Badges = new List<BadgeInfo>();
                if (FailReason == FailReason.Overtime)
                {
                    r.FailTitle = "辅导失败 · 超时太久";
                    r.FailDetail = "合计用时超出 15:00 时限 3 分钟以上，本轮直接判定失败。";
                }
                else
                {
                    r.FailTitle = "辅导失败 · 心情见底";
                    r.FailDetail = "心情值低于 1 持续超过 1 分钟，妹妹不想写了，本轮直接判定失败。";
                }
                r.GradeDialogue = LocalTutorAI.BuildResultComment(r);
            }
            return r;
        }

        // ------------------------------------------------------------------
        // 内部工具
        // ------------------------------------------------------------------

        private QuestionRecord FinishQuestion(bool correct, string finalAnswer, bool directOnly, bool skipped,
            string draft, string guidanceTag)
        {
            Question q = Current;
            var rec = new QuestionRecord
            {
                Index = Index,
                QuestionId = q.Id,
                Subject = q.Subject,
                Topic = q.Topic,
                Prompt = q.Prompt,
                FinalAnswer = finalAnswer,
                CorrectAnswer = q.AnswerDisplay,
                IsCorrect = correct,
                Skipped = skipped,
                DirectOnly = directOnly,
                TimeSpent = CurrentQuestionElapsed,
                Attempts = CurrentAttempts,
                HintsUsed = CurrentHintsUsed,
                ProgressWeightHit = CurrentProgressWeight,
                ProgressWeightTotal = q.TotalWeight,
                ScoldCount = CurrentScoldCount,
                GuidanceTag = guidanceTag
            };
            Records.Add(rec);
            CurrentDraft = draft;
            Locked = true;
            _pendingUnderstand = null;
            if (Index >= Questions.Count - 1) Phase = GamePhase.Finished;
            return rec;
        }

        private void ApplyHitIndices(List<int> indices, List<int> newlyHitOut)
        {
            if (Current == null || Current.Concepts == null || indices == null) return;
            var seen = new HashSet<int>();
            for (int i = 0; i < indices.Count; i++)
            {
                int idx = indices[i];
                if (idx < 0 || idx >= Current.Concepts.Length) continue;
                if (!seen.Add(idx)) continue;
                if ((CurrentProgressMask & (1 << idx)) == 0)
                {
                    CurrentProgressMask |= (1 << idx);
                    if (newlyHitOut != null) newlyHitOut.Add(idx);
                }
            }
        }

        private void AppendDraft(TutorDecision decision)
        {
            if (Current == null || Current.Concepts == null || decision == null || decision.HitIndices == null) return;
            if (!string.IsNullOrEmpty(decision.Draft))
            {
                CurrentDraft = ComposeAiDraft(decision.Draft);
                return;
            }
            // 展示最近点亮的新关键点，作为草稿本上新增的一行思路
            var seen = new HashSet<int>();
            string latest = "";
            for (int i = 0; i < decision.HitIndices.Count; i++)
            {
                int idx = decision.HitIndices[i];
                if (idx < 0 || idx >= Current.Concepts.Length) continue;
                if (!seen.Add(idx)) continue;
                latest = Current.Concepts[idx].Name;
            }
            if (!string.IsNullOrEmpty(latest))
            {
                CurrentDraft = Persona.Apply("小焰的草稿：\r\n“" + latest + "”……好像有点头绪了！\r\n再往下想一步……");
            }
        }

        private static string ComposeSolvedDraft(Question q)
        {
            return Persona.Apply("小焰的草稿：\r\n“原来要这样想！”\r\n她眼睛一亮，把答案认真写了下来。");
        }

        private static string ComposeDirectDraft(Question q, string finalAnswer)
        {
            return Persona.Apply("小焰的草稿：\r\n“小老师说是 " + finalAnswer + "……”\r\n她半信半疑地写下了答案。");
        }

        private static string ComposeAiDraft(string draft)
        {
            string text = (draft ?? "").Trim().Trim('“', '”', '"', '「', '」');
            if (text.Length == 0) return "";
            return Persona.Apply("小焰的草稿：\r\n“" + SafeReply(text, "") + "”");
        }

        private void WriteDraft(TutorDecision decision)
        {
            if (decision != null && !string.IsNullOrEmpty(decision.Draft))
            {
                string aiDraft = ComposeAiDraft(decision.Draft);
                if (aiDraft.Length > 0) { CurrentDraft = aiDraft; return; }
            }
            // 被凶后草稿本上留下一行委屈的小字
            if (Mood < GameConfig.ScoldDraftMood) CurrentDraft = Persona.Apply("小焰的草稿：\r\n“呜……我是不是写不好了……”");
            else CurrentDraft = Persona.Apply("小焰的草稿：\r\n“哼，我先缓一缓再写。”");
        }

        private static string EnsureAnswer(string reply, string answer)
        {
            if (string.IsNullOrEmpty(reply)) return "所以答案是【" + answer + "】！";
            if (string.IsNullOrEmpty(answer)) return reply;
            string compactReply = LocalTutorAI.Normalize(reply);
            string compactAnswer = LocalTutorAI.Normalize(answer);
            if (compactAnswer.Length > 0 && compactReply.Contains(compactAnswer)) return reply;
            return reply.TrimEnd('。', '！', '!', '～', '~') + " 所以答案是【" + answer + "】！";
        }

        private static string SafeReply(string reply, string fallback)
        {
            if (string.IsNullOrEmpty(reply)) reply = fallback;
            reply = Persona.Apply(reply ?? "");
            reply = reply.Trim();
            if (reply.Length > 140) reply = reply.Substring(0, 138) + "…";
            return reply;
        }

        private static Emotion NormalizeWarmEmotion(Emotion emotion, Emotion fallback)
        {
            if (emotion == Emotion.Shy || emotion == Emotion.Happy || emotion == Emotion.Calm || emotion == Emotion.Thinking)
                return emotion;
            return fallback;
        }

        private static List<int> MaskToList(int mask)
        {
            var list = new List<int>();
            for (int i = 0; i < 16; i++)
            {
                if ((mask & (1 << i)) != 0) list.Add(i);
            }
            return list;
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}