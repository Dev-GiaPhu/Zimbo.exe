
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using TMPro;

/// <summary>
/// HUD thanh máu Online sử dụng Slider.
///
/// Script được gắn vào Canvas trong Scene.
/// Không gắn lên Network Player Prefab.
///
/// Mỗi Client tự tìm Player do mình sở hữu,
/// sau đó hiển thị HP của Player đó.
///
/// Không xử lý damage hoặc thay đổi HP gameplay.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineHealthHUD : MonoBehaviour
{
    [Header("1. Thanh HP")]

    [Tooltip(
        "Slider thanh máu đang sử dụng trong Canvas. " +
        "Script tự đặt Min Value = 0, " +
        "Max Value = MaxHP và Value = CurrentHP. " +
        "Ví dụ Player có 75/100 HP thì Slider " +
        "hiển thị 75 trên thang 0-100. " +
        "Nên tắt Interactable trong Inspector " +
        "để người chơi không kéo chỉnh HP."
    )]
    [SerializeField]
    private Slider healthSlider;

    [Tooltip(
        "TextMeshPro hiển thị HP hiện tại / HP tối đa. " +
        "Ví dụ: 75 / 100. " +
        "Có thể để trống nếu Slider không cần " +
        "hiển thị số HP."
    )]
    [SerializeField]
    private TMP_Text healthText;

    [Header("2. Kết nối Player")]

    [Tooltip(
        "Khoảng thời gian giữa hai lần tìm Player " +
        "khi chưa tìm thấy Player do Client sở hữu. " +
        "Đơn vị giây thực. Mặc định 0.25 giây. " +
        "Giảm giá trị giúp nhận diện nhanh hơn " +
        "nhưng tăng tần suất tìm trong Scene. " +
        "Sau khi kết nối, không tiếp tục quét " +
        "cho đến khi Player bị Despawn hoặc ngắt kết nối."
    )]
    [SerializeField]
    private float searchInterval = 0.25f;

    // HP của Player do Client hiện tại sở hữu.
    private ZimboOnlinePlayerHealth boundHealth;

    private float nextSearchTime;

    private void OnEnable()
    {
        nextSearchTime = 0f;
        UnbindPlayer();
    }

    private void Update()
    {
        // Phát hiện Player đã disconnect,
        // despawn hoặc không còn thuộc Client này.
        if (boundHealth != null &&
            !IsValidLocalPlayer(boundHealth))
        {
            UnbindPlayer();
        }

        if (boundHealth != null)
            return;

        // Dedicated Server không có HUD Client.
        NetworkManager manager =
            NetworkManager.Singleton;

        if (manager == null || !manager.IsClient)
            return;

        if (Time.unscaledTime < nextSearchTime)
            return;

        nextSearchTime =
            Time.unscaledTime +
            Mathf.Max(0.05f, searchInterval);

        FindLocalPlayer();
    }

    /// <summary>
    /// Tìm Player đã được NGO Spawn và có
    /// OwnerClientId thuộc Client hiện tại.
    /// </summary>
    private void FindLocalPlayer()
    {
        ZimboOnlinePlayerHealth[] players =
            FindObjectsByType<ZimboOnlinePlayerHealth>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

        foreach (ZimboOnlinePlayerHealth player in players)
        {
            if (!IsValidLocalPlayer(player))
                continue;

            BindPlayer(player);
            return;
        }
    }

    private static bool IsValidLocalPlayer(
        ZimboOnlinePlayerHealth player)
    {
        return player != null &&
               player.isActiveAndEnabled &&
               player.IsSpawned &&
               player.IsClient &&
               player.IsOwner;
    }

    /// <summary>
    /// Kết nối HUD với HP của Player sở hữu.
    /// Không dùng HP của các Player khác.
    /// </summary>
    private void BindPlayer(
        ZimboOnlinePlayerHealth player)
    {
        if (boundHealth == player)
            return;

        UnbindPlayer();

        boundHealth = player;

        boundHealth.HealthChanged +=
            OnHealthChanged;

        // Khi mới kết nối, cập nhật HP ngay
        // mà không cần đợi lần nhận damage.
        UpdateHealthDisplay(
            boundHealth.CurrentHealth,
            boundHealth.MaxHealth
        );
    }

    /// <summary>
    /// Được gọi khi NetworkVariable HP trên
    /// Player đã cập nhật từ Server.
    /// </summary>
    private void OnHealthChanged(
        float current,
        float maximum)
    {
        UpdateHealthDisplay(
            current,
            maximum
        );
    }

    /// <summary>
    /// Cập nhật Slider theo số HP thực.
    ///
    /// Không gọi sự kiện OnValueChanged của Slider,
    /// vì đây là cập nhật hiển thị, không phải
    /// thao tác do người chơi nhập.
    /// </summary>
    private void UpdateHealthDisplay(
        float current,
        float maximum)
    {
        float safeMaximum =
            Mathf.Max(1f, maximum);

        float safeCurrent =
            Mathf.Clamp(
                current,
                0f,
                safeMaximum
            );

        if (healthSlider)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = safeMaximum;

            healthSlider.SetValueWithoutNotify(
                safeCurrent
            );
        }

        if (healthText)
        {
            healthText.text =
                Mathf.CeilToInt(safeCurrent) +
                " / " +
                Mathf.CeilToInt(safeMaximum);
        }
    }

    /// <summary>
    /// Hủy liên kết khi Player rời World
    /// hoặc khi HUD bị vô hiệu hóa.
    ///
    /// Tránh giữ event của Player đã bị Destroy.
    /// </summary>
    private void UnbindPlayer()
    {
        if (boundHealth != null)
        {
            boundHealth.HealthChanged -=
                OnHealthChanged;
        }

        boundHealth = null;

        // Chưa có Player hợp lệ thì không
        // hiển thị HP giả của người khác.
        if (healthSlider)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 100f;
            healthSlider.SetValueWithoutNotify(0f);
        }

        if (healthText)
        {
            healthText.text = "-- / --";
        }
    }

    private void OnDisable()
    {
        UnbindPlayer();
    }
}
