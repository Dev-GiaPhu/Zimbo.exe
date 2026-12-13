
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Sóng xung kích khi Zimbo Big nện đất.
///
/// - Sóng lan từ tâm ra ngoài theo thời gian.
/// - Damage Player khi mép sóng chạm Collider.
/// - Rigidbody động bị hất lên bằng vận tốc xung lực.
/// - CharacterController được hất lên và rơi bằng trọng lực.
/// - Mỗi đối tượng chỉ bị tác động một lần mỗi sóng.
/// - Không gây damage Zimbo đồng loại.
/// - Collider tĩnh không bị tác động.
/// - Không phá hệ thống HP, Save/Load hoặc NavMesh.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1250)]
public class ZimboGroundShockwave : MonoBehaviour
{
    private const int RingSegments = 64;

    // Giữ bộ đệm collider, không tạo mảng mới mỗi frame.
    private Collider[] overlapBuffer = new Collider[128];

    /// <summary>
    /// Dữ liệu chuyển động tạm thời của CharacterController.
    /// Không sửa script Movement gốc của Player hoặc Zimbo.
    /// </summary>
    private sealed class CharacterFlight
    {
        public CharacterController controller;
        public Vector3 horizontalVelocity;
        public float verticalVelocity;
        public float elapsed;
    }

    private readonly HashSet<int> affectedObjects =
        new HashSet<int>();

    private readonly List<CharacterFlight> activeFlights =
        new List<CharacterFlight>();

    private Transform source;
    private ZimboPlayerHealth playerHealth;

    private string hitKey;
    private Vector3 center;

    private float damage;
    private float maxRadius;
    private float travelSeconds;
    private float hitBand;
    private float contactHeight;

    private float ringWidth;
    private float ringHeight;

    private float upwardVelocity;
    private float outwardVelocity;
    private float controllerGravity;
    private float maxFlightSeconds;

    private LayerMask affectedLayers;

    private float elapsed;
    private float previousRadius;
    private float dustAccumulator;

    private int dustPerSecond;

    private bool configured;
    private bool playerHit;

    private Color waveColor;
    private Color dirtColor;

    private LineRenderer ring;
    private ParticleSystem dirtParticles;
    private Material runtimeMaterial;

    /// <summary>
    /// True khi sóng ngừng lan và không thể gây hit mới.
    /// Hạt đất và chuyển động hất tung vẫn được phép kết thúc.
    /// </summary>
    public bool IsFinished { get; private set; }

    /// <summary>
    /// Khởi tạo sóng tại vị trí Big nện đất.
    ///
    /// Source chỉ để bỏ qua chính Zimbo tạo sóng.
    /// Không dùng Source để gây sát thương lên Zimbo khác.
    /// </summary>
    public void Initialize(
        Vector3 worldCenter,
        ZimboPlayerHealth targetHealth,
        float waveDamage,
        string uniqueHitKey,
        float radius,
        float seconds,
        float band,
        float visualWidth,
        float visualHeight,
        Color ringTint,
        Color dirtTint,
        int dirtEmissionPerSecond,
        Transform sourceTransform,
        LayerMask physicsLayers,
        float launchUpwardVelocity,
        float launchOutwardVelocity,
        float characterGravity,
        float maximumFlightSeconds,
        float maximumContactHeight)
    {
        source = sourceTransform;

        center = worldCenter;
        transform.position = worldCenter;

        playerHealth = targetHealth;
        hitKey = uniqueHitKey;

        damage = Mathf.Max(0f, waveDamage);
        maxRadius = Mathf.Max(0.01f, radius);
        travelSeconds = Mathf.Max(0.05f, seconds);
        hitBand = Mathf.Max(0f, band);
        contactHeight = Mathf.Max(
            0.1f, maximumContactHeight);

        ringWidth = Mathf.Max(0.01f, visualWidth);
        ringHeight = visualHeight;

        upwardVelocity = Mathf.Max(
            0f, launchUpwardVelocity);

        outwardVelocity = Mathf.Max(
            0f, launchOutwardVelocity);

        controllerGravity = Mathf.Max(
            0.1f, characterGravity);

        maxFlightSeconds = Mathf.Max(
            0.1f, maximumFlightSeconds);

        affectedLayers = physicsLayers;

        waveColor = ringTint;
        dirtColor = dirtTint;

        dustPerSecond = Mathf.Clamp(
            dirtEmissionPerSecond, 0, 300);

        elapsed = 0f;
        previousRadius = 0f;
        dustAccumulator = 0f;

        playerHit = false;
        IsFinished = false;
        configured = true;

        affectedObjects.Clear();
        activeFlights.Clear();

        CreateEffects();
        UpdateRing(0.01f, 0f);
    }

    /// <summary>
    /// Tạo hiệu ứng viền sóng và đất văng.
    /// Không yêu cầu prefab hoặc Sprite bên ngoài.
    /// </summary>
    private void CreateEffects()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");

        if (!shader)
        {
            shader = Shader.Find(
                "Universal Render Pipeline/Simple Lit");
        }

        if (!shader)
        {
            Debug.LogWarning(
                "[Zimbo M04] Không tìm thấy Shader " +
                "cho sóng xung kích. " +
                "Damage và Knockup vẫn hoạt động.",
                this);

            return;
        }

        runtimeMaterial = new Material(shader);
        runtimeMaterial.name =
            "Zimbo_Big_Shockwave_Runtime";

        runtimeMaterial.SetFloat("_Surface", 1f);
        runtimeMaterial.SetFloat("_ZWrite", 0f);
        runtimeMaterial.SetInt("_SrcBlend", 5);
        runtimeMaterial.SetInt("_DstBlend", 10);
        runtimeMaterial.SetOverrideTag(
            "RenderType", "Transparent");
        runtimeMaterial.EnableKeyword(
            "_SURFACE_TYPE_TRANSPARENT");
        runtimeMaterial.renderQueue = 3000;

        runtimeMaterial.SetFloat("_Surface", 1f);
        runtimeMaterial.SetFloat("_ZWrite", 0f);
        runtimeMaterial.SetInt("_SrcBlend", 5);
        runtimeMaterial.SetInt("_DstBlend", 10);
        runtimeMaterial.SetOverrideTag(
            "RenderType", "Transparent");
        runtimeMaterial.EnableKeyword(
            "_SURFACE_TYPE_TRANSPARENT");
        runtimeMaterial.renderQueue = 3000;

        GameObject ringObject =
            new GameObject("WaveRing");

        ringObject.transform.SetParent(
            transform, false);

        ringObject.transform.rotation =
            Quaternion.Euler(90f, 0f, 0f);

        ring = ringObject.AddComponent<LineRenderer>();

        ring.sharedMaterial = runtimeMaterial;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = RingSegments;

        ring.widthMultiplier = ringWidth;
        ring.numCornerVertices = 1;
        ring.numCapVertices = 0;

        ring.alignment = LineAlignment.TransformZ;

        ring.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        ring.receiveShadows = false;

        if (dustPerSecond <= 0)
            return;

        GameObject dirtObject =
            new GameObject("FlyingDirt");

        dirtObject.transform.SetParent(
            transform, false);

        dirtObject.transform.position = Vector3.zero;

        dirtParticles =
            dirtObject.AddComponent<ParticleSystem>();

        var main = dirtParticles.main;

        main.loop = false;
        main.playOnAwake = false;

        main.duration = Mathf.Max(
            2f, travelSeconds + 1f);

        main.startLifetime = 0.45f;
        main.startSpeed = 0f;
        main.startSize = 0.1f;
        main.startColor = Color.white;
        main.gravityModifier = 1f;
        main.maxParticles = 512;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        var emission = dirtParticles.emission;
        emission.enabled = false;

        var shape = dirtParticles.shape;
        shape.enabled = false;

        var particleRenderer =
            dirtObject.GetComponent<
                ParticleSystemRenderer>();

        particleRenderer.sharedMaterial =
            runtimeMaterial;

        particleRenderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        particleRenderer.receiveShadows = false;

        dirtParticles.Play();
    }

    private void Update()
    {
        if (!configured || IsFinished)
            return;

        elapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(
            elapsed / travelSeconds);

        float currentRadius =
            maxRadius * progress;

        // Chỉ quét những Collider thực sự
        // giao với mép sóng đang di chuyển.
        ScanWaveContacts(
            previousRadius, currentRadius);

        UpdateRing(
            Mathf.Max(0.01f, currentRadius),
            progress);

        SpawnDirt(
            currentRadius, Time.deltaTime);

        previousRadius = currentRadius;

        if (progress >= 1f)
        {
            FinishWave();
        }
    }

    /// <summary>
    /// Duy trì chuyển động hất tung sau khi sóng
    /// đã đi qua, kể cả khi vòng sáng biến mất.
    /// Chạy sau Movement thông thường.
    /// </summary>
    private void LateUpdate()
    {
        UpdateCharacterFlights(Time.deltaTime);

        if (!IsFinished)
            return;

        bool particlesAlive =
            dirtParticles && dirtParticles.IsAlive();

        if (activeFlights.Count == 0 &&
            !particlesAlive)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Quét collider quanh vùng sóng.
    /// Dùng NonAlloc và bộ đệm mở rộng khi cần.
    /// </summary>
    private void ScanWaveContacts(
        float fromRadius,
        float toRadius)
    {
        Vector3 queryCenter =
            center + Vector3.up * (contactHeight * 0.5f);

        float queryRadius =
            maxRadius + contactHeight + hitBand + 1f;

        int count;

        while (true)
        {
            count = Physics.OverlapSphereNonAlloc(
                queryCenter,
                queryRadius,
                overlapBuffer,
                affectedLayers,
                QueryTriggerInteraction.Collide);

            if (count < overlapBuffer.Length ||
                overlapBuffer.Length >= 2048)
            {
                break;
            }

            overlapBuffer = new Collider[
                overlapBuffer.Length * 2];
        }

        for (int i = 0; i < count; i++)
        {
            Collider hit = overlapBuffer[i];

            if (!hit || !hit.enabled)
                continue;

            if (IsSourceObject(hit.transform))
                continue;

            if (!TouchesWave(
                hit, fromRadius, toRadius))
            {
                continue;
            }

            ProcessContact(hit);
        }
    }

    private bool IsSourceObject(Transform candidate)
    {
        if (!source || !candidate)
            return false;

        return candidate == source ||
               candidate.IsChildOf(source);
    }

    /// <summary>
    /// Kiểm tra vòng sóng quét ngang qua phần chiếm chỗ
    /// của Collider trên mặt phẳng XZ.
    ///
    /// Kiểm tra từ bán kính frame trước đến hiện tại
    /// để tránh bỏ sót khi game giảm FPS.
    /// </summary>
    private bool TouchesWave(
        Collider hit,
        float fromRadius,
        float toRadius)
    {
        Bounds bounds = hit.bounds;

        // Chỉ ảnh hưởng các collider tiếp xúc gần mặt đất.
        if (bounds.min.y > center.y + contactHeight ||
            bounds.max.y < center.y - 0.5f)
        {
            return false;
        }

        float nearestX = Mathf.Clamp(
            center.x, bounds.min.x, bounds.max.x);

        float nearestZ = Mathf.Clamp(
            center.z, bounds.min.z, bounds.max.z);

        float minX = nearestX - center.x;
        float minZ = nearestZ - center.z;

        float minimumDistance = Mathf.Sqrt(
            minX * minX + minZ * minZ);

        float farX = Mathf.Max(
            Mathf.Abs(bounds.min.x - center.x),
            Mathf.Abs(bounds.max.x - center.x));

        float farZ = Mathf.Max(
            Mathf.Abs(bounds.min.z - center.z),
            Mathf.Abs(bounds.max.z - center.z));

        float maximumDistance = Mathf.Sqrt(
            farX * farX + farZ * farZ);

        // Đối tượng không chạm vào vòng sóng
        // trong đoạn bán kính đã quét thì bỏ qua.
        return
            toRadius + hitBand >= minimumDistance &&
            fromRadius - hitBand <= maximumDistance &&
            minimumDistance <= maxRadius + hitBand;
    }

    /// <summary>
    /// Damage Player tại lần tiếp xúc đầu tiên.
    /// Các đối tượng vật lý khác chỉ nhận lực,
    /// không bị trừ HP.
    /// </summary>
    private void ProcessContact(Collider hit)
    {
        ZimboPlayerHealth contactedPlayer =
            hit.GetComponentInParent<ZimboPlayerHealth>();

        if (!playerHit &&
            contactedPlayer &&
            contactedPlayer == playerHealth)
        {
            playerHit = true;

            if (playerHealth.IsInitialized &&
                !playerHealth.IsDead &&
                damage > 0f)
            {
                playerHealth.TakeDamage(
                    damage, hitKey);
            }
        }

        CharacterController character =
            hit.GetComponentInParent<CharacterController>();

        // CharacterController không nhận lực Rigidbody.
        if (character && character.enabled)
        {
            LaunchCharacter(character);
            return;
        }

        Rigidbody body = hit.attachedRigidbody;

        if (body && !body.isKinematic)
        {
            LaunchRigidbody(body);
        }
    }

    /// <summary>
    /// Hất Rigidbody lên, kèm vận tốc văng ngang
    /// ra xa tâm sóng.
    ///
    /// ForceMode.VelocityChange giúp vận tốc hất
    /// không phụ thuộc khối lượng Rigidbody.
    /// </summary>
    private void LaunchRigidbody(Rigidbody body)
    {
        if (!body || body.isKinematic)
            return;

        if (IsSourceObject(body.transform))
            return;

        int id = body.GetInstanceID();

        if (!affectedObjects.Add(id))
            return;

        Vector3 outward = body.worldCenterOfMass - center;
        outward.y = 0f;

        if (outward.sqrMagnitude > 0.0001f)
            outward.Normalize();
        else
            outward = Vector3.zero;

        Vector3 impulse =
            Vector3.up * upwardVelocity +
            outward * outwardVelocity;

        if (impulse.sqrMagnitude <= 0f)
            return;

        if (!body.IsSleeping())
            body.WakeUp();

        body.AddForce(
            impulse,
            ForceMode.VelocityChange);
    }

    /// <summary>
    /// Hất Player/Zimbo dùng CharacterController.
    /// Không cần sửa PlayerMovement hay EnemyMovement.
    /// </summary>
    private void LaunchCharacter(
        CharacterController character)
    {
        if (!character || !character.enabled)
            return;

        if (IsSourceObject(character.transform))
            return;

        int id = character.GetInstanceID();

        if (!affectedObjects.Add(id))
            return;

        if (upwardVelocity <= 0f &&
            outwardVelocity <= 0f)
        {
            return;
        }

        Vector3 outward =
            character.transform.position - center;

        outward.y = 0f;

        if (outward.sqrMagnitude > 0.0001f)
            outward.Normalize();
        else
            outward = Vector3.zero;

        activeFlights.Add(
            new CharacterFlight
            {
                controller = character,
                horizontalVelocity =
                    outward * outwardVelocity,
                verticalVelocity = upwardVelocity,
                elapsed = 0f
            });
    }

    /// <summary>
    /// Mô phỏng lực hất tung lên rồi rơi xuống,
    /// sử dụng CharacterController.Move có va chạm.
    ///
    /// Không dùng Rigidbody cho Player.
    /// Không vô hiệu hóa NavMeshAgent của Zimbo.
    /// </summary>
    private void UpdateCharacterFlights(float deltaTime)
    {
        for (int i = activeFlights.Count - 1;
             i >= 0;
             i--)
        {
            CharacterFlight flight = activeFlights[i];

            if (!flight.controller ||
                !flight.controller.enabled)
            {
                activeFlights.RemoveAt(i);
                continue;
            }

            ZimboPlayerHealth health =
                flight.controller.GetComponent<
                    ZimboPlayerHealth>();

            if (health && health.IsDead)
            {
                activeFlights.RemoveAt(i);
                continue;
            }

            flight.elapsed += deltaTime;

            // Tính trọng lực trước khi dịch chuyển.
            flight.verticalVelocity -=
                controllerGravity * deltaTime;

            Vector3 velocity =
                flight.horizontalVelocity +
                Vector3.up * flight.verticalVelocity;

            CollisionFlags collision =
                flight.controller.Move(
                    velocity * deltaTime);

            // Gặp trần khi đang đi lên.
            if ((collision & CollisionFlags.Above) != 0 &&
                flight.verticalVelocity > 0f)
            {
                flight.verticalVelocity = 0f;
            }

            // Giảm vận tốc đẩy ngang để hạ cánh mượt.
            flight.horizontalVelocity =
                Vector3.MoveTowards(
                    flight.horizontalVelocity,
                    Vector3.zero,
                    outwardVelocity * 2f * deltaTime);

            // Zimbo dùng Agent với updatePosition=false.
            // Đồng bộ vị trí Agent khi vẫn ở NavMesh.
            NavMeshAgent agent =
                flight.controller.GetComponent<
                    NavMeshAgent>();

            if (agent &&
                agent.enabled &&
                agent.isOnNavMesh)
            {
                agent.nextPosition =
                    flight.controller.transform.position;
            }

            bool landed =
                flight.elapsed > 0.08f &&
                flight.verticalVelocity <= 0f &&
                (collision & CollisionFlags.Below) != 0;

            if (landed ||
                flight.elapsed >= maxFlightSeconds)
            {
                activeFlights.RemoveAt(i);
            }
        }
    }

    private void UpdateRing(
        float radius,
        float progress)
    {
        if (!ring)
            return;

        float y = center.y + ringHeight;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle =
                i * Mathf.PI * 2f / RingSegments;

            ring.SetPosition(
                i,
                new Vector3(
                    center.x + Mathf.Cos(angle) * radius,
                    y,
                    center.z + Mathf.Sin(angle) * radius));
        }

        Color tint = waveColor;
        tint.a *= 1f - progress * 0.85f;

        ring.startColor = tint;
        ring.endColor = tint;
    }

    private void SpawnDirt(
        float radius,
        float deltaTime)
    {
        if (!dirtParticles || dustPerSecond <= 0)
            return;

        dustAccumulator +=
            deltaTime * dustPerSecond;

        int count = Mathf.Min(
            Mathf.FloorToInt(dustAccumulator), 40);

        dustAccumulator -= count;

        for (int i = 0; i < count; i++)
        {
            float angle =
                Random.Range(0f, Mathf.PI * 2f);

            Vector3 direction = new Vector3(
                Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            ParticleSystem.EmitParams particle =
                new ParticleSystem.EmitParams
                {
                    position =
                        center +
                        direction * radius +
                        Vector3.up * ringHeight,

                    velocity =
                        direction *
                        Random.Range(0.7f, 1.8f) +
                        Vector3.up *
                        Random.Range(0.7f, 1.7f),

                    startSize =
                        Random.Range(0.055f, 0.14f),

                    startLifetime =
                        Random.Range(0.25f, 0.65f),

                    startColor = dirtColor
                };

            dirtParticles.Emit(particle, 1);
        }
    }

    private void FinishWave()
    {
        if (IsFinished)
            return;

        IsFinished = true;

        if (ring)
            ring.enabled = false;

        if (dirtParticles)
        {
            dirtParticles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting);
        }
    }

    /// <summary>
    /// Hủy tác động mới khi Attack bị ngắt.
    /// Những đối tượng đã bị hất tiếp tục rơi
    /// theo vận tốc đã nhận, không bị đứng khựng.
    /// </summary>
    public void Cancel()
    {
        configured = false;
        FinishWave();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial)
            Destroy(runtimeMaterial);
    }
}
