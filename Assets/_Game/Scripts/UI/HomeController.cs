using System.Collections;
using System.Collections.Generic;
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
    [SerializeField] private Sprite rewardGlowSprite;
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
    [SerializeField] private Sprite musicOnIconSprite;
    [SerializeField] private Sprite musicOffIconSprite;
    [SerializeField] private Sprite soundOnIconSprite;
    [SerializeField] private Sprite soundOffIconSprite;
    [SerializeField] private Text languageText;
    [SerializeField] private Sprite langRowSelectedSprite;
    [SerializeField] private Sprite langRowUnselectedSprite;

    public enum PopupAnimStyle
    {
        JellyDropSquashStretch,
        TiltSwingPop,
        CardFlip3D,
        SlideUpBounce
    }

    [Header("Popup Animation")]
    [SerializeField] private PopupAnimStyle popupAnimStyle = PopupAnimStyle.JellyDropSquashStretch;
    [SerializeField] private float popupOpenDuration = 0.34f;
    [SerializeField] private float popupCloseDuration = 0.18f;
    [SerializeField] private bool popupStaggerChildren = true;
    [SerializeField] private float popupStaggerDelay = 0.035f;

    private static readonly string[] SupportedLanguages = { "English", "Tiếng Việt" };
    private static bool dailyPopupShownThisSession;

    private DataManager data;
    private GameObject openPopup;
    private Sequence popupSequence;
    private bool isClosingPopup;
    private readonly Dictionary<Image, float> dimmerTargetAlphas = new Dictionary<Image, float>();
    private readonly Dictionary<RectTransform, Vector2> panelOriginPositions = new Dictionary<RectTransform, Vector2>();
    private readonly List<RectTransform> activeStaggerTargets = new List<RectTransform>();
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private bool rewardWasAvailable;
    private RectTransform languagePopup;
    private readonly Image[] languageRows = new Image[SupportedLanguages.Length];
    private readonly Image[] languageMarks = new Image[SupportedLanguages.Length];
    private readonly Text[] languageChoices = new Text[SupportedLanguages.Length];
    private readonly Dictionary<Text, (string Text, Font Font)> homeLanguageLabels = new Dictionary<Text, (string, Font)>();
    private RectTransform rewardGlow;
    private RectTransform rewardGlowMask;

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
        foreach (var label in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (label.gameObject.scene == gameObject.scene && label.GetComponentInParent<InputField>(true) == null)
                homeLanguageLabels[label] = (label.text, label.font);
        }
        ApplyHomeLanguage();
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
        if (rewardGlow != null && rewardGlow.gameObject.activeInHierarchy)
        {
            // The popup can open before its card layout has a valid size.
            Vector2 size = Vector2.one * (rewardGlowMask.rect.size.magnitude * 0.96f);
            if (rewardGlow.sizeDelta != size)
                rewardGlow.sizeDelta = size;
            rewardGlow.Rotate(0f, 0f, -55f * Time.unscaledDeltaTime);
        }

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
            GameLanguage.Apply(rewardText, rewardWasAvailable ? "DAILY GIFT • READY" : "DAILY GIFT");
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
        GameLanguage.Apply(comingSoonTitle, "SHOP");
        SwitchPage(shopTab);
    }

    public void ShowRank()
    {
        PlayClick();
        GameLanguage.Apply(comingSoonTitle, "RANK");
        SwitchPage(rankTab);
    }

    private void OnDestroy()
    {
        KillTabTweens(shopTabRoot, shopTabIcon);
        KillTabTweens(homeTabRoot, homeTabIcon);
        KillTabTweens(rankTabRoot, rankTabIcon);
        KillPopupTween();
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
            GameLanguage.Apply(deliveryText, available ? "Collect today's reward!" : "Next reward at 00:00 UTC");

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
                GameLanguage.Apply(rewardLabels[i], claimed ? "Collected" : GetShortRewardLabel(i));
            }
        }

        claimButton.interactable = available;
        GameLanguage.Apply(claimText, available ? "CLAIM" : "CLAIMED");
        RefreshRewardGlow(available ? next : -1);
    }

    private void RefreshRewardGlow(int index)
    {
        if (index < 0 || index >= rewardCards.Length || rewardGlowSprite == null ||
            rewardIcons == null || index >= rewardIcons.Length ||
            !(rewardIcons[index]?.transform is RectTransform icon))
        {
            if (rewardGlowMask != null) rewardGlowMask.gameObject.SetActive(false);
            return;
        }

        if (rewardGlow == null)
        {
            var mask = new GameObject("Reward Glow Mask", typeof(RectTransform), typeof(RectMask2D));
            rewardGlowMask = (RectTransform)mask.transform;
            var glow = new GameObject("Reward Glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var image = glow.GetComponent<Image>();
            image.sprite = rewardGlowSprite;
            image.color = new Color(1f, 1f, 1f, 0.5f);
            image.raycastTarget = false;
            rewardGlow = image.rectTransform;
            rewardGlow.SetParent(rewardGlowMask, false);
        }

        var parent = (RectTransform)icon.parent;
        rewardGlowMask.SetParent(parent, false);
        rewardGlowMask.SetAsFirstSibling();
        rewardGlowMask.anchorMin = new Vector2(0.06f, 0.085f);
        rewardGlowMask.anchorMax = new Vector2(0.94f, 0.72f);
        rewardGlowMask.offsetMin = rewardGlowMask.offsetMax = Vector2.zero;
        Vector2 iconCenter = (icon.anchorMin + icon.anchorMax) * 0.5f;
        rewardGlow.anchorMin = rewardGlow.anchorMax = new Vector2(
            Mathf.InverseLerp(rewardGlowMask.anchorMin.x, rewardGlowMask.anchorMax.x, iconCenter.x),
            Mathf.InverseLerp(rewardGlowMask.anchorMin.y, rewardGlowMask.anchorMax.y, iconCenter.y));
        rewardGlow.anchoredPosition = icon.anchoredPosition;
        rewardGlowMask.gameObject.SetActive(true);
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
        RefreshSettings();
    }

    public void ToggleMusic()
    {
        PlayClick();
        float value = PlayerPrefs.GetFloat("Music", 1f) > .01f ? 0f : 1f;
        if (SoundManager.Instance != null)
            SoundManager.Instance.SetMusicVolume(value);
        else
            SaveAudioPreference("Music", value);
        RefreshSettings(animateMusic: true, animateSound: false);
    }

    public void ToggleSound()
    {
        PlayClick();
        float value = PlayerPrefs.GetFloat("SFX", 1f) > .01f ? 0f : 1f;
        if (SoundManager.Instance != null)
            SoundManager.Instance.SetSFXVolume(value);
        else
            SaveAudioPreference("SFX", value);
        RefreshSettings(animateMusic: false, animateSound: true);
    }

    public void CycleLanguage()
    {
        PlayClick();
        if (languagePopup == null && !BindLanguagePopup()) return;
        GameLanguage.Apply(languagePopup.Find("Language Card/Title/Label").GetComponent<Text>(), "LANGUAGE");

        languagePopup.SetAsLastSibling();
        languagePopup.gameObject.SetActive(true);
        int current = GameLanguage.Index;
        for (int i = 0; i < languageRows.Length; i++)
        {
            bool selected = i == current;
            Sprite rowSprite = selected ? langRowSelectedSprite : langRowUnselectedSprite;
            if (rowSprite != null)
            {
                languageRows[i].sprite = rowSprite;
                languageRows[i].type = Image.Type.Sliced;
                languageRows[i].color = Color.white;
            }
            else
            {
                languageRows[i].color = selected
                    ? new Color32(88, 105, 219, 255) : new Color32(220, 220, 253, 255);
            }

            languageChoices[i].color = selected ? Color.white : new Color32(50, 35, 130, 255);
            Outline choiceOutline = languageChoices[i].GetComponent<Outline>();
            if (choiceOutline != null)
            {
                choiceOutline.enabled = selected;
            }
            languageMarks[i].gameObject.SetActive(selected);
        }

        Transform card = languagePopup.Find("Language Card");
        if (card != null)
        {
            card.DOKill(false);
            card.localScale = new Vector3(0.86f, 0.86f, 1f);
            card.DOScale(Vector3.one, 0.24f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private bool BindLanguagePopup()
    {
        var popup = settingsPopup.transform.Find("Language Popup") as RectTransform;
        if (popup == null) return false;

        var card = popup.Find("Language Card");
        card.Find("Close").GetComponent<Button>().onClick.AddListener(() =>
        {
            PlayClick();
            popup.gameObject.SetActive(false);
        });

        for (int i = 0; i < SupportedLanguages.Length; i++)
        {
            int index = i;
            var row = card.Find(SupportedLanguages[i]);
            languageRows[i] = row.GetComponent<Image>();
            languageChoices[i] = row.Find("Label").GetComponent<Text>();
            languageMarks[i] = row.Find("Marker/Selected").GetComponent<Image>();
            row.GetComponent<Button>().onClick.AddListener(() => SelectLanguage(index));
        }

        languagePopup = popup;
        return true;
    }

    private void SelectLanguage(int index)
    {
        PlayClick();
        PlayerPrefs.SetInt("Language", index);
        PlayerPrefs.Save();
        languagePopup.gameObject.SetActive(false);
        ApplyHomeLanguage();
        RefreshHome();
        RefreshRewards();
        RefreshSettings();
    }

    private void ApplyHomeLanguage()
    {
        foreach (var entry in homeLanguageLabels)
        {
            if (entry.Key != null)
            {
                entry.Key.font = entry.Value.Font;
                GameLanguage.Apply(entry.Key, entry.Value.Text);
            }
        }
        GameLanguage.Apply(levelText, $"LEVEL {data.CurrentDisplayLevel}");
    }

    private static void SaveAudioPreference(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    private void RefreshSettings(bool animateMusic = false, bool animateSound = false)
    {
        bool musicOn = PlayerPrefs.GetFloat("Music", 1f) > .01f;
        bool soundOn = PlayerPrefs.GetFloat("SFX", 1f) > .01f;

        if (musicText != null)
            GameLanguage.Apply(musicText, musicOn ? "MUSIC   /   ON" : "MUSIC   /   OFF");
        if (soundText != null)
            GameLanguage.Apply(soundText, soundOn ? "SOUND   /   ON" : "SOUND   /   OFF");

        ApplySettingsButtonVisual(musicToggleTrack, musicToggleIcon, musicOnIconSprite, musicOffIconSprite, musicOn, animateMusic);
        ApplySettingsButtonVisual(soundToggleTrack, soundToggleIcon, soundOnIconSprite, soundOffIconSprite, soundOn, animateSound);

        if (languageText != null)
        {
            int langIndex = Mathf.Clamp(PlayerPrefs.GetInt("Language", 0), 0, SupportedLanguages.Length - 1);
            if (homeLanguageLabels.TryGetValue(languageText, out var original) &&
                original.Font != null && (langIndex == 0 || original.Font.name.Contains("Baloo")))
                languageText.font = original.Font;
            else if (langIndex != 0 && (languageText.font == null || !languageText.font.name.Contains("Baloo")))
                languageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            languageText.text = SupportedLanguages[langIndex];
        }
    }

    private void ApplySettingsButtonVisual(Image buttonFace, RectTransform icon, Sprite onIcon, Sprite offIcon, bool isOn, bool animate)
    {
        if (buttonFace == null) return;

        if (toggleOnSprite != null)
            buttonFace.sprite = toggleOnSprite;
        buttonFace.color = Color.white;

        if (animate && buttonFace.transform.parent != null)
        {
            Transform btnRoot = buttonFace.transform.parent;
            btnRoot.DOKill(false);
            btnRoot.localScale = Vector3.one;
            btnRoot.DOPunchScale(new Vector3(0.08f, -0.08f, 0f), 0.22f, 6, 0.6f).SetUpdate(true);
        }

        if (icon != null && icon.TryGetComponent<Image>(out var iconImage))
        {
            Sprite targetIcon = isOn ? onIcon : offIcon;
            if (targetIcon != null)
                iconImage.sprite = targetIcon;
            iconImage.color = Color.white;
        }
    }

    private void OnDisable()
    {
        if (musicToggleTrack != null)
        {
            musicToggleTrack.DOKill();
            if (musicToggleTrack.transform.parent != null)
                musicToggleTrack.transform.parent.DOKill(false);
        }
        if (soundToggleTrack != null)
        {
            soundToggleTrack.DOKill();
            if (soundToggleTrack.transform.parent != null)
                soundToggleTrack.transform.parent.DOKill(false);
        }
        KillPopupTween();
    }

    private void OpenPopup(GameObject popup)
    {
        if (popup == null) return;

        KillPopupTween();
        isClosingPopup = false;

        if (openPopup != null && openPopup != popup)
            openPopup.SetActive(false);

        homeControls.interactable = false;
        homeControls.blocksRaycasts = false;
        navigation.interactable = false;
        navigation.blocksRaycasts = false;

        openPopup = popup;
        openPopup.SetActive(true);
        PlayPopupOpenAnimation(popup);
    }

    public void DismissPopup()
    {
        if (openPopup == null || isClosingPopup) return;
        PlayClick();
        ClosePopup(animate: true);
    }

    private void ClosePopup(bool animate = false)
    {
        if (languagePopup != null) languagePopup.gameObject.SetActive(false);
        KillPopupTween();

        if (!animate || openPopup == null || !openPopup.activeInHierarchy)
        {
            isClosingPopup = false;
            ResetPopupVisualState(profilePopup);
            ResetPopupVisualState(rewardsPopup);
            ResetPopupVisualState(settingsPopup);
            profilePopup.SetActive(false);
            rewardsPopup.SetActive(false);
            settingsPopup.SetActive(false);
            openPopup = null;
            homeControls.interactable = true;
            homeControls.blocksRaycasts = true;
            navigation.interactable = true;
            navigation.blocksRaycasts = true;
            return;
        }

        GameObject closingPopup = openPopup;
        isClosingPopup = true;

        ResolvePopupParts(closingPopup, out Image dimmer, out RectTransform panel, out CanvasGroup panelGroup);
        float closeDur = Mathf.Max(0.06f, popupCloseDuration);

        popupSequence = DOTween.Sequence().SetUpdate(true);
        if (dimmer != null)
            popupSequence.Join(dimmer.DOFade(0f, closeDur).SetEase(Ease.OutQuad));
        if (panelGroup != null)
            popupSequence.Join(panelGroup.DOFade(0f, closeDur * 0.85f).SetEase(Ease.OutQuad));

        if (panel != null)
        {
            Vector2 originPos = GetPanelOriginPosition(panel);
            switch (popupAnimStyle)
            {
                case PopupAnimStyle.JellyDropSquashStretch:
                    popupSequence.Join(panel.DOScale(new Vector3(1.05f, 0.92f, 1f), closeDur * 0.28f).SetEase(Ease.OutQuad));
                    popupSequence.Insert(closeDur * 0.28f, panel.DOScale(0.74f, closeDur * 0.72f).SetEase(Ease.InBack, 1.15f));
                    popupSequence.Insert(closeDur * 0.28f, panel.DOAnchorPosY(originPos.y - 36f, closeDur * 0.72f).SetEase(Ease.InQuad));
                    break;
                case PopupAnimStyle.TiltSwingPop:
                    popupSequence.Join(panel.DOScale(0.76f, closeDur).SetEase(Ease.InBack, 1.1f));
                    popupSequence.Join(panel.DOLocalRotate(new Vector3(0f, 0f, 5.5f), closeDur).SetEase(Ease.InQuad));
                    popupSequence.Join(panel.DOAnchorPosY(originPos.y - 55f, closeDur).SetEase(Ease.InQuad));
                    break;
                case PopupAnimStyle.CardFlip3D:
                    popupSequence.Join(panel.DOScale(0.8f, closeDur).SetEase(Ease.InQuad));
                    popupSequence.Join(panel.DOLocalRotate(new Vector3(12f, 36f, 0f), closeDur).SetEase(Ease.InQuad));
                    break;
                case PopupAnimStyle.SlideUpBounce:
                    popupSequence.Join(panel.DOAnchorPosY(originPos.y - 220f, closeDur).SetEase(Ease.InBack, 0.9f));
                    popupSequence.Join(panel.DOScale(new Vector3(0.94f, 1.04f, 1f), closeDur).SetEase(Ease.InQuad));
                    break;
            }
        }

        popupSequence.OnComplete(() =>
        {
            popupSequence = null;
            isClosingPopup = false;
            ResetPopupVisualState(closingPopup);
            closingPopup.SetActive(false);
            if (openPopup == closingPopup)
                openPopup = null;
            homeControls.interactable = true;
            homeControls.blocksRaycasts = true;
            navigation.interactable = true;
            navigation.blocksRaycasts = true;
        });
    }

    private void PlayPopupOpenAnimation(GameObject popup)
    {
        ResolvePopupParts(popup, out Image dimmer, out RectTransform panel, out CanvasGroup panelGroup);
        float openDur = Mathf.Max(0.12f, popupOpenDuration);

        popupSequence = DOTween.Sequence().SetUpdate(true);

        if (dimmer != null)
        {
            float targetAlpha = GetDimmerTargetAlpha(dimmer);
            Color c = dimmer.color;
            c.a = 0f;
            dimmer.color = c;
            popupSequence.Join(dimmer.DOFade(targetAlpha, openDur * 0.72f).SetEase(Ease.OutQuad));
        }

        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            popupSequence.Join(panelGroup.DOFade(1f, openDur * 0.42f).SetEase(Ease.OutQuad));
        }

        if (panel != null)
        {
            Vector2 originPos = GetPanelOriginPosition(panel);
            panel.anchoredPosition = originPos;
            panel.localRotation = Quaternion.identity;
            panel.localScale = Vector3.one;

            switch (popupAnimStyle)
            {
                case PopupAnimStyle.JellyDropSquashStretch:
                    panel.anchoredPosition = originPos + new Vector2(0f, 125f);
                    panel.localScale = new Vector3(0.76f, 1.18f, 1f);
                    popupSequence.Join(panel.DOAnchorPos(originPos, openDur * 0.52f).SetEase(Ease.OutCubic));
                    popupSequence.Join(panel.DOScale(new Vector3(1.07f, 0.91f, 1f), openDur * 0.52f).SetEase(Ease.OutQuad));
                    popupSequence.Insert(openDur * 0.52f, panel.DOScale(new Vector3(0.97f, 1.03f, 1f), openDur * 0.25f).SetEase(Ease.OutQuad));
                    popupSequence.Insert(openDur * 0.77f, panel.DOScale(Vector3.one, openDur * 0.23f).SetEase(Ease.OutQuad));
                    break;

                case PopupAnimStyle.TiltSwingPop:
                    panel.anchoredPosition = originPos + new Vector2(0f, -90f);
                    panel.localScale = Vector3.one * 0.72f;
                    panel.localRotation = Quaternion.Euler(0f, 0f, -7.5f);
                    popupSequence.Join(panel.DOAnchorPos(originPos, openDur * 0.75f).SetEase(Ease.OutBack, 1.35f));
                    popupSequence.Join(panel.DOScale(Vector3.one, openDur * 0.78f).SetEase(Ease.OutBack, 1.35f));
                    popupSequence.Join(panel.DOLocalRotate(new Vector3(0f, 0f, 2.4f), openDur * 0.58f).SetEase(Ease.OutCubic));
                    popupSequence.Insert(openDur * 0.58f, panel.DOLocalRotate(Vector3.zero, openDur * 0.42f).SetEase(Ease.OutQuad));
                    break;

                case PopupAnimStyle.CardFlip3D:
                    panel.localScale = Vector3.one * 0.78f;
                    panel.localRotation = Quaternion.Euler(16f, -48f, 0f);
                    popupSequence.Join(panel.DOScale(Vector3.one, openDur).SetEase(Ease.OutBack, 1.3f));
                    popupSequence.Join(panel.DOLocalRotate(Vector3.zero, openDur).SetEase(Ease.OutBack, 1.2f));
                    break;

                case PopupAnimStyle.SlideUpBounce:
                    panel.anchoredPosition = originPos + new Vector2(0f, -260f);
                    panel.localScale = new Vector3(0.94f, 1.06f, 1f);
                    popupSequence.Join(panel.DOAnchorPos(originPos, openDur).SetEase(Ease.OutBack, 1.15f));
                    popupSequence.Join(panel.DOScale(Vector3.one, openDur * 0.85f).SetEase(Ease.OutQuad));
                    break;
            }

            if (popupStaggerChildren)
                AddStaggerWaveToSequence(popup, panel, openDur * 0.22f);
        }

        popupSequence.OnComplete(() => popupSequence = null);
    }

    private void AddStaggerWaveToSequence(GameObject popup, RectTransform panel, float startDelay)
    {
        activeStaggerTargets.Clear();
        CollectStaggerTargets(popup, panel, activeStaggerTargets);
        if (activeStaggerTargets.Count == 0) return;

        float step = Mathf.Max(0.01f, popupStaggerDelay);
        for (int i = 0; i < activeStaggerTargets.Count; i++)
        {
            RectTransform item = activeStaggerTargets[i];
            if (item == null) continue;
            item.localScale = Vector3.one * 0.84f;
            popupSequence.Insert(startDelay + i * step, item.DOScale(Vector3.one, 0.22f).SetEase(Ease.OutBack, 1.5f));
        }
    }

    private void CollectStaggerTargets(GameObject popup, RectTransform panel, List<RectTransform> results)
    {
        if (popup == rewardsPopup && rewardCards != null && rewardCards.Length > 0)
        {
            for (int i = 0; i < rewardCards.Length; i++)
            {
                if (rewardCards[i] != null && rewardCards[i].gameObject.activeInHierarchy)
                    results.Add(rewardCards[i].rectTransform);
            }
            if (claimButton != null && claimButton.gameObject.activeInHierarchy)
                results.Add(claimButton.transform as RectTransform);
            return;
        }

        if (popup == settingsPopup)
        {
            TryAddStaggerTarget(results, musicToggleTrack != null ? musicToggleTrack.transform.parent as RectTransform : null);
            TryAddStaggerTarget(results, soundToggleTrack != null ? soundToggleTrack.transform.parent as RectTransform : null);
            TryAddStaggerTarget(results, languageText != null ? languageText.transform.parent as RectTransform : null);
            return;
        }

        if (popup == profilePopup)
        {
            if (avatarOptions != null && avatarOptions.activeInHierarchy)
            {
                AddActiveChildren(avatarOptions.transform, results);
                return;
            }
            if (frameOptions != null && frameOptions.activeInHierarchy)
            {
                AddActiveChildren(frameOptions.transform, results);
                return;
            }
        }
    }

    private static void TryAddStaggerTarget(List<RectTransform> results, RectTransform rt)
    {
        if (rt != null && rt.gameObject.activeInHierarchy && !results.Contains(rt))
            results.Add(rt);
    }

    private static void AddActiveChildren(Transform parent, List<RectTransform> results)
    {
        if (parent == null) return;
        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform rt = parent.GetChild(i) as RectTransform;
            if (rt != null && rt.gameObject.activeInHierarchy)
                results.Add(rt);
        }
    }

    private void ResetPopupVisualState(GameObject popup)
    {
        if (popup == null) return;
        ResolvePopupParts(popup, out Image dimmer, out RectTransform panel, out CanvasGroup panelGroup, createCanvasGroup: false);
        if (dimmer != null && dimmerTargetAlphas.TryGetValue(dimmer, out float targetAlpha))
        {
            Color c = dimmer.color;
            c.a = targetAlpha;
            dimmer.color = c;
        }
        if (panel != null)
        {
            if (panelOriginPositions.TryGetValue(panel, out Vector2 originPos))
                panel.anchoredPosition = originPos;
            panel.localRotation = Quaternion.identity;
            panel.localScale = Vector3.one;
        }
        if (panelGroup != null)
            panelGroup.alpha = 1f;

        for (int i = 0; i < activeStaggerTargets.Count; i++)
        {
            if (activeStaggerTargets[i] != null)
                activeStaggerTargets[i].localScale = Vector3.one;
        }
        activeStaggerTargets.Clear();
    }

    private Vector2 GetPanelOriginPosition(RectTransform panel)
    {
        if (!panelOriginPositions.TryGetValue(panel, out Vector2 origin))
        {
            origin = panel.anchoredPosition;
            panelOriginPositions[panel] = origin;
        }
        return origin;
    }

    private void ResolvePopupParts(GameObject popup, out Image dimmer, out RectTransform panel, out CanvasGroup panelGroup, bool createCanvasGroup = true)
    {
        dimmer = null;
        panel = null;
        panelGroup = null;
        if (popup == null) return;

        Transform root = popup.transform;
        Transform dimmerTf = root.Find("Dimmer");
        if (dimmerTf != null)
            dimmer = dimmerTf.GetComponent<Image>();

        Transform panelTf = root.Find("Panel");
        if (panelTf == null && root.childCount > 1)
            panelTf = root.GetChild(1);
        else if (panelTf == null && root.childCount == 1)
            panelTf = root.GetChild(0);

        panel = panelTf as RectTransform;
        if (panel != null)
        {
            panelGroup = panel.GetComponent<CanvasGroup>();
            if (panelGroup == null && createCanvasGroup)
                panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
        }
    }

    private float GetDimmerTargetAlpha(Image dimmer)
    {
        if (!dimmerTargetAlphas.TryGetValue(dimmer, out float alpha))
        {
            alpha = dimmer.color.a > 0.01f ? dimmer.color.a : 0.8f;
            dimmerTargetAlphas[dimmer] = alpha;
        }
        return alpha;
    }

    private void KillPopupTween()
    {
        if (popupSequence != null)
        {
            popupSequence.Kill(false);
            popupSequence = null;
        }
    }

    private static void PlayClick()
    {
        SoundManager.Instance?.PlayButtonClick();
    }
}

internal static class GameLanguage
{
    private static readonly Dictionary<string, string> Vietnamese = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
    {
        { "SET", "CÀI ĐẶT" }, { "Settings", "CÀI ĐẶT" }, { "LANGUAGE", "NGÔN NGỮ" },
        { "Language:", "Ngôn ngữ:" }, { "Music:", "Nhạc:" }, { "Sound:", "Âm thanh:" },
        { "MUSIC", "NHẠC" }, { "SOUND", "ÂM THANH" }, { "VIBRATION", "RUNG" },
        { "MUSIC   /   ON", "NHẠC   /   BẬT" }, { "MUSIC   /   OFF", "NHẠC   /   TẮT" },
        { "SOUND   /   ON", "ÂM THANH   /   BẬT" }, { "SOUND   /   OFF", "ÂM THANH   /   TẮT" },
        { "PROFILE", "HỒ SƠ" }, { "SAVE NAME", "LƯU TÊN" }, { "ICON", "ẢNH ĐẠI DIỆN" },
        { "FRAME", "KHUNG" }, { "SHOP", "CỬA HÀNG" }, { "HOME", "TRANG CHỦ" },
        { "RANK", "XẾP HẠNG" }, { "PLAY", "CHƠI" }, { "Coming Soon", "Sắp ra mắt" },
        { "COASTAL DEPOT", "BẾN XE VEN BIỂN" }, { "LEFT", "CÒN LẠI" },
        { "DAILY GIFT • READY", "QUÀ NGÀY • CÓ THỂ NHẬN" }, { "DAILY GIFT", "QUÀ HẰNG NGÀY" },
        { "Daily Check-In", "ĐIỂM DANH" }, { "DAILY REWARD", "QUÀ HẰNG NGÀY" },
        { "Collect today's depot delivery", "Nhận quà hôm nay" },
        { "Collect today's reward!", "Nhận quà hôm nay!" },
        { "Next reward at 00:00 UTC", "Quà tiếp theo lúc 00:00 UTC" },
        { "CLAIM", "NHẬN" }, { "CLAIMED", "ĐÃ NHẬN" }, { "Collected", "Đã nhận" },
        { "NEXT", "TIẾP TỤC" }, { "REPLAY", "CHƠI LẠI" }, { "YES", "ĐỒNG Ý" },
        { "USE", "DÙNG" }, { "GET IT", "NHẬN NGAY" }, { "FREE", "MIỄN PHÍ" },
        { "You're almost there!", "Bạn sắp làm được rồi!" },
        { "Ready to try this level again?", "Bạn muốn chơi lại màn này?" },
        { "Oops, Full Load", "HẾT CHỖ ĐỖ RỒI!" }, { "Out of slots", "Hết chỗ đỗ" },
        { "no parking spots left", "Không còn chỗ đỗ" },
        { "only one spot left", "Chỉ còn một chỗ đỗ" },
        { "Tap anywhere to close", "Chạm bất kỳ đâu để đóng" },
        { "RETURN TO HOME", "VỀ TRANG CHỦ" },
        { "RESTORE PURCHASE", "KHÔI PHỤC GIAO DỊCH" },
        { "PRIVACY POLICY", "CHÍNH SÁCH RIÊNG TƯ" }, { "TERMS OF USE", "ĐIỀU KHOẢN SỬ DỤNG" }
    };

    public static int Index => Mathf.Clamp(PlayerPrefs.GetInt("Language", 0), 0, 1);

    public static string Translate(string source)
    {
        if (Index == 0 || string.IsNullOrEmpty(source)) return source;
        if (Vietnamese.TryGetValue(source, out string translation)) return translation;
        if (source.StartsWith("LEVEL ", System.StringComparison.OrdinalIgnoreCase))
            return "MÀN " + source.Substring(6);
        if (source.StartsWith("DAY ", System.StringComparison.OrdinalIgnoreCase))
            return "NGÀY " + source.Substring(4);
        return source;
    }

    public static void Apply(Text label, string source)
    {
        if (label == null) return;
        string value = Translate(source);
        if (value != source && (label.font == null || !label.font.name.Contains("Baloo")))
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = value;
    }
}
