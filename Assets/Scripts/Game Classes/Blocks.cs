using Halley.Core;
using UnityEngine;

/// <summary>
/// One row: two bars with a gap between them, plus the gap trigger that
/// scores a point. <see cref="BlockSpawner"/> calls <see cref="Configure"/>
/// right after spawning; an unconfigured row (the first one on screen) is a
/// plain static row with the prefab's own gap.
///
/// Prefab layout (all three level prefabs): the root has a dynamic
/// Rigidbody2D (no gravity), the gap trigger, and two 11-wide bar colliders
/// at x = ±8.1; children B1/B2 at x = ±8 hold the bar sprites.
/// </summary>
public class Blocks : MonoBehaviour
{
    [Tooltip("Random tint for the bar sprites (BlockColor reads it).")]
    public Color[] Colors;
    [Range(0, 359)] public float Sensivity = 20;   // unused, kept for the serialized prefabs
    public Camera Cam;                             // unused, kept for the serialized prefabs
    [Tooltip("Fallback slider speed when the row isn't configured.")]
    public int Speed = 5;

    /// <summary>Tint picked for this row's bar sprites.</summary>
    public Color BackColor { get; private set; }
    public PatternKind Pattern { get; private set; }
    /// <summary>Gap centre in world space.</summary>
    public float GapCenterX { get { return transform.position.x; } }
    /// <summary>Current gap width in world units (changes while pulsing or narrowing).</summary>
    public float GapWidth { get { return _halfGapLocal * 2f * Mathf.Abs(transform.lossyScale.x); } }

    private Rigidbody2D _body;
    private BoxCollider2D _gapTrigger, _leftBar, _rightBar;
    private Transform _leftVisual, _rightVisual;
    private float _leftBarX, _rightBarX, _leftVisualX, _rightVisualX;
    private float _baseHalfGapLocal, _halfGapLocal, _configuredHalfGapLocal;
    private float _gapTriggerWidthOffset;
    private bool _rigged;

    private float _minX = -1.58f, _maxX = 1.53f;
    private float _sliderSpeed, _sliderEase = 1f, _direction = 1f;
    private float _pulseAmount, _pulseHz, _phase;
    private float _narrowAmount, _narrowTimer = -1f;
    private SpriteRenderer[] _tinted;
    private Color[] _tintBase;
    private Camera _camera;

    private const float NarrowTriggerAhead = 4.2f;   // world units above the camera centre
    private const float NarrowFlash = 0.35f;
    private const float NarrowSqueeze = 0.25f;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        BackColor = Colors != null && Colors.Length > 0 ? Colors[Random.Range(0, Colors.Length)] : Color.white;
        Rig();
        LevelAmbience.Decorate(this, _leftVisual, _rightVisual);
    }

    private void Rig()
    {
        foreach (BoxCollider2D box in GetComponents<BoxCollider2D>())
        {
            if (box.isTrigger) { if (_gapTrigger == null) _gapTrigger = box; continue; }
            if (box.size.x < 8f) continue;                      // the small off-screen collider
            if (box.offset.x < 0f) _leftBar = box; else _rightBar = box;
        }
        foreach (Transform child in transform)
        {
            if (child.localPosition.x <= -4f) _leftVisual = child;
            else if (child.localPosition.x >= 4f) _rightVisual = child;
        }

        _rigged = _leftBar != null && _rightBar != null;
        if (!_rigged) return;

        _leftBarX = _leftBar.offset.x;
        _rightBarX = _rightBar.offset.x;
        if (_leftVisual != null) _leftVisualX = _leftVisual.localPosition.x;
        if (_rightVisual != null) _rightVisualX = _rightVisual.localPosition.x;
        float leftInner = _leftBar.offset.x + _leftBar.size.x * 0.5f;
        float rightInner = _rightBar.offset.x - _rightBar.size.x * 0.5f;
        _baseHalfGapLocal = _halfGapLocal = _configuredHalfGapLocal = Mathf.Max(0.1f, (rightInner - leftInner) * 0.5f);
        if (_gapTrigger != null) _gapTriggerWidthOffset = _gapTrigger.size.x - _baseHalfGapLocal * 2f;
    }

    /// <summary>Set up a freshly spawned row.</summary>
    public void Configure(PatternKind pattern, float gapWidth, LevelRules rules, float minX, float maxX, float phase)
    {
        Pattern = pattern;
        _minX = minX;
        _maxX = maxX;
        _phase = phase;

        float scale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        _configuredHalfGapLocal = gapWidth * 0.5f / scale;
        SetHalfGap(_configuredHalfGapLocal);

        _sliderSpeed = pattern == PatternKind.Slider ? rules.SliderSpeed : 0f;
        _sliderEase = Mathf.Max(1f, rules.SliderEase);
        _direction = Random.value < 0.5f ? -1f : 1f;
        _pulseAmount = pattern == PatternKind.Pulse ? rules.PulseAmount : 0f;
        _pulseHz = rules.PulseHz;
        _narrowAmount = pattern == PatternKind.Narrow ? rules.NarrowAmount : 0f;
        _narrowTimer = -1f;
    }

    private void FixedUpdate()
    {
        bool flying = Player.State != Player.GameStatus.Stop;

        // Slide
        Vector2 velocity = Vector2.zero;
        if (flying && _sliderSpeed > 0f)
        {
            float x = transform.position.x;
            if (x <= _minX) _direction = 1f;
            else if (x >= _maxX) _direction = -1f;

            float factor = 1f;
            if (_sliderEase > 1f && _maxX > _minX)
            {
                // Slow near the edges, fast through the middle: a skid on ice.
                float edge = Mathf.Min(x - _minX, _maxX - x) / ((_maxX - _minX) * 0.5f);
                factor = Mathf.Lerp(1f / _sliderEase, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge)));
            }
            velocity = new Vector2(_direction * _sliderSpeed * factor, 0f);
        }
        if (_body != null) _body.linearVelocity = velocity;

        if (!_rigged || !flying) return;

        // Pulse: the gap breathes
        if (_pulseAmount > 0f)
        {
            float k = 0.5f + 0.5f * Mathf.Sin((Time.time * _pulseHz + _phase) * Mathf.PI * 2f);
            SetHalfGap(_configuredHalfGapLocal * (1f - _pulseAmount * k));
        }

        // Narrow: flash as it comes into view, then squeeze
        if (_narrowAmount > 0f)
        {
            if (_narrowTimer < 0f)
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera != null && transform.position.y - _camera.transform.position.y < NarrowTriggerAhead)
                    _narrowTimer = 0f;
            }
            else
            {
                _narrowTimer += Time.fixedDeltaTime;
                float flash = _narrowTimer < NarrowFlash ? Mathf.PingPong(_narrowTimer * 4f / NarrowFlash, 1f) : 0f;
                Tint(flash);
                float squeeze = Mathf.SmoothStep(0f, 1f, (_narrowTimer - NarrowFlash) / NarrowSqueeze);
                SetHalfGap(_configuredHalfGapLocal * (1f - _narrowAmount * squeeze));
            }
        }
    }

    private void SetHalfGap(float halfLocal)
    {
        if (!_rigged) return;
        _halfGapLocal = halfLocal;
        float delta = halfLocal - _baseHalfGapLocal;
        _leftBar.offset = new Vector2(_leftBarX - delta, _leftBar.offset.y);
        _rightBar.offset = new Vector2(_rightBarX + delta, _rightBar.offset.y);
        if (_leftVisual != null)
        {
            Vector3 p = _leftVisual.localPosition;
            _leftVisual.localPosition = new Vector3(_leftVisualX - delta, p.y, p.z);
        }
        if (_rightVisual != null)
        {
            Vector3 p = _rightVisual.localPosition;
            _rightVisual.localPosition = new Vector3(_rightVisualX + delta, p.y, p.z);
        }
        if (_gapTrigger != null)
            _gapTrigger.size = new Vector2(Mathf.Max(0.1f, halfLocal * 2f + _gapTriggerWidthOffset), _gapTrigger.size.y);
    }

    /// <summary>Blend the bar sprites toward white (0 = normal colour).</summary>
    private void Tint(float amount)
    {
        if (_tinted == null)
        {
            BlockColor[] bars = GetComponentsInChildren<BlockColor>();
            _tinted = new SpriteRenderer[bars.Length];
            _tintBase = new Color[bars.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                _tinted[i] = bars[i].GetComponent<SpriteRenderer>();
                _tintBase[i] = _tinted[i] != null ? _tinted[i].color : Color.white;
            }
        }
        for (int i = 0; i < _tinted.Length; i++)
            if (_tinted[i] != null) _tinted[i].color = Color.Lerp(_tintBase[i], Color.white, amount);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name == "BlockRemover") Destroy(gameObject);
    }
}
