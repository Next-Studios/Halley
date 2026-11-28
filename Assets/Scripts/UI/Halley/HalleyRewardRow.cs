using UnityEngine;

/// <summary>One "earn coins" row in the Rewards screen.</summary>
public class HalleyRewardRow : MonoBehaviour
{
    public UnityEngine.UI.Button ActionButton;
    public UnityEngine.UI.Image ActionBackground;
    public TMPro.TextMeshProUGUI ActionLabel;
    public TMPro.TextMeshProUGUI AmountLabel;

    public void SetState(string action, int amount, bool claimed)
    {
        AmountLabel.text = "+" + amount;
        ActionLabel.text = claimed ? "Claimed" : action;
        ActionBackground.color = claimed ? HalleyTheme.Surface : HalleyTheme.Accent;
        ActionLabel.color = claimed ? HalleyTheme.TextSecondary : HalleyTheme.OnAccent;
    }
}
