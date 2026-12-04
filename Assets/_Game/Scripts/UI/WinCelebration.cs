using System.Collections;
using DG.Tweening;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.UI.Image))]
public sealed class WinCelebration : MonoBehaviour
{
    private static readonly Color32[] ConfettiColors =
    {
        new Color32(255, 200, 40, 255),
        new Color32(255, 81, 143, 255),
        new Color32(37, 196, 255, 255),
        new Color32(107, 234, 69, 255),
        new Color32(181, 109, 255, 255)
    };

    private const int ConfettiCount = 18;
    private readonly UnityEngine.UI.Image[] _confetti = new UnityEngine.UI.Image[ConfettiCount];
    private RectTransform _trophy;
    private Sequence _celebration;

    private void Awake()
    {
        _trophy = (RectTransform)transform;
        for (int i = 0; i < _confetti.Length; i++)
        {
            var piece = new GameObject("Confetti", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            piece.layer = gameObject.layer;
            var image = piece.GetComponent<UnityEngine.UI.Image>();
            image.rectTransform.SetParent(_trophy.parent, false);
            image.rectTransform.SetSiblingIndex(_trophy.GetSiblingIndex());
            image.rectTransform.sizeDelta = new Vector2(14 + i % 3 * 4, 8 + i % 4 * 3);
            image.raycastTarget = false;
            piece.SetActive(false);
            _confetti[i] = image;
        }
    }

    private void OnEnable()
    {
        _trophy.localScale = Vector3.one * 0.66f;
        StartCoroutine(PlayCelebration());
    }

    private IEnumerator PlayCelebration()
    {
        // The popup sequencer activates the trophy from a DOTween callback.
        yield return null;

        _celebration = DOTween.Sequence().SetUpdate(true);
        _celebration.Join(_trophy.DOScale(1f, 0.4f).SetEase(Ease.OutBack));

        for (int i = 0; i < _confetti.Length; i++)
        {
            var image = _confetti[i];
            var rect = image.rectTransform;
            float side = i % 2 == 0 ? -1f : 1f;
            int step = i / 2;
            var origin = _trophy.anchoredPosition + new Vector2(side * 106f, -42f);
            var peak = origin + new Vector2(side * (100f + step * 18f), 70f + step % 5 * 26f);
            var end = peak + new Vector2(side * 36f, -145f - step % 3 * 30f);

            rect.anchoredPosition = origin;
            rect.localRotation = Quaternion.identity;
            image.color = ConfettiColors[i % ConfettiColors.Length];
            image.gameObject.SetActive(true);

            var flight = DOTween.Sequence();
            flight.Append(rect.DOAnchorPos(peak, 0.38f).SetEase(Ease.OutQuad));
            flight.Append(rect.DOAnchorPos(end, 0.52f).SetEase(Ease.InQuad));
            flight.Insert(0f, rect.DOLocalRotate(new Vector3(0f, 0f, side * (180f + step * 28f)),
                0.9f, RotateMode.FastBeyond360).SetEase(Ease.Linear));
            flight.Insert(0.55f, image.DOFade(0f, 0.35f));
            flight.AppendCallback(() => image.gameObject.SetActive(false));
            _celebration.Insert(0.06f + step * 0.013f, flight);
        }

        _celebration.OnKill(() => _celebration = null);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        _celebration?.Kill();
        _trophy.localScale = Vector3.one;
        foreach (var image in _confetti)
        {
            if (image != null)
                image.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        foreach (var image in _confetti)
        {
            if (image != null)
                Destroy(image.gameObject);
        }
    }
}
