using UnityEngine;

/// <summary>Turns the Player back on after a rewarded continue.</summary>
public class CodeActiver : MonoBehaviour
{
    public Player PlayerCode;

    private void OnEnable() { GameEvents.Continued += OnContinued; }
    private void OnDisable() { GameEvents.Continued -= OnContinued; }

    private void OnContinued()
    {
        if (PlayerCode != null) PlayerCode.enabled = true;
    }
}
