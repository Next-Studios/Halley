using System.Collections;
using UnityEngine;

/// <summary>Short, non-blocking message above the tab bar.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class HalleyToast : MonoBehaviour
{
    public TMPro.TextMeshProUGUI Label;
    public UnityEngine.UI.Image Background;

    private CanvasGroup _group;
    private Coroutine _routine;

    public void Show(string message, bool positive = false)
    {
        if (_group == null) _group = GetComponent<CanvasGroup>();
        Label.text = message;
        if (Background != null)
            Background.color = positive ? HalleyTheme.WithAlpha(HalleyTheme.Success, 0.95f) : HalleyTheme.DialogSurface;
        Label.color = positive ? HalleyTheme.OnAccent : HalleyTheme.Text;

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        RectTransform rt = (RectTransform)transform;
        Vector2 basePos = rt.anchoredPosition;
        basePos.y = Mathf.Max(basePos.y, 0f);

        yield return Fade(0f, 1f, rt, basePos);
        float wait = 0f;
        while (wait < HalleyTheme.ToastTime) { wait += Time.unscaledDeltaTime; yield return null; }
        yield return Fade(1f, 0f, rt, basePos);
        gameObject.SetActive(false);
        _routine = null;
    }

    private IEnumerator Fade(float from, float to, RectTransform rt, Vector2 basePos)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.16f;
            float e = HalleyScreen.EaseOut(Mathf.Clamp01(t));
            _group.alpha = Mathf.Lerp(from, to, e);
            rt.anchoredPosition = basePos + new Vector2(0f, (1f - _group.alpha) * -24f);
            yield return null;
        }
        _group.alpha = to;
        rt.anchoredPosition = basePos;
    }
}
