using System;
using System.Collections;
using UnityEngine;

/// <summary>Modal confirm dialog: title, one line of body, Cancel + one primary action.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class HalleyDialog : MonoBehaviour
{
    public enum Style { Accent, Coin, Danger }

    public RectTransform Card;
    public TMPro.TextMeshProUGUI TitleLabel;
    public TMPro.TextMeshProUGUI BodyLabel;
    public UnityEngine.UI.Button ConfirmButton;
    public UnityEngine.UI.Image ConfirmBackground;
    public TMPro.TextMeshProUGUI ConfirmLabel;
    public UnityEngine.UI.Button CancelButton;
    public TMPro.TextMeshProUGUI CancelLabel;
    public UnityEngine.UI.Button ScrimButton;

    private CanvasGroup _group;
    private Action _onConfirm;
    private Coroutine _anim;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        if (ConfirmButton != null) ConfirmButton.onClick.AddListener(Confirm);
        if (CancelButton != null) CancelButton.onClick.AddListener(Close);
        if (ScrimButton != null) ScrimButton.onClick.AddListener(Close);
    }

    public void Show(string title, string body, string confirm, Style style, Action onConfirm, string cancel = "Cancel")
    {
        if (_group == null) _group = GetComponent<CanvasGroup>();
        TitleLabel.text = title;
        BodyLabel.text = body;
        BodyLabel.gameObject.SetActive(!string.IsNullOrEmpty(body));
        ConfirmLabel.text = confirm;
        CancelLabel.text = cancel;
        _onConfirm = onConfirm;

        Color bg = style == Style.Coin ? HalleyTheme.Coin : style == Style.Danger ? HalleyTheme.Danger : HalleyTheme.Accent;
        Color fg = style == Style.Coin ? HalleyTheme.OnCoin : style == Style.Danger ? HalleyTheme.Text : HalleyTheme.OnAccent;
        ConfirmBackground.color = bg;
        ConfirmLabel.color = fg;

        IsOpen = true;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        _group.blocksRaycasts = true;
        _group.interactable = true;
        Run(1f);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _onConfirm = null;
        _group.interactable = false;
        _group.blocksRaycasts = false;
        Run(0f);
    }

    private void Confirm()
    {
        Action action = _onConfirm;
        Close();
        if (action != null) action();
    }

    private void Run(float target)
    {
        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(Animate(target));
    }

    private IEnumerator Animate(float target)
    {
        float start = _group.alpha;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / HalleyTheme.DialogFade;
            float e = HalleyScreen.EaseOut(Mathf.Clamp01(t));
            _group.alpha = Mathf.Lerp(start, target, e);
            float s = Mathf.Lerp(target > 0f ? 0.94f : 1f, target > 0f ? 1f : 0.96f, e);
            if (Card != null) Card.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        _group.alpha = target;
        if (Card != null) Card.localScale = Vector3.one;
        if (target <= 0f) gameObject.SetActive(false);
        _anim = null;
    }
}
