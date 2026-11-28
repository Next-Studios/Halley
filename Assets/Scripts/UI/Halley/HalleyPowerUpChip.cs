using UnityEngine;

/// <summary>HUD chip for an active power-up: icon in a ring that empties as it runs out.</summary>
public class HalleyPowerUpChip : MonoBehaviour
{
    public CanvasGroup Group;
    public UnityEngine.UI.Image Fill;
    public UnityEngine.UI.Image Icon;
    public UnityEngine.UI.Image Glow;
    public TMPro.TextMeshProUGUI Label;

    private bool _active;
    private float _pop;
    private string _shown = "";

    /// <param name="remaining">0..1 of the power-up left; 0 hides the chip.</param>
    public void Show(float remaining, string label, float dt)
    {
        bool active = remaining > 0f;
        if (active && !_active) _pop = 1f;
        _active = active;

        Group.alpha = Mathf.MoveTowards(Group.alpha, active ? 1f : 0f, dt * 6f);
        if (!active && Group.alpha <= 0f) return;

        if (active) Fill.fillAmount = Mathf.Clamp01(remaining);
        if (label != _shown && Label != null) { _shown = label; Label.text = label; }

        _pop = Mathf.MoveTowards(_pop, 0f, dt * 3f);
        bool low = active && remaining < 0.2f;
        float blink = low ? (Mathf.Repeat(Time.unscaledTime * 5f, 1f) < 0.5f ? 1f : 0.45f) : 1f;
        float s = 1f + 0.25f * _pop * _pop;
        transform.localScale = new Vector3(s, s, 1f);
        if (Icon != null) Icon.canvasRenderer.SetAlpha(blink);
        if (Glow != null) Glow.canvasRenderer.SetAlpha((0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f)) * blink);
    }
}
