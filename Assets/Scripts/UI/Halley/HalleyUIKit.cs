using System;
using UnityEngine;

/// <summary>Fonts and sprites the Halley UI is built from. Filled in by Halley > Build New UI.</summary>
[Serializable]
public class HalleyUIKit
{
    public TMPro.TMP_FontAsset Font;

    [Header("Shapes (Assets/UI/Halley/Generated)")]
    public Sprite Rounded;    // 9-sliced rounded rect, 48px corners
    public Sprite Circle;
    public Sprite Ring;       // thin
    public Sprite RingThick;  // countdown ring

    [Header("Icons (Assets/UI/Halley/Generated, one line style)")]
    public Sprite Home;
    public Sprite Levels;
    public Sprite Shop;
    public Sprite Settings;
    public Sprite Gift;
    public Sprite Profile;
    public Sprite Leaderboard;
    public Sprite Play;
    public Sprite Coin;
    public Sprite Video;
    public Sprite Telegram;
    public Sprite Instagram;
    public Sprite Website;
    public Sprite Music;
    public Sprite Speaker;
    public Sprite Chevron;    // points right
    public Sprite Check;
    public Sprite Lock;
    public Sprite Touch;
    public Sprite Shield;
    public Sprite Bolt;

    [Header("Original art")]
    [Tooltip("The original Play triangle. The idle player animation traces this exact shape, so Home keeps it.")]
    public Sprite PlayTriangle;
    public Sprite[] LevelPosters = new Sprite[0];
    public Sprite[] LevelTitles = new Sprite[0];

    /// <summary>Corner radius of the generated rounded sprite, in pixels.</summary>
    public const float SpriteRadius = 48f;
}
