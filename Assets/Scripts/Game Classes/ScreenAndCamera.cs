using Halley.Core;
using UnityEngine;

/// <summary>
/// Scrolls the camera up at the level's speed curve, scrolls the background
/// texture with it, shakes on impact, and swaps the menu/continue ad components.
/// </summary>
public class ScreenAndCamera : MonoBehaviour
{
    [Range(0, 30)]
    [Tooltip("Unused: speed now comes from the level's rules (LevelCatalog).")]
    public float StartSpeed, Acceleration;
    [Range(0, 2)]
    public float TextureSpeed;
    public Renderer texture;
    public GameObject[] MainPlayer = new GameObject[2];
    public AD ad;
    public float LastSpeed = 0f;

    private Rigidbody2D rigid;
    private Vector2 offset;
    private Material _backgroundMaterial;
    private float _shakeTime, _shakeDuration, _shakeAmount;
    private Vector3 _shakeOffset;

    /// <summary>Current scroll speed in world units per second.</summary>
    public float CurrentSpeed { get; private set; }

    private void Start()
    {
        rigid = GetComponent<Rigidbody2D>();
        ChangeState(0);
    }

    private void Update()
    {
        if (rigid == null) return;

        switch (Player.State)
        {
            case Player.GameStatus.Go:
                LevelRules rules = Run.Rules ?? LevelCatalog.OriginalRules();
                CurrentSpeed = DifficultyModel.Speed(rules, Run.FlightTime);
                LastSpeed = CurrentSpeed;
                rigid.linearVelocity = new Vector2(0f, CurrentSpeed);
                ScrollBackground(Time.deltaTime * CurrentSpeed / 10f);
                break;
            default:
                // Start (hold screen), Continue (waiting for the finger) and Stop all hold still.
                CurrentSpeed = 0f;
                rigid.linearVelocity = Vector2.zero;
                break;
        }
    }

    private void ScrollBackground(float amount)
    {
        if (texture == null) return;
        if (_backgroundMaterial == null)
        {
            _backgroundMaterial = texture.material;
            // The level backgrounds aren't tileable and some were imported as Clamp: scrolling
            // past the edge smeared the last row into streaks. Mirror scrolls without a seam.
            Texture tex = _backgroundMaterial.mainTexture;
            if (tex != null && tex.wrapModeV == TextureWrapMode.Clamp) tex.wrapModeV = TextureWrapMode.Mirror;
        }
        offset.y += TextureSpeed * amount;
        if (offset.y > 1000f) offset.y -= 1000f;
        _backgroundMaterial.mainTextureOffset = offset;
    }

    private void LateUpdate()
    {
        if (_shakeTime <= 0f && _shakeOffset == Vector3.zero) return;

        Vector3 next = Vector3.zero;
        if (_shakeTime > 0f)
        {
            _shakeTime -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_shakeTime / Mathf.Max(0.0001f, _shakeDuration));
            Vector2 r = Random.insideUnitCircle * (_shakeAmount * k * k);
            next = new Vector3(r.x, r.y, 0f);
        }
        transform.position += next - _shakeOffset;
        _shakeOffset = next;
    }

    /// <summary>Short decaying shake, in world units.</summary>
    public void Shake(float amount, float duration)
    {
        if (amount <= 0f || duration <= 0f) return;
        _shakeAmount = Mathf.Max(_shakeAmount * (_shakeTime > 0f ? 1f : 0f), amount);
        _shakeDuration = duration;
        _shakeTime = duration;
    }

    /// <summary>Kept for old button wiring: nudges the original speed field.</summary>
    public void ChangeSpeed(int Speed)
    {
        StartSpeed += Speed;
    }

    /// <summary>0 = menu (menu rewarded video), 1 = run (rewarded continue).</summary>
    public void ChangeState(int state)
    {
        var continueAds = GetComponent<Advertising>();
        switch (state)
        {
            case 0:
                if (continueAds != null) continueAds.enabled = false;
                if (ad != null) ad.enabled = true;
                break;
            case 1:
                if (continueAds != null) continueAds.enabled = true;
                if (ad != null) ad.enabled = false;
                break;
        }
    }
}
