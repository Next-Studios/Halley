using UnityEngine;

/// <summary>
/// Marks an old HUD element that Halley > Build New UI made invisible (with a
/// CanvasGroup at alpha 0) because the new HUD draws it instead. The object
/// stays active so the gameplay scripts that drive it keep working.
/// Halley > Restore Old UI removes the marker and its CanvasGroup.
/// </summary>
[DisallowMultipleComponent]
public class HalleyLegacyHidden : MonoBehaviour
{
}
