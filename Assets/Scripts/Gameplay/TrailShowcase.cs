using UnityEngine;

/// <summary>
/// Live preview in the trail shop: the selected trail's comet flies a
/// figure-eight in the middle of the screen so its ribbon and sparkles show.
/// Replaces the old fixed strip of five preview objects, so any number of
/// trails can be previewed.
/// </summary>
public class TrailShowcase : MonoBehaviour
{
    private const float Width = 1.25f, Height = 0.7f, Speed = 1.6f;
    private static readonly Vector3 Offset = new Vector3(0f, 1.1f, 9f);   // above centre, in front of the background

    private GameObject[] _comets;
    private GameObject _current;
    private int _index = -1;
    private float _t;

    public static TrailShowcase Create(Camera camera, GameObject[] comets)
    {
        var go = new GameObject("TrailShowcase");
        go.transform.SetParent(camera.transform, false);
        go.transform.localPosition = Offset;
        var showcase = go.AddComponent<TrailShowcase>();
        showcase._comets = comets;
        return showcase;
    }

    public void Show(int index)
    {
        if (index == _index && _current != null) return;
        _index = index;
        if (_current != null) Destroy(_current);
        _current = TrailCatalog.SpawnPreview(index, _comets, transform);
        if (_current == null) return;
        _current.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        _t = 0f;
        Place();
        TrailStyle style = _current.GetComponent<TrailStyle>();
        if (style != null) style.ClearRibbon();
    }

    private void Update()
    {
        if (_current == null) return;
        _t += Time.unscaledDeltaTime * Speed;
        Place();
    }

    private void Place()
    {
        // Lemniscate of Gerono: a smooth figure-eight.
        float x = Mathf.Sin(_t) * Width;
        float y = Mathf.Sin(_t) * Mathf.Cos(_t) * Height * 2f;
        _current.transform.localPosition = new Vector3(x, y, 0f);
    }
}
