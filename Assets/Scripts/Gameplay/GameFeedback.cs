using System.Collections.Generic;
using Halley.Core;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// Sound, haptics, camera shake and impact bursts, driven by GameEvents.
/// Created automatically in every scene (no scene setup needed).
/// Sounds play through the mixer's "Effects" group, so the sound-effects
/// switch in Settings mutes them.
/// </summary>
public class GameFeedback : MonoBehaviour
{
    private const string ResourceFolder = "Halley/Sfx/";

    private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

    private AudioSource[] _voices;
    private int _nextVoice;
    private ScreenAndCamera _camera;
    private ParticleSystem _burst;
    private int _passStreak;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Create();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Create(); }

    private static void Create()
    {
        if (FindAnyObjectByType<GameFeedback>() != null) return;
        new GameObject("HalleyFeedback").AddComponent<GameFeedback>();
    }

    private void Awake()
    {
        AudioMixerGroup effects = FindEffectsGroup();
        _voices = new AudioSource[6];
        for (int i = 0; i < _voices.Length; i++)
        {
            AudioSource v = gameObject.AddComponent<AudioSource>();
            v.playOnAwake = false;
            v.spatialBlend = 0f;
            v.outputAudioMixerGroup = effects;
            _voices[i] = v;
        }
    }

    private void OnEnable()
    {
        GameEvents.RunStarted += OnRunStarted;
        GameEvents.Scored += OnScored;
        GameEvents.Milestone += OnMilestone;
        GameEvents.Hit += OnHit;
        GameEvents.ShieldBroken += OnShieldBroken;
        GameEvents.PickedUp += OnPickedUp;
        GameEvents.RunEnded += OnRunEnded;
    }

    private void OnDisable()
    {
        GameEvents.RunStarted -= OnRunStarted;
        GameEvents.Scored -= OnScored;
        GameEvents.Milestone -= OnMilestone;
        GameEvents.Hit -= OnHit;
        GameEvents.ShieldBroken -= OnShieldBroken;
        GameEvents.PickedUp -= OnPickedUp;
        GameEvents.RunEnded -= OnRunEnded;
    }

    // ---- Reactions --------------------------------------------------------------

    private void OnRunStarted() { _passStreak = 0; Haptics.Pulse(12, 60); }

    private void OnScored(int score, bool nearMiss, int combo)
    {
        _passStreak++;
        if (nearMiss)
        {
            Play("near", 0.9f, 1f + 0.06f * Mathf.Min(combo - 1, 6));
            Haptics.Pulse(18, 120);
        }
        else
        {
            // The tick climbs over a five-pass streak, then starts again.
            Play("tick", 0.55f, 1f + 0.07f * ((_passStreak - 1) % 5));
        }
    }

    private void OnMilestone(int score)
    {
        Play("milestone", 0.9f, 1f);
        Haptics.Pulse(30, 160);
    }

    private void OnHit(Vector3 at)
    {
        Play("hit", 1f, Random.Range(0.94f, 1.04f));
        Haptics.Pulse(70, 255);
        LevelCatalog catalog = LevelCatalog.Instance;
        Shake(catalog != null ? catalog.HitShake : 0.18f, 0.28f);
        Burst(at, AccentColor(), 36);
    }

    private void OnShieldBroken(Vector3 at)
    {
        Play("shield", 1f, 1f);
        Haptics.Pulse(40, 200);
        Shake(0.08f, 0.18f);
        Burst(at, PickupArt.ShieldColor, 24);
    }

    private void OnPickedUp(PickupKind kind)
    {
        Play(kind == PickupKind.Shield ? "shield" : "coin", 0.8f, kind == PickupKind.Shield ? 1.4f : 1f);
        Haptics.Pulse(20, 140);
    }

    private void OnRunEnded(RunSummary summary)
    {
        Play("results", 0.7f, summary.NewBest ? 1.12f : 1f);
    }

    // ---- Helpers ----------------------------------------------------------------

    private void Play(string name, float volume, float pitch)
    {
        AudioClip clip = Clip(name);
        if (clip == null || _voices == null) return;
        AudioSource v = _voices[_nextVoice];
        _nextVoice = (_nextVoice + 1) % _voices.Length;
        v.pitch = pitch;
        v.PlayOneShot(clip, volume);
    }

    private static AudioClip Clip(string name)
    {
        AudioClip clip;
        if (Clips.TryGetValue(name, out clip) && clip != null) return clip;

        clip = Resources.Load<AudioClip>(ResourceFolder + name);
        if (clip == null)
        {
            float[] samples = SfxSynth.Render(name);
            if (samples.Length == 0) return null;
            clip = AudioClip.Create("sfx_" + name, samples.Length, 1, SfxSynth.SampleRate, false);
            clip.SetData(samples, 0);
        }
        Clips[name] = clip;
        return clip;
    }

    private void Shake(float amount, float duration)
    {
        if (_camera == null)
        {
            Camera main = Camera.main;
            if (main != null) _camera = main.GetComponent<ScreenAndCamera>();
        }
        if (_camera != null) _camera.Shake(amount, duration);
    }

    private static Color AccentColor()
    {
        LevelDefinition def = LevelCatalog.Get(HalleyStore.CurrentLevel);
        return def != null ? def.AccentColor : new Color(1f, 0.55f, 0.45f);
    }

    private void Burst(Vector3 at, Color color, int count)
    {
        if (_burst == null) _burst = CreateBurst();
        _burst.transform.position = new Vector3(at.x, at.y, -1f);
        var emit = new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true };
        _burst.Emit(emit, count);
    }

    private ParticleSystem CreateBurst()
    {
        var go = new GameObject("ImpactBurst");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = true;      // keeps simulating; emission is off, bursts come from Emit()
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;
        main.maxParticles = 200;
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystem.LimitVelocityOverLifetimeModule drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.drag = 3f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            var material = new Material(shader);
            material.mainTexture = PickupArt.Coin.texture;
            renderer.sharedMaterial = material;
        }
        renderer.sortingOrder = 70;
        ps.Play();
        return ps;
    }

    private static AudioMixerGroup FindEffectsGroup()
    {
        UIHandler ui = FindAnyObjectByType<UIHandler>(FindObjectsInactive.Include);
        if (ui == null || ui.AudioMixer == null) return null;
        AudioMixerGroup[] groups = ui.AudioMixer.FindMatchingGroups("Effects");
        return groups != null && groups.Length > 0 ? groups[0] : null;
    }
}
