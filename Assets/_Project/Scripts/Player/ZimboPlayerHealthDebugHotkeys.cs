
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Phím test Player HP trong Unity Editor khi Game View đang được focus.
/// Chỉ chạy trong Editor, không kích hoạt cheat trong bản Build.
/// Sử dụng hệ HP thật, không sửa các trường HP qua SerializedObject.
/// </summary>
[RequireComponent(typeof(ZimboPlayerHealth))]
[DisallowMultipleComponent]
public class ZimboPlayerHealthDebugHotkeys : MonoBehaviour
{
    [Header("1. Bật/tắt chế độ test")]

    [Tooltip("Chỉ khi BẬT mới nhận các phím test trong Play Mode. Mặc định tắt; bản Build tự vô hiệu hóa toàn bộ phím test.")]
    [SerializeField] private bool enableDebugHotkeys = false;

    [Tooltip("ZimboPlayerHealth trên Player. Để trống sẽ tự lấy component cùng GameObject.")]
    [SerializeField] private ZimboPlayerHealth playerHealth;

    [Header("2. Phím test (tránh F6/F7 đang dùng cho vũ khí)")]

    [Tooltip("Phím gây damage thử. Mặc định F8. Có thể đổi trong Inspector nếu trùng phím chức năng khác.")]
    [SerializeField] private Key damageKey = Key.F8;

    [Tooltip("Phím hồi HP thử. Mặc định F9, sử dụng chức năng Heal/Bandage đã có của ZimboPlayerHealth.")]
    [SerializeField] private Key healKey = Key.F9;

    [Tooltip("Phím Reset Health thử. Mặc định F10, gọi lệnh Reset Health For Editor có sẵn.")]
    [SerializeField] private Key resetKey = Key.F10;

    [Tooltip("Phím đưa HP về 0 ngay để test Death. Mặc định F11, chỉ tác động trong Play Mode của Editor.")]
    [SerializeField] private Key instantDeathKey = Key.F11;

    [Header("3. Thông số test")]

    [Tooltip("Damage thật gây khi nhấn phím test damage. Mặc định 25 HP; sẽ kích hoạt HUD và Death như nhận damage gameplay.")]
    [Min(0.01f)] [SerializeField] private float damageAmount = 25f;

    [Tooltip("Lượng HP yêu cầu hồi khi nhấn phím test heal. Mặc định 25 HP. Ưu tiên lệnh test hồi/Bandage có sẵn trên Health; nếu không có, thử API Heal(float).")]
    [Min(0.01f)] [SerializeField] private float healAmount = 25f;

    [Tooltip("Bật để ghi kết quả test và thông báo thiếu phương thức Health trong Unity Console.")]
    [SerializeField] private bool logDebugActions = true;

    private void Awake()
    {
        if (!playerHealth)
            playerHealth = GetComponent<ZimboPlayerHealth>();
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (!enableDebugHotkeys || !Application.isPlaying)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (!playerHealth)
            playerHealth = GetComponent<ZimboPlayerHealth>();
        if (!playerHealth || !playerHealth.IsInitialized)
            return;

        // Một lần nhấn chỉ thực hiện một lệnh để tránh
        // Reset và Damage xảy ra cùng một frame.
        if (IsKeyPressed(keyboard, damageKey))
            TestDamage();
        else if (IsKeyPressed(keyboard, healKey))
            TestHeal();
        else if (IsKeyPressed(keyboard, resetKey))
            TestReset();
        else if (IsKeyPressed(keyboard, instantDeathKey))
            TestInstantDeath();
#endif
    }

#if UNITY_EDITOR
    private static bool IsKeyPressed(Keyboard keyboard, Key key)
    {
        return key != Key.None && keyboard[key].wasPressedThisFrame;
    }

    private void TestDamage()
    {
        if (playerHealth.IsDead)
        {
            Report("Player đang chết. Dùng phím Reset trước.");
            return;
        }

        playerHealth.TakeDamage(
            Mathf.Max(0.01f, damageAmount),
            "HP_Debug_Damage_" + Guid.NewGuid().ToString("N"));
        Report("F8 / Damage: HP=" + playerHealth.CurrentHealth);
    }

    private void TestHeal()
    {
        if (playerHealth.IsDead)
        {
            Report("Player đang chết. Dùng phím Reset trước.");
            return;
        }

        // Ưu tiên gọi ContextMenu test Bandage/Heal sẵn có
        // để không tự bịa cơ chế hồi phục của dự án.
        if (Mathf.Approximately(healAmount, 25f) &&
            InvokeExistingContextMenu("heal"))
        {
            Report("F9 / Heal test từ menu Health: HP=" + playerHealth.CurrentHealth);
            return;
        }

        // Một số phiên bản Health có public Heal(float).
        // Dùng Reflection chỉ cho test Editor để tránh
        // phụ thuộc chữ ký API Health chưa có trên GitHub.
        if (InvokeFloatHeal(healAmount))
        {
            Report("F9 / Heal API: HP=" + playerHealth.CurrentHealth);
            return;
        }

        Debug.LogError(
            "[Zimbo HP Hotkeys] Không tìm thấy lệnh Heal phù hợp " +
            "trong ZimboPlayerHealth. Hãy kiểm tra ContextMenu Heal/Bandage " +
            "và API Heal(float) của bản Health trên máy bạn.", this);
    }

    private void TestReset()
    {
        if (InvokeExistingContextMenu("reset"))
        {
            Report("F10 / Reset Health: HP=" + playerHealth.CurrentHealth);
            return;
        }

        // Fallback: nếu hàm reset tồn tại nhưng không có ContextMenu.
        string[] methodNames = {"ResetHealthForEditor", "ResetHealth", "DebugResetHealth"};
        foreach (string name in methodNames)
        {
            MethodInfo method = playerHealth.GetType().GetMethod(
                name, BindingFlags.Instance | BindingFlags.Public |
                      BindingFlags.NonPublic);
            if (method == null || method.GetParameters().Length != 0)
                continue;
            try
            {
                method.Invoke(playerHealth, null);
                Report("F10 / Reset Health: HP=" + playerHealth.CurrentHealth);
                return;
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                return;
            }
        }

        Debug.LogError(
            "[Zimbo HP Hotkeys] Không tìm thấy Reset Health For Editor " +
            "trên ZimboPlayerHealth hiện tại.", this);
    }

    private void TestInstantDeath()
    {
        if (playerHealth.IsDead)
        {
            Report("Player đã chết (HP=0).");
            return;
        }

        playerHealth.TakeDamage(
            Mathf.Max(1f, playerHealth.CurrentHealth + 1f),
            "HP_Debug_Death_" + Guid.NewGuid().ToString("N"));
        Report("F11 / HP=0: HP=" + playerHealth.CurrentHealth +
               "; IsDead=" + playerHealth.IsDead);
    }

    private bool InvokeExistingContextMenu(string action)
    {
        const BindingFlags flags = BindingFlags.Instance |
            BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo best = null;
        int bestScore = -1;

        foreach (MethodInfo method in playerHealth.GetType().GetMethods(flags))
        {
            if (method.GetParameters().Length != 0) continue;
            object[] attributes = method.GetCustomAttributes(typeof(ContextMenu), true);
            foreach (object obj in attributes)
            {
                ContextMenu attribute = obj as ContextMenu;
                if (attribute == null) continue;
                string label = attribute.menuItem.ToLowerInvariant();
                string name = method.Name.ToLowerInvariant();
                int score = -1;

                if (action == "reset")
                {
                    if (label.Contains("reset") ||
                        (name.Contains("reset") && label.Contains("health")))
                        score = (label.Contains("health") || label.Contains("hp")) ? 3 : 1;
                }
                else
                {
                    bool heals = label.Contains("heal") || label.Contains("bandage") ||
                                 label.Contains("hoi mau") || name.Contains("heal");
                    if (heals)
                    {
                        score = 1;
                        if (label.Contains("25") || name.Contains("25")) score += 2;
                        if (label.Contains("bandage")) score += 2;
                    }
                }
                if (score > bestScore)
                {
                    best = method;
                    bestScore = score;
                }
            }
        }

        if (best == null) return false;
        try
        {
            best.Invoke(playerHealth, null);
            return true;
        }
        catch (Exception error)
        {
            Debug.LogException(error, this);
            return false;
        }
    }

    private bool InvokeFloatHeal(float amount)
    {
        const BindingFlags flags = BindingFlags.Instance |
            BindingFlags.Public | BindingFlags.NonPublic;

        foreach (MethodInfo method in playerHealth.GetType().GetMethods(flags))
        {
            if (!string.Equals(method.Name, "Heal", StringComparison.OrdinalIgnoreCase))
                continue;

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length == 0 || parameters[0].ParameterType != typeof(float))
                continue;

            // Chỉ gọi khi tất cả tham số còn lại đều optional.
            bool supported = true;
            object[] args = new object[parameters.Length];
            args[0] = amount;
            for (int i = 1; i < parameters.Length; i++)
            {
                if (!parameters[i].IsOptional)
                {
                    supported = false;
                    break;
                }
                args[i] = Type.Missing;
            }
            if (!supported)
                continue;

            try
            {
                method.Invoke(playerHealth, args);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                return false;
            }
        }
        return false;
    }

    private void Report(string message)
    {
        if (logDebugActions)
            Debug.Log("[Zimbo HP Hotkeys] " + message, this);
    }
#endif

    private void OnValidate()
    {
        damageAmount = Mathf.Max(0.01f, damageAmount);
        healAmount = Mathf.Max(0.01f, healAmount);
    }
}
