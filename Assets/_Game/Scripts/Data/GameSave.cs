using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GameSave
{
    [Header("-----------Game Data-----------")]
    public bool isFirstLaunch; // Dùng để kiểm tra lần đầu mở game
    public string playerName;
    public bool isNew;
    public int int_Coins;
    public int level;
    public int best;
    public float soundVolume;
    public float musicVolume;
    public float vibrateAmount;

    [Header("-----------Quantity Abilities data-----------")] 
    public int int_ShuffleCount;
    public int int_SortCount;
    public int int_VipSlotCount;

    [Header("-----------Booster Unlock data-----------")]
    public bool isShuffleUnlocked;
    public bool isSortUnlocked;
    public bool isVipSlotUnlocked;

    [Header("-----------Booster Tutorial data-----------")]
    public bool isShuffleTutorialDone;
    public bool isSortTutorialDone;
    public bool isVipSlotTutorialDone;

    [Header("-----------Home data-----------")]
    public int profileAvatar;
    public int profileFrame;
    public int dailyRewardCount;
    public long dailyRewardUtcDay;

    public GameSave() {
        isFirstLaunch = true;
        playerName = "You";
        isNew = true;
        int_Coins = 0;
        level = 0;
        best = 1;
        soundVolume = 1;
        musicVolume = 1;
        int_ShuffleCount = 0;
        int_SortCount = 0;
        int_VipSlotCount = 0;
        isShuffleUnlocked = false;
        isSortUnlocked = false;
        isVipSlotUnlocked = false;
        isShuffleTutorialDone = false;
        isSortTutorialDone = false;
        isVipSlotTutorialDone = false;
    }
}