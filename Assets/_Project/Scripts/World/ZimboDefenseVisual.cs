using UnityEngine;
using UnityEngine.AI;

/// <summary>Loại công trình phòng thủ (bẫy, súng tự động).</summary>
public enum ZimboDefenseKind
{
    None = 0,

    // Bẫy chông: Zimbo đứng trên bị đâm liên tục, bẫy mòn dần.
    SpikeTrap = 1,

    // Bẫy kẹp: sập một phát rất đau, tự giương lại sau vài giây.
    BearTrap = 2,

    // Súng tự động: tự bắn Zimbo trong tầm, cần nạp đạn.
    Turret = 3
}

/// <summary>
/// Mô hình khối (kiểu Blockbench) và hiệu ứng của công trình phòng thủ.
/// Dựng hoàn toàn bằng code (không cần Prefab), giống nhau trên mọi máy.
/// Chỉ là phần hiển thị: Server (ZimboOnlineStructureStore) quyết định
/// sát thương, đạn và trạng thái.
/// </summary>
public sealed class ZimboDefenseVisual : MonoBehaviour
{
    public const float TurretRange = 10f;

    private static readonly Color Wood = new Color(0.55f, 0.38f, 0.22f);
    private static readonly Color WoodDark = new Color(0.38f, 0.26f, 0.15f);
    private static readonly Color Steel = new Color(0.62f, 0.65f, 0.7f);
    private static readonly Color SteelDark = new Color(0.3f, 0.32f, 0.36f);
    private static readonly Color Olive = new Color(0.36f, 0.42f, 0.24f);
    private static readonly Color Rust = new Color(0.55f, 0.28f, 0.16f);

    private ZimboDefenseKind kind;
    private Transform head;
    private Transform muzzle;
    private Transform jawLeft;
    private Transform jawRight;
    private Transform spikes;
    private GameObject flash;
    private LineRenderer tracer;
    private float flashTimer;
    private float jawT;
    private bool sprung;
    private float spikePulse;
    private Vector3 aimDirection = Vector3.forward;
    private float lastShotTime = -10f;

    public ZimboDefenseKind Kind => kind;

    // ==================================================
    // DỰNG
    // ==================================================

    public static GameObject Create(ZimboDefenseKind kind, Material baseMaterial)
    {
        GameObject go = new GameObject("Defense_" + kind);
        ZimboDefenseVisual visual = go.AddComponent<ZimboDefenseVisual>();
        visual.kind = kind;
        Transform model = ZimboBlockModel.CreateRoot(go.transform);

        switch (kind)
        {
            case ZimboDefenseKind.SpikeTrap:
                visual.BuildSpikeTrap(model, baseMaterial);
                break;

            case ZimboDefenseKind.BearTrap:
                visual.BuildBearTrap(model, baseMaterial);
                break;

            case ZimboDefenseKind.Turret:
                go.layer = 7;
                model.gameObject.layer = 7;
                visual.BuildTurret(model, baseMaterial);

                BoxCollider box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.6f, 0f);
                box.size = new Vector3(0.9f, 1.2f, 0.9f);

                NavMeshObstacle obstacle = go.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = box.center;
                obstacle.size = box.size + new Vector3(0.1f, 0f, 0.1f);
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;
                break;
        }

        return go;
    }

    private void BuildSpikeTrap(Transform model, Material material)
    {
        ZimboBlockModel.Box(model, new Vector3(0f, 0.04f, 0f), new Vector3(0.95f, 0.08f, 0.95f), WoodDark, material);
        ZimboBlockModel.Box(model, new Vector3(-0.3f, 0.09f, 0f), new Vector3(0.12f, 0.04f, 0.95f), Wood, material);
        ZimboBlockModel.Box(model, new Vector3(0.3f, 0.09f, 0f), new Vector3(0.12f, 0.04f, 0.95f), Wood, material);

        spikes = ZimboBlockModel.CreateRoot(model, "Spikes");

        for (int x = 0; x < 4; x++)
        {
            for (int z = 0; z < 4; z++)
            {
                Vector3 p = new Vector3(-0.33f + x * 0.22f, 0.17f, -0.33f + z * 0.22f);
                ZimboBlockModel.Box(spikes, p, new Vector3(0.06f, 0.18f, 0.06f), Steel, material);
                ZimboBlockModel.Box(spikes, p + Vector3.up * 0.11f, new Vector3(0.03f, 0.05f, 0.03f), new Color(0.85f, 0.87f, 0.9f), material);
            }
        }
    }

    private void BuildBearTrap(Transform model, Material material)
    {
        ZimboBlockModel.Box(model, new Vector3(0f, 0.03f, 0f), new Vector3(0.75f, 0.05f, 0.18f), SteelDark, material);
        ZimboBlockModel.Box(model, new Vector3(0f, 0.05f, 0f), new Vector3(0.2f, 0.04f, 0.2f), Rust, material);
        ZimboBlockModel.Box(model, new Vector3(0.42f, 0.02f, 0.18f), new Vector3(0.05f, 0.03f, 0.3f), SteelDark, material);

        jawLeft = ZimboBlockModel.CreateRoot(model, "JawLeft");
        jawLeft.localPosition = new Vector3(0f, 0.05f, -0.06f);
        jawRight = ZimboBlockModel.CreateRoot(model, "JawRight");
        jawRight.localPosition = new Vector3(0f, 0.05f, 0.06f);

        BuildJaw(jawLeft, -1f, material);
        BuildJaw(jawRight, 1f, material);
        PoseJaws();
    }

    private static void BuildJaw(Transform jaw, float side, Material material)
    {
        ZimboBlockModel.Box(jaw, new Vector3(0f, 0.015f, side * 0.2f), new Vector3(0.7f, 0.03f, 0.05f), Steel, material);

        for (int i = 0; i < 5; i++)
        {
            float x = -0.28f + i * 0.14f;
            ZimboBlockModel.Box(jaw, new Vector3(x, 0.05f, side * 0.2f), new Vector3(0.05f, 0.07f, 0.04f), new Color(0.85f, 0.87f, 0.9f), material);
        }
    }

    private void BuildTurret(Transform model, Material material)
    {
        // Chân ba càng + hộp đạn.
        ZimboBlockModel.Box(model, new Vector3(0f, 0.06f, 0f), new Vector3(0.85f, 0.12f, 0.85f), SteelDark, material);
        ZimboBlockModel.Box(model, new Vector3(0f, 0.35f, 0f), new Vector3(0.22f, 0.5f, 0.22f), Steel, material);
        ZimboBlockModel.Box(model, new Vector3(0.3f, 0.22f, 0f), new Vector3(0.2f, 0.2f, 0.32f), Olive, material);
        ZimboBlockModel.Box(model, new Vector3(0.3f, 0.33f, 0f), new Vector3(0.21f, 0.03f, 0.33f), SteelDark, material);

        head = ZimboBlockModel.CreateRoot(model, "Head");
        head.localPosition = new Vector3(0f, 0.72f, 0f);
        ZimboBlockModel.Box(head, Vector3.zero, new Vector3(0.42f, 0.26f, 0.48f), Olive, material);
        ZimboBlockModel.Box(head, new Vector3(0f, 0.15f, -0.05f), new Vector3(0.3f, 0.05f, 0.3f), SteelDark, material);
        ZimboBlockModel.Box(head, new Vector3(0f, 0.02f, 0.42f), new Vector3(0.08f, 0.08f, 0.45f), SteelDark, material);
        ZimboBlockModel.Box(head, new Vector3(0f, 0.02f, 0.64f), new Vector3(0.11f, 0.11f, 0.06f), Steel, material);
        ZimboBlockModel.Box(head, new Vector3(0.16f, 0.06f, 0.2f), new Vector3(0.05f, 0.05f, 0.05f), new Color(1f, 0.25f, 0.2f), material, true);

        muzzle = ZimboBlockModel.CreateRoot(head, "Muzzle");
        muzzle.localPosition = new Vector3(0f, 0.02f, 0.7f);

        flash = ZimboBlockModel.Box(muzzle, Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), new Color(1f, 0.85f, 0.4f), material, true).gameObject;
        flash.SetActive(false);

        tracer = gameObject.AddComponent<LineRenderer>();
        tracer.positionCount = 2;
        tracer.useWorldSpace = true;
        tracer.widthMultiplier = 0.05f;
        tracer.numCapVertices = 0;
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.receiveShadows = false;
        tracer.sharedMaterial = ZimboVfx.CreateParticleMaterial(false, null);
        tracer.startColor = new Color(1f, 0.9f, 0.5f, 0.9f);
        tracer.endColor = new Color(1f, 0.6f, 0.2f, 0.2f);
        tracer.enabled = false;
    }

    // ==================================================
    // TRẠNG THÁI / HIỆU ỨNG (MỌI MÁY)
    // ==================================================

    /// <summary>Bẫy kẹp: true = đã sập (chờ giương lại).</summary>
    public void SetSprung(bool value)
    {
        if (kind != ZimboDefenseKind.BearTrap || sprung == value)
            return;

        sprung = value;

        if (value)
        {
            ZimboSfx.Play(ZimboSfx.Kind.Break, transform.position, 0.9f);
            ZimboCameraShake.Add(0.06f, transform.position);
        }
        else
        {
            ZimboSfx.Play(ZimboSfx.Kind.Click, transform.position, 0.8f);
        }
    }

    /// <summary>Bẫy chông vừa đâm trúng.</summary>
    public void PulseSpikes()
    {
        spikePulse = 1f;
    }

    /// <summary>Súng tự động vừa bắn một phát (máy nào cũng tự tìm mục tiêu để vẽ).</summary>
    public void PlayShot()
    {
        if (kind != ZimboDefenseKind.Turret || !head)
            return;

        Vector3 origin = head.position;
        Vector3 target = origin + aimDirection * TurretRange;
        float bestSqr = TurretRange * TurretRange;

        foreach (ZimboOnlineEnemyBridge enemy in ZimboOnlineEnemyBridge.AllSpawned)
        {
            if (!enemy || enemy.IsDeadSynced)
                continue;

            Vector3 delta = enemy.transform.position - transform.position;
            delta.y = 0f;
            float sqr = delta.sqrMagnitude;

            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                target = enemy.transform.position + Vector3.up * 0.7f;
            }
        }

        Vector3 flat = target - transform.position;
        flat.y = 0f;

        if (flat.sqrMagnitude > 0.01f)
            aimDirection = flat.normalized;

        head.rotation = Quaternion.LookRotation(aimDirection, Vector3.up);
        lastShotTime = Time.time;
        flashTimer = 0.06f;

        if (flash)
            flash.SetActive(true);

        if (tracer)
        {
            tracer.enabled = true;
            tracer.SetPosition(0, muzzle ? muzzle.position : origin);
            tracer.SetPosition(1, target);
        }

        ZimboSfx.Play(ZimboSfx.Kind.PistolShot, transform.position, 0.7f);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        switch (kind)
        {
            case ZimboDefenseKind.Turret:
                UpdateTurret(dt);
                break;

            case ZimboDefenseKind.BearTrap:
                jawT = Mathf.MoveTowards(jawT, sprung ? 1f : 0f, dt * (sprung ? 14f : 3f));
                PoseJaws();
                break;

            case ZimboDefenseKind.SpikeTrap:
                if (spikes)
                {
                    spikePulse = Mathf.MoveTowards(spikePulse, 0f, dt * 5f);
                    spikes.localPosition = Vector3.up * (0.06f * spikePulse);
                }
                break;
        }
    }

    private void UpdateTurret(float dt)
    {
        if (flashTimer > 0f)
        {
            flashTimer -= dt;

            if (flashTimer <= 0f)
            {
                if (flash)
                    flash.SetActive(false);

                if (tracer)
                    tracer.enabled = false;
            }
        }

        // Lâu không bắn: xoay đầu dò quanh chậm rãi.
        if (head && Time.time - lastShotTime > 1.5f)
        {
            aimDirection = Quaternion.Euler(0f, 25f * dt, 0f) * aimDirection;
            head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(aimDirection, Vector3.up), dt * 4f);
        }
    }

    private void PoseJaws()
    {
        if (!jawLeft || !jawRight)
            return;

        // Mở: hai hàm nằm bẹt; sập: dựng đứng khép lại.
        float angle = Mathf.Lerp(0f, 80f, jawT);
        jawLeft.localRotation = Quaternion.Euler(angle, 0f, 0f);
        jawRight.localRotation = Quaternion.Euler(-angle, 0f, 0f);
    }
}
