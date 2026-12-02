using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public sealed class HomeController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private GameManager gameBootstrap;
    [SerializeField] private RectTransform safeArea;
    [SerializeField] private CanvasGroup homeControls;
    [SerializeField] private Button playButton;
    [SerializeField] private Text levelText;
    [SerializeField] private Text coinText;
    [SerializeField] private Text rewardText;
    [SerializeField] private Text profileText;
    [SerializeField] private RawImage homeAvatar;
    [SerializeField] private Image homeFrame;

    [Header("Bottom Navigation")]
    [SerializeField] private CanvasGroup navigation;
    [SerializeField] private GameObject comingSoon;
    [SerializeField] private Text comingSoonTitle;
    [SerializeField] private Image shopTab;
    [SerializeField] private Image homeTab;
    [SerializeField] private Image rankTab;
    [SerializeField] private Color activeTabColor = new Color32(94, 72, 153, 255);
    [SerializeField] private Color inactiveTabColor = new Color32(40, 37, 70, 255);
    [SerializeField] private Sprite activeTabSprite;
    [SerializeField] private Sprite inactiveTabSprite;
    [SerializeField] private RectTransform shopTabRoot;
    [SerializeField] private RectTransform homeTabRoot;
    [SerializeField] private RectTransform rankTabRoot;
    [SerializeField] private RectTransform shopTabIcon;
    [SerializeField] private RectTransform homeTabIcon;
    [SerializeField] private RectTransform rankTabIcon;
    [SerializeField] private GameObject shopTabLabel;
    [SerializeField] private GameObject homeTabLabel;
    [SerializeField] private GameObject rankTabLabel;
    [SerializeField] private float inactiveTabTopAnchor = 0.78f;
    [SerializeField] private float activeTabTopAnchor = 1.0f;
    [SerializeField] private float inactiveIconCenterY = 0.54f;
    [SerializeField] private float activeIconCenterY = 0.78f;
    [SerializeField] private float inactiveIconScale = 0.92f;
    [SerializeField] private float activeIconScale = 1.18f;
    [SerializeField] private float tabTransitionDuration = 0.22f;

    [Header("Profile")]
    [SerializeField] private GameObject profilePopup;
    [SerializeField] private InputField nameInput;
    [SerializeField] private RawImage equippedAvatar;
    [SerializeField] private Image equippedFrame;
    [SerializeField] private GameObject avatarOptions;
    [SerializeField] private GameObject frameOptions;
    [SerializeField] private Image avatarsTab;
    [SerializeField] private Image framesTab;
    [SerializeField] private Color profileActiveTabColor = new Color32(162, 61, 255, 255);
    [SerializeField] private Color profileInactiveTabColor = new Color32(62, 59, 120, 255);
    [SerializeField] private RawImage[] avatarPreviews;
    [SerializeField] private Image[] avatarPreviewFrames;
    [SerializeField] private RawImage[] framePreviews;
    [SerializeField] private Image[] frameSwatches;
    [SerializeField] private GameObject[] equippedAvatarBadges;
    [SerializeField] private GameObject[] equippedFrameBadges;

    [Header("Daily Check-In")]
    [SerializeField] private GameObject rewardsPopup;
    [SerializeField] private Text deliveryText;
    [SerializeField] private Button claimButton;
    [SerializeField] private Text claimText;
    [SerializeField] private Image[] rewardCards;
    [SerializeField] private Text[] rewardLabels;
    [SerializeField] private GameObject[] rewardIcons;
    [SerializeField] private GameObject[] rewardClaimedBadges;
    [SerializeField] private Color availableColor = new Color32(114, 137, 255, 255);
    [SerializeField] private Color collectedColor = new Color32(156, 122, 255, 255);
    [SerializeField] private Color defaultColor = new Color32(174, 178, 198, 255);

    [Header("Settings")]
    [SerializeField] private GameObject settingsPopup;
    [SerializeField] private Text musicText;
    [SerializeField] private Text soundText;
    [SerializeField] private Image musicToggleTrack;
    [SerializeField] private RectTransform musicToggleKnob;
    [SerializeField] private RectTransform musicToggleIcon;
    [SerializeField] private Image soundToggleTrack;
    [SerializeField] private RectTransform soundToggleKnob;
    [SerializeField] private RectTransform soundToggleIcon;
    [SerializeField] private Sprite toggleOnSprite;
    [SerializeField] private Sprite toggleOffSprite;
    [SerializeField] private Text languageText;

    private static readonly string[] SupportedLanguages = { "English", "Tiếng Việt" };
    private static bool dailyPopupShownThisSession;

    private DataManager data;
    private GameObject openPopup;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private bool rewardWasAvailable;

    private int AvatarIndex => Mathf.Clamp(data.gameSave.profileAvatar, 0, avatarPreviews.Length - 1);
    private int FrameIndex => Mathf.Clamp(data.gameSave.profileFrame, 0, frameSwatches.Length - 1);

    private IEnumerator Start()
    {
        ClosePopup();
        SwitchPage(homeTab, false);
        UpdateSafeArea();
        homeControls.interactable = false;

        if (GameManager.Instance == null)
            Instantiate(gameBootstrap);

        var manager = GameManager.Instance;
        if (!manager.dataManager.isLoaded)
            yield return manager.InitializeAsync();

        data = manager.dataManager;
        levelText.text = $"LEVEL {data.CurrentDisplayLevel}";
        RefreshHome();
        homeControls.interactable = true;

        if (!dailyPopupShownThisSession && data.CanClaimDailyReward)
        {
            dailyPopupShownThisSession = true;
            OpenPopup(rewardsPopup);
            RefreshRewards();
        }
    }

    private void Update()
    {
        UpdateSafeArea();
        if (data == null || rewardWasAvailable == data.CanClaimDailyReward) return;

        RefreshHome();
        if (openPopup == rewardsPopup)
            RefreshRewards();
    }

    private void UpdateSafeArea()
    {
        Rect area = Screen.safeArea;
        var size = new Vector2Int(Screen.width, Screen.height);
        if (size.x <= 0 || size.y <= 0 || (area == lastSafeArea && size == lastScreenSize)) return;

        lastSafeArea = area;
        lastScreenSize = size;
        safeArea.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
        safeArea.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
    }

    private void RefreshHome()
    {
        rewardWasAvailable = data.CanClaimDailyReward;
        profileText.text = string.IsNullOrWhiteSpace(data.PlayerName) ? "You" : data.PlayerName;
        coinText.text = $"{data.Coin:N0}";
        if (rewardText != null)
            rewardText.text = rewardWasAvailable ? "DAILY GIFT • READY" : "DAILY GIFT";
        homeAvatar.uvRect = avatarPreviews[AvatarIndex].uvRect;
        ApplyFrameVisual(homeFrame, FrameIndex);
    }

    private void ApplyFrameVisual(Image target, int frameIndex)
    {
        if (target == null || frameSwatches == null || frameSwatches.Length == 0) return;
        Image source = frameSwatches[Mathf.Clamp(frameIndex, 0, frameSwatches.Length - 1)];
        if (source == null) return;
        if (source.sprite != null)
        {
            target.sprite = source.sprite;
            target.preserveAspect = true;
            target.color = Color.white;
        }
        else
        {
            target.color = source.color;
        }
    }

    public void PlayLevel()
    {
        PlayClick();
        playButton.interactable = false;
        SceneLoader.Load("Gameplay");
    }

    public void ShowHome()
    {
        PlayClick();
        SwitchPage(homeTab);
    }

    public void ShowShop()
    {
        PlayClick();
        comingSoonTitle.text = "SHOP";
        SwitchPage(shopTab);
    }

    public void ShowRank()
    {
        PlayClick();
        comingSoonTitle.text = "RANK";
        SwitchPage(rankTab);
    }

    private void OnDestroy()
    {
        KillTabTweens(shopTabRoot, shopTabIcon);
        KillTabTweens(homeTabRoot, homeTabIcon);
        KillTabTweens(rankTabRoot, rankTabIcon);
    }

    private static void KillTabTweens(RectTransform root, RectTransform icon)
    {
        if (root != null) root.DOKill();
        if (icon != null) icon.DOKill();
    }

    private void SwitchPage(Image selectedTab, bool animate = true)
    {
        bool isShop = selectedTab == shopTab;
        bool isHome = selectedTab == homeTab;
        bool isRank = selectedTab == rankTab;

        homeControls.gameObject.SetActive(isHome);
        comingSoon.SetActive(!isHome);

        float dur = animate ? tabTransitionDuration : 0f;
        ApplyNavTab(shopTab, shopTabRoot, shopTabIcon, shopTabLabel, isShop, dur);
        ApplyNavTab(homeTab, homeTabRoot, homeTabIcon, homeTabLabel, isHome, dur);
        ApplyNavTab(rankTab, rankTabRoot, rankTabIcon, rankTabLabel, isRank, dur);

        RectTransform activeRoot = isShop ? shopTabRoot : isHome ? homeTabRoot : rankTabRoot;
        if (activeRoot != null)
            activeRoot.SetAsLastSibling();
    }

    private void ApplyNavTab(Image face, RectTransform root, RectTransform icon, GameObject label, bool isActive, float duration)
    {
        if (face != null)
        {
            if (activeTabSprite != null && inactiveTabSprite != null)
            {
                face.sprite = isActive ? activeTabSprite : inactiveTabSprite;
                face.color = Color.white;
            }
            else
            {
                face.color = isActive ? activeTabColor : inactiveTabColor;
            }
        }

        if (label != null)
            label.SetActive(isActive);

        if (root != null)
        {
            root.DOKill();
            Vector2 targetMax = new Vector2(root.anchorMax.x, isActive ? activeTabTopAnchor : inactiveTabTopAnchor);
            if (duration > 0f)
            {
                DOTween.To(() => root.anchorMax, v => root.anchorMax = v, targetMax, duration)
                    .SetEase(isActive ? Ease.OutBack : Ease.OutQuad)
                    .SetTarget(root);
            }
            else
            {
                root.anchorMax = targetMax;
            }
        }

        if (icon != null)
        {
            icon.DOKill();
            Vector2 targetAnchor = new Vector2(0.5f, isActive ? activeIconCenterY : inactiveIconCenterY);
            Vector3 targetScale = Vector3.one * (isActive ? activeIconScale : inactiveIconScale);

            if (duration > 0f)
            {
                DOTween.To(
                    () => icon.anchorMin,
                    v =>
                    {
                        icon.anchorMin = v;
                        icon.anchorMax = v;
                    },
                    targetAnchor,
                    duration
                ).SetEase(isActive ? Ease.OutBack : Ease.OutQuad).SetTarget(icon);

                icon.DOScale(targetScale, duration)
                    .SetEase(isActive ? Ease.OutBack : Ease.OutQuad);
            }
            else
            {
                icon.anchorMin = targetAnchor;
                icon.anchorMax = targetAnchor;
                icon.localScale = targetScale;
            }
        }
    }

    public void OpenProfile()
    {
        PlayClick();
        OpenPopup(profilePopup);
        nameInput.text = profileText.text;
        SetProfileTab(false);
        RefreshProfile();
    }

    public void SaveName()
    {
        PlayClick();
        string name = nameInput.text.Trim();
        if (!string.IsNullOrEmpty(name))
            data.SetPlayerName(name);
        RefreshHome();
        nameInput.text = profileText.text;
    }

    public void ShowAvatars()
    {
        PlayClick();
        SetProfileTab(false);
    }

    public void ShowFrames()
    {
        PlayClick();
        SetProfileTab(true);
    }

    private void SetProfileTab(bool frames)
    {
        avatarOptions.SetActive(!frames);
        frameOptions.SetActive(frames);
        avatarsTab.color = frames ? profileInactiveTabColor : profileActiveTabColor;
        framesTab.color = frames ? profileActiveTabColor : profileInactiveTabColor;
    }

    public void SelectAvatar(int index)
    {
        if (index < 0 || index >= avatarPreviews.Length) return;
        PlayClick();
        data.SetProfileAppearance(index, FrameIndex);
        RefreshHome();
        RefreshProfile();
    }

    public void SelectFrame(int index)
    {
        if (index < 0 || index >= frameSwatches.Length) return;
        PlayClick();
        data.SetProfileAppearance(AvatarIndex, index);
        RefreshHome();
        RefreshProfile();
    }

    private void RefreshProfile()
    {
        equippedAvatar.uvRect = homeAvatar.uvRect;
        ApplyFrameVisual(equippedFrame, FrameIndex);
        for (int i = 0; i < avatarPreviews.Length; i++)
        {
            if (avatarPreviewFrames[i] != null)
                avatarPreviewFrames[i].color = Color.clear;
            equippedAvatarBadges[i].SetActive(i == AvatarIndex);
        }
        for (int i = 0; i < framePreviews.Length; i++)
        {
            framePreviews[i].uvRect = homeAvatar.uvRect;
            equippedFrameBadges[i].SetActive(i == FrameIndex);
        }
    }

    public void OpenRewards()
    {
        PlayClick();
        OpenPopup(rewardsPopup);
        RefreshRewards();
    }

    public void ClaimReward()
    {
        PlayClick();
        data.TryClaimDailyReward();
        RefreshHome();
        RefreshRewards();
    }

    private void RefreshRewards()
    {
        bool available = data.CanClaimDailyReward;
        int next = data.DailyRewardIndex;
        int done = next == 0 && !available ? data.DailyRewardDays : next;
        if (deliveryText != null)
            deliveryText.text = available ? "Collect today's reward!" : "Next reward at 00:00 UTC";

        for (int i = 0; i < rewardCards.Length; i++)
        {
            bool claimed = i < done;
            rewardCards[i].color = i == next && available ? availableColor : claimed ? collectedColor : defaultColor;

            bool hasIcon = rewardIcons != null && i < rewardIcons.Length && rewardIcons[i] != null;
            bool hasBadge = rewardClaimedBadges != null && i < rewardClaimedBadges.Length && rewardClaimedBadges[i] != null;

            if (hasIcon)
                rewardIcons[i].SetActive(!claimed);
            if (hasBadge)
                rewardClaimedBadges[i].SetActive(claimed);

            if (rewardLabels != null && i < rewardLabels.Length && rewardLabels[i] != null)
            {
                rewardLabels[i].gameObject.SetActive(!claimed || !hasBadge);
                rewardLabels[i].text = claimed ? "Collected" : GetShortRewardLabel(i);
            }
        }

        claimButton.interactable = available;
        claimText.text = available ? "CLAIM" : "CLAIMED";
    }

    private string GetShortRewardLabel(int index)
    {
        string full = data.GetDailyRewardLabel(index);
        if (full.Contains("coins") && !full.Contains("+"))
            return full.Replace(" coins", "").Trim();
        if (full == "+1 Sort" || full == "+1 VIP Slot")
            return "x1";
        return full.Replace(" coins", "").Replace(" Slot", "");
    }

    public void OpenSettings()
    {
        PlayClick();
        OpenPopup(settingsPopup);
        RefreshSettings(animate: false);
    }

    public void ToggleMusic()
    {
        PlayClick();
        float value = PlayerPrefs.GetFloat("Music", 1f) > .01f ? 0f : 1f;
        if (SoundManager.Instance != null)
            SoundManager.Instance.SetMusicVolume(value);
        else
            SaveAudioPreference("Music", value);
        RefreshSettings(animate: true);
    }

    public void ToggleSound()
    {
        PlayClick();
        float value = PlayerPrefs.GetFloat("SFX", 1f) > .01f ? 0f : 1f;
        if (SoundManager.Instance != null)
            SoundManager.Instance.SetSFXVolume(value);
        else
            SaveAudioPreference("SFX", value);
        RefreshSettings(animate: true);
    }

    public void CycleLanguage()
    {
        PlayClick();
        int current = Mathf.Clamp(PlayerPrefs.GetInt("Language", 0), 0, SupportedLanguages.Length - 1);
        int next = (current + 1) % SupportedLanguages.Length;
        PlayerPrefs.SetInt("Language", next);
        PlayerPrefs.Save();
        RefreshSettings(animate: false);
    }

    private static void SaveAudioPreference(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    private void RefreshSettings(bool animate = false)
    {
        bool musicOn = PlayerPrefs.GetFloat("Music", 1f) > .01f;
        bool soundOn = PlayerPrefs.GetFloat("SFX", 1f) > .01f;

        if (musicText != null)
            musicText.text = musicOn ? "MUSIC   /   ON" : "MUSIC   /   OFF";
        if (soundText != null)
            soundText.text = soundOn ? "SOUND   /   ON" : "SOUND   /   OFF";

        ApplySettingsToggleVisual(musicToggleTrack, musicToggleKnob, musicToggleIcon, musicOn, animate);
        ApplySettingsToggleVisual(soundToggleTrack, soundToggleKnob, soundToggleIcon, soundOn, animate);

        if (languageText != null)
        {
            int langIndex = Mathf.Clamp(PlayerPrefs.GetInt("Language", 0), 0, SupportedLanguages.Length - 1);
            languageText.text = SupportedLanguages[langIndex];
        }
    }

    private void ApplySettingsToggleVisual(Image track, RectTransform knob, RectTransform icon, bool isOn, bool animate)
    {
        if (track != null)
        {
            Sprite targetSprite = isOn ? toggleOnSprite : toggleOffSprite;
            if (targetSprite != null)
            {
                track.sprite = targetSprite;
                track.color = Color.white;
            }
        }

        if (knob != null)
        {
            knob.DOKill();
            float targetX = isOn ? 0.74f : 0.26f;
            float halfW = (knob.anchorMax.x - knob.anchorMin.x) * 0.5f;
            float minY = knob.anchorMin.y;
            float maxY = knob.anchorMax.y;
            if (animate)
            {
                float curX = (knob.anchorMin.x + knob.anchorMax.x) * 0.5f;
                DOTween.To(() => curX, x =>
                {
                    curX = x;
                    knob.anchorMin = new Vector2(x - halfW, minY);
                    knob.anchorMax = new Vector2(x + halfW, maxY);
                }, targetX, 0.18f).SetEase(Ease.OutBack).SetUpdate(true).SetTarget(knob);
            }
            else
            {
                knob.anchorMin = new Vector2(targetX - halfW, minY);
                knob.anchorMax = new Vector2(targetX + halfW, maxY);
            }
        }

        if (icon != null)
        {
            float iconX = isOn ? 0.30f : 0.70f;
            float halfW = (icon.anchorMax.x - icon.anchorMin.x) * 0.5f;
            icon.anchorMin = new Vector2(iconX - halfW, icon.anchorMin.y);
            icon.anchorMax = new Vector2(iconX + halfW, icon.anchorMax.y);
        }
    }

    private void OnDisable()
    {
        if (musicToggleKnob != null) musicToggleKnob.DOKill();
        if (soundToggleKnob != null) soundToggleKnob.DOKill();
    }

    private void OpenPopup(GameObject popup)
    {
        homeControls.interactable = false;
        homeControls.blocksRaycasts = false;
        navigation.interactable = false;
        navigation.blocksRaycasts = false;
        openPopup = popup;
        openPopup.SetActive(true);
    }

    public void DismissPopup()
    {
        PlayClick();
        ClosePopup();
    }

    private void ClosePopup()
    {
        profilePopup.SetActive(false);
        rewardsPopup.SetActive(false);
        settingsPopup.SetActive(false);
        openPopup = null;
        homeControls.interactable = true;
        homeControls.blocksRaycasts = true;
        navigation.interactable = true;
        navigation.blocksRaycasts = true;
    }

    private static void PlayClick()
    {
        SoundManager.Instance?.PlayButtonClick();
    }
}
