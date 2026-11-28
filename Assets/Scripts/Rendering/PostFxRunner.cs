using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Halley.Rendering
{
    /// <summary>Per-frame part of UrpPostFx: menu blur fade and the music pulse on the bloom.</summary>
    public class PostFxRunner : MonoBehaviour
    {
        public float Pulse;
        private Bloom _bloom;
        private float _bloomBase;
        private Volume _menu;

        internal void Init(Bloom bloom, float bloomBase, Volume menu)
        {
            _bloom = bloom;
            _bloomBase = bloomBase;
            _menu = menu;
        }

        private void Update()
        {
            if (_menu != null)
                _menu.weight = Mathf.MoveTowards(_menu.weight, UrpPostFx.MenuBlurWanted ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (_bloom != null && Pulse > 0f)
                _bloom.intensity.value = _bloomBase * (1f + 0.9f * Pulse);
        }
    }
}
