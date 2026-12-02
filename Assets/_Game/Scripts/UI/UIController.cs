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

    private void OnEnable()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
            _soundButtons.AddRange(root.GetComponentsInChildren<UnityEngine.UI.Button>(true));

        foreach (var button in _soundButtons)
            button.onClick.AddListener(PlayButtonSound);
    }

    private void OnDisable()
    {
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
        ResolveBoosterUIRefs();
        EnsureBoosterTutorial();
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
        text_LevelIndex.text = "Level " + (count + 1);
    }

    // win/lose/revive panels
    public void ShowWinPanel()
    {
        text_TotalEarnings.text = GameController.Instance.int_TotalCoinsEarnedThisLevel.ToString("N0");
        OpenPopup(obj_WinPanel);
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

    public void ShowWarningNotification()
    {
        txt_Notification.text = "only one spot left";
        OpenPopup(obj_NotificationPanel);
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
