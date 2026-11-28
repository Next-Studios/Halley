using System;

namespace Halley.Core
{
    /// <summary>
    /// Tiny synthesizer for the game's sound effects, so the game has feedback
    /// sounds without shipping audio files. Each sound is mono samples in -1..1.
    /// Replace any of them by dropping a clip with the same name into
    /// Assets/Resources/Halley/Sfx/.
    /// </summary>
    public static class SfxSynth
    {
        public const int SampleRate = 44100;

        public static readonly string[] Names = { "tick", "near", "hit", "milestone", "coin", "shield", "results" };

        public static float[] Render(string name)
        {
            switch (name)
            {
                case "tick": return Tone(0.07f, 1250f, 1550f, 0.35f, 40f);
                case "near": return Mix(Tone(0.14f, 900f, 1900f, 0.30f, 18f), Tone(0.14f, 1800f, 3800f, 0.10f, 18f));
                case "hit": return Mix(Noise(0.30f, 0.55f, 12f, 1234), Tone(0.38f, 140f, 45f, 0.65f, 7f));
                case "milestone": return Sequence(0.085f, 0.32f, 1046.5f, 1318.5f, 1568f, 2093f);
                case "coin": return Sequence(0.07f, 0.30f, 1568f, 2093f);
                case "shield": return Mix(Tone(0.30f, 900f, 300f, 0.35f, 9f), Noise(0.22f, 0.20f, 16f, 99));
                case "results": return Chord(0.75f, 0.22f, 523.25f, 659.25f, 783.99f);
                default: return new float[0];
            }
        }

        private static int Samples(float seconds) { return Math.Max(1, (int)(seconds * SampleRate)); }

        /// <summary>Sine sweep from <paramref name="f0"/> to <paramref name="f1"/> with exponential decay.</summary>
        private static float[] Tone(float seconds, float f0, float f1, float gain, float decay)
        {
            int n = Samples(seconds);
            var s = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float k = i / (float)n;
                double f = f0 + (f1 - f0) * k;
                phase += 2 * Math.PI * f / SampleRate;
                float env = (float)Math.Exp(-decay * t) * Attack(i);
                s[i] = (float)Math.Sin(phase) * gain * env;
            }
            return s;
        }

        private static float[] Noise(float seconds, float gain, float decay, int seed)
        {
            int n = Samples(seconds);
            var s = new float[n];
            var rng = new Random(seed);
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2 - 1);
                low += (white - low) * 0.18f;                 // soften the hiss
                s[i] = low * gain * (float)Math.Exp(-decay * t) * Attack(i);
            }
            return s;
        }

        private static float[] Sequence(float noteSeconds, float gain, params float[] freqs)
        {
            int per = Samples(noteSeconds);
            int tail = Samples(0.12f);
            var s = new float[per * freqs.Length + tail];
            for (int note = 0; note < freqs.Length; note++)
            {
                float[] tone = Tone(noteSeconds + 0.12f, freqs[note], freqs[note], gain, 14f);
                int at = note * per;
                for (int i = 0; i < tone.Length && at + i < s.Length; i++) s[at + i] += tone[i];
            }
            return Normalize(s, 0.6f);
        }

        private static float[] Chord(float seconds, float gain, params float[] freqs)
        {
            float[] s = new float[Samples(seconds)];
            foreach (float f in freqs) s = Mix(s, Tone(seconds, f, f, gain, 3.5f));
            return Normalize(s, 0.55f);
        }

        private static float[] Mix(float[] a, float[] b)
        {
            var s = new float[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < s.Length; i++) s[i] = (i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f);
            return s;
        }

        private static float[] Normalize(float[] s, float peak)
        {
            float max = 0f;
            foreach (float v in s) max = Math.Max(max, Math.Abs(v));
            if (max <= 0f || max <= peak) return s;
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
            return s;
        }

        /// <summary>2 ms fade-in so sounds don't click.</summary>
        private static float Attack(int i)
        {
            const int attack = SampleRate / 500;
            return i >= attack ? 1f : i / (float)attack;
        }
    }
}
