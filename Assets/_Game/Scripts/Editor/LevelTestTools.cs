#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Công cụ hỗ trợ nhảy màn & reset save nhanh trong Unity Editor để test Booster và Tutorial.
/// </summary>
public static class LevelTestTools
{
    private const string MenuRoot = "Bus Frenzy/Test/";

    [MenuItem(MenuRoot + "Next Level %#RIGHT", false, 10)]
    public static void NextLevel()
    {
        if (!EnsurePlayMode()) return;
        GameController.Instance.NextLevel();
    }

    [MenuItem(MenuRoot + "Previous Level %#LEFT", false, 11)]
    public static void PreviousLevel()
    {
        if (!EnsurePlayMode()) return;
        int prevDisplay = Mathf.Max(1, DataManager.Ins.CurrentDisplayLevel - 1);
        GameController.Instance.JumpToDisplayLevel(prevDisplay);
    }

    [MenuItem(MenuRoot + "Jump To Level 1", false, 30)]
    public static void JumpLevel1() => JumpTo(1);

    [MenuItem(MenuRoot + "Jump To Level 4 (Unlock Shuffle)", false, 31)]
    public static void JumpLevel4() => JumpTo(DataManager.UNLOCK_SHUFFLE_LEVEL);

    [MenuItem(MenuRoot + "Jump To Level 8 (Unlock Sort)", false, 32)]
    public static void JumpLevel8() => JumpTo(DataManager.UNLOCK_SORT_LEVEL);

    [MenuItem(MenuRoot + "Jump To Level 10 (Unlock VIP Slot)", false, 33)]
    public static void JumpLevel10() => JumpTo(DataManager.UNLOCK_VIPSLOT_LEVEL);

    [MenuItem(MenuRoot + "Reset Save & Tutorial (Level 1)", false, 50)]
    public static void ResetSaveAndReload()
    {
        PlayerPrefs.DeleteKey("GameSave");
        PlayerPrefs.Save();

        if (Application.isPlaying && DataManager.Ins != null)
        {
            DataManager.Ins.isLoaded = false;
            DataManager.Ins.LoadData();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        Debug.Log("[LevelTestTools] Đã reset GameSave và trạng thái Tutorial về Level 1.");
    }

    private static void JumpTo(int displayLevel)
    {
        if (!EnsurePlayMode()) return;
        GameController.Instance.JumpToDisplayLevel(displayLevel);
    }

    private static bool EnsurePlayMode()
    {
        if (!Application.isPlaying || GameController.Instance == null || DataManager.Ins == null)
        {
            Debug.LogWarning("[LevelTestTools] Hãy bật Play Mode trong scene Gameplay trước khi chuyển Level.");
            return false;
        }
        return true;
    }
}
#endif
