using System;
using System.Collections.Generic;
using System.Globalization;

namespace JiaoMeiMei.Core
{
    public static class GameScorer
    {
        public static double Clamp01(double v)
        {
            if (v < 0.0) return 0.0;
            if (v > 1.0) return 1.0;
            return v;
        }

        public static double ComputeTimePoints(double totalSeconds)
        {
            if (totalSeconds <= 0.0) return GameConfig.TimeWeight;
            double span = GameConfig.MaxSeconds - GameConfig.FullTimeSeconds;
            double ratio = Clamp01((GameConfig.MaxSeconds - totalSeconds) / span);
            return GameConfig.TimeWeight * ratio;
        }

        public static SessionResult Calculate(IList<QuestionRecord> records, double elapsedSeconds, double penaltySeconds,
            double maxSeconds, double fullTimeSeconds, int maxCombo, int scoldCount, int hintsUsed)
        {
            var result = new SessionResult();
            result.MaxSeconds = maxSeconds;
            result.FullTimeSeconds = fullTimeSeconds;
            result.ElapsedSeconds = Math.Max(0.0, elapsedSeconds);
            result.PenaltySeconds = Math.Max(0.0, penaltySeconds);
            result.TotalSeconds = result.ElapsedSeconds + result.PenaltySeconds;
            result.Records = new List<QuestionRecord>(records ?? new List<QuestionRecord>());
            result.TotalCount = result.Records.Count;
            result.MaxCombo = maxCombo;
            result.ScoldCount = Math.Max(0, scoldCount);
            result.HintsUsed = Math.Max(0, hintsUsed);

            int correct = 0;
            int directOnly = 0;
            int skipped = 0;
            int attempts = 0;
            for (int i = 0; i < result.Records.Count; i++)
            {
                QuestionRecord r = result.Records[i];
                if (r.IsCorrect) correct++;
                if (r.DirectOnly) directOnly++;
                if (r.Skipped) skipped++;
                attempts += Math.Max(0, r.Attempts);
            }

            result.CorrectCount = correct;
            result.DirectOnlyCount = directOnly;
            result.SkippedCount = skipped;
            result.TotalAttempts = attempts;
            result.Accuracy = result.TotalCount > 0 ? (double)correct / result.TotalCount : 0.0;

            double span = Math.Max(1.0, maxSeconds - fullTimeSeconds);
            double timeRatio = Clamp01((maxSeconds - result.TotalSeconds) / span);
            result.TimePoints = result.TotalCount == 0 ? 0.0 : GameConfig.TimeWeight * timeRatio;
            result.AccuracyPoints = result.TotalCount == 0 ? 0.0 : GameConfig.AccuracyWeight * result.Accuracy;
            double raw = result.AccuracyPoints + result.TimePoints;
            if (raw < 0.0) raw = 0.0;
            if (raw > 100.0) raw = 100.0;
            result.TotalPoints = Math.Round(raw, 1, MidpointRounding.AwayFromZero);

            if (result.TotalPoints >= 90.0) result.Grade = Grade.S;
            else if (result.TotalPoints >= 80.0) result.Grade = Grade.A;
            else if (result.TotalPoints >= 68.0) result.Grade = Grade.B;
            else if (result.TotalPoints >= 55.0) result.Grade = Grade.C;
            else result.Grade = Grade.D;

            FillGradeCopy(result);
            BuildBadges(result);
            return result;
        }

        public static SessionResult Calculate(IList<QuestionRecord> records, double elapsedSeconds, double penaltySeconds,
            int maxCombo, int scoldCount, int hintsUsed)
        {
            return Calculate(records, elapsedSeconds, penaltySeconds, GameConfig.MaxSeconds, GameConfig.FullTimeSeconds,
                maxCombo, scoldCount, hintsUsed);
        }

        private static void FillGradeCopy(SessionResult result)
        {
            switch (result.Grade)
            {
                case Grade.S:
                    result.GradeTitle = "满分小老师";
                    result.GradeDialogue = "哇！小老师讲得太清楚了，我今晚的脑袋像开了一整串小灯泡！";
                    result.FinalEmotion = Emotion.Proud;
                    break;
                case Grade.A:
                    result.GradeTitle = "金牌辅导官";
                    result.GradeDialogue = "大部分都听懂啦！明天晚上……还能继续教我吗？";
                    result.FinalEmotion = Emotion.Happy;
                    break;
                case Grade.B:
                    result.GradeTitle = "稳步带飞";
                    result.GradeDialogue = "虽然有几题绕了远路，但我已经学会怎么一步一步想啦。";
                    result.FinalEmotion = Emotion.Calm;
                    break;
                case Grade.C:
                    result.GradeTitle = "再多一点耐心";
                    result.GradeDialogue = "唔……有几题还是晕晕的，下次慢一点教我，我一定能跟上！";
                    result.FinalEmotion = Emotion.Sad;
                    break;
                default:
                    result.GradeTitle = "明晚再战";
                    result.GradeDialogue = "小老师别叹气，我把我不会的地方都圈起来了，我们明天再一起加油！";
                    result.FinalEmotion = Emotion.Sad;
                    break;
            }
        }

        private static void BuildBadges(SessionResult r)
        {
            var badges = new List<BadgeInfo>();
            if (r.CorrectCount == r.TotalCount && r.TotalCount > 0)
            {
                badges.Add(new BadgeInfo { Title = "全对学霸", Description = r.TotalCount + " 道题全部答对", Symbol = "全" });
            }
            if (r.DirectOnlyCount == 0 && r.ScoldCount == 0 && r.CorrectCount >= Math.Max(1, r.TotalCount - 1))
            {
                badges.Add(new BadgeInfo { Title = "讲题达人", Description = "没有直接报答案，把思路讲明白了", Symbol = "讲" });
            }
            if (r.TotalSeconds <= r.FullTimeSeconds + 8.0 && r.TotalSeconds > 0.0)
            {
                badges.Add(new BadgeInfo { Title = "速战速决", Description = "用时控制在 " + FormatSpoken(r.FullTimeSeconds + 8.0) + " 内", Symbol = "速" });
            }
            if (r.ScoldCount == 0)
            {
                badges.Add(new BadgeInfo { Title = "温柔辅导官", Description = "全程没有凶小焰", Symbol = "柔" });
            }
            if (r.MaxCombo >= 3)
            {
                badges.Add(new BadgeInfo { Title = "连对达人", Description = "最高连续答对 " + r.MaxCombo + " 题", Symbol = "连" });
            }
            if (badges.Count == 0)
            {
                badges.Add(new BadgeInfo { Title = "坚持到底", Description = "完整陪小焰写完了今晚的作业", Symbol = "伴" });
            }
            r.Badges = badges;
        }

        public static string FormatTime(double seconds)
        {
            if (seconds < 0.0) seconds = 0.0;
            int total = (int)Math.Floor(seconds + 0.0001);
            int m = total / 60;
            int s = total % 60;
            return m.ToString("00") + ":" + s.ToString("00");
        }

        /// <summary>把秒数说成“7 分 08 秒”/“38 秒”这样的口语时长。</summary>
        public static string FormatSpoken(double seconds)
        {
            if (seconds < 0.0) seconds = 0.0;
            int total = (int)Math.Round(seconds, MidpointRounding.AwayFromZero);
            int m = total / 60;
            int s = total % 60;
            if (m <= 0) return s + " 秒";
            return m + " 分 " + s.ToString("00") + " 秒";
        }

        public static string FormatScore(double score)
        {
            return score.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }
}