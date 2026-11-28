using System;

namespace Halley.Core
{
    /// <summary>Turns a level's rules plus run progress into concrete numbers.</summary>
    public static class DifficultyModel
    {
        /// <summary>Camera scroll speed after <paramref name="seconds"/> of play.</summary>
        public static float Speed(LevelRules rules, float seconds)
        {
            float t = Math.Max(0f, seconds);
            float speed = rules.StartSpeed + rules.Acceleration * (float)Math.Sqrt(t);
            return rules.MaxSpeed > 0f ? Math.Min(speed, Math.Max(rules.StartSpeed, rules.MaxSpeed)) : speed;
        }

        /// <summary>0 at score 0, 1 at RampScore and beyond, smoothstep in between.</summary>
        public static float Progress(LevelRules rules, int score)
        {
            if (rules.RampScore <= 0) return 1f;
            float x = Clamp01(score / (float)rules.RampScore);
            return x * x * (3f - 2f * x);
        }

        public static float GapWidth(LevelRules rules, int score)
        {
            return Lerp(rules.GapStart, Math.Min(rules.GapStart, rules.GapMin), Progress(rules, score));
        }

        public static float Spacing(LevelRules rules, int score)
        {
            return Lerp(rules.SpacingStart, Math.Min(rules.SpacingStart, rules.SpacingMin), Progress(rules, score));
        }

        internal static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        internal static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
    }
}
