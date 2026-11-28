using UnityEngine;

/// <summary>One icon in the bottom tab bar. The selected tab turns accent and shows a dot.</summary>
public class HalleyTab : MonoBehaviour
{
    public UnityEngine.UI.Button Button;
    public UnityEngine.UI.Image Icon;
    public UnityEngine.UI.Image Indicator;
    public HalleyScreen Target;

    public void SetSelected(bool selected)
    {
        if (Icon != null) Icon.color = selected ? HalleyTheme.Accent : HalleyTheme.WithAlpha(HalleyTheme.TextSecondary, 0.8f);
        if (Indicator != null) Indicator.enabled = selected;
    }
}
