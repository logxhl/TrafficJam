using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DataManager : MonoBehaviour {
    public static DataManager Ins;
    public bool isLoaded = false;
    public GameSave gameSave;
    public GameSave gameSave_BackUp;

    void OnApplicationPause(bool pause) {
        if (pause == true)
            SaveGame();
    }
    void OnApplicationQuit() { SaveGame(); }

    void Reset() {
        gameSave.isNew = true;
    }

    public void Init() {
        if (Ins == null) {
            Ins = this;
            DontDestroyOnLoad(gameObject);
        }
    }
    public void LoadData() {
        if (isLoaded == false) {
            if (PlayerPrefs.HasKey("GameSave"))
                gameSave = JsonUtility.FromJson<GameSave>(PlayerPrefs.GetString("GameSave"));
            if (gameSave == null || gameSave.isNew) {
                InitData();
            } else {
                MigrateBoosterUnlockFlags();
            }
            isLoaded = true;
        }
    }

    private void MigrateBoosterUnlockFlags()
    {
        if (gameSave == null) return;
        if (gameSave.int_ShuffleCount > 0) gameSave.isShuffleUnlocked = true;
        // Daily rewards can add Sort and VIP Slot to inventory before their unlock levels.
        if (gameSave.dailyRewardCount > 0) return;
        if (gameSave.int_SortCount > 0) gameSave.isSortUnlocked = true;
        if (gameSave.int_VipSlotCount > 0) gameSave.isVipSlotUnlocked = true;
    }

    public void SaveGame() {
        try {
            if (!isLoaded)
                return;
            if (gameSave == null) {
                if (gameSave_BackUp != null) {
                    gameSave = gameSave_BackUp;
                    Debug.LogError("gameSave bị null , backup thành công ");
                } else {
                    InitData();
                    Debug.LogError("gameSave bị null , backup không thành công . Reset data");
                }
            }
            gameSave_BackUp = gameSave;
            PlayerPrefs.SetString("GameSave", JsonUtility.ToJson(gameSave));
            PlayerPrefs.Save();
        } catch (Exception ex) {
            Debug.LogError("Lỗi LoadData:" + ex);
        }
    }

    void InitData() {
        gameSave = new GameSave();
        gameSave.isNew = false;
    }

    // ============================================================
    // ================    API ĐỌC / GHI DỮ LIỆU    ===============
    // ============================================================

    // --------- Coin ---------
    public int Coin => gameSave?.int_Coins ?? 0;
    public void SetCoin(int value)
    {
        gameSave.int_Coins = Mathf.Max(0, value);
        SaveGame();
    }
    public void AddCoin(int delta)
    {
        long sum = (long)gameSave.int_Coins + delta;
        gameSave.int_Coins = (int)Mathf.Max(0, sum);
        SaveGame();
    }
    public bool TryMinusCoin(int delta)
    {
        if (gameSave.int_Coins >= delta)
        {
            gameSave.int_Coins -= delta;
            SaveGame();
            return true;
        }
        return false;
    }

    // --------- Level / Best ---------
    public bool IsFirstLaunch => gameSave?.isFirstLaunch ?? true;
    public void SetFirstLaunch(bool isFirst)
    {
        gameSave.isFirstLaunch = isFirst;
        SaveGame();
    }
    public int Level => gameSave?.level ?? 0;
    public void SetLevel(int level)
    {
        gameSave.level = Mathf.Max(0, level);
        SaveGame();
    }
    public void NextLevel(int levelCount)
    {
        if (levelCount <= 0) return;

        gameSave.level = Level < levelCount - 1 ? Level + 1 : 0;
        SaveGame();
    }

    public int Best => gameSave?.best ?? 0;

    public void SetBestRank(int score)
    {
        gameSave.best = score;
        SaveGame();
    }
    
    // --------- Player Name ---------
    public string PlayerName => gameSave?.playerName ?? "You";
    public void SetPlayerName(string name)
    {
        gameSave.playerName = name;
        SaveGame();
    }

    public void SetProfileAppearance(int avatar, int frame)
    {
        gameSave.profileAvatar = avatar;
        gameSave.profileFrame = frame;
        SaveGame();
    }

    private static readonly (int Coins, int Sort, int Vip)[] DailyRewards =
    {
        (50, 0, 0), (0, 1, 0), (75, 0, 0), (0, 0, 1),
        (100, 0, 0), (0, 1, 0), (150, 1, 1)
    };

    public int DailyRewardDays => DailyRewards.Length;
    public int DailyRewardIndex => gameSave.dailyRewardCount % DailyRewardDays;
    public bool CanClaimDailyReward => DateTime.UtcNow.Date.Ticks > gameSave.dailyRewardUtcDay;

    public string GetDailyRewardLabel(int index)
    {
        var reward = DailyRewards[index];
        if (reward.Sort > 0 && reward.Vip > 0) return $"{reward.Coins} coins + Sort + VIP Slot";
        if (reward.Sort > 0) return "+1 Sort";
        if (reward.Vip > 0) return "+1 VIP Slot";
        return $"{reward.Coins} coins";
    }

    public bool TryClaimDailyReward()
    {
        long today = DateTime.UtcNow.Date.Ticks;
        if (!isLoaded || today <= gameSave.dailyRewardUtcDay) return false;

        var reward = DailyRewards[DailyRewardIndex];
        gameSave.int_Coins = (int)Math.Min(int.MaxValue, (long)Coin + reward.Coins);
        gameSave.int_SortCount = (int)Math.Min(int.MaxValue, (long)SortCount + reward.Sort);
        gameSave.int_VipSlotCount = (int)Math.Min(int.MaxValue, (long)VipSlotCount + reward.Vip);
        gameSave.dailyRewardUtcDay = today;
        // Keep the count bounded while distinguishing existing saves that predate daily rewards.
        gameSave.dailyRewardCount = DailyRewardIndex + 1;
        SaveGame();
        return true;
    }

    // --------- Volume (Âm thanh) ---------
    public float SoundVolume => gameSave?.soundVolume ?? 1f;
    public float MusicVolume => gameSave?.musicVolume ?? 0f;
    public float VibrateAmount => gameSave?.vibrateAmount ?? 0f;

    public void SetSoundVolume(float v)
    {
        gameSave.soundVolume = Mathf.Clamp01(v);
        SaveGame();
    }
    public void SetMusicVolume(float v)
    {
        gameSave.musicVolume = Mathf.Clamp01(v);
        SaveGame();
    }
    
    public void UpdateVibrateAmount(float amount) {
        gameSave.vibrateAmount = amount;
        SaveGame();
    }

    // --------- Abilities & Unlock Roadmap ---------
    public const int UNLOCK_SHUFFLE_LEVEL = 4;
    public const int UNLOCK_SORT_LEVEL = 8;
    public const int UNLOCK_VIPSLOT_LEVEL = 10;
    public const int INITIAL_UNLOCK_BOOSTER_GIFT = 2;

    public int CurrentDisplayLevel => Level + 1;

    public int GetBoosterUnlockLevel(BoosterType type)
    {
        switch (type)
        {
            case BoosterType.Shuffle: return UNLOCK_SHUFFLE_LEVEL;
            case BoosterType.Sort: return UNLOCK_SORT_LEVEL;
            case BoosterType.VipSlot: return UNLOCK_VIPSLOT_LEVEL;
            default: return 1;
        }
    }

    public bool IsBoosterUnlocked(BoosterType type)
    {
        if (gameSave == null) return false;
        bool savedFlag = type switch
        {
            BoosterType.Shuffle => gameSave.isShuffleUnlocked,
            BoosterType.Sort => gameSave.isSortUnlocked,
            BoosterType.VipSlot => gameSave.isVipSlotUnlocked,
            _ => false
        };
        return savedFlag || CurrentDisplayLevel >= GetBoosterUnlockLevel(type);
    }

    public bool IsBoosterTutorialDone(BoosterType type)
    {
        if (gameSave == null) return true;
        return type switch
        {
            BoosterType.Shuffle => gameSave.isShuffleTutorialDone,
            BoosterType.Sort => gameSave.isSortTutorialDone,
            BoosterType.VipSlot => gameSave.isVipSlotTutorialDone,
            _ => true
        };
    }

    public void SetBoosterTutorialDone(BoosterType type)
    {
        if (gameSave == null) return;
        switch (type)
        {
            case BoosterType.Shuffle: gameSave.isShuffleTutorialDone = true; break;
            case BoosterType.Sort: gameSave.isSortTutorialDone = true; break;
            case BoosterType.VipSlot: gameSave.isVipSlotTutorialDone = true; break;
        }
        SaveGame();
    }

    public List<BoosterType> CheckAndGrantNewBoosterUnlocks()
    {
        var newlyUnlocked = new List<BoosterType>();
        if (gameSave == null) return newlyUnlocked;

        int displayLevel = CurrentDisplayLevel;
        bool changed = false;

        if (displayLevel >= UNLOCK_SHUFFLE_LEVEL && !gameSave.isShuffleUnlocked)
        {
            gameSave.isShuffleUnlocked = true;
            gameSave.int_ShuffleCount += INITIAL_UNLOCK_BOOSTER_GIFT;
            newlyUnlocked.Add(BoosterType.Shuffle);
            changed = true;
        }

        if (displayLevel >= UNLOCK_SORT_LEVEL && !gameSave.isSortUnlocked)
        {
            gameSave.isSortUnlocked = true;
            gameSave.int_SortCount += INITIAL_UNLOCK_BOOSTER_GIFT;
            newlyUnlocked.Add(BoosterType.Sort);
            changed = true;
        }

        if (displayLevel >= UNLOCK_VIPSLOT_LEVEL && !gameSave.isVipSlotUnlocked)
        {
            gameSave.isVipSlotUnlocked = true;
            gameSave.int_VipSlotCount += INITIAL_UNLOCK_BOOSTER_GIFT;
            newlyUnlocked.Add(BoosterType.VipSlot);
            changed = true;
        }

        if (changed)
            SaveGame();

        return newlyUnlocked;
    }

    public int ShuffleCount   => gameSave?.int_ShuffleCount   ?? 0;
    public int SortCount      => gameSave?.int_SortCount      ?? 0;
    public int VipSlotCount   => gameSave?.int_VipSlotCount   ?? 0;
    public void AddShuffle(int delta)
    {
        long sum = (long)gameSave.int_ShuffleCount + delta;
        gameSave.int_ShuffleCount = (int)Mathf.Max(0, sum);
        SaveGame();
    }
    public void MinusShuffle()
    {
        long sum = (long)gameSave.int_ShuffleCount - 1;
        gameSave.int_ShuffleCount = (int)Mathf.Max(0, sum);
        SaveGame();
    }

    public void AddSort(int delta)
    {
        long sum = (long)gameSave.int_SortCount + delta;
        gameSave.int_SortCount = (int)Mathf.Max(0, sum);
        SaveGame();
    }
    public void MinusSort()
    {
        long sum = (long)gameSave.int_SortCount - 1;
        gameSave.int_SortCount = (int)Mathf.Max(0, sum);
        SaveGame();
    }
    public void AddVipSlot(int delta)
    {
        long sum = (long)gameSave.int_VipSlotCount + delta;
        gameSave.int_VipSlotCount = (int)Mathf.Max(0, sum);
        SaveGame();
    }
    public void MinusVipSlot()
    {
        long sum = (long)gameSave.int_VipSlotCount - 1;
        gameSave.int_VipSlotCount = (int)Mathf.Max(0, sum);
        SaveGame();
    }
}
