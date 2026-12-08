using UnityEngine;

/// <summary>
/// Phát tín hiệu tiếng súng, Bat và bước chân để hệ thống thính giác Zimbo tiếp nhận.
/// Script đặt trên GameObject gốc Player, cùng nơi có ZimboPlayerMovement.
/// Không thay đổi logic bắn, nạp đạn, di chuyển hoặc phát âm thanh thật của Player.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1400)]
public class ZimboPlayerNoiseEmitter : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "WeaponVisualDirection quản lý animation tấn công và thời điểm bắt đầu đòn hợp lệ.\n" +
        "Để trống sẽ tự tìm trong các GameObject con, kể cả object đang tắt.\n" +
        "Script dùng CurrentAttackEndTime để nhận biết animation tấn công mới, không dựa vào nút chuột."
    )]
    [SerializeField] private WeaponVisualDirection weaponVisual;

    [Tooltip(
        "ZimboPlayerMovement trên Player. Dùng để ngừng phát tín hiệu khi bộ điều khiển Player bị tắt.\n" +
        "Để trống sẽ tự tìm trên GameObject đang gắn script này."
    )]
    [SerializeField] private ZimboPlayerMovement playerMovement;

    [Tooltip(
        "CharacterController trên Player, dùng để lấy vận tốc di chuyển thực tế theo mặt phẳng XZ.\n" +
        "Để trống sẽ tự tìm trên GameObject đang gắn script này."
    )]
    [SerializeField] private CharacterController playerController;

    [Header("2. Bán kính tiếng súng — Q430")]

    [Tooltip(
        "Bán kính Zimbo có thể nghe MỖI PHÁT Pistol, tính bằng đơn vị World.\n" +
        "Mặc định thử nghiệm: 12. Tăng để nhiều Zimbo ở xa nghe được; giảm để tiếng súng kín đáo hơn.\n" +
        "0 = Pistol không phát tín hiệu thính giác. Tường không chặn âm theo Q431."
    )]
    [Min(0f)]
    [SerializeField] private float pistolNoiseRadius = 12f;

    [Tooltip(
        "Bán kính Zimbo có thể nghe MỖI PHÁT Rifle/AK, tính bằng đơn vị World.\n" +
        "Mặc định thử nghiệm: 18. Đây là bán kính độc lập với Pistol và Shotgun.\n" +
        "0 = Rifle/AK không phát tín hiệu thính giác. Tường không chặn âm theo Q431."
    )]
    [Min(0f)]
    [SerializeField] private float rifleNoiseRadius = 18f;

    [Tooltip(
        "Bán kính Zimbo có thể nghe MỖI LẦN BÓP CÒ Shotgun, tính bằng đơn vị World.\n" +
        "Mặc định thử nghiệm: 20. Một lần bắn chỉ phát một tín hiệu, không nhân theo số pellet.\n" +
        "0 = Shotgun không phát tín hiệu thính giác. Tường không chặn âm theo Q431."
    )]
    [Min(0f)]
    [SerializeField] private float shotgunNoiseRadius = 20f;

    [Header("3. Tiếng cận chiến và bước chân — Q419/Q430")]

    [Tooltip(
        "Bán kính Zimbo có thể nghe một lần tấn công Bat/cận chiến đã được chấp nhận, tính bằng đơn vị World.\n" +
        "Mặc định thử nghiệm: 5. Chỉ phát khi animation Attack thực sự bắt đầu.\n" +
        "0 = Bat/cận chiến không phát tín hiệu thính giác."
    )]
    [Min(0f)]
    [SerializeField] private float meleeNoiseRadius = 5f;

    [Tooltip(
        "Bật/tắt tín hiệu tiếng bước chân khi Player đang di chuyển trên mặt đất.\n" +
        "Tắt chỉ vô hiệu hóa tiếng bước chân; tiếng súng và Bat vẫn hoạt động."
    )]
    [SerializeField] private bool enableFootstepNoise = true;

    [Tooltip(
        "Bán kính Zimbo có thể nghe mỗi tín hiệu bước chân, tính bằng đơn vị World.\n" +
        "Mặc định thử nghiệm: 3. Nên nhỏ hơn tiếng súng; 0 = không tạo tín hiệu bước chân."
    )]
    [Min(0f)]
    [SerializeField] private float footstepNoiseRadius = 3f;

    [Tooltip(
        "Khoảng thời gian giữa hai tín hiệu bước chân liên tiếp khi Player di chuyển, tính bằng giây.\n" +
        "Ví dụ 0.55 = tối đa một tín hiệu sau mỗi 0.55 giây. Giảm để bước chân dày hơn; tăng để thưa hơn."
    )]
    [Min(0.05f)]
    [SerializeField] private float footstepInterval = 0.55f;

    [Tooltip(
        "Vận tốc ngang XZ tối thiểu để tính là đang bước, đơn vị World/giây.\n" +
        "Tăng để bỏ qua di chuyển rất chậm/rung nhẹ; giảm để nhận cả chuyển động chậm."
    )]
    [Min(0f)]
    [SerializeField] private float footstepMinSpeed = 0.2f;

    [Header("4. Kiểm tra")]

    [Tooltip(
        "Bật log khi Player phát tín hiệu tiếng động logic cho AI.\n" +
        "Không phát âm thanh thật. Có thể tạo nhiều log khi bắn liên tục hoặc di chuyển; nên tắt khi chơi bình thường."
    )]
    [SerializeField] private bool logNoiseEvents = false;

    // WeaponVisualDirection đặt CurrentAttackEndTime khi TryPlayAttackAnimation thành công.
    // Giá trị được đặt lại về 0 khi animation bị reset; so sánh thay đổi thay vì so với Time.time
    // để không bỏ lỡ phát bắn ở FPS thấp hoặc khi frame bị khựng.
    private float lastAttackEndTime;
    private float nextFootstepTime;

    private void Awake()
    {
        if (!weaponVisual)
            weaponVisual = GetComponentInChildren<WeaponVisualDirection>(true);

        if (!playerMovement)
            playerMovement = GetComponent<ZimboPlayerMovement>();

        if (!playerController)
            playerController = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        lastAttackEndTime = weaponVisual
            ? weaponVisual.CurrentAttackEndTime
            : 0f;

        nextFootstepTime = Time.time;
    }

    private Vector3 lastOnlinePosition;
    private bool hasOnlinePosition;

    private void LateUpdate()
    {
        // Online: chỉ Server mô phỏng Zimbo. Tiếng súng do ZimboOnlineWeaponCombat
        // báo (EmitWeaponNoise); bước chân tính theo quãng di chuyển thực của Player
        // (bản sao trên Server không có CharacterController hoạt động).
        Unity.Netcode.NetworkManager network = Unity.Netcode.NetworkManager.Singleton;

        if (network && network.IsListening)
        {
            if (network.IsServer)
                UpdateFootstepNoiseOnline();

            return;
        }

        if (!playerMovement || !playerMovement.isActiveAndEnabled)
            return;

        UpdateWeaponNoise();
        UpdateFootstepNoise();
    }

    /// <summary>
    /// Nhận biết đòn tấn công mới từ thời điểm kết thúc animation mà WeaponVisualDirection công bố.
    /// Không dựa vào input chuột nên đòn bị cooldown/reload từ chối sẽ không tạo tiếng.
    /// </summary>
    private void UpdateWeaponNoise()
    {
        if (!weaponVisual ||
            !weaponVisual.isActiveAndEnabled ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            return;
        }

        float currentAttackEndTime = weaponVisual.CurrentAttackEndTime;
        bool attackStarted =
            weaponVisual.IsShootAnimationPlaying &&
            currentAttackEndTime > 0f &&
            !Mathf.Approximately(currentAttackEndTime, lastAttackEndTime);

        // Luôn cập nhật mốc, kể cả khi animation bị reset về 0 khi đổi trang bị.
        lastAttackEndTime = currentAttackEndTime;

        if (!attackStarted)
            return;

        WeaponData weapon = weaponVisual.EquippedWeapon;
        if (!weapon)
            return;

        float radius = GetWeaponNoiseRadius(weapon.weaponType);
        Vector3 origin = weapon.IsMelee
            ? transform.position
            : weaponVisual.MuzzleWorldPosition;

        Emit(
            origin,
            radius,
            weapon.IsMelee ? ZimboNoiseKind.Melee : ZimboNoiseKind.Gunshot
        );
    }

    /// <summary>
    /// Phát tín hiệu định kỳ theo vận tốc ngang thực tế của CharacterController.
    /// Đây chỉ là tín hiệu AI; không tạo AudioSource hoặc âm thanh cho người chơi.
    /// </summary>
    private void UpdateFootstepNoise()
    {
        if (!enableFootstepNoise ||
            footstepNoiseRadius <= 0f ||
            !playerController ||
            !playerController.enabled ||
            !playerController.isGrounded)
        {
            return;
        }

        Vector3 horizontalVelocity = playerController.velocity;
        horizontalVelocity.y = 0f;

        float horizontalSpeedSqr = horizontalVelocity.sqrMagnitude;

        // Ngay cả khi ngưỡng được đặt bằng 0, đứng yên vẫn không tạo bước chân.
        if (horizontalSpeedSqr <= 0.0001f ||
            horizontalSpeedSqr < footstepMinSpeed * footstepMinSpeed)
        {
            return;
        }

        if (Time.time < nextFootstepTime)
            return;

        nextFootstepTime = Time.time + Mathf.Max(0.05f, footstepInterval);
        Emit(transform.position, footstepNoiseRadius, ZimboNoiseKind.Footstep);
    }

    private void UpdateFootstepNoiseOnline()
    {
        Vector3 position = transform.position;

        if (!hasOnlinePosition)
        {
            lastOnlinePosition = position;
            hasOnlinePosition = true;
            return;
        }

        if (!enableFootstepNoise || footstepNoiseRadius <= 0f || Time.time < nextFootstepTime)
            return;

        float interval = Mathf.Max(0.05f, footstepInterval);
        Vector3 moved = position - lastOnlinePosition;
        moved.y = 0f;
        lastOnlinePosition = position;
        nextFootstepTime = Time.time + interval;

        if (moved.magnitude / interval < Mathf.Max(0.05f, footstepMinSpeed))
            return;

        Emit(position, footstepNoiseRadius, ZimboNoiseKind.Footstep);
    }

    /// <summary>Server Online: báo tiếng súng / đòn cận chiến cho Zimbo nghe.</summary>
    public void EmitWeaponNoise(WeaponType type, Vector3 origin)
    {
        Emit(origin, GetWeaponNoiseRadius(type), type == WeaponType.Melee ? ZimboNoiseKind.Melee : ZimboNoiseKind.Gunshot);
    }

    /// <summary>Trả về bán kính riêng của từng loại vũ khí đã có trong WeaponData.</summary>
    private float GetWeaponNoiseRadius(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Pistol:
                return pistolNoiseRadius;

            case WeaponType.Rifle:
                return rifleNoiseRadius;

            case WeaponType.Shotgun:
                return shotgunNoiseRadius;

            case WeaponType.Melee:
                return meleeNoiseRadius;

            default:
                return 0f;
        }
    }

    /// <summary>Gửi tín hiệu đến các Zimbo đang hoạt động; không kiểm tra vật cản.</summary>
    private void Emit(Vector3 position, float radius, ZimboNoiseKind kind)
    {
        if (radius <= 0f)
            return;

        ZimboWorldNoiseSignals.EmitNoise(position, radius, kind, transform);

        if (logNoiseEvents)
        {
            Debug.Log(
                "[Zimbo Noise] " + kind + " | radius=" + radius,
                this
            );
        }
    }

    private void OnValidate()
    {
        pistolNoiseRadius = Mathf.Max(0f, pistolNoiseRadius);
        rifleNoiseRadius = Mathf.Max(0f, rifleNoiseRadius);
        shotgunNoiseRadius = Mathf.Max(0f, shotgunNoiseRadius);
        meleeNoiseRadius = Mathf.Max(0f, meleeNoiseRadius);
        footstepNoiseRadius = Mathf.Max(0f, footstepNoiseRadius);
        footstepInterval = Mathf.Max(0.05f, footstepInterval);
        footstepMinSpeed = Mathf.Max(0f, footstepMinSpeed);
    }
}