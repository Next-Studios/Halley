using UnityEngine;

/// <summary>Signature effects that give each trail its character (TrailStyle).</summary>
public enum TrailFx { None, Confetti, Twinkle, Speed, Embers, Aurora, Electric, Glint, Void, Prism }

/// <summary>How one trail looks, layered on top of one of the five comet prefabs.</summary>
public class TrailLook
{
    public string Name;
    public int Price;
    /// <summary>Index into ScreenAndCamera.MainPlayer (the comet prefabs 0-4).</summary>
    public int BaseIndex;
    /// <summary>Recolour the prefab's own particles from A to B. Off = keep the original colours.</summary>
    public bool Recolor;
    public Color ParticleA = Color.white, ParticleB = Color.white;
    /// <summary>Ribbon behind the comet, head to tail.</summary>
    public Color TrailHead = Color.white, TrailTail = Color.white;
    public float TrailWidth = 0.3f;
    public float TrailTime = 0.3f;
    /// <summary>Soft glow at the comet's core (world units).</summary>
    public Color Core = Color.white;
    public float CoreSize = 0.9f;
    public bool Sparkles;
    public Color SparkleA = Color.white, SparkleB = Color.white;
    /// <summary>Cycle the hue of everything over time.</summary>
    public bool Rainbow;
    /// <summary>Signature effect on top of ribbon, glow and sparkles.</summary>
    public TrailFx Fx = TrailFx.None;
    /// <summary>The gameplay perk that makes the trail worth buying.</summary>
    public TrailAbility Ability = TrailAbility.None;
}

/// <summary>
/// Every trail in store order. The index is saved (PlayerPrefs "Trail" and
/// "halley.trail.owned.N"), so only append. 0-4 are the original trails,
/// now with a ribbon and glow; 5+ are new looks built on the same comets.
/// </summary>
public static class TrailCatalog
{
    public static readonly TrailLook[] All =
    {
        new TrailLook { Name = "Simple", Price = 0, BaseIndex = 0,
            Ability = new TrailAbility { Title = "Steady hands", Description = "50% longer to put your finger back", GraceScale = 1.5f },
            TrailHead = Hex(0xE8FBFF, 0.85f), TrailTail = Hex(0x6EE7F2, 0f), TrailWidth = 0.26f, TrailTime = 0.28f,
            Core = Hex(0xCFF8FF, 0.8f), CoreSize = 0.8f },
        new TrailLook { Name = "Color spark", Price = 250, BaseIndex = 1, Fx = TrailFx.Confetti,
            Ability = new TrailAbility { Title = "Lucky", Description = "+15% coins", CoinScale = 1.15f },
            TrailHead = Hex(0xFF5EDB, 0.8f), TrailTail = Hex(0x4FC3F7, 0f), TrailWidth = 0.3f, TrailTime = 0.32f,
            Core = Hex(0xFFB3F0, 0.75f), CoreSize = 0.85f,
            Sparkles = true, SparkleA = Hex(0xFF5EDB, 1f), SparkleB = Hex(0x64FFDA, 1f) },
        new TrailLook { Name = "Stars", Price = 1500, BaseIndex = 2, Fx = TrailFx.Twinkle,
            Ability = new TrailAbility { Title = "Stargazer", Description = "Power-ups appear twice as often", PickupScale = 2f },
            TrailHead = Hex(0xFFF6C8, 0.85f), TrailTail = Hex(0xFFB347, 0f), TrailWidth = 0.28f, TrailTime = 0.34f,
            Core = Hex(0xFFE7A0, 0.8f), CoreSize = 0.9f,
            Sparkles = true, SparkleA = Hex(0xFFF6C8, 1f), SparkleB = Hex(0xFFD54F, 1f) },
        new TrailLook { Name = "Line spark", Price = 800, BaseIndex = 3, Fx = TrailFx.Speed,
            Ability = new TrailAbility { Title = "Daredevil", Description = "Bigger near-miss zone, +1 point each", NearMissScale = 1.8f, NearMissBonus = 1 },
            TrailHead = Hex(0x9DFBFF, 0.9f), TrailTail = Hex(0x2F6BFF, 0f), TrailWidth = 0.16f, TrailTime = 0.4f,
            Core = Hex(0x7DF9FF, 0.8f), CoreSize = 0.75f },
        new TrailLook { Name = "Fire", Price = 1800, BaseIndex = 4, Fx = TrailFx.Embers,
            Ability = new TrailAbility { Title = "Phoenix", Description = "Survive one crash every run", Revives = 1 },
            TrailHead = Hex(0xFFE08A, 0.9f), TrailTail = Hex(0xFF3D00, 0f), TrailWidth = 0.34f, TrailTime = 0.3f,
            Core = Hex(0xFFAB40, 0.85f), CoreSize = 1f,
            Sparkles = true, SparkleA = Hex(0xFFD180, 1f), SparkleB = Hex(0xFF6E40, 1f) },

        // New trails
        new TrailLook { Name = "Aurora", Price = 1200, BaseIndex = 0, Recolor = true, Fx = TrailFx.Aurora,
            Ability = new TrailAbility { Title = "Magnet", Description = "Power-ups fly to you", MagnetRadius = 2.2f },
            ParticleA = Hex(0x7CFFB2, 1f), ParticleB = Hex(0x7B5CFF, 1f),
            TrailHead = Hex(0x7CFFB2, 0.85f), TrailTail = Hex(0x7B5CFF, 0f), TrailWidth = 0.42f, TrailTime = 0.45f,
            Core = Hex(0xB9FFD9, 0.8f), CoreSize = 0.95f },
        new TrailLook { Name = "Plasma", Price = 2000, BaseIndex = 3, Recolor = true, Fx = TrailFx.Electric,
            Ability = new TrailAbility { Title = "Overcharge", Description = "Power-ups last 50% longer", PowerUpScale = 1.5f },
            ParticleA = Hex(0xB388FF, 1f), ParticleB = Hex(0x00E5FF, 1f),
            TrailHead = Hex(0xE1F5FF, 0.95f), TrailTail = Hex(0x7C4DFF, 0f), TrailWidth = 0.22f, TrailTime = 0.38f,
            Core = Hex(0xB388FF, 0.9f), CoreSize = 1f,
            Sparkles = true, SparkleA = Hex(0x00E5FF, 1f), SparkleB = Hex(0xE1F5FF, 1f) },
        new TrailLook { Name = "Gold rush", Price = 2600, BaseIndex = 2, Recolor = true, Fx = TrailFx.Glint,
            Ability = new TrailAbility { Title = "Midas", Description = "+40% coins", CoinScale = 1.4f },
            ParticleA = Hex(0xFFF59D, 1f), ParticleB = Hex(0xFFB300, 1f),
            TrailHead = Hex(0xFFF59D, 0.9f), TrailTail = Hex(0xFF8F00, 0f), TrailWidth = 0.32f, TrailTime = 0.36f,
            Core = Hex(0xFFD54F, 0.9f), CoreSize = 1.05f,
            Sparkles = true, SparkleA = Hex(0xFFFFFF, 1f), SparkleB = Hex(0xFFD54F, 1f) },
        new TrailLook { Name = "Void", Price = 3200, BaseIndex = 0, Recolor = true, Fx = TrailFx.Void,
            Ability = new TrailAbility { Title = "Event horizon", Description = "Gaps are 10% wider", GapScale = 1.1f },
            ParticleA = Hex(0xEDE7FF, 1f), ParticleB = Hex(0x6200EA, 1f),
            TrailHead = Hex(0xFFFFFF, 0.9f), TrailTail = Hex(0x4A00E0, 0f), TrailWidth = 0.36f, TrailTime = 0.5f,
            Core = Hex(0x7C4DFF, 0.95f), CoreSize = 1.15f,
            Sparkles = true, SparkleA = Hex(0xB388FF, 1f), SparkleB = Hex(0xFFFFFF, 1f) },
        new TrailLook { Name = "Rainbow", Price = 4000, BaseIndex = 1, Recolor = true, Rainbow = true, Fx = TrailFx.Prism,
            Ability = new TrailAbility { Title = "Prism", Description = "+25% coins, more power-ups, magnet", CoinScale = 1.25f, PickupScale = 1.5f, MagnetRadius = 1.6f },
            ParticleA = Hex(0xFF5252, 1f), ParticleB = Hex(0x448AFF, 1f),
            TrailHead = Hex(0xFFFFFF, 0.9f), TrailTail = Hex(0xFFFFFF, 0f), TrailWidth = 0.4f, TrailTime = 0.42f,
            Core = Hex(0xFFFFFF, 0.8f), CoreSize = 0.95f,
            Sparkles = true, SparkleA = Hex(0xFFFFFF, 1f), SparkleB = Hex(0xFFFFFF, 1f) },
    };

    private static HalleyStore.Item[] _items;

    public static HalleyStore.Item[] StoreItems
    {
        get
        {
            if (_items != null) return _items;
            _items = new HalleyStore.Item[All.Length];
            for (int i = 0; i < All.Length; i++) _items[i] = new HalleyStore.Item(All[i].Name, All[i].Price);
            return _items;
        }
    }

    public static TrailLook Get(int index)
    {
        return All[Mathf.Clamp(index, 0, All.Length - 1)];
    }

    /// <summary>The comet prefab a trail is built on.</summary>
    public static GameObject BasePrefab(int index, GameObject[] comets)
    {
        if (comets == null || comets.Length == 0) return null;
        return comets[Mathf.Clamp(Get(index).BaseIndex, 0, comets.Length - 1)];
    }

    /// <summary>The playable comet for a trail: the base prefab with its look applied.</summary>
    public static GameObject SpawnPlayer(int index, GameObject[] comets)
    {
        GameObject prefab = BasePrefab(index, comets);
        if (prefab == null) return null;
        GameObject go = Object.Instantiate(prefab);
        TrailStyle.Apply(go, Get(index));
        return go;
    }

    /// <summary>
    /// A look-only copy for the shop preview: no Player, collider, sound or
    /// animator, and not tagged Player (so nothing mistakes it for the comet).
    /// </summary>
    public static GameObject SpawnPreview(int index, GameObject[] comets, Transform parent)
    {
        GameObject prefab = BasePrefab(index, comets);
        if (prefab == null) return null;

        var holder = new GameObject("PreviewHolder");
        holder.SetActive(false);
        GameObject go = Object.Instantiate(prefab, holder.transform);   // inactive: no Awake yet
        go.tag = "Untagged";
        foreach (MonoBehaviour b in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
        foreach (Collider2D c in go.GetComponentsInChildren<Collider2D>(true)) Object.DestroyImmediate(c);
        foreach (Animator a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        foreach (AudioSource s in go.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(s);
        go.transform.SetParent(parent, false);
        Object.Destroy(holder);
        TrailStyle.Apply(go, Get(index));
        return go;
    }

    private static Color Hex(int rgb, float alpha)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
    }
}
