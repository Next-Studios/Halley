using System;
using UnityEngine;

namespace Halley.Core
{
    /// <summary>Obstacle row types. Values are saved in level assets: only append.</summary>
    public enum PatternKind
    {
        /// <summary>A bar with a gap that doesn't move.</summary>
        Static = 0,
        /// <summary>The whole row slides left and right.</summary>
        Slider = 1,
        /// <summary>The gap opens and closes.</summary>
        Pulse = 2,
        /// <summary>Three close rows, gaps alternating left and right.</summary>
        Zigzag = 3,
        /// <summary>The gap flashes, then squeezes shut for a moment.</summary>
        Narrow = 4,
    }

    [Serializable]
    public class PatternRule
    {
        public PatternKind Kind = PatternKind.Static;
        [Tooltip("The pattern can appear once the score reaches this.")]
        public int UnlockScore = 0;
        [Tooltip("Relative chance among the unlocked patterns.")]
        [Min(0f)] public float Weight = 1f;

        public PatternRule() { }

        public PatternRule(PatternKind kind, int unlockScore, float weight)
        {
            Kind = kind;
            UnlockScore = unlockScore;
            Weight = weight;
        }
    }

    /// <summary>
    /// How one level plays. All distances are world units (the screen is
    /// about 5.9 wide and 10.6 tall); speeds are world units per second.
    /// </summary>
    [Serializable]
    public class LevelRules
    {
        [Header("Scroll speed: start + acceleration * sqrt(seconds), capped")]
        public float StartSpeed = 10f;
        public float Acceleration = 0.5f;
        public float MaxSpeed = 15f;

        [Header("Rows (eased from Start to Min as the score goes 0 to RampScore)")]
        [Tooltip("Gap width. The original bars leave 2.08.")]
        public float GapStart = 2.08f;
        public float GapMin = 1.6f;
        [Tooltip("Vertical distance between rows. The original game used 8.")]
        public float SpacingStart = 8f;
        public float SpacingMin = 7f;
        public int RampScore = 80;
        [Tooltip("Largest sideways jump between one gap and the next.")]
        public float MaxLateralStep = 2.4f;

        [Header("Patterns")]
        public PatternRule[] Patterns =
        {
            new PatternRule(PatternKind.Static, 0, 3f),
            new PatternRule(PatternKind.Slider, 1, 1f),
        };
        [Tooltip("Slider speed. The original sliding bars moved at 2.")]
        public float SliderSpeed = 2f;
        [Tooltip("1 = constant speed, higher = eases in and out at the edges (Iceland's skid).")]
        public float SliderEase = 1f;
        [Tooltip("How far a pulsing gap closes, as a fraction of its width.")]
        [Range(0f, 0.6f)] public float PulseAmount = 0.3f;
        public float PulseHz = 0.9f;
        [Tooltip("Rows in a zigzag run.")]
        public int ZigzagRows = 3;
        [Tooltip("Row spacing inside a zigzag, as a fraction of normal spacing.")]
        [Range(0.3f, 1f)] public float ZigzagSpacing = 0.55f;
        [Tooltip("How far a narrowing gap squeezes, as a fraction of its width.")]
        [Range(0f, 0.6f)] public float NarrowAmount = 0.35f;

        [Header("Rewards")]
        [Tooltip("Coins per PassesPerCoin rows are multiplied by this.")]
        public float CoinMultiplier = 1f;
        public int PassesPerCoin = 2;
        [Tooltip("Extra points for passing close to a bar.")]
        public int NearMissBonus = 1;
    }
}
