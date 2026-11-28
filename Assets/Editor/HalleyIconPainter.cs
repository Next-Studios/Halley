using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws the Halley icon set and UI shapes as anti-aliased signed-distance
/// images, so every icon shares one stroke weight and one visual language.
/// All icons are 128x128 white line art, tinted by the UI at runtime.
/// Coordinates: origin bottom-left, y up.
/// </summary>
public static class HalleyIconPainter
{
    private const float W = 5.5f; // half stroke width (11px at 128, ~5 units on screen)

    public delegate float Sdf(float x, float y);

    // =====================================================================
    // Icons
    // =====================================================================

    public static float Home(float x, float y)
    {
        float roof = Mathf.Min(Seg(x, y, 18, 60, 64, 104), Seg(x, y, 64, 104, 110, 60));
        float walls = Mathf.Min(Mathf.Min(Seg(x, y, 32, 72, 32, 22), Seg(x, y, 32, 22, 96, 22)), Seg(x, y, 96, 22, 96, 72));
        return Mathf.Min(roof, walls) - W;
    }

    public static float Levels(float x, float y)
    {
        // Planet with a tilted ring; the ring passes behind the planet on top.
        float planet = Mathf.Abs(Dist(x, y, 64, 64) - 27f) - W;
        float py;
        float ring = Mathf.Abs(Ellipse(x, y, 64, 64, 58f, 15f, -18f, out py)) - W * 0.9f;
        if (py > 0f && Dist(x, y, 64, 64) < 27f + W + 3f) ring = 999f;
        return Mathf.Min(planet, ring);
    }

    public static float Shop(float x, float y)
    {
        float bag = Mathf.Abs(RoundedBox(x, y, 64, 50, 40, 32, 10)) - W;
        float handle = Arc(x, y, 64, 82, 20f, 0f, 180f) - W;
        return Mathf.Min(bag, handle);
    }

    public static float Settings(float x, float y)
    {
        // Three sliders
        float d = Mathf.Min(Mathf.Min(Seg(x, y, 18, 96, 110, 96), Seg(x, y, 18, 64, 110, 64)), Seg(x, y, 18, 32, 110, 32)) - W;
        d = Mathf.Min(d, Dist(x, y, 44, 96) - 12f);
        d = Mathf.Min(d, Dist(x, y, 84, 64) - 12f);
        d = Mathf.Min(d, Dist(x, y, 56, 32) - 12f);
        return d;
    }

    public static float Gift(float x, float y)
    {
        float box = Mathf.Abs(RoundedBox(x, y, 64, 44, 38, 28, 6)) - W;
        float lid = Mathf.Abs(RoundedBox(x, y, 64, 80, 46, 10, 5)) - W;
        float ribbon = Seg(x, y, 64, 16, 64, 90) - W;
        float bowL = Arc(x, y, 51, 103, 12f, -30f, 210f) - W;
        float bowR = Arc(x, y, 77, 103, 12f, -30f, 210f) - W;
        return Mathf.Min(Mathf.Min(box, lid), Mathf.Min(ribbon, Mathf.Min(bowL, bowR)));
    }

    public static float Profile(float x, float y)
    {
        float head = Mathf.Abs(Dist(x, y, 64, 82) - 20f) - W;
        float body = Arc(x, y, 64, 14, 42f, 14f, 166f) - W;
        return Mathf.Min(head, body);
    }

    public static float Leaderboard(float x, float y)
    {
        // Podium bars
        return Mathf.Min(Mathf.Min(Seg(x, y, 34, 22, 34, 66), Seg(x, y, 64, 22, 64, 100)), Seg(x, y, 94, 22, 94, 80)) - W * 1.1f;
    }

    public static float Play(float x, float y)
    {
        return Polygon(x, y, new[] { new Vector2(42, 24), new Vector2(42, 104), new Vector2(106, 64) }) - 6f;
    }

    public static float Coin(float x, float y)
    {
        float disc = Dist(x, y, 64, 64) - 50f;
        float groove = Mathf.Abs(Dist(x, y, 64, 64) - 32f) - 3.5f;
        return Mathf.Max(disc, -groove);
    }

    public static float Shield(float x, float y)
    {
        // Heater shield outline with a centre line.
        var outline = new[]
        {
            new Vector2(64, 110), new Vector2(104, 96), new Vector2(102, 60), new Vector2(92, 38),
            new Vector2(64, 16), new Vector2(36, 38), new Vector2(26, 60), new Vector2(24, 96),
        };
        float edge = float.MaxValue;
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
            edge = Mathf.Min(edge, Seg(x, y, a.x, a.y, b.x, b.y));
        }
        return Mathf.Min(edge, Seg(x, y, 64, 92, 64, 36)) - W;
    }

    public static float Bolt(float x, float y)
    {
        return Polygon(x, y, new[]
        {
            new Vector2(74, 116), new Vector2(34, 58), new Vector2(60, 58),
            new Vector2(52, 12), new Vector2(96, 74), new Vector2(68, 74),
        }) - 2f;
    }

    public static float Video(float x, float y)
    {
        float frame = Mathf.Abs(RoundedBox(x, y, 64, 64, 48, 36, 14)) - W;
        float tri = Polygon(x, y, new[] { new Vector2(54, 46), new Vector2(54, 82), new Vector2(82, 64) }) - 2f;
        return Mathf.Min(frame, tri);
    }

    public static float Telegram(float x, float y)
    {
        Vector2 a = new Vector2(16, 64), b = new Vector2(112, 104), c = new Vector2(80, 22);
        float outline = Mathf.Min(Mathf.Min(Seg(x, y, a.x, a.y, b.x, b.y), Seg(x, y, b.x, b.y, c.x, c.y)), Seg(x, y, c.x, c.y, a.x, a.y));
        float fold = Seg(x, y, b.x, b.y, 54, 52);
        return Mathf.Min(outline, fold) - W;
    }

    public static float Instagram(float x, float y)
    {
        float frame = Mathf.Abs(RoundedBox(x, y, 64, 64, 44, 44, 26)) - W;
        float lens = Mathf.Abs(Dist(x, y, 64, 64) - 20f) - W;
        float dot = Dist(x, y, 89, 89) - 6.5f;
        return Mathf.Min(frame, Mathf.Min(lens, dot));
    }

    public static float Website(float x, float y)
    {
        float globe = Mathf.Abs(Dist(x, y, 64, 64) - 46f) - W;
        float equator = Seg(x, y, 20, 64, 108, 64) - W;
        float unused;
        float meridian = Mathf.Abs(Ellipse(x, y, 64, 64, 20f, 46f, 0f, out unused)) - W * 0.9f;
        return Mathf.Min(globe, Mathf.Min(equator, meridian));
    }

    public static float Music(float x, float y)
    {
        float head = Dist(x, y, 56, 34) - 16f;
        float stem = Seg(x, y, 70, 38, 70, 104) - W;
        float flag = Seg(x, y, 70, 104, 98, 90) - W;
        return Mathf.Min(head, Mathf.Min(stem, flag));
    }

    public static float Speaker(float x, float y)
    {
        var poly = new[] { new Vector2(16, 50), new Vector2(36, 50), new Vector2(58, 30), new Vector2(58, 98), new Vector2(36, 78), new Vector2(16, 78) };
        float body = Polygon(x, y, poly) - 1f;
        float a1 = Arc(x, y, 62, 64, 24f, -42f, 42f) - W;
        float a2 = Arc(x, y, 62, 64, 44f, -42f, 42f) - W;
        return Mathf.Min(body, Mathf.Min(a1, a2));
    }

    public static float Chevron(float x, float y)
    {
        return Mathf.Min(Seg(x, y, 48, 24, 84, 64), Seg(x, y, 84, 64, 48, 104)) - W * 1.2f;
    }

    public static float Check(float x, float y)
    {
        return Mathf.Min(Seg(x, y, 28, 64, 52, 40), Seg(x, y, 52, 40, 100, 90)) - W * 1.4f;
    }

    public static float Lock(float x, float y)
    {
        float body = Mathf.Abs(RoundedBox(x, y, 64, 42, 38, 28, 10)) - W;
        float shackle = Mathf.Min(Arc(x, y, 64, 78, 20f, 0f, 180f), Mathf.Min(Seg(x, y, 44, 78, 44, 70), Seg(x, y, 84, 78, 84, 70))) - W;
        float keyhole = Seg(x, y, 64, 36, 64, 50) - W;
        return Mathf.Min(body, Mathf.Min(shackle, keyhole));
    }

    public static float Touch(float x, float y)
    {
        return Dist(x, y, 64, 64) - 22f;
    }

    // =====================================================================
    // Shapes
    // =====================================================================

    public static float Rounded(float x, float y) { return RoundedBox(x, y, 64, 64, 64, 64, 48) + 0.5f; }
    public static float Circle(float x, float y) { return Dist(x, y, 128, 128) - 126f; }
    public static float Ring(float x, float y) { return Mathf.Abs(Dist(x, y, 128, 128) - 122f) - 3f; }
    public static float RingThick(float x, float y) { return Mathf.Abs(Dist(x, y, 128, 128) - 116f) - 9f; }

    // =====================================================================
    // Writing
    // =====================================================================

    public static Sprite Paint(string folder, string name, int size, int border, bool mips, Sdf sdf)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 2x2 supersampling for clean edges on diagonals and curves
                float a = 0f;
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                        a += Mathf.Clamp01(0.5f - sdf(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 0.25f * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();

        string path = folder + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = mips;
        importer.filterMode = FilterMode.Trilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // =====================================================================
    // Primitives
    // =====================================================================

    private static float Dist(float x, float y, float cx, float cy)
    {
        float dx = x - cx, dy = y - cy;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    private static float Seg(float x, float y, float ax, float ay, float bx, float by)
    {
        float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>Distance to a circular arc from a0 to a1 degrees (counter-clockwise), with round caps.</summary>
    private static float Arc(float x, float y, float cx, float cy, float r, float a0, float a1)
    {
        float ang = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg;
        float rel = Mathf.Repeat(ang - a0, 360f);
        if (rel <= a1 - a0) return Mathf.Abs(Dist(x, y, cx, cy) - r);
        float e0x = cx + Mathf.Cos(a0 * Mathf.Deg2Rad) * r, e0y = cy + Mathf.Sin(a0 * Mathf.Deg2Rad) * r;
        float e1x = cx + Mathf.Cos(a1 * Mathf.Deg2Rad) * r, e1y = cy + Mathf.Sin(a1 * Mathf.Deg2Rad) * r;
        return Mathf.Min(Dist(x, y, e0x, e0y), Dist(x, y, e1x, e1y));
    }

    /// <summary>
    /// Approximate signed distance to an ellipse (semi-axes a, b, rotated by
    /// rot degrees), normalized by the gradient so strokes keep an even width.
    /// py is the point's y in the ellipse's own frame.
    /// </summary>
    private static float Ellipse(float x, float y, float cx, float cy, float a, float b, float rot, out float py)
    {
        float c = Mathf.Cos(-rot * Mathf.Deg2Rad), s = Mathf.Sin(-rot * Mathf.Deg2Rad);
        float dx = x - cx, dy = y - cy;
        float px = dx * c - dy * s;
        py = dx * s + dy * c;
        float f = Mathf.Sqrt(px * px / (a * a) + py * py / (b * b));
        float gx = px / (a * a), gy = py / (b * b);
        float g = Mathf.Sqrt(gx * gx + gy * gy);
        if (g < 1e-5f) return -Mathf.Min(a, b);
        return f * (f - 1f) / g;
    }

    public static float RoundedBox(float x, float y, float cx, float cy, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x - cx) - (hx - r);
        float qy = Mathf.Abs(y - cy) - (hy - r);
        float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
        return outside + inside - r;
    }

    /// <summary>Exact signed distance to a polygon (negative inside).</summary>
    private static float Polygon(float x, float y, Vector2[] v)
    {
        Vector2 p = new Vector2(x, y);
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float s = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
            d = Mathf.Min(d, Vector2.Dot(b, b));
            bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
        }
        return s * Mathf.Sqrt(d);
    }
}
