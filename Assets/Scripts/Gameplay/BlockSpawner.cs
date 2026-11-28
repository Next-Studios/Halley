using Halley.Core;
using UnityEngine;

/// <summary>
/// Spawns rows ahead of the camera using the level's rules: spacing and gap
/// width tighten with the score, each row gets a pattern, and every gap is
/// within reach of the one before it.
/// </summary>
public class BlockSpawner
{
    /// <summary>Rows exist up to this far above the camera centre (the original kept about two rows ahead).</summary>
    public const float Lookahead = 17f;

    private readonly GameObject _prefab;
    private readonly LevelRules _rules;
    private readonly PatternPicker _picker;
    private readonly float _minX, _maxX;
    private float _nextY, _lastX;
    private int _zigzagLeft, _zigzagIndex;
    private int _rowsSpawned;

    public BlockSpawner(GameObject prefab, LevelRules rules, float firstRowY, float firstRowX, float minX, float maxX, int seed)
    {
        _prefab = prefab;
        _rules = rules ?? LevelCatalog.OriginalRules();
        _picker = new PatternPicker(seed);
        _minX = minX;
        _maxX = maxX;
        _lastX = firstRowX;
        _nextY = firstRowY + DifficultyModel.Spacing(_rules, 0);
    }

    public void FillAhead(float cameraY, int score)
    {
        if (_prefab == null) return;
        int guard = 0;
        while (_nextY < cameraY + Lookahead && guard++ < 8) SpawnRow(score);
    }

    private void SpawnRow(int score)
    {
        float spacing = DifficultyModel.Spacing(_rules, score);
        float gap = DifficultyModel.GapWidth(_rules, score) * Run.Ability.GapScale;
        PatternKind kind;
        float x;

        if (_zigzagLeft > 0)
        {
            kind = PatternKind.Zigzag;
            x = _picker.NextZigzagCenter(_lastX, _minX, _maxX, _rules.MaxLateralStep, _zigzagIndex++);
            _zigzagLeft--;
        }
        else
        {
            // The first two rows after the start are always calm.
            kind = _rowsSpawned < 2 ? PatternKind.Static : _picker.Pick(_rules, score);
            x = _picker.NextGapCenter(_lastX, _minX, _maxX, _rules.MaxLateralStep);
            if (kind == PatternKind.Zigzag)
            {
                _zigzagLeft = Mathf.Max(0, _rules.ZigzagRows - 1);
                _zigzagIndex = 0;
            }
        }

        Vector3 position = new Vector3(x, _nextY, _prefab.transform.position.z);
        GameObject row = Object.Instantiate(_prefab, position, _prefab.transform.rotation);
        Blocks blocks = row.GetComponent<Blocks>();
        if (blocks != null) blocks.Configure(kind, gap, _rules, _minX, _maxX, _picker.NextFloat());

        if (kind != PatternKind.Zigzag && kind != PatternKind.Narrow) TryPlacePickup(row, score);

        _lastX = x;
        _rowsSpawned++;
        _nextY += _zigzagLeft > 0 ? spacing * _rules.ZigzagSpacing : spacing;
    }

    private void TryPlacePickup(GameObject row, int score)
    {
        LevelCatalog catalog = LevelCatalog.Instance;
        float chance = Mathf.Min(0.6f, (catalog != null ? catalog.PickupChance : 0f) * Run.Ability.PickupScale);
        int from = catalog != null ? catalog.PickupFromScore : 10;
        if (score < from || _picker.NextFloat() >= chance) return;

        PickupKind kind;
        if (Run.HasShield) kind = PickupKind.DoubleCoins;
        else if (Run.DoubleCoinPassesLeft > 0) kind = PickupKind.Shield;
        else kind = _picker.NextFloat() < 0.5f ? PickupKind.Shield : PickupKind.DoubleCoins;
        Pickup.Spawn(kind, row.transform);
    }
}
