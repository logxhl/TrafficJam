using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển kịch bản tutorial cho từng Booster khi lần đầu được mở khóa (Shuffle Lv.4, Sort Lv.8, VIP Slot Lv.10).
/// </summary>
public class BoosterTutorialController : MonoBehaviour
{
    public enum TutorialStep
    {
        None,
        IntroPanel,
        PointBoosterButton,
        PointConfirmButton,
        PointVipCar
    }

    [Header("---- Core Refs ----")]
    public UIController uiController;

    [Header("---- Unlocked Intro Panels ----")]
    public GameObject obj_ShuffleUnlockedPanel;
    public GameObject obj_SortUnlockedPanel;
    public GameObject obj_VipUnlockedPanel;

    [Header("---- Confirm Buttons Inside Booster Panels ----")]
    public RectTransform rect_ShuffleConfirmButton;
    public RectTransform rect_SortConfirmButton;
    public RectTransform rect_VipConfirmButton;

    [Header("---- Hand Guide & Tooltip ----")]
    public RectTransform rect_Hand;
    public GameObject obj_HintBox;
    public TextMeshProUGUI text_Hint;
    [SerializeField] private Vector2 handOffsetUI = new Vector2(20f, -20f);
    [SerializeField] private Vector2 handOffsetConfirmUI = new Vector2(55f, -35f);
    [SerializeField] private Vector2 handOffsetWorldCar = new Vector2(20f, -15f);
    [SerializeField] private float handBounceDistance = 18f;
    [SerializeField] private float handBounceDuration = 0.45f;

    public TutorialStep CurrentStep { get; private set; } = TutorialStep.None;
    public BoosterType? ActiveBooster { get; private set; }

    public bool IsTutorialActive => CurrentStep != TutorialStep.None;
    public bool ShouldBlockCarClicks =>
        CurrentStep == TutorialStep.IntroPanel ||
        CurrentStep == TutorialStep.PointBoosterButton ||
        CurrentStep == TutorialStep.PointConfirmButton;

    private readonly Queue<BoosterType> _pendingTutorials = new Queue<BoosterType>();
    private readonly HashSet<Button> _boundIntroButtons = new HashSet<Button>();
    private Tween _handTween;
    private Coroutine _waitStartCoroutine;
    private Canvas _rootCanvas;

    private void Awake()
    {
        if (uiController == null)
            uiController = GetComponentInParent<UIController>();
        RefreshAutoRefs();
        HideGuideVisuals();
    }

    public void RefreshAutoRefs()
    {
        if (uiController == null)
            uiController = GetComponentInParent<UIController>();

        Transform gameplayRoot = null;
        if (uiController != null)
        {
            if (uiController.trans_GameplayUIBottomRoot != null)
                gameplayRoot = uiController.trans_GameplayUIBottomRoot.parent;
            else if (uiController.obj_ShufflePanel != null)
                gameplayRoot = uiController.obj_ShufflePanel.transform.parent;
        }

        if (gameplayRoot != null)
            _rootCanvas = gameplayRoot.GetComponentInParent<Canvas>();
        if (_rootCanvas == null)
            _rootCanvas = GetComponentInParent<Canvas>();

        DisableGuideRaycasts();
        ResolvePanelFallbacks(gameplayRoot);
    }

    private void ResolvePanelFallbacks(Transform gameplayRoot)
    {
        if (gameplayRoot != null)
        {
            if (obj_ShuffleUnlockedPanel == null)
                obj_ShuffleUnlockedPanel = gameplayRoot.Find("ShuffleUnlockedPanel")?.gameObject;
            if (obj_SortUnlockedPanel == null)
                obj_SortUnlockedPanel = gameplayRoot.Find("SortUnlockedPanel")?.gameObject;
            if (obj_VipUnlockedPanel == null)
                obj_VipUnlockedPanel = gameplayRoot.Find("VipUnlockedPanel")?.gameObject;
        }

        BindIntroButtons(obj_ShuffleUnlockedPanel);
        BindIntroButtons(obj_SortUnlockedPanel);
        BindIntroButtons(obj_VipUnlockedPanel);

        if (uiController != null)
        {
            if (rect_ShuffleConfirmButton == null && uiController.obj_ShufflePanel != null)
                rect_ShuffleConfirmButton = uiController.obj_ShufflePanel.GetComponentInChildren<Button>(true)?.GetComponent<RectTransform>();
            if (rect_SortConfirmButton == null && uiController.obj_SortPanel != null)
                rect_SortConfirmButton = uiController.obj_SortPanel.GetComponentInChildren<Button>(true)?.GetComponent<RectTransform>();
            if (rect_VipConfirmButton == null && uiController.obj_VipSlotPanel != null)
                rect_VipConfirmButton = uiController.obj_VipSlotPanel.GetComponentInChildren<Button>(true)?.GetComponent<RectTransform>();
        }
    }

    private void BindIntroButtons(GameObject panel)
    {
        if (panel == null) return;
        foreach (var btn in panel.GetComponentsInChildren<Button>(true))
        {
            if (btn == null || _boundIntroButtons.Contains(btn)) continue;
            _boundIntroButtons.Add(btn);
            btn.onClick.AddListener(OnIntroContinueClicked);
        }
    }

    private void OnDisable()
    {
        if (_waitStartCoroutine != null)
        {
            StopCoroutine(_waitStartCoroutine);
            _waitStartCoroutine = null;
        }
        StopHandTween();
    }

    private void DisableGuideRaycasts()
    {
        if (rect_Hand != null)
        {
            foreach (var g in rect_Hand.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
        }
        if (obj_HintBox != null)
        {
            foreach (var g in obj_HintBox.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
        }
    }

    public void EnqueueTutorials(List<BoosterType> newlyUnlocked)
    {
        var dm = GameManager.Instance != null ? GameManager.Instance.dataManager : null;
        if (dm == null) return;

        if (newlyUnlocked != null)
        {
            foreach (var type in newlyUnlocked)
            {
                if (!dm.IsBoosterTutorialDone(type) && !_pendingTutorials.Contains(type))
                    _pendingTutorials.Enqueue(type);
            }
        }

        // Trường hợp vào lại màn unlock khi trước đó chưa hoàn tất tutorial
        foreach (BoosterType type in new[] { BoosterType.Shuffle, BoosterType.Sort, BoosterType.VipSlot })
        {
            if (dm.IsBoosterUnlocked(type) &&
                !dm.IsBoosterTutorialDone(type) &&
                dm.CurrentDisplayLevel >= dm.GetBoosterUnlockLevel(type) &&
                !_pendingTutorials.Contains(type))
            {
                _pendingTutorials.Enqueue(type);
            }
        }

        if (_pendingTutorials.Count > 0 && !IsTutorialActive && _waitStartCoroutine == null)
            _waitStartCoroutine = StartCoroutine(WaitForGameplayReadyThenStart());
    }

    private IEnumerator WaitForGameplayReadyThenStart()
    {
        while (GameController.Instance == null || !GameController.Instance.isGameStarted)
            yield return null;

        _waitStartCoroutine = null;
        StartNextTutorial();
    }

    private void StartNextTutorial()
    {
        if (_pendingTutorials.Count == 0)
        {
            FinishCurrentState();
            return;
        }

        ActiveBooster = _pendingTutorials.Dequeue();
        CurrentStep = TutorialStep.IntroPanel;

        GameObject introPanel = GetIntroPanel(ActiveBooster.Value);
        if (introPanel != null)
        {
            Time.timeScale = 0f;
            introPanel.SetActive(true);
        }
        else
        {
            // Nếu scene chưa có panel Intro riêng thì chuyển thẳng sang bước chỉ nút Booster
            OnIntroContinueClicked();
        }
    }

    /// <summary>
    /// Gắn vào nút Continue / Claim trên ShuffleUnlockedPanel, SortUnlockedPanel, VipUnlockedPanel.
    /// </summary>
    public void OnIntroContinueClicked()
    {
        if (CurrentStep != TutorialStep.IntroPanel || !ActiveBooster.HasValue)
            return;

        HideAllIntroPanels();
        Time.timeScale = 1f;

        CurrentStep = TutorialStep.PointBoosterButton;
        ShowHandAtBoosterButton(ActiveBooster.Value);
    }

    public bool IsBoosterButtonAllowed(BoosterType type)
    {
        if (!IsTutorialActive || !ActiveBooster.HasValue)
            return true;
        return ActiveBooster.Value == type &&
               (CurrentStep == TutorialStep.PointBoosterButton || CurrentStep == TutorialStep.PointConfirmButton);
    }

    public void NotifyBoosterPanelOpened(BoosterType type)
    {
        if (!IsTutorialActive || !ActiveBooster.HasValue || ActiveBooster.Value != type)
            return;
        if (CurrentStep != TutorialStep.PointBoosterButton)
            return;

        CurrentStep = TutorialStep.PointConfirmButton;
        RectTransform confirmRect = GetConfirmButtonRect(type);
        if (confirmRect != null)
            PointHandAtRect(confirmRect, handOffsetConfirmUI, GetConfirmHint(type));
        else
            HideGuideVisuals();
    }

    public void NotifyBoosterPanelClosedWithoutUse(BoosterType type)
    {
        if (!IsTutorialActive || !ActiveBooster.HasValue || ActiveBooster.Value != type)
            return;
        if (CurrentStep == TutorialStep.PointConfirmButton)
        {
            CurrentStep = TutorialStep.PointBoosterButton;
            ShowHandAtBoosterButton(type);
        }
    }

    public void NotifyBoosterUsed(BoosterType type)
    {
        if (!IsTutorialActive || !ActiveBooster.HasValue || ActiveBooster.Value != type)
            return;

        if (type == BoosterType.VipSlot)
        {
            CurrentStep = TutorialStep.PointVipCar;
            PointHandAtSuggestedVipCar();
            return;
        }

        CompleteActiveTutorial();
    }

    public void NotifyVipCarSelected()
    {
        if (!IsTutorialActive || ActiveBooster != BoosterType.VipSlot)
            return;

        CompleteActiveTutorial();
    }

    private void CompleteActiveTutorial()
    {
        if (ActiveBooster.HasValue)
            GameManager.Instance?.dataManager?.SetBoosterTutorialDone(ActiveBooster.Value);

        FinishCurrentState();

        if (_pendingTutorials.Count > 0)
            StartNextTutorial();
    }

    private void FinishCurrentState()
    {
        CurrentStep = TutorialStep.None;
        ActiveBooster = null;
        HideAllIntroPanels();
        HideGuideVisuals();
    }

    private void ShowHandAtBoosterButton(BoosterType type)
    {
        RectTransform btnRect = GetBoosterButtonRect(type);
        if (btnRect != null)
            PointHandAtRect(btnRect, handOffsetUI, GetButtonHint(type));
        else
            HideGuideVisuals();
    }

    private void PointHandAtSuggestedVipCar()
    {
        CarControl targetCar = FindSuggestedVipCar();
        if (targetCar == null || rect_Hand == null)
        {
            ShowHintOnly("Tap a car to park in VIP Slot!");
            return;
        }

        Camera cam = Camera.main;
        RectTransform handParent = rect_Hand.parent as RectTransform;
        if (cam == null || handParent == null)
        {
            ShowHintOnly("Tap a car to park in VIP Slot!");
            return;
        }

        Vector2 screenPos = cam.WorldToScreenPoint(targetCar.transform.position);
        Camera uiCam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? _rootCanvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(handParent, screenPos, uiCam, out Vector2 localPos))
        {
            PlayHandAtLocalPos(localPos + handOffsetWorldCar, "Tap this car!");
        }
    }

    private static CarControl FindSuggestedVipCar()
    {
        var lot = GameController.Instance != null ? GameController.Instance.parkingLotManager : null;
        if (lot == null || lot.listCarControl_CarInParkingLot == null) return null;

        CarControl fallback = null;
        foreach (var car in lot.listCarControl_CarInParkingLot)
        {
            if (car == null || car.HasLeftLot || car.isWaitingAtGate || !car.gameObject.activeInHierarchy)
                continue;
            if (fallback == null) fallback = car;
            if (car.isBlocked) return car;
        }
        return fallback;
    }

    private void PointHandAtRect(RectTransform targetRect, Vector2 offset, string hint)
    {
        if (rect_Hand == null || targetRect == null)
        {
            ShowHintOnly(hint);
            return;
        }

        RectTransform handParent = rect_Hand.parent as RectTransform;
        if (handParent == null) return;

        Camera uiCam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? _rootCanvas.worldCamera
            : null;
        Vector3 worldCenter = targetRect.TransformPoint(targetRect.rect.center);
        Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(uiCam, worldCenter);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(handParent, screenPos, uiCam, out Vector2 localPos))
            PlayHandAtLocalPos(localPos + offset, hint);
    }

    private void PlayHandAtLocalPos(Vector2 localPos, string hint)
    {
        StopHandTween();
        rect_Hand.gameObject.SetActive(true);
        rect_Hand.anchoredPosition = localPos;
        ShowHintOnly(hint);

        _handTween = rect_Hand
            .DOAnchorPos(localPos + new Vector2(handBounceDistance * 0.5f, -handBounceDistance), handBounceDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void ShowHintOnly(string hint)
    {
        if (obj_HintBox != null)
            obj_HintBox.SetActive(!string.IsNullOrEmpty(hint));
        if (text_Hint != null && !string.IsNullOrEmpty(hint))
            text_Hint.text = hint;
    }

    private void HideGuideVisuals()
    {
        StopHandTween();
        if (rect_Hand != null)
            rect_Hand.gameObject.SetActive(false);
        if (obj_HintBox != null)
            obj_HintBox.SetActive(false);
    }

    private void StopHandTween()
    {
        _handTween?.Kill();
        _handTween = null;
    }

    private void HideAllIntroPanels()
    {
        if (obj_ShuffleUnlockedPanel != null) obj_ShuffleUnlockedPanel.SetActive(false);
        if (obj_SortUnlockedPanel != null) obj_SortUnlockedPanel.SetActive(false);
        if (obj_VipUnlockedPanel != null) obj_VipUnlockedPanel.SetActive(false);
    }

    private GameObject GetIntroPanel(BoosterType type)
    {
        return type switch
        {
            BoosterType.Shuffle => obj_ShuffleUnlockedPanel,
            BoosterType.Sort => obj_SortUnlockedPanel,
            BoosterType.VipSlot => obj_VipUnlockedPanel,
            _ => null
        };
    }

    private RectTransform GetBoosterButtonRect(BoosterType type)
    {
        if (uiController == null) return null;
        return type switch
        {
            BoosterType.Shuffle => uiController.rect_ShuffleButton,
            BoosterType.Sort => uiController.rect_SortButton,
            BoosterType.VipSlot => uiController.rect_VipSlotButton,
            _ => null
        };
    }

    private RectTransform GetConfirmButtonRect(BoosterType type)
    {
        return type switch
        {
            BoosterType.Shuffle => rect_ShuffleConfirmButton,
            BoosterType.Sort => rect_SortConfirmButton,
            BoosterType.VipSlot => rect_VipConfirmButton,
            _ => null
        };
    }

    private static string GetButtonHint(BoosterType type)
    {
        return type switch
        {
            BoosterType.Shuffle => "Tap Shuffle to remix car colors!",
            BoosterType.Sort => "Tap Sort to organize passengers!",
            BoosterType.VipSlot => "Tap VIP Slot to move any car!",
            _ => string.Empty
        };
    }

    private static string GetConfirmHint(BoosterType type)
    {
        return type switch
        {
            BoosterType.Shuffle => "Tap Use to shuffle cars!",
            BoosterType.Sort => "Tap Use to sort the line!",
            BoosterType.VipSlot => "Tap Use to activate VIP Slot!",
            _ => string.Empty
        };
    }
}
