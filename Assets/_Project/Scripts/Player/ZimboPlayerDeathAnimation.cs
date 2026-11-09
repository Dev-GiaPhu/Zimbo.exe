
using UnityEngine;

/// <summary>
/// Chọn một trong ba kiểu Death có sẵn trên Body Animator.
/// Tắt máu: Death1. Bật máu: random Death2/Death3.
/// Tay không dùng Body có tay; trang bị dùng Body NoHands
/// cùng Death của WeaponVisualData.
/// Không có mảng Sprite gán thủ công trong Inspector.
/// </summary>
[RequireComponent(typeof(ZimboPlayerHealth))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(1800)]
public class ZimboPlayerDeathAnimation : MonoBehaviour
{
    [Header("1. Tham chiếu Player")]

    [Tooltip(
        "ZimboPlayerHealth trên Player. Để trống sẽ tự tìm. " +
        "Dùng Died/HealthChanged và IsDead.")]
    [SerializeField]
    private ZimboPlayerHealth playerHealth;

    [Tooltip(
        "ZimboPlayerMovement trên Player. " +
        "Dùng hướng nhìn cuối cùng để chọn Death_Left/Right.")]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [Tooltip(
        "Animator trên Player/Visual/Body. " +
        "Dùng Body.controller và Override Controller hiện có.")]
    [SerializeField]
    private Animator bodyAnimator;

    [Tooltip(
        "PlayerEquipmentVisual trên Player. " +
        "IsEquipped xác định Body có tay hay NoHands.")]
    [SerializeField]
    private PlayerEquipmentVisual playerEquipment;

    [Tooltip(
        "PlayerVisualAim trên Player/Visual. " +
        "Tạm dừng xoay Visual trong lúc chết.")]
    [SerializeField]
    private PlayerVisualAim playerVisualAim;

    [Header("2. Tham chiếu vũ khí")]

    [Tooltip(
        "WeaponVisualDirection trên Player/Visual/Weapon. " +
        "Chứa EquippedWeapon và dữ liệu Death đã có.")]
    [SerializeField]
    private WeaponVisualDirection weaponVisual;

    [Tooltip(
        "SpriteRenderer trên Player/Visual/Weapon. " +
        "Hiển thị animation Death của vũ khí.")]
    [SerializeField]
    private SpriteRenderer weaponRenderer;

    [Header("3. Cấu hình Death")]

    [Tooltip(
        "TẮT: chỉ Death1. BẬT: ngẫu nhiên Death2 hoặc Death3. " +
        "Mặc định TẮT. Settings sau này có thể gọi " +
        "SetBloodEffectsEnabled(bool).")]
    [SerializeField]
    private bool showBloodEffects = false;

    [Tooltip(
        "Tốc độ Death. 1 = bình thường; " +
        "0.5 = chậm một nửa. Không ảnh hưởng Idle/Run.")]
    [Min(0.05f)]
    [SerializeField]
    private float deathPlaybackSpeed = 1f;

    [Tooltip(
        "Bật để đưa vũ khí về tư thế bên trái/phải khi Death. " +
        "Dùng vị trí tùy chỉnh trong WeaponData nếu có. " +
        "Tắt để giữ nguyên tư thế tại thời điểm chết.")]
    [SerializeField]
    private bool alignWeaponToDeathSide = true;

    [Tooltip(
        "Offset vị trí vũ khí khi Death. " +
        "Chỉnh để khớp với Body NoHands. " +
        "Không thay đổi vị trí vũ khí khi sống.")]
    [SerializeField]
    private Vector3 deathWeaponPositionOffset = Vector3.zero;

    [Tooltip(
        "In tên Death1/2/3, hướng và trạng thái " +
        "trang bị trong Console để kiểm tra.")]
    [SerializeField]
    private bool logDeath = false;

    public bool BloodEffectsEnabled => showBloodEffects;
    public int CurrentDeathVariant { get; private set; }
    public bool IsPlayingDeath => deathActive;

    private bool subscribed;
    private bool deathActive;
    private bool armedDeath;
    private bool leftDeath;

    private bool oldVisualAimEnabled;
    private bool oldWeaponVisualEnabled;
    private bool oldWeaponRendererEnabled;
    private bool oldMuzzleActive;

    private int activeDeathHash;
    private int previousBodyStateHash;

    private float previousBodyStateTime;
    private float previousBodySpeed;

    private AnimatorUpdateMode previousBodyUpdateMode;

    private WeaponAnimation currentWeaponDeath;
    private Sprite oldWeaponSprite;

    private Vector3 oldWeaponLocalPosition;
    private Quaternion oldWeaponLocalRotation;

    private int oldWeaponSortingLayer;
    private int oldWeaponSortingOrder;

#if UNITY_EDITOR
    // Chỉ dùng một lần khi test.
    private int editorForcedNextVariant;
#endif

    private void Awake()
    {
        FindReferences();
    }

    private void OnEnable()
    {
        FindReferences();

        if (playerHealth && !subscribed)
        {
            playerHealth.Died += OnDied;
            playerHealth.HealthChanged += OnHealthChanged;
            subscribed = true;
        }
    }

    private void Start()
    {
        // Cho hệ trang bị khởi tạo trước khi
        // xử lý trạng thái chết đã lưu.
        SynchronizeLifeState();
    }

    private void Update()
    {
        // Hỗ trợ cả trường hợp Save/Load
        // khôi phục trạng thái chết mà không gọi Died.
        SynchronizeLifeState();
    }

    /// <summary>
    /// API để kết nối UI Settings sau này.
    /// Chỉ áp dụng từ lượt chết tiếp theo.
    /// </summary>
    public void SetBloodEffectsEnabled(bool enabled)
    {
        showBloodEffects = enabled;
    }

    private void FindReferences()
    {
        if (!playerHealth)
            playerHealth = GetComponent<ZimboPlayerHealth>();

        if (!playerMovement)
            playerMovement = GetComponent<ZimboPlayerMovement>();

        if (!playerEquipment)
            playerEquipment = GetComponent<PlayerEquipmentVisual>();

        Transform visual = transform.Find("Visual");
        Transform body = transform.Find("Visual/Body");
        Transform weapon = transform.Find("Visual/Weapon");

        if (!bodyAnimator && body)
            bodyAnimator = body.GetComponent<Animator>();

        if (!playerVisualAim && visual)
            playerVisualAim = visual.GetComponent<PlayerVisualAim>();

        if (!weaponVisual && weapon)
            weaponVisual =
                weapon.GetComponent<WeaponVisualDirection>();

        if (!weaponRenderer && weapon)
            weaponRenderer =
                weapon.GetComponent<SpriteRenderer>();
    }

    private void OnDied()
    {
        SynchronizeLifeState();
    }

    private void OnHealthChanged(float current, float maximum)
    {
        SynchronizeLifeState();
    }

    private void SynchronizeLifeState()
    {
        if (!playerHealth || !playerHealth.IsInitialized)
            return;

        if (playerHealth.IsDead)
        {
            if (!deathActive)
                BeginDeath();
        }
        else if (deathActive)
        {
            RestoreLivingVisuals();
        }
    }

    private bool IsFacingLeft()
    {
        if (!playerMovement)
            return false;

        if (playerMovement.FacingDirection == "Left")
            return true;

        if (playerMovement.FacingDirection == "Right")
            return false;

        // Asset Death chỉ có trái và phải.
        return playerMovement.AimDirectionWorldXZ.x < 0f;
    }

    private int ChooseDeathVariant()
    {
        if (!showBloodEffects)
        {
#if UNITY_EDITOR
            editorForcedNextVariant = 0;
#endif
            return 1;
        }

#if UNITY_EDITOR
        if (editorForcedNextVariant == 2 ||
            editorForcedNextVariant == 3)
        {
            int forced = editorForcedNextVariant;
            editorForcedNextVariant = 0;
            return forced;
        }
#endif

        // Cận trên 4 không được tính:
        // kết quả luôn là 2 hoặc 3.
        return Random.Range(2, 4);
    }

    private static string GetStateName(
        int variant,
        bool armed,
        bool left)
    {
        // Giữ tên state Death1 của bản trước.
        string prefix = variant == 1
            ? "Death"
            : "Death" + variant;

        return prefix +
               (armed ? "_Armed_" : "_Unarmed_") +
               (left ? "Left" : "Right");
    }

    private static bool ValidWeaponDeath(
        WeaponAnimation animation)
    {
        if (animation == null ||
            animation.frames == null ||
            animation.frames.Length == 0)
        {
            return false;
        }

        foreach (Sprite frame in animation.frames)
        {
            if (!frame)
                return false;
        }

        return true;
    }

    private void BeginDeath()
    {
        FindReferences();

        if (!bodyAnimator ||
            !bodyAnimator.isActiveAndEnabled ||
            !bodyAnimator.runtimeAnimatorController ||
            bodyAnimator.layerCount == 0)
        {
            Debug.LogError(
                "[Zimbo Death] Thiếu Body Animator hợp lệ " +
                "tại Player/Visual/Body.",
                this
            );
            return;
        }

        int variant = ChooseDeathVariant();
        bool left = IsFacingLeft();

        bool equipped =
            playerEquipment &&
            playerEquipment.IsEquipped &&
            weaponVisual &&
            weaponRenderer &&
            weaponVisual.gameObject.activeInHierarchy &&
            weaponVisual.EquippedWeapon &&
            weaponVisual.EquippedWeapon.visualData;

        WeaponAnimation weaponAnimation = null;

        if (equipped)
        {
            string side = left ? "Left" : "Right";

            WeaponDirectionVisual sideData =
                weaponVisual.EquippedWeapon.visualData
                    .GetDirection(side);

            weaponAnimation = sideData != null
                ? sideData.GetAnimation(
                    WeaponAnimationType.Death)
                : null;

            if (!ValidWeaponDeath(weaponAnimation))
            {
                Debug.LogWarning(
                    "[Zimbo Death] Weapon thiếu Death frames " +
                    side + ". Dùng Body có tay.",
                    this
                );

                equipped = false;
                weaponAnimation = null;
            }
        }

        string stateName =
            GetStateName(variant, equipped, left);

        int deathHash = Animator.StringToHash(
            bodyAnimator.GetLayerName(0) + "." + stateName
        );

        if (!bodyAnimator.HasState(0, deathHash))
        {
            Debug.LogError(
                "[Zimbo Death] Thiếu Animator State " +
                stateName +
                ". Chạy Tools > Zimbo > Player > " +
                "Generate Death Animations.",
                this
            );
            return;
        }

        AnimatorStateInfo previous =
            bodyAnimator.GetCurrentAnimatorStateInfo(0);

        previousBodyStateHash = previous.fullPathHash;
        previousBodyStateTime =
            Mathf.Repeat(previous.normalizedTime, 1f);

        previousBodySpeed = bodyAnimator.speed;
        previousBodyUpdateMode = bodyAnimator.updateMode;

        oldVisualAimEnabled =
            playerVisualAim && playerVisualAim.enabled;

        oldWeaponVisualEnabled =
            weaponVisual && weaponVisual.enabled;

        oldWeaponRendererEnabled =
            weaponRenderer && weaponRenderer.enabled;

        oldMuzzleActive =
            weaponVisual &&
            weaponVisual.MuzzlePoint &&
            weaponVisual.MuzzlePoint.gameObject.activeSelf;

        if (weaponVisual)
        {
            oldWeaponLocalPosition =
                weaponVisual.transform.localPosition;

            oldWeaponLocalRotation =
                weaponVisual.transform.localRotation;
        }

        if (weaponRenderer)
        {
            oldWeaponSprite = weaponRenderer.sprite;
            oldWeaponSortingLayer =
                weaponRenderer.sortingLayerID;
            oldWeaponSortingOrder =
                weaponRenderer.sortingOrder;
        }

        CurrentDeathVariant = variant;
        activeDeathHash = deathHash;
        leftDeath = left;
        armedDeath = equipped;
        currentWeaponDeath = weaponAnimation;
        deathActive = true;

        if (playerVisualAim)
            playerVisualAim.enabled = false;

        // WeaponVisualDirection bình thường ghi đè
        // Sprite trong LateUpdate. Tạm ngưng khi chết.
        if (weaponVisual)
            weaponVisual.enabled = false;

        // EndPoseEditing có thể bật Movement.
        // HP=0 thì Player vẫn phải dừng.
        if (playerMovement && playerHealth.IsDead)
            playerMovement.enabled = false;

        if (weaponVisual && weaponVisual.MuzzlePoint)
        {
            weaponVisual.MuzzlePoint
                .gameObject.SetActive(false);
        }

        if (weaponRenderer)
        {
            weaponRenderer.enabled = armedDeath;

            if (armedDeath)
            {
                if (alignWeaponToDeathSide)
                    PositionWeaponForDeath();

                SpriteRenderer bodyRenderer =
                    bodyAnimator.GetComponent<SpriteRenderer>();

                if (bodyRenderer)
                {
                    weaponRenderer.sortingLayerID =
                        bodyRenderer.sortingLayerID;

                    weaponRenderer.sortingOrder =
                        bodyRenderer.sortingOrder + 1;
                }

                weaponRenderer.sprite =
                    currentWeaponDeath.frames[0];
            }
        }

        bodyAnimator.updateMode =
            AnimatorUpdateMode.UnscaledTime;

        bodyAnimator.speed =
            Mathf.Max(0.01f, deathPlaybackSpeed);

        bodyAnimator.Play(activeDeathHash, 0, 0f);

        if (logDeath)
        {
            Debug.Log(
                "[Zimbo Death] " + stateName +
                "; variant=" + variant +
                "; Weapon=" +
                (armedDeath
                    ? weaponVisual.EquippedWeapon.name
                    : "không"),
                this
            );
        }
    }

    private void PositionWeaponForDeath()
    {
        WeaponData data = weaponVisual
            ? weaponVisual.EquippedWeapon
            : null;

        if (!data)
            return;

        string side = leftDeath ? "Left" : "Right";

        Vector3 defaultPos = leftDeath
            ? new Vector3(-0.3f, 0.4f, -0.3f)
            : new Vector3(0.3f, 0.4f, -0.3f);

        Vector3 pos = data.useCustomWeaponPositions
            ? data.GetWeaponPosition(side)
            : defaultPos;

        float rotationX = data.useCustomWeaponRotationX
            ? data.GetWeaponRotationX(side)
            : 75f;

        weaponVisual.transform.localPosition =
            pos + deathWeaponPositionOffset;

        weaponVisual.transform.localRotation =
            Quaternion.Euler(rotationX, 0f, 0f);
    }

    private void LateUpdate()
    {
        if (!deathActive ||
            !playerHealth ||
            !playerHealth.IsDead)
        {
            return;
        }

        if (weaponVisual && weaponVisual.enabled)
        {
            // Không để hệ trang bị ghi đè Death.
            weaponVisual.enabled = false;

            if (playerMovement)
                playerMovement.enabled = false;
        }

        if (!bodyAnimator ||
            !bodyAnimator.isActiveAndEnabled)
        {
            return;
        }

        AnimatorStateInfo state =
            bodyAnimator.GetCurrentAnimatorStateInfo(0);

        if (state.fullPathHash != activeDeathHash &&
            bodyAnimator.HasState(0, activeDeathHash))
        {
            bodyAnimator.Play(
                activeDeathHash,
                0,
                0f
            );

            state =
                bodyAnimator.GetCurrentAnimatorStateInfo(0);
        }

        if (!armedDeath ||
            !weaponRenderer ||
            !ValidWeaponDeath(currentWeaponDeath))
        {
            return;
        }

        // Body Death2/3 có 7 frame,
        // Weapon Death hiện có 6 frame.
        // Đồng bộ theo tiến độ animation.
        float progress =
            state.fullPathHash == activeDeathHash
                ? Mathf.Clamp01(state.normalizedTime)
                : 0f;

        int index = Mathf.Min(
            currentWeaponDeath.frames.Length - 1,
            Mathf.FloorToInt(
                progress *
                currentWeaponDeath.frames.Length
            )
        );

        weaponRenderer.enabled = true;

        weaponRenderer.sprite =
            currentWeaponDeath.frames[index];
    }

    private void RestoreLivingVisuals()
    {
        deathActive = false;
        activeDeathHash = 0;
        armedDeath = false;
        currentWeaponDeath = null;
        CurrentDeathVariant = 0;

        if (bodyAnimator)
        {
            bodyAnimator.speed = previousBodySpeed;

            bodyAnimator.updateMode =
                previousBodyUpdateMode;

            // Khôi phục state cũ để tương thích
            // cache animation của PlayerMovement.
            if (bodyAnimator.isActiveAndEnabled &&
                bodyAnimator.layerCount > 0)
            {
                if (previousBodyStateHash != 0 &&
                    bodyAnimator.HasState(
                        0, previousBodyStateHash))
                {
                    bodyAnimator.Play(
                        previousBodyStateHash,
                        0,
                        previousBodyStateTime
                    );
                }
                else
                {
                    int idle = Animator.StringToHash(
                        bodyAnimator.GetLayerName(0) +
                        ".Idle_Down"
                    );

                    if (bodyAnimator.HasState(0, idle))
                        bodyAnimator.Play(idle, 0, 0f);
                }
            }
        }

        if (weaponVisual)
        {
            weaponVisual.transform.localPosition =
                oldWeaponLocalPosition;

            weaponVisual.transform.localRotation =
                oldWeaponLocalRotation;

            if (weaponVisual.MuzzlePoint)
            {
                weaponVisual.MuzzlePoint.gameObject
                    .SetActive(oldMuzzleActive);
            }

            weaponVisual.enabled =
                oldWeaponVisualEnabled;
        }

        if (weaponRenderer)
        {
            weaponRenderer.enabled =
                oldWeaponRendererEnabled;

            weaponRenderer.sprite = oldWeaponSprite;

            weaponRenderer.sortingLayerID =
                oldWeaponSortingLayer;

            weaponRenderer.sortingOrder =
                oldWeaponSortingOrder;
        }

        if (playerVisualAim)
            playerVisualAim.enabled = oldVisualAimEnabled;
    }

    private void OnDisable()
    {
        if (subscribed && playerHealth)
        {
            playerHealth.Died -= OnDied;

            playerHealth.HealthChanged -=
                OnHealthChanged;
        }

        subscribed = false;

        if (deathActive)
            RestoreLivingVisuals();
    }

    private void OnValidate()
    {
        deathPlaybackSpeed =
            Mathf.Max(0.05f, deathPlaybackSpeed);
    }

#if UNITY_EDITOR
    [ContextMenu(
        "Test/Death - Ep Death2 cho lan chet tiep"
    )]
    private void TestForceNextDeath2()
    {
        editorForcedNextVariant = 2;

        Debug.Log(
            "[Zimbo Death] Lần chết tiếp theo dùng Death2 " +
            "nếu bật Show Blood Effects.",
            this
        );
    }

    [ContextMenu(
        "Test/Death - Ep Death3 cho lan chet tiep"
    )]
    private void TestForceNextDeath3()
    {
        editorForcedNextVariant = 3;

        Debug.Log(
            "[Zimbo Death] Lần chết tiếp theo dùng Death3 " +
            "nếu bật Show Blood Effects.",
            this
        );
    }
#endif
}
