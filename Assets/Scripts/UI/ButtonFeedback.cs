using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Gives a button a quick "squish" when pressed so taps feel acknowledged.
/// Works alongside Animators that also drive localScale: each LateUpdate it
/// re-reads whatever scale the Animator (or anything else) wrote and applies
/// the press factor on top, instead of fighting it.
/// </summary>
[DisallowMultipleComponent]
public class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField, Range(0.7f, 1f)] private float pressedScale = 0.92f;
    [SerializeField] private float speed = 22f;

    private UnityEngine.UI.Selectable _selectable;
    private Vector3 _baseScale;
    private Vector3 _lastApplied;
    private float _factor = 1f;
    private bool _pressed;
    private bool _hasBase;

    private void Awake()
    {
        _selectable = GetComponent<UnityEngine.UI.Selectable>();
    }

    private void OnDisable()
    {
        _pressed = false;
        if (_hasBase)
        {
            transform.localScale = _baseScale;
        }
        _factor = 1f;
        _hasBase = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_selectable != null && !_selectable.IsInteractable()) return;
        _pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _pressed = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _pressed = false;
    }

    private void LateUpdate()
    {
        Vector3 current = transform.localScale;

        // Something other than us changed the scale (an Animator, a script that
        // hides panels with scale 0, ...). Treat that as the new base.
        if (!_hasBase || current != _lastApplied)
        {
            _baseScale = current;
            _hasBase = true;
        }

        float target = _pressed ? pressedScale : 1f;
        // unscaledDeltaTime so feedback still works while the game is paused (timeScale 0).
        _factor = Mathf.MoveTowards(_factor, target, speed * Time.unscaledDeltaTime);

        if (Mathf.Approximately(_factor, 1f) && !_pressed)
        {
            _factor = 1f;
            _lastApplied = _baseScale;
            if (current != _baseScale) transform.localScale = _baseScale;
            return;
        }

        _lastApplied = new Vector3(_baseScale.x * _factor, _baseScale.y * _factor, _baseScale.z);
        transform.localScale = _lastApplied;
    }
}
