using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class ParkingLotManager : MonoBehaviour
{
    [Header("---- Board Grid ----")]
    public int int_BoardWidth = 9;
    public int int_BoardHeight = 7;

    [Header("---- References ----")]
    public CarConfig carConfig;
    public Transform trans_ParkingSpacesParent;
    public List<CarControl> listCarControl_CarInParkingLot = new();
    public List<ParkingSpace> listParkingSpaces_All = new();
    public List<ParkingSpace> listParkingSpaces_current = new();
    public Transform trans_ParkingEntrance;
    [Tooltip("0: LeftDown, 1: LeftUp, 2: RightDown, 3: RightUp")]
    public List<Transform> listTrans_Points;

    //private int[,] occupancy;
    private Dictionary<CarControl, Vector2Int> carHeadCells = new();

    [Header("---- Exit Queue ----")]
    [SerializeField] private float exitInterval = 0.25f;
    [SerializeField] private float exitMergeLeftClearance = 3.2f;
    [SerializeField] private float exitMergeRightClearance = 2.6f;
    [SerializeField] private float exitLaneFollowDistance = 2.6f;
    private float _nextAllowedExitTime = 0f;

    [Header("---- Special Car Variants ----")]
    public Sprite mysteryBadgeSprite;
    public Material mysteryCarMaterial;
    public Sprite frozenLockBadgeSprite;
    public Material frozenCarMaterial;
    public Font variantBadgeFont;
    [SerializeField] private int mysteryUnlockLevel = 4;
    [SerializeField] private int lockedUnlockLevel = 6;

    // ==== NEW: Lưu slot mục tiêu của từng xe ====
    private readonly Dictionary<CarControl, ParkingSpace> activeTargets = new();
    
    public IEnumerator HandleStart()
    {
        _nextAllowedExitTime = 0f;
        //InitializeBoard();
        RegisterCars();
        LoadParkingSpaces();
        yield return null;
    }

    public float ReserveNextExitTime()
    {
        float releaseTime = Mathf.Max(Time.time, _nextAllowedExitTime);
        _nextAllowedExitTime = releaseTime + Mathf.Max(0f, exitInterval);
        return releaseTime;
    }

    /// <summary>
    /// Kiểm tra cửa v2_EntrancePos của xe có thông thoáng để bắt đầu rời ô đỗ không
    /// (tránh xe từ ô bên trái chạy ngang qua đè lên xe ô bên phải vừa đi ra).
    /// </summary>
    public bool CanStartExiting(CarControl car)
    {
        if (car == null) return true;
        Vector2 entrance = car.v2_EntrancePos;

        foreach (var other in listCarControl_CarInParkingLot)
        {
            if (other == null || other == car || !other.gameObject.activeInHierarchy)
                continue;

            bool otherLeaving = other.isParked && (other.isMoving || other.IsActivelyExiting);
            if (!otherLeaving) continue;

            Vector2 otherPos = other.transform.position;
            if (Mathf.Abs(otherPos.y - entrance.y) > 1.8f)
                continue;

            float dx = otherPos.x - entrance.x;
            // Nếu xe khác đang ở sát bên trái (sắp chạy ngang qua) hoặc ngay trước cửa bên phải
            if (dx > -exitMergeLeftClearance && dx < exitMergeRightClearance)
                return false;
        }
        return true;
    }

    /// <summary>
    /// Kiểm tra trên làn thoát Directions.Right có xe nào ngay phía trước cần giữ khoảng cách không.
    /// </summary>
    public bool IsBlockedOnExitLane(CarControl car)
    {
        if (car == null) return false;
        Vector2 myPos = car.transform.position;

        foreach (var other in listCarControl_CarInParkingLot)
        {
            if (other == null || other == car || !other.gameObject.activeInHierarchy)
                continue;

            bool otherOnExitLane = other.isParked && (other.isMoving || other.IsActivelyExiting);
            if (!otherOnExitLane) continue;

            Vector2 otherPos = other.transform.position;
            if (Mathf.Abs(otherPos.y - myPos.y) > 1.2f)
                continue;

            float dx = otherPos.x - myPos.x;
            if (dx > 0.01f && dx < exitLaneFollowDistance)
                return true;
        }
        return false;
    }

    void LoadParkingSpaces()
    {
        listParkingSpaces_All.Clear();
        listParkingSpaces_current.Clear();
        listParkingSpaces_All = trans_ParkingSpacesParent.GetComponentsInChildren<ParkingSpace>(true).ToList();
        for(int i = 1; i < 5; i++) // Bỏ qua VIP slot ở index 0
        {
            listParkingSpaces_current.Add(listParkingSpaces_All[i]);
        }
        foreach (var pk in listParkingSpaces_current)
        {
            pk.obj_Locked.SetActive(false);
            pk.obj_Unlocked.SetActive(true);
            pk.isOccupied = false;
            pk.isLocked = false;
        }
    }

    // void InitializeBoard()
    // {
    //     occupancy = new int[int_BoardWidth, int_BoardHeight];
    //     for (int x = 0; x < int_BoardWidth; x++)
    //         for (int y = 0; y < int_BoardHeight; y++)
    //             occupancy[x, y] = -1;
    // }

    void RegisterCars()
    {
        for (int i = 0; i < listCarControl_CarInParkingLot.Count; i++)
        {
            var car = listCarControl_CarInParkingLot[i];
            car.HandleStart();
            // Subscribe sự kiện tới đích
            car.OnArrivedParking += HandleArrivedParking;
        }
    }

    // --------------------------------------------------------------
    private void HandleArrivedParking(CarControl car)
    {
        // Xe đã chạm tới đúng vị trí slot (snap ở CarControl)
        if (activeTargets.TryGetValue(car, out var slot))
        {
            slot.Occupy();                  // Đánh dấu slot đã nhận xe
            activeTargets.Remove(car);
        }
    }
    
    /// <summary>
    /// Shuffle màu trong từng nhóm kích cỡ, chỉ cho các xe chưa rời bãi.
    /// Ưu tiên đưa màu của khách đang ở đầu hàng ra xe có thể đi được và không bị cone/xe khác chặn.
    /// Trả về số xe thực sự bị đổi màu.
    /// </summary>
    public int ShuffleColorsSmart()
    {
        // Lấy các xe còn trong bãi và chưa di chuyển/đỗ
        var activeCars = listCarControl_CarInParkingLot
            .Where(c => c != null && !c.HasLeftLot && !c.isWaitingAtGate &&
                        !c.isMoving && !c.isParking && !c.isParked && !c.isFulled &&
                        c.gameObject.activeInHierarchy)
            .ToList();
        if (activeCars.Count <= 1)
            return 0;

        ObjectColor? frontGuestColor = GetFrontGuestColor();
        int changedCount = 0;

        // Nhóm theo kích cỡ để bảo toàn tổng sức chứa theo màu
        var groups = activeCars
            .GroupBy(c => c.carInfo.carSize)
            .ToList();

        foreach (var group in groups)
        {
            var cars = group.ToList();
            if (cars.Count <= 1) continue;

            var originalColors = cars.Select(c => c.carInfo.objectColor_car).ToList();
            bool hasMultipleColors = originalColors.Distinct().Count() > 1;

            var movableIndices = new List<int>();
            for (int i = 0; i < cars.Count; i++)
            {
                if (!cars[i].IsLocked && IsCarClearToExit(cars[i]))
                    movableIndices.Add(i);
            }

            List<ObjectColor> colors = null;
            const int maxAttempts = 5;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                colors = new List<ObjectColor>(originalColors);
                FisherYatesShuffle(colors);

                if (frontGuestColor.HasValue && movableIndices.Count > 0)
                {
                    EnsureColorOnMovableCar(colors, movableIndices, frontGuestColor.Value);
                }

                if (!hasMultipleColors || HasAnyColorChanged(originalColors, colors))
                    break;
            }

            // Gán lại – đếm số xe thật sự đổi màu để thống kê
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i].carInfo.objectColor_car != colors[i])
                {
                    cars[i].SetColor(colors[i]);
                    changedCount++;
                }
            }
        }

        return changedCount;
    }

    private static ObjectColor? GetFrontGuestColor()
    {
        var gm = GameController.Instance != null ? GameController.Instance.guestManager : null;
        if (gm != null && gm.listGuests != null && gm.listGuests.Count > 0 && gm.listGuests[0] != null)
            return gm.listGuests[0].objectColor;
        return null;
    }

    private static void EnsureColorOnMovableCar(List<ObjectColor> colors, List<int> movableIndices, ObjectColor targetColor)
    {
        foreach (int idx in movableIndices)
        {
            if (colors[idx] == targetColor)
                return;
        }

        var movableSet = new HashSet<int>(movableIndices);
        for (int j = 0; j < colors.Count; j++)
        {
            if (movableSet.Contains(j) || colors[j] != targetColor)
                continue;

            int targetIdx = movableIndices[Random.Range(0, movableIndices.Count)];
            (colors[targetIdx], colors[j]) = (colors[j], colors[targetIdx]);
            return;
        }
    }

    private static bool HasAnyColorChanged(List<ObjectColor> original, List<ObjectColor> shuffled)
    {
        for (int i = 0; i < original.Count; i++)
        {
            if (original[i] != shuffled[i])
                return true;
        }
        return false;
    }

    private sealed class RaycastHitDistanceComparer : IComparer<RaycastHit2D>
    {
        public int Compare(RaycastHit2D a, RaycastHit2D b) => a.distance.CompareTo(b.distance);
    }

    private static readonly RaycastHit2D[] _clearExitHitsBuffer = new RaycastHit2D[32];
    private static readonly RaycastHitDistanceComparer _hitDistanceComparer = new RaycastHitDistanceComparer();

    private static bool IsCarClearToExit(CarControl car)
    {
        if (car == null || car.isBlocked)
            return false;

        Vector2 dir = car.GetForwardDirection();
        if (dir == Vector2.zero)
            return false;

        Vector2 origin = car.transform.position;
        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = false,
            useTriggers = Physics2D.queriesHitTriggers
        };
        int hitCount = Physics2D.Raycast(origin, dir, filter, _clearExitHitsBuffer, 30f);
        if (hitCount <= 0)
            return true;

        Array.Sort(_clearExitHitsBuffer, 0, hitCount, _hitDistanceComparer);

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = _clearExitHitsBuffer[i];
            if (hit.collider == null || car.OwnsCollider(hit.collider))
                continue;

            if (hit.collider.GetComponentInParent<BoundaryNode>() != null)
                return true;

            var cone = hit.collider.GetComponentInParent<ConeBlocker>();
            if (cone != null && cone.gameObject.activeInHierarchy && hit.collider.enabled)
                return false;

            var otherCar = hit.collider.GetComponentInParent<CarControl>();
            if (otherCar != null && otherCar != car && !otherCar.HasLeftLot && otherCar.gameObject.activeInHierarchy)
                return false;
        }

        return true;
    }

    // Fisher–Yates chuẩn
    private static void FisherYatesShuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public void SetupSpecialCarVariants(int displayLevel)
    {
        if (listCarControl_CarInParkingLot == null || listCarControl_CarInParkingLot.Count < 4)
            return;

        var candidates = new List<CarControl>();
        var blockedCandidates = new List<CarControl>();
        var clearCandidates = new List<CarControl>();

        foreach (var car in listCarControl_CarInParkingLot)
        {
            if (car == null || car.HasLeftLot || car.isWaitingAtGate || !car.gameObject.activeInHierarchy)
                continue;
            candidates.Add(car);
            if (IsCarClearToExit(car))
                clearCandidates.Add(car);
            else
                blockedCandidates.Add(car);
        }

        // Deterministic per-level pick so layouts feel authored and fair
        var rng = new System.Random(displayLevel * 73856093 ^ candidates.Count * 19349663);

        // 1) Mystery Bus (?): Level 4+, only on blocked cars so revealing them is a surprise
        if (displayLevel >= mysteryUnlockLevel && blockedCandidates.Count > 0)
        {
            int mysteryTarget = displayLevel >= 8 ? Mathf.Min(2, blockedCandidates.Count) : 1;
            for (int i = 0; i < mysteryTarget; i++)
            {
                int pick = rng.Next(blockedCandidates.Count);
                var chosen = blockedCandidates[pick];
                blockedCandidates.RemoveAt(pick);
                chosen.SetMystery(mysteryBadgeSprite, mysteryCarMaterial);
            }
        }

        // 2) Locked / Frozen Car (countdown 2..3): Level 6+, always keep >= 2 clear unlocked cars to guarantee solvability
        if (displayLevel >= lockedUnlockLevel && candidates.Count >= 5)
        {
            int lockablePoolCount = blockedCandidates.Count + Mathf.Max(0, clearCandidates.Count - 2);
            int lockTarget = displayLevel >= 10 ? Mathf.Min(2, lockablePoolCount) : Mathf.Min(1, lockablePoolCount);
            int countdown = displayLevel >= 9 ? 3 : 2;

            var lockPool = new List<CarControl>(blockedCandidates);
            if (clearCandidates.Count > 2)
            {
                for (int i = 2; i < clearCandidates.Count; i++)
                    lockPool.Add(clearCandidates[i]);
            }

            for (int i = 0; i < lockTarget && lockPool.Count > 0; i++)
            {
                int pick = rng.Next(lockPool.Count);
                var chosen = lockPool[pick];
                lockPool.RemoveAt(pick);
                if (!chosen.isMystery)
                    chosen.SetLocked(countdown, frozenLockBadgeSprite, variantBadgeFont, frozenCarMaterial);
            }
        }
    }

    public void NotifyCarDepartedForLocks()
    {
        if (listCarControl_CarInParkingLot == null) return;
        foreach (var car in listCarControl_CarInParkingLot)
        {
            if (car != null && car.IsLocked && !car.HasLeftLot && car.gameObject.activeInHierarchy)
                car.DecrementLock();
        }
    }

    public bool HasAnyFreeParkingSpace()
    {
        if (listParkingSpaces_current == null) return false;
        foreach (var space in listParkingSpaces_current)
        {
            if (space != null && !space.isLocked && !space.isOccupied)
                return true;
        }
        return false;
    }

    public CarControl FindBestHintCar()
    {
        if (!HasAnyFreeParkingSpace() || listCarControl_CarInParkingLot == null)
            return null;

        ObjectColor? frontGuestColor = GetFrontGuestColor();
        CarControl fallbackClear = null;

        foreach (var car in listCarControl_CarInParkingLot)
        {
            if (car == null || !car.gameObject.activeInHierarchy) continue;
            if (car.HasLeftLot || car.isWaitingAtGate || car.isMoving || car.isParking || car.isParked || car.isFulled)
                continue;
            if (car.IsLocked || !IsCarClearToExit(car))
                continue;

            if (frontGuestColor.HasValue && !car.isMystery && car.carInfo.objectColor_car == frontGuestColor.Value)
                return car;

            if (fallbackClear == null)
                fallbackClear = car;
        }

        return fallbackClear;
    }

    private void OnDrawGizmosSelected()
    {
        //listCarControl_CarInParkingLot = new List<CarControl>(FindObjectsOfType<CarControl>());
    }
}
