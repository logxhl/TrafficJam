using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LosePopupAnimation : MonoBehaviour
{
    private RectTransform _card;
    private RectTransform _bus;
    private RectTransform _title;
    private RectTransform _message;
    private RectTransform _replay;
    private Image _backdrop;
    private Button _replayButton;
    private Vector3 _cardScale;
    private Vector3 _busScale;
    private Vector3 _titleScale;
    private Vector3 _messageScale;
    private Vector3 _replayScale;
    private Vector2 _busPosition;
    private Color _backdropColor;
    private bool _busWasActive;
    private bool _messageWasActive;
    private bool _replayWasActive;
    private bool _replayWasInteractable;
    private Sequence _sequence;

    private void Awake()
    {
        var content = transform.Find("Lose");
        _card = (RectTransform)content.Find("LoseCard");
        _bus = (RectTransform)content.Find("icon_lose");
        _title = (RectTransform)content.Find("label_Lose");
        _message = (RectTransform)content.Find("Text_Lose");
        _replay = (RectTransform)content.Find("Button_Replay");
        _backdrop = GetComponent<Image>();
        _replayButton = _replay.GetComponent<Button>();

        _cardScale = _card.localScale;
        _busScale = _bus.localScale;
        _titleScale = _title.localScale == Vector3.zero ? Vector3.one : _title.localScale;
        _messageScale = _message.localScale;
        _replayScale = _replay.localScale;
        _busPosition = _bus.anchoredPosition;
        _backdropColor = _backdrop.color;
        _busWasActive = _bus.gameObject.activeSelf;
        _messageWasActive = _message.gameObject.activeSelf;
        _replayWasActive = _replay.gameObject.activeSelf;
        _replayWasInteractable = _replayButton.interactable;
    }

    private void OnEnable()
    {
        _bus.gameObject.SetActive(true);
        _message.gameObject.SetActive(true);
        _replay.gameObject.SetActive(true);
        _replayButton.interactable = false;

        _card.localScale = _cardScale * 0.72f;
        _bus.localScale = _busScale * 0.8f;
        _bus.anchoredPosition = _busPosition + Vector2.up * 100f;
        _title.localScale = Vector3.zero;
        _message.localScale = Vector3.zero;
        _replay.localScale = Vector3.zero;
        _backdrop.color = new Color(_backdropColor.r, _backdropColor.g, _backdropColor.b, 0f);

        _sequence = DOTween.Sequence().SetUpdate(true);
        _sequence.Insert(0f, _backdrop.DOFade(_backdropColor.a, 0.2f));
        _sequence.Insert(0f, _card.DOScale(_cardScale, 0.35f).SetEase(Ease.OutBack));
        _sequence.Insert(0.16f, _bus.DOAnchorPos(_busPosition, 0.35f).SetEase(Ease.OutBack));
        _sequence.Insert(0.16f, _bus.DOScale(_busScale, 0.35f).SetEase(Ease.OutBack));
        _sequence.Insert(0.24f, _title.DOScale(_titleScale, 0.3f).SetEase(Ease.OutBack));
        _sequence.Insert(0.46f, _message.DOScale(_messageScale, 0.2f).SetEase(Ease.OutBack));
        _sequence.Insert(0.54f, _replay.DOScale(_replayScale, 0.25f).SetEase(Ease.OutBack));
        _sequence.OnComplete(() => _replayButton.interactable = _replayWasInteractable);
    }

    private void OnDisable()
    {
        _sequence?.Kill();
        _sequence = null;
        _card.localScale = _cardScale;
        _bus.localScale = _busScale;
        _title.localScale = _titleScale;
        _message.localScale = _messageScale;
        _replay.localScale = _replayScale;
        _bus.anchoredPosition = _busPosition;
        _backdrop.color = _backdropColor;
        _replayButton.interactable = _replayWasInteractable;
        _bus.gameObject.SetActive(_busWasActive);
        _message.gameObject.SetActive(_messageWasActive);
        _replay.gameObject.SetActive(_replayWasActive);
    }
}
