using System;

namespace JiaoMeiMei.Core
{
    public class EmotionAction
    {
        public string ActionName = "";
        public string Icon = "";
        public string Motion = "";
        public string ShortLabel { get { return Icon + " " + ActionName; } }
    }

    /// <summary>v2.0：不同心情对应不同的立绘动作与文案（纯 C#，可被核心单测编译）。</summary>
    public static class EmotionActionRules
    {
        public const string MotionBreathe = "breathe";
        public const string MotionTilt = "tilt";
        public const string MotionBounce = "bounce";
        public const string MotionShrink = "shrink";
        public const string MotionShake = "shake";
        public const string MotionDroop = "droop";
        public const string MotionSway = "sway";
        public const string MotionTap = "tap";
        public const string MotionDrift = "drift";
        public const string MotionSnap = "snap";

        public static EmotionAction For(Emotion emotion)
        {
            switch (emotion)
            {
                case Emotion.Thinking: return new EmotionAction { ActionName = "托腮思考", Icon = "🤔", Motion = MotionTilt };
                case Emotion.Happy: return new EmotionAction { ActionName = "开心晃笔", Icon = "✨", Motion = MotionBounce };
                case Emotion.Shy: return new EmotionAction { ActionName = "害羞捂脸", Icon = "♡", Motion = MotionShrink };
                case Emotion.Confused: return new EmotionAction { ActionName = "歪头疑惑", Icon = "❓", Motion = MotionTilt };
                case Emotion.Pout: return new EmotionAction { ActionName = "鼓腮跺脚", Icon = "💢", Motion = MotionShake };
                case Emotion.Sad: return new EmotionAction { ActionName = "低头委屈", Icon = "💧", Motion = MotionDroop };
                case Emotion.Proud: return new EmotionAction { ActionName = "得意扬头", Icon = "⭐", Motion = MotionSway };
                case Emotion.Impatient: return new EmotionAction { ActionName = "敲桌催促", Icon = "⏰", Motion = MotionTap };
                default: return new EmotionAction { ActionName = "安静陪伴", Icon = "🫧", Motion = MotionBreathe };
            }
        }

        public static EmotionAction Daydream()
        {
            return new EmotionAction { ActionName = "盯着窗外开小差", Icon = "💭", Motion = MotionDrift };
        }

        public static EmotionAction SnappedBack()
        {
            return new EmotionAction { ActionName = "被叫回神", Icon = "⚡", Motion = MotionSnap };
        }

        public static string Badge(Emotion emotion)
        {
            return EmotionLabel(emotion) + " · " + For(emotion).ShortLabel;
        }

        public static string DaydreamBadge()
        {
            EmotionAction a = Daydream();
            return "开小差 · " + a.ShortLabel;
        }

        public static string EmotionLabel(Emotion emotion)
        {
            switch (emotion)
            {
                case Emotion.Thinking: return "思考";
                case Emotion.Happy: return "开心";
                case Emotion.Shy: return "害羞";
                case Emotion.Confused: return "疑惑";
                case Emotion.Pout: return "生气";
                case Emotion.Sad: return "委屈";
                case Emotion.Proud: return "得意";
                case Emotion.Impatient: return "不耐烦";
                default: return "平静";
            }
        }

        public static string MoodWord(int mood)
        {
            if (mood >= 80) return "超开心";
            if (mood >= 55) return "开心";
            if (mood >= 30) return "平静";
            if (mood >= 12) return "有点委屈";
            return "快哭了";
        }

        /// <summary>开小差时出现在气泡里的第一人称旁白：把“走神 + 一点小趣味”写出来。</summary>
        public static string DaydreamLine(string studentName, int variant)
        {
            string s = string.IsNullOrEmpty(studentName) ? "小焰" : studentName;
            string[] lines =
            {
                "（" + s + "盯着窗外的云发呆，笔尖在草稿本角落画了一只小猫……）",
                "（" + s + "托着腮数天花板上的格子，数到第十七格突然忘了数到哪……）",
                "（" + s + "偷偷在草稿本上写你的名字，写完又慌慌张张用橡皮擦掉——开小差被发现了！）",
                "（" + s + "正在和眼皮打架，脑袋一点一点，像小鸡啄米……）"
            };
            int i = variant % lines.Length;
            if (i < 0) i += lines.Length;
            return lines[i];
        }

        public static string SnapBackLine(string playerName, int variant)
        {
            string p = string.IsNullOrEmpty(playerName) ? "小老师" : playerName;
            string[] lines =
            {
                "啊——！我、我没走神！" + p + "讲到哪儿了？我这就跟上！",
                "唔……刚才好像灵魂出窍了一小会儿。好啦好啦，回神了，我们继续！",
                "才、才没有在草稿本上画小猫！" + p + "快说下一步，我认真听！"
            };
            int i = variant % lines.Length;
            if (i < 0) i += lines.Length;
            return lines[i];
        }
    }
}