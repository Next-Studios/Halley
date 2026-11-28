using UnityEngine;

/// <summary>
/// A collectible floating in a gap. Shield absorbs one hit while it lasts;
/// Double coins doubles coin gains for a number of rows. Durations come
/// from the store upgrades (PowerUps). Built in code (no prefab) and
/// parented to its row so it moves with sliding rows.
///
/// Look: soft glow, a dashed ring turning around a painted emblem, three
/// orbiting sparkles, a gentle bob; it pops when collected.
/// </summary>
public class Pickup : MonoBehaviour
{
    public PickupKind Kind;

    private const float WorldSize = 0.62f;
    private const float PopTime = 0.28f;

    private Transform _visual, _ring, _orbit;
    private SpriteRenderer _glow, _emblem, _ringSprite;
    private SpriteRenderer[] _sparkles;
    private float _seed;
    private float _popTimer = -1f;

    public static Pickup Spawn(PickupKind kind, Transform row)
    {
        var go = new GameObject("Pickup " + kind);
        go.transform.SetParent(row, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.5f);

        // Undo the row's non-uniform scale so the pickup is round and WorldSize wide.
        Vector3 rowScale = row.lossyScale;
        go.transform.localScale = new Vector3(
            WorldSize / Mathf.Max(0.0001f, Mathf.Abs(rowScale.x)),
            WorldSize / Mathf.Max(0.0001f, Mathf.Abs(rowScale.y)),
            1f);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        var pickup = go.AddComponent<Pickup>();
        pickup.Kind = kind;
        pickup.Build();
        return pickup;
    }

    private void Build()
    {
        Color tint = Kind == PickupKind.Shield ? PickupArt.ShieldColor : PickupArt.CoinColor;
        _visual = new GameObject("Visual").transform;
        _visual.SetParent(transform, false);

        _glow = PickupArt.Layer(_visual, "Glow", FxArt.GlowSprite, new Color(tint.r, tint.g, tint.b, 0.55f), 2.4f, 48);
        _ringSprite = PickupArt.Layer(_visual, "Ring", FxArt.CompassSprite, new Color(tint.r, tint.g, tint.b, 0.95f), 1.6f, 49);
        _ring = _ringSprite.transform;
        _emblem = PickupArt.Layer(_visual, "Emblem", Kind == PickupKind.Shield ? PickupArt.ShieldEmblem : PickupArt.CoinEmblem, Color.white, 1f, 50);

        _orbit = new GameObject("Orbit").transform;
        _orbit.SetParent(_visual, false);
        _sparkles = new SpriteRenderer[3];
        for (int i = 0; i < _sparkles.Length; i++)
        {
            _sparkles[i] = PickupArt.Layer(_orbit, "Sparkle", FxArt.StarSprite, Color.Lerp(tint, Color.white, 0.6f), 0.28f, 51);
            float a = i * Mathf.PI * 2f / _sparkles.Length;
            _sparkles[i].transform.localPosition = new Vector3(Mathf.Cos(a) * 0.82f, Mathf.Sin(a) * 0.82f, 0f);
        }
    }

    private void Awake()
    {
        _seed = Random.value * 10f;
    }

    private void Update()
    {
        if (_visual == null) return;
        float t = Time.time + _seed;

        if (_popTimer >= 0f)
        {
            _popTimer += Time.deltaTime;
            float k = Mathf.Clamp01(_popTimer / PopTime);
            float s = 1f + 1.2f * (1f - (1f - k) * (1f - k));
            _visual.localScale = new Vector3(s, s, 1f);
            float a = 1f - k;
            Fade(_glow, 0.55f * a); Fade(_ringSprite, 0.9f * a); Fade(_emblem, a);
            foreach (SpriteRenderer sp in _sparkles) Fade(sp, a);
            if (k >= 1f) Destroy(gameObject);
            return;
        }

        Magnetize();
        _visual.localPosition = new Vector3(0f, 0.08f * Mathf.Sin(t * 3f), 0f);
        float breathe = 1f + 0.06f * Mathf.Sin(t * 6f);
        _visual.localScale = new Vector3(breathe, breathe, 1f);
        _ring.localRotation = Quaternion.Euler(0f, 0f, -t * 90f);
        _orbit.localRotation = Quaternion.Euler(0f, 0f, t * 140f);
        _emblem.transform.localRotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(t * 2.2f));
        Fade(_glow, 0.4f + 0.2f * Mathf.Sin(t * 4f));
        for (int i = 0; i < _sparkles.Length; i++)
        {
            float tw = 0.5f + 0.5f * Mathf.Sin(t * 9f + i * 2.1f);
            _sparkles[i].transform.localScale = Vector3.one * (0.18f + 0.16f * tw);
        }
    }

    /// <summary>Magnet trails (Aurora, Rainbow): pull the pickup to the comet once it's close.</summary>
    private void Magnetize()
    {
        float radius = Run.Ability.MagnetRadius;
        if (radius <= 0f || Player.Current == null || Player.State != Player.GameStatus.Go) return;
        Vector3 target = Player.Current.transform.position;
        Vector3 here = transform.position;
        Vector2 delta = (Vector2)(target - here);
        float distance = delta.magnitude;
        if (distance > radius || distance < 0.01f) return;
        float speed = Mathf.Lerp(14f, 5f, distance / radius);
        Vector2 step = delta.normalized * Mathf.Min(distance, speed * Time.deltaTime);
        transform.position = new Vector3(here.x + step.x, here.y + step.y, here.z);
    }

    public void Collect()
    {
        if (_popTimer >= 0f) return;
        _popTimer = 0f;
        if (Kind == PickupKind.Shield)
        {
            Run.ShieldDuration = PowerUps.ShieldSeconds() * Run.Ability.PowerUpScale;
            Run.ShieldTimeLeft = Run.ShieldDuration;
        }
        else
        {
            Run.DoubleCoinPassesTotal = Mathf.RoundToInt(PowerUps.DoubleCoinRows() * Run.Ability.PowerUpScale);
            Run.DoubleCoinPassesLeft = Run.DoubleCoinPassesTotal;
        }
        GameEvents.RaisePickedUp(Kind);
        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = false;
        transform.SetParent(null, true);   // the pop shouldn't be squashed by the row
    }

    private static void Fade(SpriteRenderer r, float a)
    {
        if (r == null) return;
        Color c = r.color;
        c.a = Mathf.Clamp01(a);
        r.color = c;
    }
}
