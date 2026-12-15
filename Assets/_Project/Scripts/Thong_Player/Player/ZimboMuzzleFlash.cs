
using System.Collections.Generic;
using UnityEngine;

public class ZimboMuzzleFlash : MonoBehaviour
{
    [Header("1. Sprite Renderers")]

    [Tooltip(
        "Danh sách tất cả SpriteRenderer của Muzzle Flash.\n\n" +
        "Mọi Renderer trong danh sách sẽ hiển thị " +
        "CÙNG MỘT SPRITE ở cùng thời điểm.\n\n" +
        "Ví dụ:\n" +
        "Element 0 = Visual/SpriteRenderer\n" +
        "Element 1 = Glow/SpriteRenderer\n\n" +
        "Có thể dùng Material, Scale và Color khác nhau " +
        "cho từng Renderer trong Prefab."
    )]
    [SerializeField]
    private List<SpriteRenderer> spriteRenderers =
        new List<SpriteRenderer>();

    [Header("2. Fire Animation")]

    [Tooltip(
        "Một bộ frame dùng chung cho TẤT CẢ SpriteRenderer.\n\n" +
        "Các renderer cùng hiển thị Frames[0], " +
        "sau đó Frames[1], Frames[2]...\n\n" +
        "Nút cập nhật Prefab sẽ cập nhật mảng này " +
        "từ sheet Fire của hướng tương ứng."
    )]
    [SerializeField]
    private Sprite[] frames;

    [Tooltip(
        "Tốc độ animation, số frame/giây.\n" +
        "Ví dụ 30 FPS với 3 frame là 0.1 giây.\n\n" +
        "F7 Preview sẽ phát lặp liên tục."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float framesPerSecond = 30f;

    [Header("3. Sorting")]

    [Tooltip(
        "BẬT: đưa các Renderer của Fire lên " +
        "Sorting Layer của Weapon.\n\n" +
        "Giữ nguyên độ chênh Sorting Order " +
        "giữa các Renderer.\n\n" +
        "TẮT: sử dụng Sorting đã chỉnh " +
        "trực tiếp trong Prefab."
    )]
    [SerializeField]
    private bool matchWeaponSorting = true;

    [Header("4. Debug")]

    [Tooltip(
        "In cảnh báo nếu không tìm thấy " +
        "ZimboWeaponMuzzles.asset."
    )]
    [SerializeField]
    private bool logMissingDatabase = false;

    // Giữ trường cũ để những Prefab đã tạo
    // không bị mất tham chiếu khi nâng cấp script.
    [SerializeField, HideInInspector]
    private SpriteRenderer spriteRenderer;

    [SerializeField, HideInInspector]
    private Transform visualRoot;

    public Quaternion BaseLocalRotation =>
        baseLocalRotation;

    public IReadOnlyList<SpriteRenderer> SpriteRenderers =>
        spriteRenderers;

    private Quaternion baseLocalRotation;

    private float elapsed;
    private bool initialized;
    private bool previewLoop;

    private void Awake()
    {
        baseLocalRotation = transform.localRotation;
    }

    // =========================================
    // FIRE KHI BẮN
    // =========================================

    public void Initialize(
        Vector3 aimDirection,
        string direction,
        Camera camera,
        int sortingLayer,
        int sortingOrder)
    {
        if (!ValidateSetup())
        {
            Destroy(gameObject);
            return;
        }

        ConfigureSorting(sortingLayer, sortingOrder);

        Vector3 savedRotation = Vector3.zero;

        WeaponVisualDirection weaponVisual =
            GetComponentInParent<WeaponVisualDirection>();

        if (weaponVisual &&
            weaponVisual.EquippedWeapon)
        {
            WeaponMuzzleDatabase database =
                Resources.Load<WeaponMuzzleDatabase>(
                    "ZimboWeaponMuzzles"
                );

            if (database)
            {
                database.TryGetFlashRotation(
                    weaponVisual.EquippedWeapon,
                    direction,
                    out savedRotation
                );
            }
            else if (logMissingDatabase)
            {
                Debug.LogWarning(
                    "[Zimbo Fire] Không tìm thấy " +
                    "ZimboWeaponMuzzles.asset.",
                    this
                );
            }
        }

        // Góc xoay Fire đã lưu qua F7.
        // Không tự ép theo Camera Rotation.
        ApplyManualRotation(savedRotation);

        StartAnimation(false);

        // Tia lửa + chớp sáng + khói nhẹ ở đầu nòng (thư viện ZimboVfx dùng chung).
        Vector3 dir = aimDirection;
        dir.y = 0f;
        Color fire = new Color(1f, 0.72f, 0.3f, 1f);

        ZimboVfx.Flash(transform.position, fire, 0.9f, 0.08f);
        ZimboVfx.Sparks(
            transform.position,
            fire,
            6,
            9f,
            dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward,
            0.35f
        );
        ZimboVfx.Glow(transform.position, new Color(0.55f, 0.5f, 0.45f, 0.6f), 2, 0.05f, 0.25f, 0.6f, 0.4f);
    }

    // =========================================
    // FIRE PREVIEW KHI F7
    // =========================================

    public void InitializePreview(
        int sortingLayer,
        int sortingOrder)
    {
        if (!ValidateSetup())
        {
            Destroy(gameObject);
            return;
        }

        ConfigureSorting(sortingLayer, sortingOrder);

        // Trong F7, tất cả Renderer phát lặp
        // cùng bộ frame để dễ căn rotation.
        StartAnimation(true);
    }

    public void ApplyManualRotation(
        Vector3 eulerDegrees)
    {
        transform.localRotation =
            baseLocalRotation *
            Quaternion.Euler(eulerDegrees);
    }

    // =========================================
    // VALIDATION
    // =========================================

    private bool ValidateSetup()
    {
        if (GetMainRenderer() == null)
        {
            Debug.LogError(
                "[Zimbo Fire] Chưa gán SpriteRenderer.",
                this
            );

            return false;
        }

        if (frames == null || frames.Length == 0)
        {
            Debug.LogError(
                "[Zimbo Fire] Chưa gán Frames.",
                this
            );

            return false;
        }

        return true;
    }

    private SpriteRenderer GetMainRenderer()
    {
        if (spriteRenderers != null)
        {
            foreach (SpriteRenderer renderer
                in spriteRenderers)
            {
                if (renderer)
                    return renderer;
            }
        }

        // Fallback cho Prefab cũ.
        if (spriteRenderer)
            return spriteRenderer;

        return GetComponentInChildren<SpriteRenderer>(true);
    }

    // =========================================
    // ANIMATION
    // =========================================

    private void StartAnimation(bool looping)
    {
        previewLoop = looping;
        elapsed = 0f;
        initialized = true;

        ApplyFrame(0);
    }

    private void Update()
    {
        if (!initialized)
            return;

        elapsed += Time.deltaTime;

        float fps = Mathf.Max(0.1f, framesPerSecond);

        int frameIndex = Mathf.FloorToInt(
            elapsed * fps
        );

        if (previewLoop)
        {
            frameIndex %= frames.Length;
        }
        else if (frameIndex >= frames.Length)
        {
            Destroy(gameObject);
            return;
        }

        ApplyFrame(frameIndex);
    }

    private void ApplyFrame(int frameIndex)
    {
        if (frames == null ||
            frameIndex < 0 ||
            frameIndex >= frames.Length)
        {
            return;
        }

        Sprite frame = frames[frameIndex];

        if (!frame)
            return;

        bool hasAssignedRenderer = false;

        if (spriteRenderers != null)
        {
            foreach (SpriteRenderer renderer
                in spriteRenderers)
            {
                if (!renderer)
                    continue;

                // TẤT CẢ Renderer dùng chung frame.
                renderer.sprite = frame;
                hasAssignedRenderer = true;
            }
        }

        // Tương thích với Prefab cũ
        // chưa có danh sách SpriteRenderers.
        if (!hasAssignedRenderer)
        {
            SpriteRenderer main = GetMainRenderer();

            if (main)
                main.sprite = frame;
        }
    }

    // =========================================
    // SORTING
    // =========================================

    private void ConfigureSorting(
        int sortingLayer,
        int sortingOrder)
    {
        if (!matchWeaponSorting)
            return;

        SpriteRenderer main = GetMainRenderer();

        if (!main)
            return;

        int originalMainOrder = main.sortingOrder;
        bool hasAssignedRenderer = false;

        if (spriteRenderers != null)
        {
            foreach (SpriteRenderer renderer
                in spriteRenderers)
            {
                if (!renderer)
                    continue;

                hasAssignedRenderer = true;

                int relativeOrder =
                    renderer.sortingOrder -
                    originalMainOrder;

                renderer.sortingLayerID = 0;
                renderer.sortingOrder = 0;
            }
        }

        if (!hasAssignedRenderer)
        {
            main.sortingLayerID = 0;
            main.sortingOrder = 0;
        }
    }
}
