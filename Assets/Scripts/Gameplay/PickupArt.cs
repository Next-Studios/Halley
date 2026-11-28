using System;
using UnityEngine;

/// <summary>
/// Art for pickups, the shield bubble and soft glows, painted once at
/// runtime from signed-distance shapes (anti-aliased, 2x2 supersampled).
/// No texture assets needed; call <see cref="Warm"/> early to avoid a hitch.
/// </summary>
public static class PickupArt
{
    public static readonly Color ShieldColor = new Color(0.43f, 0.91f, 0.95f, 1f);
    public static readonly Color CoinColor = new Color(1f, 0.79f, 0.29f, 1f);

    private static Sprite _shield, _coin, _glow, _dashRing, _bubble, _sparkle, _disc;

    public static Sprite ShieldEmblem { get { return _shield != null ? _shield : (_shield = Paint(256, ShieldPixel)); } }
    public static Sprite CoinEmblem { get { return _coin != null ? _coin : (_coin = Paint(256, CoinPixel)); } }
    public static Sprite Glow { get { return _glow != null ? _glow : (_glow = Paint(128, GlowPixel)); } }
    public static Sprite DashRing { get { return _dashRing != null ? _dashRing : (_dashRing = Paint(256, DashRingPixel)); } }
    public static Sprite Bubble { get { return _bubble != null ? _bubble : (_bubble = Paint(256, BubblePixel)); } }
    public static Sprite Sparkle { get { return _sparkle != null ? _sparkle : (_sparkle = Paint(64, SparklePixel)); } }
    /// <summary>Plain soft disc, used for particle bursts.</summary>
    public static Sprite Disc { get { return _disc != null ? _disc : (_disc = Paint(64, DiscPixel)); } }

    // Kept for older callers.
    public static Sprite Shield { get { return ShieldEmblem; } }
    public static Sprite Coin { get { return Disc; } }

    public static void Warm()
    {
        var _ = ShieldEmblem; _ = CoinEmblem; _ = Glow; _ = DashRing; _ = Bubble; _ = Sparkle; _ = Disc;
    }

    // ---- Shield bubble around the comet ---------------------------------------------------

    /// <summary>A bubble around the comet while a shield is active. Hidden until needed.</summary>
    public static GameObject CreateHalo(Transform comet)
    {
        var go = new GameObject("ShieldHalo");
        go.transform.SetParent(comet, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        go.AddComponent<ShieldBubble>();
        go.SetActive(false);
        return go;
    }

    /// <summary>Size the bubble to about 1.1 world units, whatever the comet's current scale.</summary>
    public static void FitHalo(GameObject halo, Transform comet)
    {
        Vector3 s = comet.lossyScale;
        if (Mathf.Abs(s.x) < 0.01f || Mathf.Abs(s.y) < 0.01f) return;
        const float size = 1.1f;
        halo.transform.localScale = new Vector3(size / Mathf.Abs(s.x), size / Mathf.Abs(s.y), 1f);
    }

    public static SpriteRenderer Layer(Transform parent, string name, Sprite sprite, Color color, float scale, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingOrder = order;
        return r;
    }

    // ---- Painting ---------------------------------------------------------------------------

    private delegate Color Pixel(float x, float y, float px);   // x, y in -1..1, px = one pixel in those units

    private static Sprite Paint(int size, Pixel pixel)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[size * size];
        float px = 2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color sum = new Color(0, 0, 0, 0);
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float u = (x + 0.25f + sx * 0.5f) / size * 2f - 1f;
                        float v = (y + 0.25f + sy * 0.5f) / size * 2f - 1f;
                        Color c = pixel(u, v, px);
                        // Premultiply so edges average correctly.
                        sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                    }
                sum *= 0.25f;
                pixels[y * size + x] = sum.a > 0.0001f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : new Color(1, 1, 1, 0);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static float Cover(float d, float px) { return Mathf.Clamp01(0.5f - d / px); }

    private static Color Over(Color under, Color over, float amount)
    {
        float a = Mathf.Clamp01(over.a * amount);
        float outA = a + under.a * (1f - a);
        if (outA <= 0f) return new Color(0, 0, 0, 0);
        Color c = (over * a + under * under.a * (1f - a)) / outA;
        c.a = outA;
        return c;
    }

    private static Color GlowPixel(float x, float y, float px)
    {
        float d = Mathf.Sqrt(x * x + y * y);
        float a = Mathf.Clamp01(1f - d);
        return new Color(1, 1, 1, a * a * a);
    }

    private static Color DiscPixel(float x, float y, float px)
    {
        float d = Mathf.Sqrt(x * x + y * y);
        float a = Mathf.Clamp01(1f - d);
        return new Color(1, 1, 1, Mathf.Clamp01(a * 2.2f) * Mathf.SmoothStep(0f, 1f, a));
    }

    private static Color SparklePixel(float x, float y, float px)
    {
        // Four-point star: thin cross plus a small core.
        float cross = Mathf.Min(Mathf.Abs(x) * 6f + Mathf.Abs(y), Mathf.Abs(y) * 6f + Mathf.Abs(x));
        float a = Mathf.Clamp01(1f - cross) ;
        float core = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) * 4f);
        return new Color(1, 1, 1, Mathf.Clamp01(a * a + core));
    }

    private static Color DashRingPixel(float x, float y, float px)
    {
        float d = Mathf.Sqrt(x * x + y * y);
        float ring = Mathf.Abs(d - 0.86f) - 0.045f;
        float angle = Mathf.Atan2(y, x);
        float dashes = Mathf.Sin(angle * 12f);                     // 12 dashes
        float a = Cover(ring, px) * Mathf.Clamp01(dashes * 3f + 0.4f);
        float inner = Cover(Mathf.Abs(d - 0.74f) - 0.012f, px) * 0.5f;
        return new Color(1, 1, 1, Mathf.Clamp01(a + inner));
    }

    private static Color BubblePixel(float x, float y, float px)
    {
        float d = Mathf.Sqrt(x * x + y * y);
        // Fresnel-like edge, faint fill, a highlight on the top left.
        float rim = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.1f);
        float fill = d < 0.92f ? 0.10f + 0.25f * Mathf.Pow(d / 0.92f, 4f) : 0f;
        float edge = Cover(d - 0.97f, px);
        float hx = x + 0.38f, hy = y - 0.42f;
        float highlight = Mathf.Clamp01(1f - Mathf.Sqrt(hx * hx * 1.6f + hy * hy * 4f) / 0.32f);
        float a = Mathf.Clamp01((rim * rim * 0.9f + fill) * edge + highlight * 0.6f * edge);
        return new Color(1, 1, 1, a);
    }

    private static Color ShieldPixel(float x, float y, float px)
    {
        Color outsideGlow = new Color(0.43f, 0.91f, 0.95f, 0f);
        float d = Mathf.Sqrt(x * x + y * y);

        // Round badge: dark teal centre, bright cyan rim.
        Color badge = Color.Lerp(Hex(0x0B2E4A), Hex(0x1E7FA8), Mathf.Clamp01(0.55f - y * 0.45f));
        badge = Color.Lerp(badge, Hex(0x9FF6FF), Mathf.Pow(Mathf.Clamp01(d / 0.86f), 6f) * 0.7f);
        Color c = Over(outsideGlow, badge, Cover(d - 0.86f, px));
        c = Over(c, Hex(0xBFFBFF), Cover(Mathf.Abs(d - 0.83f) - 0.025f, px));   // rim line

        // Heater shield emblem.
        float s = ShieldShape(x / 0.62f, (y + 0.02f) / 0.62f) * 0.62f;
        Color emblem = Color.Lerp(Hex(0xFFFFFF), Hex(0xBDEFFF), Mathf.Clamp01(0.5f - y));
        c = Over(c, new Color(0, 0.1f, 0.15f, 0.5f), Cover(ShieldShape((x - 0.03f) / 0.62f, (y + 0.07f) / 0.62f) * 0.62f, px)); // shadow
        c = Over(c, emblem, Cover(s, px));
        // Inner bevel line and a vertical split for detail.
        c = Over(c, Hex(0x5CC9E6), Cover(Mathf.Abs(s + 0.07f) - 0.018f, px) * 0.9f);
        float split = Mathf.Max(Mathf.Abs(x) - 0.018f, s + 0.08f);
        c = Over(c, Hex(0x5CC9E6), Cover(split, px) * 0.8f);

        // Gloss across the top.
        float gloss = Mathf.Clamp01((y - 0.1f) * 2f) * (d < 0.8f ? 0.18f : 0f);
        c = Over(c, Color.white, gloss);
        return c;
    }

    private static Color CoinPixel(float x, float y, float px)
    {
        float d = Mathf.Sqrt(x * x + y * y);
        Color c = new Color(1f, 0.8f, 0.3f, 0f);

        // Edge (darker), face (gradient), inner rim.
        c = Over(c, Hex(0xB86B00), Cover(d - 0.88f, px));
        Color face = Color.Lerp(Hex(0xFFB300), Hex(0xFFE58A), Mathf.Clamp01(0.5f + (y - x) * 0.45f));
        c = Over(c, face, Cover(d - 0.78f, px));
        c = Over(c, Hex(0xFFF3C4), Cover(Mathf.Abs(d - 0.66f) - 0.02f, px) * 0.85f);

        // "x2" embossed: shadow then glyph.
        float glyph = X2(x, y);
        c = Over(c, Hex(0x9A5B00), Cover(X2(x - 0.025f, y + 0.03f), px) * 0.6f);
        c = Over(c, Hex(0xFFFDF2), Cover(glyph, px));

        // Shine.
        float shine = Mathf.Clamp01(1f - Mathf.Abs((x + y) * 0.7f + 0.35f) / 0.12f) * (d < 0.78f ? 0.35f : 0f);
        c = Over(c, Color.white, shine);
        return c;
    }

    private static float ShieldShape(float x, float y)
    {
        // Top: a box; bottom: two circles meeting in a point.
        float top = Box(x, y - 0.22f, 0.48f, 0.32f, 0.06f);
        float a = Mathf.Sqrt((x - 0.27f) * (x - 0.27f) + (y + 0.1f) * (y + 0.1f)) - 0.75f;
        float b = Mathf.Sqrt((x + 0.27f) * (x + 0.27f) + (y + 0.1f) * (y + 0.1f)) - 0.75f;
        float bottom = Mathf.Max(Mathf.Max(a, b), y + 0.1f);
        return Mathf.Min(top, bottom);
    }

    private static float X2(float x, float y)
    {
        const float w = 0.065f;
        // x
        float g = Mathf.Min(Seg(x, y, -0.46f, -0.2f, -0.14f, 0.14f), Seg(x, y, -0.46f, 0.14f, -0.14f, -0.2f)) - w * 0.85f;
        // 2: arc on top, diagonal, base
        float two = float.MaxValue;
        float cx = 0.24f, cy = 0.12f, r = 0.16f;
        float prevX = cx + r * Mathf.Cos(Mathf.PI * 0.95f), prevY = cy + r * Mathf.Sin(Mathf.PI * 0.95f);
        for (int i = 1; i <= 10; i++)
        {
            float t = Mathf.Lerp(Mathf.PI * 0.95f, -Mathf.PI * 0.2f, i / 10f);
            float nx = cx + r * Mathf.Cos(t), ny = cy + r * Mathf.Sin(t);
            two = Mathf.Min(two, Seg(x, y, prevX, prevY, nx, ny));
            prevX = nx; prevY = ny;
        }
        two = Mathf.Min(two, Seg(x, y, prevX, prevY, 0.06f, -0.24f));
        two = Mathf.Min(two, Seg(x, y, 0.06f, -0.24f, 0.44f, -0.24f));
        return Mathf.Min(g, two - w);
    }

    private static float Seg(float x, float y, float ax, float ay, float bx, float by)
    {
        float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    private static float Box(float x, float y, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    private static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}

/// <summary>The shield bubble: slow spin, gentle pulse, and it blinks in its last two seconds.</summary>
public class ShieldBubble : MonoBehaviour
{
    private SpriteRenderer _bubble, _ring, _glow;

    private void Awake()
    {
        _glow = PickupArt.Layer(transform, "Glow", PickupArt.Glow, new Color(0.43f, 0.91f, 0.95f, 0.35f), 1.6f, 58);
        _bubble = PickupArt.Layer(transform, "Bubble", PickupArt.Bubble, new Color(0.7f, 0.97f, 1f, 0.9f), 1f, 60);
        _ring = PickupArt.Layer(transform, "Ring", PickupArt.DashRing, new Color(0.6f, 0.95f, 1f, 0.8f), 1.12f, 61);
    }

    private void Update()
    {
        float t = Time.time;
        _ring.transform.localRotation = Quaternion.Euler(0f, 0f, -t * 70f);
        float pulse = 1f + 0.04f * Mathf.Sin(t * 5f);
        _bubble.transform.localScale = new Vector3(pulse, pulse, 1f);

        float alpha = 1f;
        if (Run.ShieldTimeLeft < 2f) alpha = Mathf.Repeat(t * (Run.ShieldTimeLeft < 0.8f ? 12f : 6f), 1f) < 0.5f ? 1f : 0.25f;
        SetAlpha(_bubble, 0.9f * alpha);
        SetAlpha(_ring, 0.8f * alpha);
        SetAlpha(_glow, 0.35f * alpha);
    }

    private static void SetAlpha(SpriteRenderer r, float a)
    {
        Color c = r.color;
        c.a = a;
        r.color = c;
    }
}
