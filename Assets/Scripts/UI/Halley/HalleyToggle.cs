using System;
using System.Collections;
using UnityEngine;

/// <summary>An on/off switch. The whole row is the tap target.</summary>
public class HalleyToggle : MonoBehaviour
{
    public UnityEngine.UI.Button Button;
    public UnityEngine.UI.Image Track;
    public RectTransform Knob;
    public TMPro.TextMeshProUGUI StateLabel;
    public float KnobTravel = 44f;

    public event Action<bool> Changed;

    private bool _on;
    private Coroutine _anim;

    public bool IsOn { get { return _on; } }

    private void Awake()
    {
        if (Button != null) Button.onClick.AddListener(() => Set(!_on, true, true));
    }

    public void Set(bool on, bool animate, bool notify)
    {
        _on = on;
        if (StateLabel != null) StateLabel.text = on ? "On" : "Off";
        if (_anim != null) StopCoroutine(_anim);
        if (animate && isActiveAndEnabled) _anim = StartCoroutine(Slide());
        else Apply(1f);
        if (notify && Changed != null) Changed(on);
    }

    private IEnumerator Slide()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.14f;
            Apply(HalleyScreen.EaseOut(Mathf.Clamp01(t)));
            yield return null;
        }
        Apply(1f);
        _anim = null;
    }

    private void Apply(float k)
    {
        float from = _on ? -KnobTravel : KnobTravel;
        float to = _on ? KnobTravel : -KnobTravel;
        if (Knob != null) Knob.anchoredPosition = new Vector2(Mathf.Lerp(from, to, k), 0f);
        if (Track != null)
        {
            Color off = HalleyTheme.SurfaceStrong;
            Color on = HalleyTheme.Accent;
            Track.color = _on ? Color.Lerp(off, on, k) : Color.Lerp(on, off, k);
        }
    }
}
