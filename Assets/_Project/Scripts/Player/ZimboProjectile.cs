
using UnityEngine;

public class ZimboProjectile : MonoBehaviour
{
    [Header("1. Prefab Visual")]

    [Tooltip(
        "Transform con tên Visual, chứa SpriteRenderer.\n" +
        "Chỉ Visual xoay theo hướng bay.\n" +
        "Object gốc giữ rotation ổn định."
    )]
    [SerializeField] private Transform visualRoot;

    [Tooltip(
        "SpriteRenderer được tạo sẵn trong Prefab.\n" +
        "Có thể thay sprite, Material và Sorting trong Prefab."
    )]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("2. Hướng hiển thị")]

    [Tooltip(
        "BẬT: sprite đạn luôn hướng mặt phẳng về camera 2.5D.\n" +
        "TẮT: giữ rotation đã thiết lập trong Prefab."
    )]
    [SerializeField] private bool billboardToCamera = true;

    [Tooltip(
        "BẬT: sprite đạn quay theo hướng di chuyển " +
        "được chiếu lên màn hình.\n\n" +
        "Dùng cho sprite đạn hình ngang.\n" +
        "TẮT: sprite giữ góc đã thiết lập."
    )]
    [SerializeField] private bool rotateToTravelDirection = true;

    [Tooltip(
        "Bù góc sprite đạn quanh trục Z của camera.\n" +
        "Nếu hình đạn bị ngược hoặc quay sai, " +
        "thử 90, -90 hoặc 180 độ."
    )]
    [SerializeField] private float headingOffsetDegrees = 0f;

    private Camera gameplayCamera;
    private Vector3 moveDirection;

    private float speed;
    private float maxDistance;
    private float traveledDistance;
    private float collisionRadius;

    private LayerMask hitLayers;
    private Transform shooterRoot;

    private Quaternion initialVisualLocalRotation;

    private bool initialized;
    private bool logHits;

    private void Awake()
    {
        if (!spriteRenderer)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!visualRoot && spriteRenderer)
        {
            visualRoot = spriteRenderer.transform;
        }

        initialVisualLocalRotation = visualRoot
            ? visualRoot.localRotation
            : Quaternion.identity;
    }

    public void Initialize(
        Vector3 direction,
        float moveSpeed,
        float range,
        float radius,
        LayerMask collisionMask,
        Transform owner,
        Camera camera,
        int sortingLayer,
        int sortingOrder,
        bool enableHitLogs)
    {
        if (!spriteRenderer || !spriteRenderer.sprite)
        {
            Debug.LogError(
                "[Zimbo Projectile] Prefab thiếu SpriteRenderer " +
                "hoặc chưa gán Sprite.",
                this
            );

            Destroy(gameObject);
            return;
        }

        moveDirection = direction;
        moveDirection.y = 0f;

        if (moveDirection.sqrMagnitude < 0.000001f)
        {
            Destroy(gameObject);
            return;
        }

        moveDirection.Normalize();

        speed = Mathf.Max(0.1f, moveSpeed);
        maxDistance = Mathf.Max(0.1f, range);
        collisionRadius = Mathf.Max(0.005f, radius);

        hitLayers = collisionMask;
        shooterRoot = owner ? owner.root : null;
        gameplayCamera = camera;
        logHits = enableHitLogs;

        spriteRenderer.sortingLayerID = sortingLayer;
        spriteRenderer.sortingOrder = sortingOrder;

        traveledDistance = 0f;
        initialized = true;

        UpdateVisualOrientation();
    }

    private void Update()
    {
        if (!initialized)
            return;

        float remaining =
            maxDistance - traveledDistance;

        if (remaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        float step = Mathf.Min(
            speed * Time.deltaTime,
            remaining
        );

        if (step <= 0f)
            return;

        if (TryFindHit(step, out RaycastHit hit))
        {
            if (logHits)
            {
                Debug.Log(
                    "[Zimbo Projectile] Va chạm: " +
                    hit.collider.name,
                    hit.collider
                );
            }

            // Damage được triển khai ở bước sau.
            Destroy(gameObject);
            return;
        }

        transform.position += moveDirection * step;
        traveledDistance += step;

        UpdateVisualOrientation();

        if (traveledDistance >= maxDistance)
        {
            Destroy(gameObject);
        }
    }

    private bool TryFindHit(
        float distance,
        out RaycastHit closestHit)
    {
        closestHit = default;

        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position,
            collisionRadius,
            moveDirection,
            distance,
            hitLayers,
            QueryTriggerInteraction.Collide
        );

        bool found = false;
        float closestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (!hit.collider)
                continue;

            // Bỏ qua Player đã bắn Projectile.
            if (shooterRoot &&
                hit.collider.transform.IsChildOf(shooterRoot))
            {
                continue;
            }

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestHit = hit;
                found = true;
            }
        }

        return found;
    }

    private void UpdateVisualOrientation()
    {
        if (!visualRoot)
            return;

        if (!billboardToCamera)
            return;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (!gameplayCamera)
            return;

        float screenAngle = 0f;

        if (rotateToTravelDirection)
        {
            Vector3 cameraRight =
                gameplayCamera.transform.right;

            Vector3 cameraUp =
                gameplayCamera.transform.up;

            float x = Vector3.Dot(
                moveDirection,
                cameraRight
            );

            float y = Vector3.Dot(
                moveDirection,
                cameraUp
            );

            screenAngle =
                Mathf.Atan2(y, x) * Mathf.Rad2Deg;
        }

        // Chỉ Visual quay theo camera.
        // LightAnchor có thể là object con riêng
        // của Projectile, không bị rotation này ảnh hưởng.
        visualRoot.rotation =
            gameplayCamera.transform.rotation *
            Quaternion.Euler(
                0f,
                0f,
                screenAngle + headingOffsetDegrees
            ) *
            initialVisualLocalRotation;
    }
}
