
using UnityEngine;

public class ZimboProjectile : MonoBehaviour
{
    [Header("1. Prefab Visual")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("2. Hướng hiển thị")]
    [SerializeField] private bool billboardToCamera = true;
    [SerializeField] private bool rotateToTravelDirection = true;
    [SerializeField] private float headingOffsetDegrees = 0f;

    [Header("3. Fallback Damage")]
    [Tooltip(
        "Chỉ dùng khi Projectile không được tạo từ WD.\n" +
        "Đạn bắn từ Player sử dụng Damage trong WeaponData."
    )]
    [Min(0f)]
    [SerializeField] private float damage = 20f;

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

    private float impactDamage;
    private float impactKnockbackForce;

    private ZimboDeathVariant impactDeathVariant =
        ZimboDeathVariant.Auto;

    private void Awake()
    {
        if (!spriteRenderer)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!visualRoot && spriteRenderer)
            visualRoot = spriteRenderer.transform;

        initialVisualLocalRotation = visualRoot
            ? visualRoot.localRotation
            : Quaternion.identity;

        impactDamage = damage;
        impactKnockbackForce = 0f;
    }

    public void ConfigureWeaponImpact(WeaponData weapon)
    {
        if (!weapon)
            return;

        // Chụp giá trị ngay tại thời điểm bắn.
        impactDamage =
            Mathf.Max(0f, weapon.projectileDamage);

        impactKnockbackForce =
            Mathf.Max(0f, weapon.knockbackForce);

        impactDeathVariant =
            weapon.ResolveDeathVariant();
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
                "[Zimbo Projectile] Thiếu SpriteRenderer " +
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

            ZimboEnemyHealth health =
                hit.collider.GetComponentInParent<
                    ZimboEnemyHealth
                >();

            if (health)
            {
                health.TakeDamage(
                    impactDamage,
                    moveDirection,
                    impactKnockbackForce,
                    impactDeathVariant
                );
            }

            Destroy(gameObject);
            return;
        }

        transform.position += moveDirection * step;
        traveledDistance += step;

        UpdateVisualOrientation();

        if (traveledDistance >= maxDistance)
            Destroy(gameObject);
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
        if (!visualRoot || !billboardToCamera)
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

        // Chỉ xoay Visual.
        // LightAnchor giữ Transform riêng.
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
