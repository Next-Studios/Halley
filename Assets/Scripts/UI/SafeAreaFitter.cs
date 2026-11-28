using UnityEngine;

/// <summary>
/// Shrinks a full-screen RectTransform to the device safe area so notches,
/// punch-hole cameras and rounded corners don't cover UI.
/// Put it on a stretch-anchored container directly under a Canvas.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    [SerializeField] private bool applyTop = true;
    [SerializeField] private bool applyBottom = true;
    [SerializeField] private bool applySides = true;

    private RectTransform _rect;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    private ScreenOrientation _lastOrientation;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        if (_lastSafeArea != Screen.safeArea
            || _lastScreenSize.x != Screen.width
            || _lastScreenSize.y != Screen.height
            || _lastOrientation != Screen.orientation)
        {
            Apply();
        }
    }

    private void Apply()
    {
        if (_rect == null) _rect = GetComponent<RectTransform>();
        if (Screen.width <= 0 || Screen.height <= 0) return;

        Rect safe = Screen.safeArea;
        _lastSafeArea = safe;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        _lastOrientation = Screen.orientation;

        Vector2 min = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        Vector2 max = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);

        if (!applySides) { min.x = 0f; max.x = 1f; }
        if (!applyBottom) { min.y = 0f; }
        if (!applyTop) { max.y = 1f; }

        _rect.anchorMin = min;
        _rect.anchorMax = max;
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }
}
