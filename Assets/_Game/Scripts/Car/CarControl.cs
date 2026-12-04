using UnityEngine;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CarControl : MonoBehaviour
{
    [Header("----- Base Data -----")]
    public CarInfo carInfo;

    [Header("----- Components -----")]
    public SpriteRenderer spriteRenderer_CarBody;
    public SpriteRenderer spriteRenderer_Arrow;
    [Tooltip("Các sprite con thể hiện hướng(0: Up, 1: UpLeft, 2: Down, 3: DownLeft, 4: Left, 5: Parking)")]
    public List<Sprite> listSprite_CarDirections; // các sprite con thể hiện hướng
    public SpriteColliderSync spriteColliderSync;
    public Transform trans_BusDoor;                   // điểm khách chạy tới (cửa xe)
    public List<SpriteRenderer> listSpriteRenderer_GuestsOnCar;    // danh sách khách trên xe (hiện tại chỉ dùng để ẩn hiện)
    
    [Header("----- Move Config -----")]
    public float float_MoveSpeed = 10f;
    public float float_GateRayCast = 2f;
    public LayerMask carLayer;

    [Header("----- Smoke Effect -----")]
    [SerializeField] private ParticleSystem smokeParticle;
    [SerializeField] private float smokeRearOffset = 0.55f;

    [Header("----- Boarding Bounce -----")]
    [SerializeField] private Vector3 boardBouncePunch = new Vector3(0.025f, -0.04f, 0f);
    [SerializeField] private float boardBounceDuration = 0.16f;
    [SerializeField] private int boardBounceVibrato = 4;
    [SerializeField] private float boardBounceElasticity = 0.5f;

    [Header("----- Game Feel -----")]
    [SerializeField] private float blockedShakeDuration = 0.22f;
    [SerializeField] private float blockedShakeStrength = 0.14f;
    [SerializeField] private Color blockedFlashColor = new Color(1f, 0.52f, 0.52f, 1f);
    [SerializeField] private Vector3 carFullBouncePunch = new Vector3(0.11f, 0.11f, 0f);
    [SerializeField] private float exitSpeedMultiplier = 1.35f;

    // ==== NEW: Runtime Nav to parking ====
    [Header("----- Runtime Nav -----")]
    public bool HasLeftLot;          // <== Map theo project bạn
    public int int_GuestCount;
    public Vector2 v2_EntrancePos = new  Vector2(-1000f, -1000f);
    public bool isParking;           // đang có mục tiêu?
    public bool isMoving;
    public bool isParked;
    public bool isFulled;
    public bool isBoarding;
    public bool isBlocked;
    public bool isVipCar;
    public bool isInSort;
    public bool isMystery;
    public int lockCountdown;
    public bool IsLocked => lockCountdown > 0;
    
    // === Tiện ích ===
    public int Capacity => carInfo.carSize == CarSize.Big10Slots ? 10 :
        carInfo.carSize == CarSize.Medium6Slots ? 6 : 4;
    public ParkingSpace parkingSpace_current;
    private BoundaryNode pendingBoundary;
    private Directions pendingBoundaryOutgoing;
    private bool pendingBoundaryMatchesHeading;
    private Vector2 v2_base;
    private bool isCanControl = true;
    [HideInInspector] public bool isWaitingAtGate = false;
    [HideInInspector] public Sprite sprite_GarageSign;          // biểu tượng gara hiển thị trên mini map
    private Transform _root;
    private HashSet<Collider2D> _selfCols;          // tất cả collider thuộc chiếc xe này
    private Vector3 _baseBodyScale = Vector3.one;
    private Vector3 _baseBodyLocalPos;
    private Color _baseBodyColor = Color.white;
    private Material _baseBodyMaterial;
    private Tween _boardBounceTween;
    private Tween _blockedShakeTween;
    private Tween _blockedColorTween;
    private Tween _hintScaleTween;
    private Tween _hintColorTween;
    private GameObject _mysteryBadgeObj;
    private GameObject _lockBadgeObj;
    private Text _lockCountdownText;
    private readonly List<(ParticleSystem particle, ParticleSystemRenderer renderer, Vector3 localPosition)> _smokeEffects = new();
    private bool _usePrefabSmokePositions;
    private Vector2 _smokeRearLocal;
    private float _exitReleaseTime;
    private bool _hasStartedExitMove;
    public bool IsActivelyExiting => isFulled && _hasStartedExitMove;
    private Transform BounceTarget => spriteRenderer_CarBody != null ? spriteRenderer_CarBody.transform : transform;

    // Sự kiện
    public event Action<CarControl> OnArrivedParking; // báo về ParkingLotManager
    public static event Action<ObjectColor, int> OnCarDepartedFull;
    public static void RaiseCarDepartedFull(ObjectColor color, int boarded)
        => OnCarDepartedFull?.Invoke(color, boarded);

    private void Awake()
    {
        v2_EntrancePos = new Vector2(-1000f, -1000f);
        isParking = false;
        _baseBodyScale = BounceTarget.localScale;
        _baseBodyLocalPos = BounceTarget.localPosition;
        if (spriteRenderer_CarBody != null)
        {
            _baseBodyColor = spriteRenderer_CarBody.color;
            _baseBodyMaterial = spriteRenderer_CarBody.sharedMaterial;
        }
        if (spriteRenderer_CarBody != null)
        {
            foreach (Transform child in spriteRenderer_CarBody.transform)
            {
                if ((child.name == "CarSmokeEffect" || child.name.StartsWith("CarSmokeEffect (", StringComparison.Ordinal)) &&
                    child.TryGetComponent<ParticleSystem>(out var particle))
                {
                    _smokeEffects.Add((particle, child.GetComponent<ParticleSystemRenderer>(), child.localPosition));
                    _smokeRearLocal += (Vector2)child.localPosition;
                }
            }
        }

        _usePrefabSmokePositions = _smokeEffects.Count > 0;
        if (_usePrefabSmokePositions)
            _smokeRearLocal /= _smokeEffects.Count;
        else if (smokeParticle != null)
            _smokeEffects.Add((smokeParticle, smokeParticle.GetComponent<ParticleSystemRenderer>(), Vector3.zero));
    }

    private void OnDisable()
    {
        pendingBoundary = null;
        _boardBounceTween?.Kill();
        _boardBounceTween = null;
        _blockedShakeTween?.Kill();
        _blockedShakeTween = null;
        _blockedColorTween?.Kill();
        _blockedColorTween = null;
        _hintScaleTween?.Kill();
        _hintScaleTween = null;
        _hintColorTween?.Kill();
        _hintColorTween = null;
        if (spriteRenderer_CarBody != null)
        {
            spriteRenderer_CarBody.color = _baseBodyColor;
            if (_baseBodyMaterial != null)
                spriteRenderer_CarBody.sharedMaterial = _baseBodyMaterial;
        }
        foreach (var effect in _smokeEffects)
        {
            if (effect.particle != null)
                effect.particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    public void HandleStart()
    {
        _root = transform;
        _selfCols = new HashSet<Collider2D>(_root.GetComponentsInChildren<Collider2D>(true));
        v2_EntrancePos = new Vector2(-1000f, -1000f); // khởi tạo xa khỏi map
        isParking = false;
        SetColor(carInfo.objectColor_car);
        v2_base = transform.position;
    }
    
    private void Update()
    {
        // Các callback physics chỉ chọn tường. Áp dụng một lần trước khi xe tiếp tục chạy.
        var boundary = pendingBoundary;
        pendingBoundary = null;
        if (boundary != null && CanRedirectAtBoundary())
            ApplyBoundaryRedirect(boundary, pendingBoundaryOutgoing);

        CheckBlockByRaycast();
        if (isMystery && !isBlocked && !HasLeftLot && GameController.Instance != null && GameController.Instance.isGameStarted)
            RevealMystery(animate: true);
        UpdateSmokeEffect();

        if(!isCanControl || GameController.Instance.isLose) return;
        
        if (isParked)
        {
            // Gọi boarding từng người một theo MÀU xe
            if (GameController.Instance.guestManager != null)
            {
                int capacityLeft = Capacity - int_GuestCount;
                if (capacityLeft > 0)
                {
                    // cho khách khớp màu lên từng người một
                    GameController.Instance.guestManager
                        .BoardPassengersSequentiallyByColor(this, trans_BusDoor != null ? trans_BusDoor : transform, capacityLeft, carInfo.objectColor_car, 0.25f);
                }
            }
        }
        
        if (isFulled && !_hasStartedExitMove && Time.time >= _exitReleaseTime)
        {
            var lot = GameController.Instance != null ? GameController.Instance.parkingLotManager : null;
            if (lot == null || lot.CanStartExiting(this))
                _hasStartedExitMove = true;
        }

        bool isReadyToExit = isFulled && _hasStartedExitMove;
        if (isReadyToExit)
        {
            if (isVipCar)
            {
                GameController.Instance.parkingLotManager.listParkingSpaces_All[0].gameObject.SetActive(false);
                GameController.Instance.parkingLotManager.listParkingSpaces_All[0].spriteRenderer_ParkingVip.sortingLayerName = "Guest";
                GameController.Instance.parkingLotManager.listParkingSpaces_All[0].spriteRenderer_ParkingVip.sortingOrder = 9000;
                GameController.Instance.isUseVipSlot = false;
                isVipCar = false;
            }
            transform.position = Vector2.MoveTowards(transform.position, v2_EntrancePos, float_MoveSpeed * exitSpeedMultiplier * Time.deltaTime);
        }
        
        if (((isReadyToExit && isParked) || (isMoving && !isParked && parkingSpace_current != null)) &&
            Vector2.Distance(transform.position, v2_EntrancePos) < 0.3f)
        {
            if (isParked)
            {
                if (parkingSpace_current != null)
                {
                    parkingSpace_current.isOccupied = false;
                    parkingSpace_current = null;
                }
                carInfo.directions_Car = Directions.Right;
                isMoving = true;
                isFulled = false;
            }
            else
            {
                transform.rotation = Quaternion.Euler(0, 0, 0);
                spriteRenderer_CarBody.sprite = listSprite_CarDirections[5]; // sprite parking
                spriteColliderSync.ApplyCurrentSpriteShape();
                isMoving = false;
                isParking = true;
            }
        }

        // Nếu có điểm đích → kiểm tra đã tới chưa
        if (isParking)
        {
            Park();
        }
        
        if (!isMoving) return;
        // Giữ khoảng cách an toàn trên làn thoát Directions.Right để không bao giờ đè lên xe phía trước
        if (isParked && carInfo.directions_Car == Directions.Right)
        {
            var lot = GameController.Instance != null ? GameController.Instance.parkingLotManager : null;
            if (lot != null && lot.IsBlockedOnExitLane(this))
                return;
        }
        // Luôn đảm bảo hình xoay khớp hướng enum (hướng sẽ đổi khi đụng BoundaryNode)
        SetupVisuals();

        // Di chuyển thẳng theo hướng
        switch (carInfo.directions_Car)
        {
            case Directions.Up:
                transform.Translate(Vector2.up * Time.deltaTime * float_MoveSpeed, Space.World);
                break;

            case Directions.UpLeft:
                transform.Translate(new Vector2(-1f, 1f).normalized * Time.deltaTime * float_MoveSpeed, Space.World);
                break;

            case Directions.UpRight:
                transform.Translate(new Vector2(1f, 1f).normalized * Time.deltaTime * float_MoveSpeed, Space.World);
                break;

            case Directions.Right:
            {
                float rightSpeed = isParked ? float_MoveSpeed * exitSpeedMultiplier : float_MoveSpeed;
                transform.Translate(Vector2.right * Time.deltaTime * rightSpeed, Space.World);
                break;
            }

            case Directions.Down:
                transform.Translate(Vector2.down * Time.deltaTime * float_MoveSpeed, Space.World);
                break;

            case Directions.Left:
                transform.Translate(Vector2.left * Time.deltaTime * float_MoveSpeed, Space.World);
                break;

            case Directions.DownLeft:
                transform.Translate(new Vector2(-1f, -1f).normalized * Time.deltaTime * float_MoveSpeed, Space.World);
                break;

            case Directions.DownRight:
                transform.Translate(new Vector2(1f, -1f).normalized * Time.deltaTime * float_MoveSpeed, Space.World);
                break;
        }
    }

    private void LateUpdate()
    {
        spriteColliderSync.HandleLateUpdate();
        KeepVariantBadgesUpright();
    }

    private void KeepVariantBadgesUpright()
    {
        if (_mysteryBadgeObj != null && _mysteryBadgeObj.activeSelf)
            _mysteryBadgeObj.transform.rotation = Quaternion.identity;
        if (_lockBadgeObj != null && _lockBadgeObj.activeSelf)
            _lockBadgeObj.transform.rotation = Quaternion.identity;
    }
    public void SetActiveControl(bool value)
    {
        isCanControl = value;
        // nếu bạn có AI/movement riêng thì enable/disable tại đây
        // vd: navAgent.enabled = value; hoặc bật/tắt update trong Update()
    }

    public void SetWaitingAtGate(bool value)
    {
        isWaitingAtGate = value;
        // có thể bật icon mũi tên, đèn garage, v.v…
    }

    // Được gọi khi người chơi bấm vào xe đang đứng chờ
    public void OnLeaveGate()
    {
        isMoving = true;
        spriteRenderer_Arrow.gameObject.SetActive(false);
    }
    
    // Gọi hàm này để đổi màu + cập nhật sprite/material/UI liên quan
    public void SetColor(ObjectColor c)
    {
        carInfo.objectColor_car = c;
        // TODO: cập nhật sprite/material/outline... theo color c
        // ví dụ: spriteRenderer.sprite = skinByColor[c]; ...
        foreach (var carConfig in GameController.Instance.parkingLotManager.carConfig.carInfoConfigs)
        {
            if (carConfig.carColor == c && carConfig.carSize == carInfo.carSize)
            {
                listSprite_CarDirections = carConfig.listSprite_CarDirections;
                SetupVisuals();
                foreach (var guest in listSpriteRenderer_GuestsOnCar)
                {
                    guest.sprite = carConfig.sprite_GuestInCar;
                    sprite_GarageSign = carConfig.sprite_GarageSign;
                }
                return;
            }
        }
    }

    public void SetupVisuals()
    {
        if (carInfo == null) { Debug.LogWarning($"🚗 {name} chưa có CarInfo!"); return; }

        //Xoay theo hướng (chỉ dùng trục Z vì game 2D)
        switch (carInfo.directions_Car)
        {
            case Directions.Up:
            {
                transform.rotation = Quaternion.Euler(0, 0, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, 0);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[0];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
            case Directions.UpLeft:
            {
                transform.rotation = Quaternion.Euler(0, 0, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, 50f);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[1];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
            case Directions.UpRight:
            {
                transform.rotation = Quaternion.Euler(0, -180f, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, -50f);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[1];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
            case Directions.DownRight:
            {
                transform.rotation = Quaternion.Euler(0, -180f, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, -130f);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[3];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
            case Directions.DownLeft:
            {
                transform.rotation = Quaternion.Euler(0, 0, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, 130f);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[3];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
            case Directions.Right:
            {
                transform.rotation = Quaternion.Euler(0, -180f, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, -90f);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[4];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
            case Directions.Down:
            {
                transform.rotation = Quaternion.Euler(0, 0, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, 180f);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[2];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
            case Directions.Left:
            {
                transform.rotation = Quaternion.Euler(0, 0, 0);
                spriteRenderer_Arrow.transform.rotation = Quaternion.Euler(0, 0, 90f);
                if (listSprite_CarDirections.Count > 0)
                {
                    spriteRenderer_CarBody.sprite = listSprite_CarDirections[4];
                    spriteColliderSync.ApplyCurrentSpriteShape();
                }

                break;
            }
        }
    }

    private void OnMouseUpAsButton()
    {
        if (!isCanControl || GameController.Instance.isLose) return; // ✅ thêm dòng này để xe đang chờ ở cửa không nhận click "đi park"
        if (isMoving || isParking || isParked || isFulled || !GameController.Instance.isGameStarted || Time.timeScale <= 0f) return;
        var tut = GameController.Instance.uiController != null ? GameController.Instance.uiController.boosterTutorial : null;
        if (tut != null && tut.ShouldBlockCarClicks) return;
        GameController.Instance?.NotifyPlayerActivity();
        if (IsLocked && !GameController.Instance.isUseVipSlot)
        {
            PlayBlockedFeedback(playSound: true);
            if (_lockBadgeObj != null)
                _lockBadgeObj.transform.DOPunchScale(Vector3.one * 0.2f, 0.2f, 6, 0.6f).SetLink(_lockBadgeObj);
            return;
        }
        if (GameController.Instance.isUseVipSlot)
        {
            var vipSpace = GameController.Instance.parkingLotManager.listParkingSpaces_All[0];
            if (vipSpace == null || vipSpace.isOccupied) return;

            if (isMystery) RevealMystery(animate: true);
            if (IsLocked) UnlockImmediately(playEffect: true);
            tut?.NotifyVipCarSelected();

            HasLeftLot = true;
            isVipCar = true;
            // ✅ CHUẨN BỊ HÀNG KHÁCH CHO VIP (dồn đúng màu + spawn bù)
            var gm = GameController.Instance.guestManager;
            if (gm != null)
            {
                gm.PrepareLineForCar(this); // dồn đúng màu lên đầu + đủ số lượng
            }
            
            parkingSpace_current = vipSpace;
            parkingSpace_current.isOccupied = true;

            // ✅ LẤY ENTRANCE CỦA SLOT VIP cho bước rời bãi
            v2_EntrancePos = parkingSpace_current.transform.GetChild(0).position;

            spriteRenderer_Arrow.sprite = null;
            transform.rotation = Quaternion.Euler(0, 0, 0);
            spriteRenderer_CarBody.sprite = listSprite_CarDirections[5]; // sprite parking
            spriteColliderSync.ApplyCurrentSpriteShape();

            DOTween.Kill(transform);
            SoundManager.Instance?.PlayCarRun();
            transform.DOMove(parkingSpace_current.trans_anchor.position, 1f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    transform.position = parkingSpace_current.trans_anchor.position;
                    isParking = false;
                    isMoving = false;
                    isParked = true;   // ⚠️ đặt sau khi PrepareLineForCar để Update() bắt đầu boarding ngay

                    SoundManager.Instance?.PlayCarPark();
                    OnArrivedParking?.Invoke(this);
                    GameController.Instance.uiController.HideUsingVipSlotPanel();
                });
            return;
        }
        parkingSpace_current = FindNextAvailableParkingSpace();
        if(parkingSpace_current == null)
        {
            // Không có chỗ đỗ trống -> phản hồi rung + còi + thông báo
            PlayBlockedFeedback(playSound: true);
            GameController.Instance?.uiController?.ShowWarningNotification("no parking spots left");
            return;
        }
        isMoving = true;
        SetWaitingAtGate(false);
        SoundManager.Instance?.PlayCarRun();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            gameObject.SetActive(false);
            // Nếu hết khách → thắng
            if (GameController.Instance.guestManager.listGuests.Count == 0 &&
                !GameController.Instance.isWin)
            {
                GameController.Instance.OnGameWin();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isParked || GameController.Instance.isUseVipSlot || isWaitingAtGate ||
            other.gameObject == gameObject) return;

        var node = other.GetComponent<BoundaryNode>();
        if (node != null && node.rules != null && node.rules.Count > 0)
        {
            if (CanRedirectAtBoundary())
                QueueBoundaryRedirect(node);
            return;
        }

        if (pendingBoundary != null) return;
        if (isBlocked && !HasLeftLot)
        {
            bool wasMoving = isMoving;
            if (wasMoving)
                PlayBlockedFeedback(playSound: true);
            isMoving = false;
            // Cập nhật trạng thái bãi xe
            if (parkingSpace_current != null)
            {
                parkingSpace_current.isOccupied = false;
                parkingSpace_current = null;
            }
            v2_EntrancePos = new Vector2(-1000f, -1000f);
            // Hủy tween cũ nếu đang có
            DOTween.Kill(transform);

            // Di chuyển mượt về vị trí ban đầu
            transform.DOMove(v2_base, 0.2f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    spriteRenderer_Arrow.gameObject.SetActive(true);
                });
        }
    }

    private bool CanRedirectAtBoundary()
    {
        return isActiveAndEnabled && isMoving && !isParking && !isParked && !isWaitingAtGate &&
               !GameController.Instance.isUseVipSlot;
    }

    private void QueueBoundaryRedirect(BoundaryNode node)
    {
        var incoming = GetDirectionVector(carInfo.directions_Car);
        float bestAlignment = 0f;
        var outgoing = node.rules[0].outgoing;
        foreach (var rule in node.rules)
        {
            // Hai hướng chéo cũng có thể tiến vào một tường cấu hình theo trục ngang hoặc dọc.
            float alignment = Vector2.Dot(incoming, GetDirectionVector(rule.incoming));
            if (alignment <= bestAlignment) continue;
            bestAlignment = alignment;
            outgoing = rule.outgoing;
        }

        // Lần chạm đầu dùng hướng rẽ đã cấu hình kể cả khi incoming lệch.
        // Sau khi xe rời bãi, collider đổi theo sprite có thể chạm lại tường vừa rẽ khỏi.
        bool matchesHeading = bestAlignment > 0f;
        if (HasLeftLot && !matchesHeading) return;
        if (pendingBoundary != null && !PreferBoundary(node, outgoing, matchesHeading)) return;

        pendingBoundary = node;
        pendingBoundaryOutgoing = outgoing;
        pendingBoundaryMatchesHeading = matchesHeading;
    }

    private bool PreferBoundary(BoundaryNode node, Directions outgoing, bool matchesHeading)
    {
        if (matchesHeading != pendingBoundaryMatchesHeading) return matchesHeading;

        int priority = GetBoundaryPriority(node.kind);
        int pendingPriority = GetBoundaryPriority(pendingBoundary.kind);
        if (priority != pendingPriority) return priority > pendingPriority;

        float distance = (node.transform.position - transform.position).sqrMagnitude;
        float pendingDistance = (pendingBoundary.transform.position - transform.position).sqrMagnitude;
        if (distance != pendingDistance) return distance < pendingDistance;

        return (int)outgoing < (int)pendingBoundaryOutgoing;
    }

    private static int GetBoundaryPriority(BoundaryNode.NodeKind kind)
    {
        switch (kind)
        {
            case BoundaryNode.NodeKind.Entrance:
                return 2;
            case BoundaryNode.NodeKind.Corner:
            case BoundaryNode.NodeKind.LeftDown:
            case BoundaryNode.NodeKind.RightDown:
                return 1;
            default:
                return 0;
        }
    }

    private void ApplyBoundaryRedirect(BoundaryNode node, Directions outgoing)
    {
        int defaultLayer = LayerMask.NameToLayer("Default");
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = defaultLayer;
        }
        HasLeftLot = true;
        spriteRenderer_Arrow.sprite = null;
        if(node.kind == BoundaryNode.NodeKind.Entrance)
        {
            if (parkingSpace_current != null)
            {
                if (v2_EntrancePos.x < transform.position.x)
                {
                    if(Vector2.Distance(transform.position, GameController.Instance.parkingLotManager.listTrans_Points[3].position) < 1.5f)
                        transform.position = GameController.Instance.parkingLotManager.listTrans_Points[3].position;
                    else
                    {
                        transform.position = new Vector2(transform.position.x, GameController.Instance.parkingLotManager.listTrans_Points[3].position.y);
                    }
                    carInfo.directions_Car = Directions.Left;
                }
                else if (v2_EntrancePos.x > transform.position.x)
                {
                    if(Vector2.Distance(transform.position, GameController.Instance.parkingLotManager.listTrans_Points[1].position) < 1.5f)
                        transform.position = GameController.Instance.parkingLotManager.listTrans_Points[1].position;
                    else
                    {
                        transform.position = new Vector2(transform.position.x, GameController.Instance.parkingLotManager.listTrans_Points[3].position.y);
                    }
                    carInfo.directions_Car = Directions.Right;
                }
            }
            return;
        }

        if (node.kind == BoundaryNode.NodeKind.LeftDown)
        {
            if (Vector2.Distance(transform.position,
                    GameController.Instance.parkingLotManager.listTrans_Points[0].position) < 1.5f)
            {
                transform.position = GameController.Instance.parkingLotManager.listTrans_Points[0].position;
                carInfo.directions_Car = Directions.Up;
                return;
            }
            transform.position =
                new Vector2(GameController.Instance.parkingLotManager.listTrans_Points[0].position.x,
                    transform.position.y);

            if (Vector2.Distance(transform.position,
                    GameController.Instance.parkingLotManager.listTrans_Points[1].position) < 1.5f)
            {
                transform.position = GameController.Instance.parkingLotManager.listTrans_Points[1].position;
                carInfo.directions_Car = Directions.Right;
                return;
            }
        }
        else if (node.kind == BoundaryNode.NodeKind.RightDown)
        {
            if (Vector2.Distance(transform.position,
                    GameController.Instance.parkingLotManager.listTrans_Points[2].position) < 1.5f)
            {
                transform.position = GameController.Instance.parkingLotManager.listTrans_Points[2].position;
                carInfo.directions_Car = Directions.Up;
                return;
            }
            transform.position =
                new Vector2(GameController.Instance.parkingLotManager.listTrans_Points[2].position.x,
                    transform.position.y);

            if (Vector2.Distance(transform.position,
                    GameController.Instance.parkingLotManager.listTrans_Points[3].position) < 1.5f)
            {
                transform.position = GameController.Instance.parkingLotManager.listTrans_Points[3].position;
                carInfo.directions_Car = Directions.Left;
                return;
            }
        }
        else if (node.kind == BoundaryNode.NodeKind.Wall)
        {
            transform.position = new Vector2(transform.position.x, GameController.Instance.parkingLotManager.listTrans_Points[0].position.y);
        }
        carInfo.directions_Car = outgoing;
    }

    // Tìm ParkingSpace trống (theo thứ tự trái sang phải)
    private ParkingSpace FindNextAvailableParkingSpace()
    {
        // Lấy tất cả parkingSpaces từ ParkingLotManager
        var lot = GameController.Instance.parkingLotManager;
        if (lot == null)
        {
            isMoving = false;
            return null;
        }

        foreach (var space in lot.listParkingSpaces_current)
        {
            if (space != null && !space.isOccupied && !space.isLocked && !space.isVipSlot) // tùy thuộc vào logic slot của bạn
            {
                v2_EntrancePos = space.transform.GetChild(0).position;
                parkingSpace_current = space;
                parkingSpace_current.isOccupied = true; // Đánh dấu tạm thời để tránh xe khác chọn trùng
                spriteRenderer_Arrow.gameObject.SetActive(false);
                return space;
            }
        }
        return null;
    }
    
    // Di chuyển tới chỗ đỗ
    private void Park()
    {
        if (parkingSpace_current == null || parkingSpace_current.trans_anchor == null)
        {
            isParking = false;
            return;
        }

        if (Vector2.Distance(transform.position, parkingSpace_current.trans_anchor.position) < 0.1f)
        {
            // Dừng tại chỗ đỗ
            transform.position = parkingSpace_current.trans_anchor.position;
            isParking = false;
            isMoving = false;
            isParked = true;
            SoundManager.Instance?.PlayCarPark();
            OnArrivedParking?.Invoke(this);
            return;
        }
        transform.position = Vector2.MoveTowards(transform.position, parkingSpace_current.trans_anchor.position, float_MoveSpeed * Time.deltaTime);
    }

    public void OnPassengerBoarded()
    {
        PlayBoardBounce();
        listSpriteRenderer_GuestsOnCar[int_GuestCount].gameObject.SetActive(true);
        int_GuestCount++;
        if (int_GuestCount >= Capacity && !isFulled)
        {
            SoundManager.Instance?.PlayCarFull();
            PlayCarFullBounce();
            TriggerHaptic();
            Transform badgeAnchor = parkingSpace_current != null ? parkingSpace_current.trans_Canvas : null;
            GameController.Instance?.uiController?.ShowCarFullBadge(badgeAnchor);
            //isFulled = true;
            BeginExit(); // tách riêng logic rời bãi cho gọn
            foreach (var g in listSpriteRenderer_GuestsOnCar)
            {
                g.gameObject.SetActive(false);
            }
        }
        else
        {
            SoundManager.Instance?.PlayGuestEnter();
        }
    }

    private void PlayBoardBounce()
    {
        Transform target = BounceTarget;
        if (target == null) return;

        _boardBounceTween?.Kill();
        target.localScale = _baseBodyScale;
        _boardBounceTween = target
            .DOPunchScale(boardBouncePunch, boardBounceDuration, boardBounceVibrato, boardBounceElasticity)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                if (target != null) target.localScale = _baseBodyScale;
            })
            .OnKill(() =>
            {
                if (target != null) target.localScale = _baseBodyScale;
            });
    }

    private void PlayCarFullBounce()
    {
        Transform target = BounceTarget;
        if (target == null) return;

        _boardBounceTween?.Kill();
        target.localScale = _baseBodyScale;
        _boardBounceTween = target
            .DOPunchScale(carFullBouncePunch, 0.24f, 6, 0.7f)
            .SetLink(gameObject)
            .OnComplete(() => { if (target != null) target.localScale = _baseBodyScale; })
            .OnKill(() => { if (target != null) target.localScale = _baseBodyScale; });
    }

    private void PlayBlockedFeedback(bool playSound)
    {
        if (playSound)
            SoundManager.Instance?.PlayCarHit();

        TriggerHaptic();

        Transform target = BounceTarget;
        if (target != null && target != transform)
        {
            _blockedShakeTween?.Kill();
            target.localPosition = _baseBodyLocalPos;
            _blockedShakeTween = target
                .DOShakePosition(blockedShakeDuration, blockedShakeStrength, 16, 90f, false, true)
                .SetLink(gameObject)
                .OnComplete(() => { if (target != null) target.localPosition = _baseBodyLocalPos; })
                .OnKill(() => { if (target != null) target.localPosition = _baseBodyLocalPos; });
        }

        if (spriteRenderer_CarBody != null)
        {
            Color restColor = GetCurrentRestColor();
            _blockedColorTween?.Kill();
            spriteRenderer_CarBody.color = blockedFlashColor;
            _blockedColorTween = spriteRenderer_CarBody
                .DOColor(restColor, blockedShakeDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject)
                .OnKill(() => { if (spriteRenderer_CarBody != null) spriteRenderer_CarBody.color = GetCurrentRestColor(); });
        }
    }

    private Color GetCurrentRestColor()
    {
        if (isMystery || IsLocked) return Color.white;
        return _baseBodyColor;
    }

    private int GetTopOverlaySortingOrder(int extraOffset)
    {
        int bodyOrder = spriteRenderer_CarBody != null ? spriteRenderer_CarBody.sortingOrder : 1;
        int arrowOrder = spriteRenderer_Arrow != null ? spriteRenderer_Arrow.sortingOrder : bodyOrder;
        return Mathf.Max(bodyOrder, arrowOrder) + extraOffset;
    }

    public void SetMystery(Sprite badgeSprite, Material whiteMaterial = null)
    {
        if (HasLeftLot || isParked || isMoving || isFulled) return;
        isMystery = true;
        if (spriteRenderer_CarBody != null)
        {
            if (whiteMaterial != null)
                spriteRenderer_CarBody.sharedMaterial = whiteMaterial;
            spriteRenderer_CarBody.color = Color.white;
        }

        if (_mysteryBadgeObj == null && badgeSprite != null)
        {
            _mysteryBadgeObj = new GameObject("MysteryBadge", typeof(SpriteRenderer));
            _mysteryBadgeObj.transform.SetParent(transform, false);
            _mysteryBadgeObj.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            _mysteryBadgeObj.transform.localScale = Vector3.one * 0.42f;
            var sr = _mysteryBadgeObj.GetComponent<SpriteRenderer>();
            sr.sprite = badgeSprite;
            if (spriteRenderer_CarBody != null)
            {
                sr.sortingLayerID = spriteRenderer_CarBody.sortingLayerID;
                sr.sortingOrder = GetTopOverlaySortingOrder(6);
            }
        }
        if (_mysteryBadgeObj != null)
        {
            _mysteryBadgeObj.SetActive(true);
            _mysteryBadgeObj.transform.rotation = Quaternion.identity;
            _mysteryBadgeObj.transform.DOKill();
            _mysteryBadgeObj.transform.localScale = Vector3.one * 0.42f;
            _mysteryBadgeObj.transform.DOScale(Vector3.one * 0.46f, 0.75f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(_mysteryBadgeObj);
        }
    }

    public void RevealMystery(bool animate = true)
    {
        if (!isMystery) return;
        isMystery = false;
        if (spriteRenderer_CarBody != null)
        {
            _blockedColorTween?.Kill();
            if (_baseBodyMaterial != null)
                spriteRenderer_CarBody.sharedMaterial = _baseBodyMaterial;
            spriteRenderer_CarBody.color = GetCurrentRestColor();
        }
        if (_mysteryBadgeObj != null)
        {
            _mysteryBadgeObj.transform.DOKill();
            if (animate)
            {
                GameObject badge = _mysteryBadgeObj;
                badge.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack).SetLink(badge)
                    .OnComplete(() => { if (badge != null) badge.SetActive(false); });
            }
            else
            {
                _mysteryBadgeObj.SetActive(false);
            }
        }
        if (animate)
        {
            PlayCarFullBounce();
            SoundManager.Instance?.PlayConeClear();
        }
    }

    public void SetLocked(int countdown, Sprite lockSprite, Font font, Material frozenMaterial = null)
    {
        if (countdown <= 0 || HasLeftLot || isParked || isMoving || isFulled) return;
        lockCountdown = countdown;
        if (spriteRenderer_CarBody != null)
        {
            if (frozenMaterial != null)
                spriteRenderer_CarBody.sharedMaterial = frozenMaterial;
            spriteRenderer_CarBody.color = Color.white;
        }

        if (_lockBadgeObj == null && lockSprite != null)
        {
            _lockBadgeObj = new GameObject("FrozenLockBadge", typeof(SpriteRenderer));
            _lockBadgeObj.transform.SetParent(transform, false);
            _lockBadgeObj.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            _lockBadgeObj.transform.localScale = Vector3.one * 0.46f;
            var sr = _lockBadgeObj.GetComponent<SpriteRenderer>();
            sr.sprite = lockSprite;
            int topOrder = GetTopOverlaySortingOrder(7);
            if (spriteRenderer_CarBody != null)
            {
                sr.sortingLayerID = spriteRenderer_CarBody.sortingLayerID;
                sr.sortingOrder = topOrder;
            }

            var canvasGo = new GameObject("LockCanvas", typeof(RectTransform), typeof(Canvas));
            var canvasRect = (RectTransform)canvasGo.transform;
            canvasRect.SetParent(_lockBadgeObj.transform, false);
            canvasRect.localPosition = new Vector3(0f, -0.31f, 0f);
            canvasRect.localScale = Vector3.one * 0.017f;
            canvasRect.sizeDelta = new Vector2(120f, 120f);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            if (spriteRenderer_CarBody != null)
            {
                canvas.sortingLayerID = spriteRenderer_CarBody.sortingLayerID;
                canvas.sortingOrder = topOrder + 2;
            }

            var textGo = new GameObject("Count", typeof(RectTransform), typeof(Text), typeof(Outline));
            var textRect = (RectTransform)textGo.transform;
            textRect.SetParent(canvasRect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            _lockCountdownText = textGo.GetComponent<Text>();
            _lockCountdownText.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _lockCountdownText.fontStyle = FontStyle.Bold;
            _lockCountdownText.fontSize = 58;
            _lockCountdownText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _lockCountdownText.verticalOverflow = VerticalWrapMode.Overflow;
            _lockCountdownText.alignment = TextAnchor.MiddleCenter;
            _lockCountdownText.color = Color.white;
            _lockCountdownText.raycastTarget = false;
            var ol = textGo.GetComponent<Outline>();
            ol.effectColor = new Color(0.04f, 0.12f, 0.30f, 1f);
            ol.effectDistance = new Vector2(3.0f, -3.0f);
        }

        if (_lockBadgeObj != null)
        {
            _lockBadgeObj.SetActive(true);
            _lockBadgeObj.transform.rotation = Quaternion.identity;
            _lockBadgeObj.transform.DOKill();
            _lockBadgeObj.transform.localScale = Vector3.one * 0.46f;
            _lockBadgeObj.transform.DOScale(Vector3.one * 0.50f, 0.85f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(_lockBadgeObj);
        }
        if (_lockCountdownText != null)
            _lockCountdownText.text = lockCountdown.ToString();
    }

    public void DecrementLock()
    {
        if (!IsLocked) return;
        lockCountdown = Mathf.Max(0, lockCountdown - 1);
        if (lockCountdown > 0)
        {
            if (_lockCountdownText != null)
                _lockCountdownText.text = lockCountdown.ToString();
            if (_lockBadgeObj != null)
                _lockBadgeObj.transform.DOPunchScale(Vector3.one * 0.18f, 0.22f, 5, 0.6f).SetLink(_lockBadgeObj);
            return;
        }
        UnlockImmediately(playEffect: true);
    }

    public void UnlockImmediately(bool playEffect)
    {
        if (!IsLocked && (_lockBadgeObj == null || !_lockBadgeObj.activeSelf)) return;
        lockCountdown = 0;
        if (spriteRenderer_CarBody != null)
        {
            _blockedColorTween?.Kill();
            if (!isMystery && _baseBodyMaterial != null)
                spriteRenderer_CarBody.sharedMaterial = _baseBodyMaterial;
            spriteRenderer_CarBody.color = GetCurrentRestColor();
        }
        if (_lockBadgeObj != null)
        {
            _lockBadgeObj.transform.DOKill();
            if (playEffect)
            {
                GameObject badge = _lockBadgeObj;
                badge.transform.DOScale(Vector3.zero, 0.22f).SetEase(Ease.InBack).SetLink(badge)
                    .OnComplete(() => { if (badge != null) badge.SetActive(false); });
            }
            else
            {
                _lockBadgeObj.SetActive(false);
            }
        }
        if (playEffect)
        {
            PlayCarFullBounce();
            SoundManager.Instance?.PlayConeClear();
        }
    }

    public void SetHintHighlight(bool active)
    {
        _hintScaleTween?.Kill();
        _hintScaleTween = null;
        _hintColorTween?.Kill();
        _hintColorTween = null;

        Transform target = BounceTarget;
        if (target != null)
            target.localScale = _baseBodyScale;
        if (spriteRenderer_CarBody != null)
            spriteRenderer_CarBody.color = GetCurrentRestColor();

        if (!active || HasLeftLot || isMoving || isParked || isFulled || !gameObject.activeInHierarchy)
            return;

        if (target != null)
        {
            _hintScaleTween = target
                .DOScale(_baseBodyScale * 1.08f, 0.42f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }

        if (spriteRenderer_CarBody != null)
        {
            _hintColorTween = spriteRenderer_CarBody
                .DOColor(new Color(1f, 0.96f, 0.65f, 1f), 0.42f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }
    }

    private static void TriggerHaptic()
    {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        var dm = GameManager.Instance != null ? GameManager.Instance.dataManager : null;
        if (dm == null || dm.VibrateAmount > 0.01f)
            Handheld.Vibrate();
#endif
    }

// Khi đủ khách → xoay xe, set sprite, nhả chỗ, chạy về Entrance
    private void BeginExit()
    {
        // visual quay đầu (giữ logic hiện tại của bạn)
        GameController.Instance.int_SortingNumberCarInParking--;
        isInSort = false;
        transform.rotation = Quaternion.Euler(0, -180f, 0);
        if (listSprite_CarDirections.Count > 0)
        {
            spriteRenderer_CarBody.sprite = listSprite_CarDirections[3]; // DownLeft sprite bạn đang dùng khi quay đầu
            spriteColliderSync.ApplyCurrentSpriteShape();
        }
        // mở cờ rời bãi (slot sẽ được nhả khi xe tới v2_EntrancePos trong Update)
        _hasStartedExitMove = false;
        var lot = GameController.Instance != null ? GameController.Instance.parkingLotManager : null;
        _exitReleaseTime = lot != null ? lot.ReserveNextExitTime() : Time.time;
        
        // ✅ bật cờ rời bãi để Update() MoveTowards(v2_EntrancePos)
        //isFulled = true;
    }
    
    private static readonly RaycastHit2D[] _blockRaycastBuffer = new RaycastHit2D[16];
    private ContactFilter2D _blockRaycastFilter;
    private bool _blockFilterInitialized;

    private void CheckBlockByRaycast()
    {
        if (HasLeftLot || isParked || isParking || isFulled)
        {
            isBlocked = false;
            return;
        }

        // 1) Lấy hướng
        Vector2 dir = GetDirectionVector(carInfo.directions_Car);
        if (dir == Vector2.zero) { isBlocked = false; return; }

        if (!_blockFilterInitialized)
        {
            _blockRaycastFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = carLayer,
                useTriggers = Physics2D.queriesHitTriggers
            };
            _blockFilterInitialized = true;
        }

        // 2) Bắn ray 0-GC bằng ContactFilter2D + buffer dùng lại (chuẩn Unity 6)
        Vector2 origin = _root != null ? (Vector2)_root.position : (Vector2)transform.position;
        int hitCount = Physics2D.Raycast(origin, dir, _blockRaycastFilter, _blockRaycastBuffer, float_GateRayCast);

        // 3) Chọn va chạm hợp lệ gần nhất (khác “chiếc xe này”)
        RaycastHit2D bestHit = default;
        float bestDist = float.PositiveInfinity;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = _blockRaycastBuffer[i];
            if (hit.collider == null) continue;

            // ✅ Bỏ qua collider thuộc chiếc xe này
            if (_selfCols != null && _selfCols.Contains(hit.collider)) continue;

            if (hit.distance < bestDist)
            {
                bestDist = hit.distance;
                bestHit = hit;
            }
        }

        // 4) Kết luận & debug draw (chỉ chạy trong Editor để tránh tốn CPU trên Android)
        isBlocked = bestHit.collider != null;

#if UNITY_EDITOR
        Debug.DrawRay(origin, dir * float_GateRayCast, Color.red);
        if (isBlocked)
        {
            Debug.DrawLine(origin, bestHit.point, Color.green);
        }
#endif
    }


    private void UpdateSmokeEffect()
    {
        if (_smokeEffects.Count == 0) return;

        bool isLost = GameController.Instance != null && GameController.Instance.isLose;
        bool isExiting = isFulled && _hasStartedExitMove;
        bool shouldEmit = isCanControl && !isLost && (isMoving || isParking || isExiting);
        Vector2 moveDir = shouldEmit ? GetSmokeMoveDirection() : Vector2.zero;
        Vector3 exhaustDir = -(Vector3)moveDir;
        Quaternion smokePositionRotation = Quaternion.identity;
        if (_usePrefabSmokePositions && moveDir != Vector2.zero && _smokeRearLocal.sqrMagnitude > 0.0001f)
        {
            Vector2 rearLocal = spriteRenderer_CarBody.transform.InverseTransformVector(exhaustDir);
            float angle = Vector2.SignedAngle(_smokeRearLocal, rearLocal);
            smokePositionRotation = Quaternion.AngleAxis(angle, Vector3.forward);
        }

        foreach (var effect in _smokeEffects)
        {
            var particle = effect.particle;
            if (particle == null || !particle.gameObject.activeInHierarchy) continue;

            if (!shouldEmit)
            {
                if (particle.isPlaying)
                    particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                continue;
            }

            if (moveDir != Vector2.zero)
            {
                if (_usePrefabSmokePositions)
                    particle.transform.localPosition = smokePositionRotation * effect.localPosition;
                else
                    particle.transform.position = (Vector2)transform.position - moveDir * smokeRearOffset;

                particle.transform.rotation = Quaternion.LookRotation(exhaustDir, Vector3.back);
            }

            if (effect.renderer != null && spriteRenderer_CarBody != null)
            {
                effect.renderer.sortingLayerID = spriteRenderer_CarBody.sortingLayerID;
                effect.renderer.sortingOrder = spriteRenderer_CarBody.sortingOrder - 1;
            }

            if (!particle.isPlaying)
                particle.Play();
        }
    }

    private Vector2 GetSmokeMoveDirection()
    {
        if (isFulled && isParked)
        {
            Vector2 toEntrance = v2_EntrancePos - (Vector2)transform.position;
            if (toEntrance.sqrMagnitude > 0.0001f)
                return toEntrance.normalized;
        }
        else if (isParking && parkingSpace_current != null && parkingSpace_current.trans_anchor != null)
        {
            Vector2 toAnchor = (Vector2)parkingSpace_current.trans_anchor.position - (Vector2)transform.position;
            if (toAnchor.sqrMagnitude > 0.0001f)
                return toAnchor.normalized;
        }
        return GetForwardDirection();
    }

    public Vector2 GetForwardDirection() => GetDirectionVector(carInfo != null ? carInfo.directions_Car : Directions.Up);

    public bool OwnsCollider(Collider2D col)
    {
        if (col == null) return false;
        if (_selfCols != null && _selfCols.Contains(col)) return true;
        return col.transform.IsChildOf(transform);
    }

    // Helper: đổi enum -> vector hướng (8 hướng)
    private Vector2 GetDirectionVector(Directions d)
    {
        switch (d)
        {
            case Directions.Up:        return Vector2.up;
            case Directions.UpLeft:    return new Vector2(-1, 1).normalized;
            case Directions.UpRight:   return new Vector2( 1, 1).normalized;
            case Directions.Right:     return Vector2.right;
            case Directions.Down:      return Vector2.down;
            case Directions.DownRight: return new Vector2( 1,-1).normalized;
            case Directions.DownLeft:  return new Vector2(-1,-1).normalized;
            case Directions.Left:      return Vector2.left;
            default:                   return Vector2.zero;
        }
    }
}
