using System;

namespace Halley.Core
{
    /// <summary>
    /// Chooses what the next row is and where its gap goes. Seeded, so tests
    /// (and bug reports) can replay a run exactly.
    /// </summary>
    public class PatternPicker
    {
        private readonly Random _rng;

        public PatternPicker(int seed)
        {
            _rng = new Random(seed);
        }

        public float NextFloat() { return (float)_rng.NextDouble(); }

        public float Range(float min, float max) { return min + (max - min) * NextFloat(); }

        /// <summary>Weighted pick among the patterns unlocked at this score. Falls back to Static.</summary>
        public PatternKind Pick(LevelRules rules, int score)
        {
            PatternRule[] patterns = rules.Patterns;
            if (patterns == null || patterns.Length == 0) return PatternKind.Static;

            float total = 0f;
            foreach (PatternRule p in patterns)
                if (p != null && p.Weight > 0f && score >= p.UnlockScore) total += p.Weight;
            if (total <= 0f) return PatternKind.Static;

            float roll = NextFloat() * total;
            foreach (PatternRule p in patterns)
            {
                if (p == null || p.Weight <= 0f || score < p.UnlockScore) continue;
                roll -= p.Weight;
                if (roll < 0f) return p.Kind;
            }
            // Floating point edge: return the last unlocked pattern.
            for (int i = patterns.Length - 1; i >= 0; i--)
                if (patterns[i] != null && patterns[i].Weight > 0f && score >= patterns[i].UnlockScore) return patterns[i].Kind;
            return PatternKind.Static;
        }

        /// <summary>
        /// A gap center in [minX, maxX] at most <paramref name="maxStep"/> away from
        /// the previous one, so every row is reachable from the last.
        /// </summary>
        public float NextGapCenter(float previous, float minX, float maxX, float maxStep)
        {
            if (minX > maxX) { float t = minX; minX = maxX; maxX = t; }
            float prev = Math.Min(maxX, Math.Max(minX, previous));
            float step = Math.Max(0f, maxStep);
            float lo = Math.Max(minX, prev - step);
            float hi = Math.Min(maxX, prev + step);
            return Range(lo, hi);
        }

        /// <summary>
        /// Zigzag row: jumps to the opposite side of <paramref name="previous"/> by
        /// between half and all of <paramref name="maxStep"/>, staying in range.
        /// </summary>
        public float NextZigzagCenter(float previous, float minX, float maxX, float maxStep, int rowIndex)
        {
            float prev = Math.Min(maxX, Math.Max(minX, previous));
            float dir = (rowIndex % 2 == 0) ? 1f : -1f;
            // Prefer the side with room.
            if (prev + dir * maxStep * 0.5f > maxX || prev + dir * maxStep * 0.5f < minX) dir = -dir;
            float jump = Range(maxStep * 0.5f, maxStep);
            float next = prev + dir * jump;
            return Math.Min(maxX, Math.Max(minX, next));
        }
    }
}
