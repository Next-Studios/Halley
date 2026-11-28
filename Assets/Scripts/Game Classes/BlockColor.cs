using UnityEngine;

/// <summary>Tints a bar sprite with the colour its row picked.</summary>
public class BlockColor : MonoBehaviour
{
    private void Start()
    {
        Blocks row = GetComponentInParent<Blocks>();
        var sprite = GetComponent<SpriteRenderer>();
        if (row != null && sprite != null) sprite.color = row.BackColor;
    }
}
