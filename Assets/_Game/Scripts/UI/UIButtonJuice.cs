using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float pressDuration = 0.08f;
    [SerializeField] private float releaseDuration = 0.22f;

    private Button button;
    private Vector3 restScale = Vector3.one;
    private bool isPressed;

    private void Awake()
    {
        button = GetComponent<Button>();
        restScale = transform.localScale;
    }

    private void OnDisable()
    {
        isPressed = false;
        transform.DOKill();
        transform.localScale = restScale;
    }

    private void OnDestroy()
    {
        transform.DOKill();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        isPressed = true;
        transform.DOKill();
        transform.DOScale(restScale * pressedScale, pressDuration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPressed) return;
        isPressed = false;
        ReleaseBounce();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isPressed) return;
        isPressed = false;
        ReleaseBounce();
    }

    private void ReleaseBounce()
    {
        transform.DOKill();
        transform.DOScale(restScale, releaseDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);
    }
}
