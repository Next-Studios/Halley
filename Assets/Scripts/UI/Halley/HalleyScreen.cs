using System.Collections;
using UnityEngine;

/// <summary>
/// Base class for a full menu screen. Screens fade and slide in using
/// unscaled time, so they animate even while the game is paused.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class HalleyScreen : MonoBehaviour
{
    [Header("Chrome")]
    public string Title = "";
    public bool ShowTabBar = true;
    public bool ShowBackButton = false;
    public bool ShowGiftButton = false;
    public bool ShowProfileButton = false;
    [Range(0f, 1f)] public float ScrimAlpha = 0.55f;
    public bool ShowPlayer = false;
    public bool CameraBlur = true;

    [HideInInspector] public HalleyUIRouter Router;

    private CanvasGroup _group;
    private RectTransform _rect;
    private Coroutine _anim;

    public bool IsVisible { get; private set; }

    protected CanvasGroup Group
    {
        get { if (_group == null) _group = GetComponent<CanvasGroup>(); return _group; }
    }

    protected HalleyGameBridge Bridge { get { return Router != null ? Router.Bridge : null; } }

    public void Show(bool animate)
    {
        IsVisible = true;
        gameObject.SetActive(true);
        Group.interactable = true;
        Group.blocksRaycasts = true;
        OnShow();
        Animate(1f, animate);
    }

    public void Hide(bool animate)
    {
        if (!IsVisible && !gameObject.activeSelf) return;
        IsVisible = false;
        Group.interactable = false;
        Group.blocksRaycasts = false;
        OnHide();
        Animate(0f, animate);
    }

    /// <summary>Refresh content every time the screen opens.</summary>
    protected virtual void OnShow() { }
    protected virtual void OnHide() { }

    /// <summary>Return true if the screen handled Back itself.</summary>
    public virtual bool OnBack() { return false; }

    private void Animate(float target, bool animate)
    {
        if (_rect == null) _rect = (RectTransform)transform;
        if (_anim != null) StopCoroutine(_anim);

        if (!animate || !isActiveAndEnabled)
        {
            Group.alpha = target;
            _rect.anchoredPosition = Vector2.zero;
            if (target <= 0f) gameObject.SetActive(false);
            return;
        }
        _anim = StartCoroutine(AnimateRoutine(target));
    }

    private IEnumerator AnimateRoutine(float target)
    {
        float start = Group.alpha;
        float startY = target > 0f ? -HalleyTheme.ScreenSlide : _rect.anchoredPosition.y;
        float endY = target > 0f ? 0f : -HalleyTheme.ScreenSlide * 0.5f;
        if (target > 0f && start <= 0.01f) _rect.anchoredPosition = new Vector2(0f, startY);
        else startY = _rect.anchoredPosition.y;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / HalleyTheme.ScreenFade;
            float e = EaseOut(Mathf.Clamp01(t));
            Group.alpha = Mathf.Lerp(start, target, e);
            _rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, e));
            yield return null;
        }
        Group.alpha = target;
        _rect.anchoredPosition = Vector2.zero;
        if (target <= 0f) gameObject.SetActive(false);
        _anim = null;
    }

    public static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
