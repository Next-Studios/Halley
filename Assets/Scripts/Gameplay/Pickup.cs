using UnityEngine;

/// <summary>
/// A collectible floating in a gap. Shield absorbs the next hit; Double
/// coins doubles coin gains for a number of rows. Built in code (no prefab):
/// a sprite, a trigger collider and this component, parented to its row so
/// it moves with sliding rows.
/// </summary>
public class Pickup : MonoBehaviour
{
    public PickupKind Kind;

    private const float WorldSize = 0.55f;
    private SpriteRenderer _sprite;
    private Vector3 _baseScale;
    private float _seed;
    private bool _taken;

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

        var sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = kind == PickupKind.Shield ? PickupArt.Shield : PickupArt.Coin;
        sprite.color = kind == PickupKind.Shield ? PickupArt.ShieldColor : PickupArt.CoinColor;
        sprite.sortingOrder = 50;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        var pickup = go.AddComponent<Pickup>();
        pickup.Kind = kind;
        return pickup;
    }

    private void Awake()
    {
        _sprite = GetComponent<SpriteRenderer>();
        _seed = Random.value * 10f;
    }

    private void Start()
    {
        _baseScale = transform.localScale;
    }

    private void Update()
    {
        if (_taken) return;
        float pulse = 1f + 0.08f * Mathf.Sin((Time.time + _seed) * 6f);
        transform.localScale = _baseScale * pulse;
    }

    public void Collect()
    {
        if (_taken) return;
        _taken = true;
        if (Kind == PickupKind.Shield) Run.HasShield = true;
        else
        {
            LevelCatalog c = LevelCatalog.Instance;
            Run.DoubleCoinPassesLeft = c != null ? c.DoubleCoinPasses : 10;
        }
        GameEvents.RaisePickedUp(Kind);
        foreach (Collider2D col in GetComponents<Collider2D>()) col.enabled = false;
        if (_sprite != null) _sprite.enabled = false;
        Destroy(gameObject);
    }
}

/// <summary>Sprites for pickups and the shield halo, drawn once at runtime.</summary>
public static class PickupArt
{
    public static readonly Color ShieldColor = new Color(0.43f, 0.91f, 0.95f, 1f);
    public static readonly Color CoinColor = new Color(1f, 0.79f, 0.29f, 1f);

    private static Sprite _shield, _coin, _halo;

    public static Sprite Shield { get { return _shield != null ? _shield : (_shield = Draw(128, 0.30f, 0.46f, true)); } }
    public static Sprite Coin { get { return _coin != null ? _coin : (_coin = Draw(128, 0f, 0.46f, false)); } }
    public static Sprite Halo { get { return _halo != null ? _halo : (_halo = Draw(128, 0.40f, 0.48f, true)); } }

    /// <summary>A ring around the comet while a shield is active. Hidden until needed.</summary>
    public static GameObject CreateHalo(Transform comet)
    {
        var go = new GameObject("ShieldHalo");
        go.transform.SetParent(comet, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = Halo;
        r.color = new Color(ShieldColor.r, ShieldColor.g, ShieldColor.b, 0.85f);
        r.sortingOrder = 60;
        go.SetActive(false);
        return go;
    }

    /// <summary>Size the halo to about 1.1 world units, whatever the comet's current scale.</summary>
    public static void FitHalo(GameObject halo, Transform comet)
    {
        Vector3 s = comet.lossyScale;
        if (Mathf.Abs(s.x) < 0.01f || Mathf.Abs(s.y) < 0.01f) return;
        const float size = 1.1f;
        halo.transform.localScale = new Vector3(size / Mathf.Abs(s.x), size / Mathf.Abs(s.y), 1f);
    }

    /// <summary>Antialiased disc (inner = 0) or ring, radii as a fraction of the texture size.</summary>
    private static Sprite Draw(int size, float inner, float outer, bool glow)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        float aa = 1.5f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((outer - d) / aa);
                if (inner > 0f) a *= Mathf.Clamp01((d - inner) / aa);
                if (glow) a = Mathf.Max(a, 0.35f * Mathf.Clamp01(1f - Mathf.Abs(d - (inner + outer) * 0.5f) / 0.08f) * (d < 0.5f ? 1f : 0f));
                if (inner <= 0f) a *= 0.75f + 0.25f * Mathf.Clamp01((0.30f - Mathf.Abs(d - 0.30f)) * 8f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
