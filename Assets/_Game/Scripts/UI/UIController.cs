using System.Collections.Generic;
using BrunoMikoski.AnimationSequencer;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [Header("---- Refs ----")]
    // win/lose/revive panels
    public GameObject obj_WinPanel;
    public GameObject obj_RevivePanel;
    public GameObject obj_LosePanel;
    // Notification
    public AnimationSequencerController animationSequencerController_Notification;
    public GameObject obj_NotificationPanel;
    public UnityEngine.UI.Text txt_Notification;

    // Text display
    public UnityEngine.UI.Text text_GuestCount;
    public UnityEngine.UI.Text text_CoinCount;
    public UnityEngine.UI.Text text_LevelIndex;
    public UnityEngine.UI.Text text_ShuffleCount;
    public UnityEngine.UI.Text text_ShuffleCountInPanel;
    public UnityEngine.UI.Text text_SortCount;
    public UnityEngine.UI.Text text_SortCountInPanel;
    public UnityEngine.UI.Text text_VipSlotCount;
    public UnityEngine.UI.Text text_VipSlotCountInPanel;
    public UnityEngine.UI.Text text_TotalEarnings;

    //In GamePlay Panel
    public GameObject obj_SettingsPanel;
    public GameObject obj_ReplayPanel;
    public GameObject obj_ShufflePanel;
    public GameObject obj_QuantityShuffle;
    public GameObject obj_BuyShufflePanel;
    public GameObject obj_SortPanel;
    public GameObject obj_BuySortPanel;
    public GameObject obj_QuantitySort;
    public GameObject obj_VipSlotPanel;
    public GameObject obj_BuyVipSlotPanel;
    public GameObject obj_QuantityVipSlot;
    public GameObject obj_UsingVipSlotPanel;
    public GameObject obj_SlotExtraPanel;
    public RectTransform trans_GameplayUIBottomRoot; // Gán UI gốc (chứa các nút Shuffle, Slot, ...)

    [Header("---- Booster Unlock UI (Optional) ----")]
    public RectTransform rect_ShuffleButton;
    public RectTransform rect_SortButton;
    public RectTransform rect_VipSlotButton;
    public GameObject obj_ShuffleLocked;
    public UnityEngine.UI.Text text_ShuffleUnlockLevel;
    public GameObject obj_SortLocked;
    public UnityEngine.UI.Text text_SortUnlockLevel;
    public GameObject obj_VipSlotLocked;
    public UnityEngine.UI.Text text_VipSlotUnlockLevel;

    [Header("---- Booster Unlock Popup (Optional) ----")]
    public GameObject obj_BoosterUnlockPopup;
    public Image img_BoosterUnlockIcon;

    [Header("---- Level Progress & Feedback ----")]
    public Image img_LevelProgressFill;
    public UnityEngine.UI.Text text_LevelProgress;
    public RectTransform rect_LevelProgressRoot;
    public Sprite sprite_CarFullBadge;
    public Sprite[] sprites_CarFullBadges;
    public Sprite[] sprites_ComboWords;
    public Font font_CarFullBadge;

    private Tween _progressFillTween;
    private Tween _progressPunchTween;
    private Tween _boosterHintTween;
    private RectTransform _hintedBoosterRect;
    private int _carFullBadgeColorIndex;
    public UnityEngine.UI.Text text_BoosterUnlockTitle;
    public UnityEngine.UI.Text text_BoosterUnlockDesc;
    public Sprite sprite_ShuffleUnlockIcon;
    public Sprite sprite_SortUnlockIcon;
    public Sprite sprite_VipSlotUnlockIcon;

    [Header("---- Booster Tutorial (Optional) ----")]
    public BoosterTutorialController boosterTutorial;

    // Gameplay
    public GameObject obj_SpecialCoins;

    [Header("---- Runtime ----")]
    bool isReviveShown = false;
    private readonly Queue<BoosterType> _pendingUnlockPopups = new Queue<BoosterType>();
    private Button _returnHomeButton;
    private readonly List<UnityEngine.UI.Button> _soundButtons = new List<UnityEngine.UI.Button>();
    private Sequence _winCoinSequence;

    private void OnEnable()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
            _soundButtons.AddRange(root.GetComponentsInChildren<UnityEngine.UI.Button>(true));

        foreach (var button in _soundButtons)
            button.onClick.AddListener(PlayButtonSound);
    }

    private void OnDisable()
    {
        _winCoinSequence?.Kill();
        _winCoinSequence = null;
        _progressFillTween?.Kill();
        _progressFillTween = null;
        _progressPunchTween?.Kill();
        _progressPunchTween = null;
        SetBoosterHintHighlight(false, null);
        foreach (var button in _soundButtons)
        {
            if (button != null)
                button.onClick.RemoveListener(PlayButtonSound);
        }
        _soundButtons.Clear();
    }

    private void PlayButtonSound()
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayButtonClick();
    }

    internal static void OpenPopup(GameObject popup)
    {
        bool wasVisible = popup.activeInHierarchy;
        popup.SetActive(true);
        if (!wasVisible && popup.activeInHierarchy && SoundManager.Instance != null)
            SoundManager.Instance.PlayPopupOpen();
    }

    public void HandleAwake()
    {
        // GameManager.Instance.maxAdsManager.trans_GameplayUIBottomRoot = trans_GameplayUIBottomRoot;
        if (GameLanguage.Index != 0)
        {
            foreach (var label in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (label.gameObject.scene == gameObject.scene)
                    GameLanguage.Apply(label, label.text);
            }
        }
        ResolveBoosterUIRefs();
        EnsureBoosterTutorial();
        if (obj_LosePanel != null && obj_LosePanel.transform.Find("Lose/LoseCard") != null &&
            obj_LosePanel.transform.Find("Lose/icon_lose") != null &&
            obj_LosePanel.transform.Find("Lose/label_Lose") != null &&
            obj_LosePanel.transform.Find("Lose/Text_Lose") != null &&
            obj_LosePanel.transform.Find("Lose/Button_Replay") != null)
        {
            var sequencer = obj_LosePanel.GetComponent<AnimationSequencerController>();
            if (sequencer != null) sequencer.enabled = false;
            if (obj_LosePanel.GetComponent<LosePopupAnimation>() == null)
                obj_LosePanel.AddComponent<LosePopupAnimation>();
        }
    }

    private void EnsureBoosterTutorial()
    {
        if (boosterTutorial == null)
        {
            boosterTutorial = GetComponentInChildren<BoosterTutorialController>(true);
            if (boosterTutorial == null)
                boosterTutorial = gameObject.AddComponent<BoosterTutorialController>();
        }
        boosterTutorial.uiController = this;
        boosterTutorial.RefreshAutoRefs();
    }

    private void ResolveBoosterUIRefs()
    {
        if (trans_GameplayUIBottomRoot == null) return;

        if (rect_ShuffleButton == null)
            rect_ShuffleButton = trans_GameplayUIBottomRoot.Find("Shuffle") as RectTransform;
        if (rect_SortButton == null)
            rect_SortButton = trans_GameplayUIBottomRoot.Find("Sort") as RectTransform;
        if (rect_VipSlotButton == null)
            rect_VipSlotButton = trans_GameplayUIBottomRoot.Find("Vip") as RectTransform;

        if (obj_ShuffleLocked == null)
            obj_ShuffleLocked = trans_GameplayUIBottomRoot.Find("Locked 4")?.gameObject;
        if (obj_SortLocked == null)
            obj_SortLocked = trans_GameplayUIBottomRoot.Find("Locked 8")?.gameObject;
        if (obj_VipSlotLocked == null)
            obj_VipSlotLocked = trans_GameplayUIBottomRoot.Find("Locked 10")?.gameObject;
    }

    public void HandleStart()
    {
        // if(GameManager.Instance.maxAdsManager._isBannerVisible) GameManager.Instance.maxAdsManager.MoveUpUI();
        UpdateCoinCountDisplay(GameManager.Instance.dataManager.Coin);
        UpdateLevelTextDisplay(GameManager.Instance.dataManager.Level);
        UpdateAbilityCountsDisplay();
    }

    public void UpdateAbilityCountsDisplay()
    {
        ResolveBoosterUIRefs();
        var dm = GameManager.Instance.dataManager;
        UpdateSingleBoosterUI(BoosterType.Shuffle, dm.ShuffleCount, rect_ShuffleButton, obj_ShuffleLocked, text_ShuffleUnlockLevel, obj_QuantityShuffle, text_ShuffleCount);
        UpdateSingleBoosterUI(BoosterType.Sort, dm.SortCount, rect_SortButton, obj_SortLocked, text_SortUnlockLevel, obj_QuantitySort, text_SortCount);
        UpdateSingleBoosterUI(BoosterType.VipSlot, dm.VipSlotCount, rect_VipSlotButton, obj_VipSlotLocked, text_VipSlotUnlockLevel, obj_QuantityVipSlot, text_VipSlotCount);
    }

    private void UpdateSingleBoosterUI(
        BoosterType type,
        int count,
        RectTransform buttonRect,
        GameObject lockObj,
        UnityEngine.UI.Text unlockLevelText,
        GameObject quantityObj,
        UnityEngine.UI.Text countText)
    {
        var dm = GameManager.Instance.dataManager;
        bool unlocked = dm != null && dm.IsBoosterUnlocked(type);

        // Kiểu truyền thống: chưa unlock thì tắt nút booster và bật Locked tương ứng; đã unlock thì ngược lại
        if (buttonRect != null)
            buttonRect.gameObject.SetActive(unlocked);

        if (lockObj != null)
            lockObj.SetActive(!unlocked);

        if (!unlocked)
        {
            if (unlockLevelText != null && dm != null)
                unlockLevelText.text = $"Lv.{dm.GetBoosterUnlockLevel(type)}";
            if (quantityObj != null)
                quantityObj.SetActive(false);
            if (countText != null)
                countText.text = "0";
            return;
        }

        if (countText != null)
            countText.text = count.ToString("N0");

        if (quantityObj != null)
            quantityObj.SetActive(count > 0);
    }
    public void UpdateCoinCountDisplay(int count)
    {
        text_CoinCount.text = count.ToString("N0");
    }
    public void UpdateLevelTextDisplay(int count)
    {
        GameLanguage.Apply(text_LevelIndex, "Level " + (count + 1));
    }

    // win/lose/revive panels
    public void ShowWinPanel()
    {
        text_TotalEarnings.text = GameController.Instance.int_TotalCoinsEarnedThisLevel.ToString("N0");
        OpenPopup(obj_WinPanel);
    }

    public bool PlayWinCoinFlight(System.Action onComplete, System.Action onCancel)
    {
        if (obj_WinPanel == null || !obj_WinPanel.activeInHierarchy ||
            text_TotalEarnings == null || text_CoinCount == null ||
            GameController.Instance.int_TotalCoinsEarnedThisLevel <= 0)
            return false;

        var source = text_TotalEarnings.transform.parent.Find("RewardCoin")?.GetComponent<UnityEngine.UI.Image>();
        var layer = obj_WinPanel.transform as RectTransform;
        var sourceCanvas = source != null ? source.canvas : null;
        var targetCanvas = text_CoinCount.canvas;
        var layerCanvas = obj_WinPanel.GetComponentInParent<Canvas>();
        if (source == null || source.sprite == null || layer == null ||
            sourceCanvas == null || targetCanvas == null || layerCanvas == null)
            return false;

        Camera sourceCamera = sourceCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : sourceCanvas.worldCamera;
        Camera targetCamera = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : targetCanvas.worldCamera;
        Camera layerCamera = layerCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : layerCanvas.worldCamera;
        Vector2 startScreen = RectTransformUtility.WorldToScreenPoint(sourceCamera, source.rectTransform.position);
        var target = text_CoinCount.rectTransform.parent as RectTransform;
        Vector3 targetPosition = target != null
            ? target.TransformPoint(new Vector3(-target.rect.width * 0.3f, 0f, 0f))
            : text_CoinCount.rectTransform.position;
        Vector2 endScreen = RectTransformUtility.WorldToScreenPoint(targetCamera, targetPosition);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, startScreen, layerCamera, out Vector2 start) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, endScreen, layerCamera, out Vector2 end))
            return false;

        var button = obj_WinPanel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        if (button != null) button.interactable = false;

        var container = new GameObject("WinCoinFlight", typeof(RectTransform));
        var containerRect = (RectTransform)container.transform;
        containerRect.SetParent(layer, false);
        containerRect.anchorMin = containerRect.anchorMax = layer.pivot;
        containerRect.anchoredPosition = Vector2.zero;
        containerRect.SetAsLastSibling();

        const int coinCount = 8;
        bool completed = false;
        var sequence = DOTween.Sequence().SetUpdate(true).SetLink(obj_WinPanel, LinkBehaviour.KillOnDisable);
        _winCoinSequence = sequence;

        for (int i = 0; i < coinCount; i++)
        {
            var coin = new GameObject("Coin", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            coin.layer = obj_WinPanel.layer;
            var image = coin.GetComponent<UnityEngine.UI.Image>();
            image.sprite = source.sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            var rect = image.rectTransform;
            rect.SetParent(containerRect, false);
            rect.sizeDelta = new Vector2(64f, 64f);
            rect.anchoredPosition = start;
            rect.localScale = Vector3.zero;

            float angle = i * (Mathf.PI * 2f / coinCount);
            Vector2 restingPosition = start + new Vector2(Mathf.Cos(angle) * 105f, Mathf.Sin(angle) * 70f);
            sequence.Insert(0f, rect.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
            sequence.Insert(0f, rect.DOAnchorPos(restingPosition, 0.22f).SetEase(Ease.OutQuad));

            var flight = DOTween.Sequence();
            Vector2 bend = Vector2.Lerp(restingPosition, end, 0.5f) + new Vector2(-80f, 0f);
            flight.Append(DOTween.To(() => 0f, value =>
            {
                float inverse = 1f - value;
                rect.anchoredPosition = inverse * inverse * restingPosition +
                    2f * inverse * value * bend + value * value * end;
            }, 1f, 0.65f).SetEase(Ease.InQuad));
            flight.Join(rect.DOScale(0.55f, 0.65f).SetEase(Ease.InQuad));
            flight.AppendCallback(() => coin.SetActive(false));
            sequence.Insert(0.72f + i * 0.1f, flight);
        }

        sequence.OnComplete(() =>
        {
            completed = true;
            onComplete?.Invoke();
        });
        sequence.OnKill(() =>
        {
            _winCoinSequence = null;
            if (container != null) Destroy(container);
            if (!completed)
            {
                if (button != null) button.interactable = true;
                onCancel?.Invoke();
            }
        });
        return true;
    }
    public void ShowRevivePanel()
    {
        obj_NotificationPanel.SetActive(false);
        OpenPopup(obj_RevivePanel);
    }
    public void HideRevivePanel()
    {
        obj_RevivePanel.SetActive(false);
    }
    public void ShowLosePanel()
    {
        obj_RevivePanel.SetActive(false);
        OpenPopup(obj_LosePanel);
    }

    //In GamePlay Panel
    public void ShowSettingsPanel()
    {
        if (_returnHomeButton == null)
            CreateReturnHomeButton();

        Time.timeScale = 0f;
        OpenPopup(obj_SettingsPanel);
    }
    private void CreateReturnHomeButton()
    {
        var buttonObject = new GameObject("Return to Home", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)buttonObject.transform;
        rect.SetParent(obj_SettingsPanel.transform, false);
        rect.anchorMin = new Vector2(.29f, .16f);
        rect.anchorMax = new Vector2(.71f, .22f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color32(18, 55, 64, 255);
        _returnHomeButton = buttonObject.GetComponent<Button>();
        _returnHomeButton.targetGraphic = image;
        _returnHomeButton.onClick.AddListener(() =>
        {
            _returnHomeButton.interactable = false;
            PlayButtonSound();
            SceneLoader.Load("Home");
        });

        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontStyle = FontStyle.Bold;
        label.fontSize = 42;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = 42;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.text = "RETURN TO HOME";
        label.raycastTarget = false;
    }

    public void HideSettingsPanel()
    {
        Time.timeScale = 1f;
        obj_SettingsPanel.SetActive(false);
    }
    public void ShowReplayPanel()
    {
        Time.timeScale = 0f;
        OpenPopup(obj_ReplayPanel);
    }

    private bool TryNotifyIfBoosterLocked(BoosterType type)
    {
        var dm = GameManager.Instance.dataManager;
        if (dm == null || dm.IsBoosterUnlocked(type)) return false;

        int unlockLevel = dm.GetBoosterUnlockLevel(type);
        if (txt_Notification != null)
            txt_Notification.text = $"Unlock at Level {unlockLevel}";
        if (obj_NotificationPanel != null)
        {
            obj_NotificationPanel.SetActive(false);
            OpenPopup(obj_NotificationPanel);
        }
        return true;
    }

    public void ShowBoosterUnlockQueue(List<BoosterType> newlyUnlocked)
    {
        if (boosterTutorial != null)
        {
            boosterTutorial.EnqueueTutorials(newlyUnlocked);
            return;
        }

        if (newlyUnlocked == null || newlyUnlocked.Count == 0) return;
        foreach (var b in newlyUnlocked)
            _pendingUnlockPopups.Enqueue(b);

        if (obj_BoosterUnlockPopup == null)
        {
            _pendingUnlockPopups.Clear();
            return;
        }

        if (!obj_BoosterUnlockPopup.activeSelf)
            ShowNextBoosterUnlockPopup();
    }

    private void ShowNextBoosterUnlockPopup()
    {
        if (obj_BoosterUnlockPopup == null || _pendingUnlockPopups.Count == 0)
        {
            Time.timeScale = 1f;
            UpdateAbilityCountsDisplay();
            return;
        }

        BoosterType type = _pendingUnlockPopups.Dequeue();
        Time.timeScale = 0f;

        switch (type)
        {
            case BoosterType.Shuffle:
                if (img_BoosterUnlockIcon != null && sprite_ShuffleUnlockIcon != null)
                    img_BoosterUnlockIcon.sprite = sprite_ShuffleUnlockIcon;
                if (text_BoosterUnlockTitle != null)
                    text_BoosterUnlockTitle.text = "SHUFFLE UNLOCKED!";
                if (text_BoosterUnlockDesc != null)
                    text_BoosterUnlockDesc.text = $"Shuffle car colors in the lot.\n+{DataManager.INITIAL_UNLOCK_BOOSTER_GIFT} Free!";
                break;

            case BoosterType.Sort:
                if (img_BoosterUnlockIcon != null && sprite_SortUnlockIcon != null)
                    img_BoosterUnlockIcon.sprite = sprite_SortUnlockIcon;
                if (text_BoosterUnlockTitle != null)
                    text_BoosterUnlockTitle.text = "SORT UNLOCKED!";
                if (text_BoosterUnlockDesc != null)
                    text_BoosterUnlockDesc.text = $"Sort waiting passengers to match cars.\n+{DataManager.INITIAL_UNLOCK_BOOSTER_GIFT} Free!";
                break;

            case BoosterType.VipSlot:
                if (img_BoosterUnlockIcon != null && sprite_VipSlotUnlockIcon != null)
                    img_BoosterUnlockIcon.sprite = sprite_VipSlotUnlockIcon;
                if (text_BoosterUnlockTitle != null)
                    text_BoosterUnlockTitle.text = "VIP SLOT UNLOCKED!";
                if (text_BoosterUnlockDesc != null)
                    text_BoosterUnlockDesc.text = $"Move any car to the VIP slot.\n+{DataManager.INITIAL_UNLOCK_BOOSTER_GIFT} Free!";
                break;
        }

        OpenPopup(obj_BoosterUnlockPopup);
    }

    public void HideBoosterUnlockPopup()
    {
        if (obj_BoosterUnlockPopup != null)
            obj_BoosterUnlockPopup.SetActive(false);

        if (_pendingUnlockPopups.Count > 0)
            ShowNextBoosterUnlockPopup();
        else
        {
            Time.timeScale = 1f;
            UpdateAbilityCountsDisplay();
        }
    }

    public void ShowShufflePanel()
    {
        if (!GameController.Instance.isGameStarted || GameController.Instance.isUseVipSlot || GameController.Instance.int_SortingNumberCarInParking > 0) return;
        if (boosterTutorial != null && !boosterTutorial.IsBoosterButtonAllowed(BoosterType.Shuffle)) return;
        if (TryNotifyIfBoosterLocked(BoosterType.Shuffle)) return;
        Time.timeScale = 0f;
        if (GameManager.Instance.dataManager.ShuffleCount > 0)
        {
            text_ShuffleCountInPanel.text = GameManager.Instance.dataManager.ShuffleCount.ToString("N0");
            OpenPopup(obj_ShufflePanel);
            boosterTutorial?.NotifyBoosterPanelOpened(BoosterType.Shuffle);
            return;
        }
        OpenPopup(obj_BuyShufflePanel);
    }
    public void HideShufflePanel()
    {
        Time.timeScale = 1f;
        obj_ShufflePanel.SetActive(false);
        obj_BuyShufflePanel.SetActive(false);
        boosterTutorial?.NotifyBoosterPanelClosedWithoutUse(BoosterType.Shuffle);
    }
    public void ShowSortPanel()
    {
        if (!GameController.Instance.isGameStarted || GameController.Instance.isUseVipSlot || GameController.Instance.int_SortingNumberCarInParking > 0) return;
        if (boosterTutorial != null && !boosterTutorial.IsBoosterButtonAllowed(BoosterType.Sort)) return;
        if (TryNotifyIfBoosterLocked(BoosterType.Sort)) return;
        Time.timeScale = 0f;
        if (GameManager.Instance.dataManager.SortCount > 0)
        {
            text_SortCountInPanel.text = GameManager.Instance.dataManager.SortCount.ToString("N0");
            OpenPopup(obj_SortPanel);
            boosterTutorial?.NotifyBoosterPanelOpened(BoosterType.Sort);
            return;
        }
        OpenPopup(obj_BuySortPanel);
    }
    public void HideSortPanel()
    {
        Time.timeScale = 1f;
        obj_SortPanel.SetActive(false);
        obj_BuySortPanel.SetActive(false);
        boosterTutorial?.NotifyBoosterPanelClosedWithoutUse(BoosterType.Sort);
    }
    public void ShowVipSlotPanel()
    {
        if (!GameController.Instance.isGameStarted || GameController.Instance.isUseVipSlot || GameController.Instance.int_SortingNumberCarInParking > 0) return;
        if (boosterTutorial != null && !boosterTutorial.IsBoosterButtonAllowed(BoosterType.VipSlot)) return;
        if (TryNotifyIfBoosterLocked(BoosterType.VipSlot)) return;
        Time.timeScale = 0f;
        if (GameManager.Instance.dataManager.VipSlotCount > 0)
        {
            text_VipSlotCountInPanel.text = GameManager.Instance.dataManager.VipSlotCount.ToString("N0");
            OpenPopup(obj_VipSlotPanel);
            boosterTutorial?.NotifyBoosterPanelOpened(BoosterType.VipSlot);
            return;
        }
        OpenPopup(obj_BuyVipSlotPanel);
    }
    public void HideVipSlotPanel()
    {
        Time.timeScale = 1f;
        obj_VipSlotPanel.SetActive(false);
        obj_BuyVipSlotPanel.SetActive(false);
        boosterTutorial?.NotifyBoosterPanelClosedWithoutUse(BoosterType.VipSlot);
    }
    public void HideUsingVipSlotPanel()
    {
        obj_UsingVipSlotPanel.SetActive(false);
        GameController.Instance.parkingLotManager.listParkingSpaces_All[0].spriteRenderer_ParkingVip.sortingLayerName = "Parking";
        GameController.Instance.parkingLotManager.listParkingSpaces_All[0].spriteRenderer_ParkingVip.sortingOrder = 0;
        GameController.Instance.parkingLotManager.listParkingSpaces_current.Remove(GameController.Instance
             .parkingLotManager.listParkingSpaces_All[0]);
        foreach (var car in GameController.Instance.parkingLotManager.listCarControl_CarInParkingLot)
        {
            car.spriteRenderer_CarBody.sortingLayerName = "Cars";
            car.spriteRenderer_CarBody.sortingOrder = 1;
        }
    }
    public void ShowSlotExtraPanel()
    {
        Time.timeScale = 0f;
        OpenPopup(obj_SlotExtraPanel);
    }

    public void HideSlotExtraPanel()
    {
        Time.timeScale = 1f;
        obj_SlotExtraPanel.SetActive(false);
    }

    public void ShowWarningNotification(string customMessage = null)
    {
        if (txt_Notification != null)
            GameLanguage.Apply(txt_Notification, string.IsNullOrEmpty(customMessage) ? "only one spot left" : customMessage);
        OpenPopup(obj_NotificationPanel);
    }

    public void UpdateLevelProgress(int boarded, int total, bool animate = true)
    {
        int safeTotal = Mathf.Max(1, total);
        int safeBoarded = Mathf.Clamp(boarded, 0, safeTotal);
        float targetFill = (float)safeBoarded / safeTotal;

        if (text_LevelProgress != null)
            text_LevelProgress.text = $"{safeBoarded} / {safeTotal}";

        if (img_LevelProgressFill != null)
        {
            _progressFillTween?.Kill();
            if (animate)
            {
                _progressFillTween = img_LevelProgressFill
                    .DOFillAmount(targetFill, 0.22f)
                    .SetEase(Ease.OutCubic)
                    .SetUpdate(true)
                    .SetLink(img_LevelProgressFill.gameObject);
            }
            else
            {
                img_LevelProgressFill.fillAmount = targetFill;
            }
        }

        if (animate && rect_LevelProgressRoot != null)
        {
            _progressPunchTween?.Kill();
            rect_LevelProgressRoot.localScale = Vector3.one;
            _progressPunchTween = rect_LevelProgressRoot
                .DOPunchScale(new Vector3(0.06f, 0.10f, 0f), 0.18f, 4, 0.5f)
                .SetUpdate(true)
                .SetLink(rect_LevelProgressRoot.gameObject)
                .OnComplete(() => { if (rect_LevelProgressRoot != null) rect_LevelProgressRoot.localScale = Vector3.one; })
                .OnKill(() => { if (rect_LevelProgressRoot != null) rect_LevelProgressRoot.localScale = Vector3.one; });
        }
    }

    public void ShowCarFullBadge(Transform anchorCanvas = null)
    {
        Transform parent = anchorCanvas != null ? anchorCanvas : transform;
        bool isWorldCanvas = anchorCanvas != null;

        Sprite wordArtSprite = GetNextCarFullWordArtSprite();

        var go = new GameObject("CarFullBadge", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = isWorldCanvas ? new Vector2(0f, 0.48f) : new Vector2(0f, 180f);
        rect.sizeDelta = isWorldCanvas ? new Vector2(2.1f, 0.95f) : new Vector2(280f, 128f);
        rect.localScale = Vector3.one * 0.45f;
        float tiltZ = Random.Range(-6f, 6f);
        rect.localRotation = Quaternion.Euler(0f, 0f, tiltZ);

        var bg = go.GetComponent<Image>();
        bg.raycastTarget = false;
        if (wordArtSprite != null)
        {
            bg.sprite = wordArtSprite;
            bg.type = Image.Type.Simple;
            bg.preserveAspect = true;
            bg.color = Color.white;
        }
        else if (sprite_CarFullBadge != null)
        {
            bg.sprite = sprite_CarFullBadge;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
        }
        else
        {
            bg.color = new Color32(46, 206, 26, 255);
        }

        if (wordArtSprite == null)
        {
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(UnityEngine.UI.Text), typeof(Outline));
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            if (isWorldCanvas)
            {
                labelRect.localScale = Vector3.one * 0.01f;
                labelRect.sizeDelta = new Vector2(155f, 66f);
                labelRect.anchorMin = new Vector2(0.5f, 0.5f);
                labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            }

            var txt = labelGo.GetComponent<UnityEngine.UI.Text>();
            txt.text = "FULL!";
            txt.font = font_CarFullBadge != null ? font_CarFullBadge : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontStyle = FontStyle.Bold;
            txt.fontSize = isWorldCanvas ? 40 : 42;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = 44;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;

            var outline = labelGo.GetComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.34f, 0.04f, 1f);
            outline.effectDistance = new Vector2(2.4f, -2.4f);
        }

        var cg = go.GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        float lift = isWorldCanvas ? 1.05f : 120f;
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(go);
        seq.Append(cg.DOFade(1f, 0.10f));
        seq.Join(rect.DOScale(1f, 0.24f).SetEase(Ease.OutBack, 1.75f));
        seq.Join(rect.DOAnchorPosY(rect.anchoredPosition.y + lift * 0.55f, 0.32f).SetEase(Ease.OutQuad));
        seq.AppendInterval(0.20f);
        seq.Append(rect.DOAnchorPosY(rect.anchoredPosition.y + lift, 0.28f).SetEase(Ease.InSine));
        seq.Join(cg.DOFade(0f, 0.28f));
        seq.OnComplete(() => { if (go != null) Destroy(go); });
    }

    private Sprite GetNextCarFullWordArtSprite()
    {
        if (sprites_CarFullBadges == null || sprites_CarFullBadges.Length == 0)
            return null;

        int len = sprites_CarFullBadges.Length;
        for (int attempt = 0; attempt < len; attempt++)
        {
            Sprite candidate = sprites_CarFullBadges[_carFullBadgeColorIndex % len];
            _carFullBadgeColorIndex = (_carFullBadgeColorIndex + 1) % len;
            if (candidate != null)
                return candidate;
        }
        return null;
    }

    public void ShowComboBanner(int comboCount, int bonusCoins)
    {
        int spriteIdx = Mathf.Clamp(comboCount - 2, 0, (sprites_ComboWords != null ? sprites_ComboWords.Length : 1) - 1);
        Sprite comboSprite = (sprites_ComboWords != null && sprites_ComboWords.Length > 0) ? sprites_ComboWords[spriteIdx] : null;

        var root = new GameObject("ComboBanner", typeof(RectTransform), typeof(CanvasGroup));
        var rect = (RectTransform)root.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0.5f, 0.78f);
        rect.anchorMax = new Vector2(0.5f, 0.78f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(440f, 150f);
        rect.localScale = Vector3.one * 0.45f;

        if (comboSprite != null)
        {
            var imgGo = new GameObject("ComboWordArt", typeof(RectTransform), typeof(Image));
            var imgRect = (RectTransform)imgGo.transform;
            imgRect.SetParent(rect, false);
            imgRect.anchorMin = new Vector2(0f, 0.22f);
            imgRect.anchorMax = new Vector2(1f, 1f);
            imgRect.offsetMin = Vector2.zero;
            imgRect.offsetMax = Vector2.zero;
            var img = imgGo.GetComponent<Image>();
            img.sprite = comboSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        if (bonusCoins > 0)
        {
            var bonusGo = new GameObject("ComboBonusText", typeof(RectTransform), typeof(UnityEngine.UI.Text), typeof(Outline));
            var bRect = (RectTransform)bonusGo.transform;
            bRect.SetParent(rect, false);
            bRect.anchorMin = new Vector2(0.15f, 0f);
            bRect.anchorMax = new Vector2(0.85f, 0.30f);
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;
            var txt = bonusGo.GetComponent<UnityEngine.UI.Text>();
            txt.text = $"+{bonusCoins} COINS!";
            txt.font = font_CarFullBadge != null ? font_CarFullBadge : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontStyle = FontStyle.Bold;
            txt.fontSize = 34;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color32(255, 236, 72, 255);
            txt.raycastTarget = false;
            var ol = bonusGo.GetComponent<Outline>();
            ol.effectColor = new Color(0.28f, 0.12f, 0.02f, 1f);
            ol.effectDistance = new Vector2(2.4f, -2.4f);
        }

        var cg = root.GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        var seq = DOTween.Sequence().SetUpdate(true).SetLink(root);
        seq.Append(cg.DOFade(1f, 0.12f));
        seq.Join(rect.DOScale(1f, 0.28f).SetEase(Ease.OutBack, 1.7f));
        seq.AppendInterval(0.55f);
        seq.Append(rect.DOAnchorPosY(70f, 0.32f).SetRelative().SetEase(Ease.InSine));
        seq.Join(cg.DOFade(0f, 0.32f));
        seq.OnComplete(() => { if (root != null) Destroy(root); });
    }

    public void SetBoosterHintHighlight(bool active, BoosterType? preferredBooster)
    {
        _boosterHintTween?.Kill();
        _boosterHintTween = null;
        if (_hintedBoosterRect != null)
        {
            _hintedBoosterRect.localScale = Vector3.one;
            _hintedBoosterRect = null;
        }

        if (!active || !preferredBooster.HasValue)
            return;

        ResolveBoosterUIRefs();
        RectTransform target = preferredBooster.Value == BoosterType.Sort
            ? rect_SortButton
            : preferredBooster.Value == BoosterType.Shuffle
                ? rect_ShuffleButton
                : rect_VipSlotButton;

        if (target == null || !target.gameObject.activeInHierarchy)
            return;

        _hintedBoosterRect = target;
        _boosterHintTween = target
            .DOScale(Vector3.one * 1.12f, 0.45f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(target.gameObject);
    }

    public void ActiveSpecialCoinsCollectedUI(Transform trans_ParkingCanvas = null, Vector2? anchoredStart = null)
    {
        // 1) Lấy object từ pool và gắn vào canvas đúng cách
        var go = PoolManager.Instance.GetObj(obj_SpecialCoins.gameObject);
        var parent = trans_ParkingCanvas != null ? trans_ParkingCanvas : this.transform;
        go.transform.SetParent(parent, worldPositionStays: false);
        go.SetActive(true);

        // 2) Cache component
        var rect = go.GetComponent<RectTransform>();
        var cg = go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();

        // 3) Reset trạng thái trước khi tween (phòng reuse từ pool)
        DOTween.Kill(go);
        DOTween.Kill(rect);
        rect.rotation = Quaternion.identity;
        rect.localScale = Vector3.one * 0.85f;
        rect.anchoredPosition = anchoredStart ?? Vector2.zero; // mặc định ở (0,0) của container
        cg.alpha = 0f;
        rect.gameObject.SetActive(true);

        // 4) Sequence hiệu ứng: pop-in nhẹ -> bay lên -> giữ 1 nhịp -> bay lên + mờ dần -> trả pool
        float up1 = 1.5f; // quãng bay lên lần 1 (pixel UI)
        float up2 = 0.5f; // quãng bay lên lần 2
        var seq = DOTween.Sequence().SetUpdate(true); // chạy được khi timeScale=0

        seq.Append(cg.DOFade(1f, 0.12f)); // hiện nhanh
        seq.Join(rect.DOScale(1f, 0.22f).From(0.6f).SetEase(Ease.OutBack));
        seq.Join(rect.DOAnchorPosY(rect.anchoredPosition.y + up1, 0.9f).SetEase(Ease.OutQuad));

        seq.AppendInterval(0.15f);
        seq.Append(rect.DOAnchorPosY(up2, 0.5f).SetRelative().SetEase(Ease.InSine));
        seq.Join(cg.DOFade(0f, 0.5f));

        seq.OnComplete(() =>
        {
            go.SetActive(false);
            // Nếu PoolManager có API trả về pool thì dùng nó:
            // PoolManager.Instance.ReleaseObj(go);
        });
    }

}
