
using UnityEngine;

/// <summary>
/// M06/2 - Rìu được ném bởi Zimbo Axe.
/// Bay -> Rơi -> Tiếp đất -> Nằm đất -> Biến mất.
///
/// Chỉ gây damage khi đang bay và chạm Player.
/// Không gây damage cho Zimbo khác.
/// Không thể được Player nhặt trong V1.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(450)]
public class ZimboAxeProjectile : MonoBehaviour
{
    private enum AxeState
    {
        Flying,
        Falling,
        Landing,
        Landed,
        Collected
    }

    private const int MaxCollisionHits = 64;

    private readonly RaycastHit[] collisionHits =
        new RaycastHit[MaxCollisionHits];

    private readonly RaycastHit[] groundHits =
        new RaycastHit[MaxCollisionHits];

    private ZimboAxeCombat owner;

    // INT-DF-13: bản sao trên Client chỉ hiển thị, không gây sát thương.
    private bool visualOnly;

    public void MarkVisualOnly()
    {
        visualOnly = true;
    }
    private ZimboEnemyVisualData visualData;
    private SpriteRenderer spriteRenderer;
    private SphereCollider pickupCollider;

    private AxeState state;
    private string directionName;
    private string hitKey;

    private Vector3 flightDirection;

    private float flightSpeed;
    private float maximumFlightDistance;
    private float collisionRadius;
    private float gravity;
    private float landedLifetime;
    private float flyingFPS;
    private float landingFPS;

    private float travelledDistance;
    private float fallingVelocity;
    private float fallingElapsed;
    private float animationElapsed;
    private float landedAt;

    private LayerMask collisionLayers;
    private LayerMask groundLayers;

    private Sprite[] flyingFrames;
    private Sprite[] landingFrames;
    private Sprite landedSprite;

    private bool initialized;
    private bool logEvents;

    public bool IsLanded =>
        initialized && state == AxeState.Landed;

    public bool IsFlying =>
        initialized && state == AxeState.Flying;

    public bool IsCollected =>
        state == AxeState.Collected;

    public Vector3 PickupPosition => transform.position;

    /// <summary>
    /// Khởi tạo rìu bằng dữ liệu từ ZimboAxeCombat.
    /// Không cần prefab riêng cho vật thể rìu.
    /// </summary>
    public void Initialize(
        ZimboAxeCombat axeOwner,
        ZimboEnemyVisualData data,
        string facing,
        Vector3 launchDirection,
        float speed,
        float maximumDistance,
        float radius,
        float fallGravity,
        float lifetime,
        float thrownFPS,
        float impactFPS,
        LayerMask flightLayers,
        LayerMask floorLayers,
        int sortingOrder,
        string uniqueHitKey,
        bool enableLogs)
    {
        owner = axeOwner;
        visualData = data;
        directionName = facing;
        hitKey = uniqueHitKey;

        flightDirection = launchDirection.normalized;

        if (flightDirection.sqrMagnitude < 0.0001f)
            flightDirection = Vector3.forward;

        flightSpeed = Mathf.Max(0.1f, speed);

        maximumFlightDistance =
            Mathf.Max(0.1f, maximumDistance);

        collisionRadius = Mathf.Max(0.01f, radius);
        gravity = Mathf.Max(0.1f, fallGravity);
        landedLifetime = Mathf.Max(0.1f, lifetime);
        flyingFPS = Mathf.Max(0.1f, thrownFPS);
        landingFPS = Mathf.Max(0.1f, impactFPS);

        collisionLayers = flightLayers;
        groundLayers = floorLayers;
        logEvents = enableLogs;

        flyingFrames =
            visualData.GetAxeThrownFrames(directionName);

        landingFrames =
            visualData.GetAxeLandingFrames(directionName);

        landedSprite =
            visualData.GetAxeLandedSprite(directionName);

        spriteRenderer =
            GetComponent<SpriteRenderer>();

        if (!spriteRenderer)
            spriteRenderer =
                gameObject.AddComponent<SpriteRenderer>();

        SpriteRenderer ownerRenderer =
            owner != null &&
            owner.Visual != null
                ? owner.Visual.MainSpriteRenderer
                : null;

        if (ownerRenderer)
        {
            spriteRenderer.sharedMaterial =
                ownerRenderer.sharedMaterial;
        }

        spriteRenderer.sortingLayerID = 0;
        spriteRenderer.sortingOrder = 0;

        pickupCollider =
            GetComponent<SphereCollider>();

        if (!pickupCollider)
            pickupCollider =
                gameObject.AddComponent<SphereCollider>();

        pickupCollider.isTrigger = true;
        pickupCollider.radius = collisionRadius;

        state = AxeState.Flying;
        animationElapsed = 0f;
        travelledDistance = 0f;
        initialized = true;

        if (flyingFrames == null ||
            flyingFrames.Length == 0)
        {
            Debug.LogWarning(
                "[Zimbo Axe] Thiếu Sprite rìu bay hướng " +
                directionName + ". Kiểm tra ZV_ZimboAxe.",
                this
            );
        }

        ShowFrame(flyingFrames, 0);
        FaceCamera();
    }

    private void Update()
    {
        if (!initialized)
            return;

        float dt = Time.deltaTime;

        switch (state)
        {
            case AxeState.Flying:
                UpdateFlying(dt);
                break;

            case AxeState.Falling:
                UpdateFalling(dt);
                break;

            case AxeState.Landing:
                UpdateLanding(dt);
                break;

            case AxeState.Landed:
                if (Time.time - landedAt >= landedLifetime)
                    Destroy(gameObject);
                break;
        }

        FaceCamera();
    }

    private void UpdateFlying(float dt)
    {
        animationElapsed += dt;

        ShowLoopingFrames(
            flyingFrames,
            animationElapsed,
            flyingFPS
        );

        float remaining =
            maximumFlightDistance - travelledDistance;

        if (remaining <= 0f)
        {
            BeginFalling();
            return;
        }

        float step = Mathf.Min(
            flightSpeed * dt,
            remaining
        );

        if (step <= 0f)
            return;

        if (FindFlightCollision(step, out RaycastHit hit))
        {
            // Dừng trước bề mặt va chạm.
            transform.position =
                hit.point +
                hit.normal * collisionRadius;

            ZimboPlayerHealth player =
                hit.collider
                    .GetComponentInParent<ZimboPlayerHealth>();

            // Q413: chỉ tính damage khi rìu còn bay.
            if (player &&
                player.IsInitialized &&
                !player.IsDead &&
                owner != null &&
                !visualOnly)
            {
                player.TakeDamage(
                    owner.ThrowDamage,
                    hitKey
                );
            }

            if (logEvents)
            {
                Debug.Log(
                    "[Zimbo Axe] Rìu va chạm " +
                    hit.collider.name,
                    this
                );
            }

            // Chạm mặt đất thì chuyển trực tiếp
            // sang animation tiếp đất.
            if (hit.normal.y >= 0.45f &&
                !player)
            {
                BeginLanding(
                    hit.point +
                    Vector3.up * collisionRadius
                );
            }
            else
            {
                BeginFalling();
            }

            return;
        }

        transform.position += flightDirection * step;
        travelledDistance += step;

        if (travelledDistance >= maximumFlightDistance)
            BeginFalling();
    }

    /// <summary>
    /// Quét theo toàn bộ đoạn di chuyển trong frame.
    /// Tránh bỏ qua Player/tường khi FPS thấp.
    /// Bỏ qua collider của mọi Zimbo.
    /// </summary>
    private bool FindFlightCollision(
        float distance,
        out RaycastHit nearestHit)
    {
        nearestHit = default(RaycastHit);

        int count = Physics.SphereCastNonAlloc(
            transform.position,
            collisionRadius,
            flightDirection,
            collisionHits,
            distance,
            collisionLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearestDistance = float.PositiveInfinity;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = collisionHits[i];

            if (!hit.collider)
                continue;

            if (ShouldIgnoreCollider(hit.collider))
                continue;

            if (hit.distance >= nearestDistance)
                continue;

            nearestDistance = hit.distance;
            nearestHit = hit;
            found = true;
        }

        return found;
    }

    private bool ShouldIgnoreCollider(Collider collider)
    {
        if (!collider)
            return true;

        // Không va chạm chính vật thể tạo rìu.
        if (collider == pickupCollider)
            return true;

        // Không có friendly-fire giữa các Zimbo.
        if (collider.GetComponentInParent<ZimboEnemyHealth>())
            return true;

        return false;
    }

    private void BeginFalling()
    {
        state = AxeState.Falling;
        fallingVelocity = 0f;
        fallingElapsed = 0f;
    }

    private void UpdateFalling(float dt)
    {
        // Rìu rơi không còn kiểm tra sát thương Player.
        fallingElapsed += dt;
        fallingVelocity -= gravity * dt;

        float downwardStep =
            Mathf.Abs(fallingVelocity) * dt;

        if (TryFindGround(
            downwardStep + collisionRadius + 0.15f,
            out Vector3 groundPoint))
        {
            BeginLanding(
                groundPoint +
                Vector3.up * collisionRadius
            );

            return;
        }

        transform.position +=
            Vector3.down * downwardStep;

        // Bảo vệ khi Scene thiếu collider mặt đất.
        // Không để vật thể rơi vô hạn.
        if (fallingElapsed >= 3f)
            BeginLanding(transform.position);
    }

    /// <summary>
    /// Chỉ chọn bề mặt có pháp tuyến hướng lên.
    /// Không coi Player hoặc Zimbo là mặt đất.
    /// </summary>
    private bool TryFindGround(
        float distanceBelow,
        out Vector3 groundPoint)
    {
        groundPoint = transform.position;

        Vector3 origin =
            transform.position + Vector3.up * 0.1f;

        int count = Physics.RaycastNonAlloc(
            origin,
            Vector3.down,
            groundHits,
            Mathf.Max(0.2f, distanceBelow + 0.1f),
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearest = float.PositiveInfinity;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = groundHits[i];

            if (!hit.collider)
                continue;

            if (ShouldIgnoreCollider(hit.collider))
                continue;

            if (hit.collider
                .GetComponentInParent<ZimboPlayerHealth>())
            {
                continue;
            }

            if (hit.normal.y < 0.45f)
                continue;

            if (hit.distance >= nearest)
                continue;

            nearest = hit.distance;
            groundPoint = hit.point;
            found = true;
        }

        return found;
    }

    private void BeginLanding(Vector3 position)
    {
        transform.position = position;
        fallingVelocity = 0f;
        animationElapsed = 0f;
        state = AxeState.Landing;

        // Asset gốc không có Landing Up.
        // Không lấy nhầm animation của hướng khác.
        if (landingFrames == null ||
            landingFrames.Length == 0)
        {
            FinishLanding();
            return;
        }

        ShowFrame(landingFrames, 0);
    }

    private void UpdateLanding(float dt)
    {
        animationElapsed += dt;

        if (landingFrames == null ||
            landingFrames.Length == 0)
        {
            FinishLanding();
            return;
        }

        int frame = Mathf.FloorToInt(
            animationElapsed * landingFPS
        );

        if (frame >= landingFrames.Length)
        {
            FinishLanding();
            return;
        }

        ShowFrame(landingFrames, frame);
    }

    private void FinishLanding()
    {
        state = AxeState.Landed;
        landedAt = Time.time;

        if (landedSprite)
        {
            spriteRenderer.sprite = landedSprite;
        }
        else if (landingFrames != null &&
                 landingFrames.Length > 0)
        {
            ShowFrame(
                landingFrames,
                landingFrames.Length - 1
            );
        }
        else if (flyingFrames != null &&
                 flyingFrames.Length > 0)
        {
            ShowFrame(
                flyingFrames,
                flyingFrames.Length - 1
            );
        }
    }

    /// <summary>
    /// Chỉ Zimbo đã ném chiếc rìu này mới nhặt lại.
    /// Player không được gọi cơ chế nhặt rìu V1.
    /// </summary>
    public bool TryCollect(ZimboAxeCombat collector)
    {
        if (!IsLanded ||
            collector == null ||
            collector != owner)
        {
            return false;
        }

        state = AxeState.Collected;
        initialized = false;

        Destroy(gameObject);
        return true;
    }

    private void ShowLoopingFrames(
        Sprite[] frames,
        float elapsed,
        float fps)
    {
        if (frames == null || frames.Length == 0)
            return;

        int frame =
            Mathf.FloorToInt(elapsed * fps) %
            frames.Length;

        ShowFrame(frames, frame);
    }

    private void ShowFrame(Sprite[] frames, int index)
    {
        if (!spriteRenderer ||
            frames == null ||
            frames.Length == 0)
        {
            return;
        }

        int safeIndex =
            Mathf.Clamp(index, 0, frames.Length - 1);

        Sprite current = frames[safeIndex];

        if (current && spriteRenderer.sprite != current)
            spriteRenderer.sprite = current;
    }

    private void FaceCamera()
    {
        Camera camera = Camera.main;

        if (camera)
            transform.rotation = camera.transform.rotation;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            Mathf.Max(0.01f, collisionRadius)
        );
    }
}
