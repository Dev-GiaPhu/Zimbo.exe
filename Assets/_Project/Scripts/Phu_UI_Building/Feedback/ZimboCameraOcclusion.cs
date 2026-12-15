using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Vật che giữa camera và người chơi (nhà, tường, cây, công trình…)
/// được khoét một lỗ tròn viền sạch, nở / thu mượt.
/// - Chỉ đổi hình ảnh phía Client: Collider, bóng đổ (Shadow Caster
///   giữ nguyên) và đồng bộ mạng không bị ảnh hưởng.
/// - Tạm thay Material URP Lit bằng bản sao dùng shader
///   "Zimbo/OccluderDitherLit" (cùng thuộc tính), trả lại khi hết che.
/// - Giới hạn số vật che xử lý cùng lúc để giữ hiệu năng.
/// Tự tạo khi chạy game, không cần đặt vào Scene.
/// </summary>
[DefaultExecutionOrder(1000)]
public sealed class ZimboCameraOcclusion : MonoBehaviour
{
    private const string LitShaderName = "Universal Render Pipeline/Lit";
    private const string DitherMaterialPath = "Rendering/ZimboOccluderDither";

    private static readonly int FromId = Shader.PropertyToID("_ZimboOccluderFrom");
    private static readonly int ToId = Shader.PropertyToID("_ZimboOccluderTo");
    private static readonly int ParamsId = Shader.PropertyToID("_ZimboOccluderParams");
    private static readonly int FadeId = Shader.PropertyToID("_ZimboOccluderFade");
    private static readonly int GhostId = Shader.PropertyToID("_ZimboOccluderGhost");
    private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
    private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
    private static readonly int SrcBlendAlphaId = Shader.PropertyToID("_SrcBlendAlpha");
    private static readonly int DstBlendAlphaId = Shader.PropertyToID("_DstBlendAlpha");
    private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

    // Chế độ bản sao Material (khớp _ZimboOccluderGhost trong ZimboOccluderDither.hlsl).
    private const int ModeCut = 0;
    private const int ModeGhost = 1;
    private const int ModeSprite = 2;
    private const int ModeGhostDepth = 3;
    private static readonly int ColorMaskId = Shader.PropertyToID("_ZimboColorMask");

    [Tooltip("Độ đục của vật che ở giữa vòng tròn (0 = trong suốt hẳn, 1 = đục).")]
    [Range(0f, 1f)]
    [SerializeField]
    private float coverOpacity = 0.55f;

    [Tooltip("Bán kính lỗ khoét quanh đường nhìn (mét).")]
    [SerializeField]
    private float holeRadius = 1.6f;

    [Tooltip("Độ mềm / nhiễu của viền lỗ (mét).")]
    [SerializeField]
    private float edgeSoftness = 0.45f;

    [Tooltip("Thời gian mờ vào / hiện lại (giây).")]
    [SerializeField]
    private float fadeTime = 0.22f;

    [Tooltip("Giữ lỗ mở thêm bao lâu sau khi vật hết che (giây), chống thu phóng liên tục.")]
    [SerializeField]
    private float holdTime = 1.0f;

    [Tooltip("Vật che phải cao tới ít nhất mức này so với chân người chơi (mét) mới khoét.")]
    [SerializeField]
    private float minCoverHeight = 0.9f;

    [Tooltip("Vật che phải rộng ít nhất mức này theo chiều ngang màn hình (mét) mới khoét.")]
    [SerializeField]
    private float minCoverWidth = 0.9f;

    [Tooltip("Vật 3D phải dày ít nhất mức này ở cả hai chiều ngang (mét) mới khoét (loại cột đèn mảnh).")]
    [SerializeField]
    private float minCoverThickness = 0.6f;

    [Tooltip("Bán kính quét quanh đường nhìn để tìm cây cối dạng Sprite (mét).")]
    [SerializeField]
    private float spriteSearchRadius = 2.5f;

    [Tooltip("Số vật che tối đa xử lý cùng lúc.")]
    [SerializeField]
    private int maxOccluders = 12;

    [Tooltip("Số Renderer tối đa đang khoét cùng lúc.")]
    [SerializeField]
    private int maxRenderers = 48;

    [Tooltip("Chu kỳ dò vật che (giây).")]
    [SerializeField]
    private float probeInterval = 0.08f;

    private sealed class Tracked
    {
        public Renderer renderer;
        public Material[] original;
        public bool hadBlock;
        public float lastNear;

        // Vật 3D: lớp mờ vẽ thêm mỗi frame cho từng submesh (null nếu không áp dụng).
        public Mesh mesh;
        public int subMeshStart;
        public bool staticBatched;
        public Material[] ghosts;
        public Material[] ghostDepths;
    }

    // Độ mở lỗ CHUNG cho mọi vật (0..1). Chỉ phụ thuộc việc người chơi có bị che
    // hay không, không phụ thuộc vật lân cận nào vào / ra vùng dò.
    private float openAmount;
    private float lastBlocked = -100f;

    private readonly Dictionary<Renderer, Tracked> tracked = new Dictionary<Renderer, Tracked>();
    private readonly List<Renderer> removeBuffer = new List<Renderer>();
    private readonly List<Renderer> rendererBuffer = new List<Renderer>();
    private readonly List<Renderer> candidateBuffer = new List<Renderer>();
    private readonly HashSet<Renderer> wantedNow = new HashSet<Renderer>();
    private readonly Dictionary<Material, Material>[] copies =
    {
        new Dictionary<Material, Material>(),
        new Dictionary<Material, Material>(),
        new Dictionary<Material, Material>(),
        new Dictionary<Material, Material>()
    };
    private readonly RaycastHit[] hits = new RaycastHit[24];
    private readonly Collider[] overlapBuffer = new Collider[48];

    private MaterialPropertyBlock block;
    private Shader ditherShader;
    private bool supported;
    private float nextProbe;
    private Transform offlinePlayer;
    private ZimboPlayerHealth offlinePlayerHealth;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<ZimboCameraOcclusion>())
            return;

        GameObject host = new GameObject("Zimbo Camera Occlusion (Auto)");
        DontDestroyOnLoad(host);
        host.AddComponent<ZimboCameraOcclusion>();
    }

    private void Awake()
    {
        block = new MaterialPropertyBlock();

        Material template = Resources.Load<Material>(DitherMaterialPath);
        ditherShader = template ? template.shader : Shader.Find("Zimbo/OccluderDitherLit");

        // Shader lỗi biên dịch / không hỗ trợ: tắt hẳn, không bao giờ hiện màu hồng.
        supported = ditherShader && ditherShader.isSupported;
    }

    private void OnDisable()
    {
        RestoreAll();
    }

    private void OnDestroy()
    {
        RestoreAll();

        foreach (Dictionary<Material, Material> map in copies)
        {
            foreach (Material copy in map.Values)
            {
                if (copy)
                    Destroy(copy);
            }

            map.Clear();
        }
    }

    private void LateUpdate()
    {
        if (!supported)
            return;

        Camera camera = Camera.main;
        ZimboOnlineItemPickup local = ZimboOnlineItemPickup.Local;
        Transform player = local ? local.transform : offlinePlayer;

        // Camera occlusion phải hoạt động cả trong Scene Offline,
        // nơi không tồn tại ZimboOnlineItemPickup.Local.
        if (!local && !player)
        {
            ZimboPlayerMovement movement =
                FindFirstObjectByType<ZimboPlayerMovement>();

            if (movement)
            {
                offlinePlayer = movement.transform;
                offlinePlayerHealth =
                    movement.GetComponent<ZimboPlayerHealth>();
                player = offlinePlayer;
            }
        }

        bool isDead = local
            ? local.IsOwnerDead
            : offlinePlayerHealth && offlinePlayerHealth.IsDead;
        bool active = camera && player && !isDead;

        if (active)
        {
            Vector3 from = camera.transform.position;
            Vector3 to = player.position + Vector3.up * 1.0f;

            Shader.SetGlobalVector(FromId, from);
            Shader.SetGlobalVector(ToId, to);
            Shader.SetGlobalVector(ParamsId, BuildParams());

            if (Time.unscaledTime >= nextProbe)
            {
                nextProbe = Time.unscaledTime + probeInterval;
                Probe(from, to, player);
            }
        }
        else
        {
            wantedNow.Clear();
            lastBlocked = -100f;

            foreach (Tracked t in tracked.Values)
                t.lastNear = -100f;
        }

        Animate(active);

        if (active)
            DrawGhosts(camera);
    }

    private Vector4 BuildParams()
    {
        return new Vector4(holeRadius, edgeSoftness, Mathf.SmoothStep(0f, 1f, openAmount), coverOpacity);
    }

    // Vật 3D: phần trong vòng tròn bị bỏ ở Material chính, nên vẽ lại phần đó
    // bằng lớp bán trong suốt, SAU người chơi (hàng đợi Transparent) để thấy người chơi qua vật.
    // Hai lượt: (1) chỉ ghi độ sâu của mọi vật che, (2) vẽ màu mờ với ZTest LEqual.
    // Nhờ vậy chỉ mặt gần camera nhất được tô, không thấy nhiều lớp mờ chồng nhau.
    private void DrawGhosts(Camera camera)
    {
        if (openAmount <= 0f)
            return;

        foreach (Tracked t in tracked.Values)
        {
            if (t.ghosts == null || !t.mesh || !t.renderer || !t.renderer.enabled || !t.renderer.isVisible)
                continue;

            Matrix4x4 matrix = t.staticBatched ? Matrix4x4.identity : t.renderer.localToWorldMatrix;
            int subMeshCount = t.mesh.subMeshCount;

            for (int i = 0; i < t.ghosts.Length; i++)
            {
                int subMesh = t.subMeshStart + i;

                if (subMesh >= subMeshCount)
                    continue;

                RenderGhost(camera, t, t.ghostDepths[i], subMesh, matrix);
                RenderGhost(camera, t, t.ghosts[i], subMesh, matrix);
            }
        }
    }

    private static void RenderGhost(Camera camera, Tracked t, Material material, int subMesh, Matrix4x4 matrix)
    {
        if (!material)
            return;

        RenderParams rp = new RenderParams(material)
        {
            camera = camera,
            layer = t.renderer.gameObject.layer,
            renderingLayerMask = t.renderer.renderingLayerMask,
            shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
            receiveShadows = true,
            worldBounds = t.renderer.bounds
        };

        Graphics.RenderMesh(rp, t.mesh, subMesh, matrix);
    }

    // ==================================================
    // DÒ VẬT CHE
    // ==================================================

    private void Probe(Vector3 from, Vector3 to, Transform player)
    {
        wantedNow.Clear();

        Vector3 direction = to - from;
        float distance = direction.magnitude - 0.6f;

        if (distance > 0.1f)
        {
            // Quét rộng bằng cả bán kính lỗ: vật lân cận được đổi Material SẴN trước khi
            // lọt vào vòng tròn, nên khi vào vòng nó bị khoét giống hệt vật che chính.
            int count = Physics.SphereCastNonAlloc(
                from,
                holeRadius + 0.6f,
                direction.normalized,
                hits,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            // Gần camera trước để vật che chính luôn được xử lý khi đầy giới hạn.
            System.Array.Sort(hits, 0, count, HitDistanceComparer.Instance);

            int occluders = 0;
            float floorY = player.position.y + 0.4f;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            side = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right;

            for (int i = 0; i < count && occluders < maxOccluders; i++)
            {
                Collider collider = hits[i].collider;

                if (!collider ||
                    collider is TerrainCollider ||
                    collider.transform.IsChildOf(player))
                {
                    continue;
                }

                // Zimbo, người chơi, đồ rơi: không khoét (chỉ khoét công trình người chơi xây).
                NetworkObject networkObject = collider.GetComponentInParent<NetworkObject>();
                bool playerBuiltStructure =
                    collider.GetComponentInParent<ZimboStructureMarker>() != null;

                if (networkObject &&
                    !networkObject.GetComponent<ZimboOnlineStructureStore>() &&
                    !playerBuiltStructure)
                    continue;

                Transform root = collider.attachedRigidbody ? collider.attachedRigidbody.transform : collider.transform;
                root.GetComponentsInChildren(false, rendererBuffer);

                if (rendererBuffer.Count == 0 && root.parent)
                    root.parent.GetComponentsInChildren(false, rendererBuffer);

                candidateBuffer.Clear();
                Bounds cover = default;
                bool anySprite = false;

                foreach (Renderer renderer in rendererBuffer)
                {
                    // Cây cối dạng 2.5D là SpriteRenderer: cũng khoét được.
                    if (!(renderer is MeshRenderer || renderer is SpriteRenderer) ||
                        !renderer.enabled ||
                        renderer.bounds.max.y < floorY ||
                        !HasLitMaterial(renderer))
                    {
                        continue;
                    }

                    if (candidateBuffer.Count == 0)
                        cover = renderer.bounds;
                    else
                        cover.Encapsulate(renderer.bounds);

                    candidateBuffer.Add(renderer);
                    anySprite |= renderer is SpriteRenderer;
                }

                // Vật nhỏ (thùng, cột mảnh, bụi thấp…) không che hết người chơi: bỏ qua.
                if (candidateBuffer.Count == 0 || !CoversPlayer(cover, player.position.y, side))
                    continue;

                // Vật 3D mảnh theo một chiều (cột đèn, cột điện, hàng rào): bỏ qua.
                // Công trình người chơi xây (tường mỏng) vẫn khoét bình thường.
                if (!anySprite && !networkObject && !collider.GetComponentInParent<ZimboStructureMarker>() &&
                    Mathf.Min(cover.size.x, cover.size.z) < minCoverThickness)
                {
                    continue;
                }

                foreach (Renderer renderer in candidateBuffer)
                {
                    if (wantedNow.Count >= maxRenderers)
                        break;

                    wantedNow.Add(renderer);
                }

                occluders++;
            }

            ProbeSprites(from, direction, distance, player, side, Mathf.Max(spriteSearchRadius, holeRadius + 0.6f));
        }

        // wantedNow giờ gồm cả vật lân cận (trong bán kính lỗ). Chúng chỉ được đổi
        // Material, KHÔNG quyết định độ mở lỗ. Lỗ mở khi có vật thật sự cắt đường
        // nhìn (khung bao chạm tia camera -> người chơi).
        Ray sight = new Ray(from, direction.normalized);
        float now = Time.unscaledTime;

        foreach (Renderer renderer in wantedNow)
        {
            if (tracked.TryGetValue(renderer, out Tracked existing))
            {
                existing.lastNear = now;
                continue;
            }

            Tracked t = Begin(renderer);

            if (t != null)
            {
                t.lastNear = now;
                tracked.Add(renderer, t);
            }
        }

        foreach (Tracked t in tracked.Values)
        {
            if (!t.renderer)
                continue;

            if (StillBlocks(t.renderer, sight, distance, 0.15f))
            {
                lastBlocked = now;
                t.lastNear = now;
            }
            else if (StillBlocks(t.renderer, sight, distance, holeRadius + 0.6f))
            {
                t.lastNear = now;
            }
        }
    }

    // Cây 2.5D: Collider chỉ ở gốc thân nên tia dò thường đi qua tán lá mà không
    // trúng. Quét Collider quanh đường nhìn rồi kiểm tra khung bao của Sprite.
    private void ProbeSprites(Vector3 from, Vector3 direction, float distance, Transform player, Vector3 side, float searchRadius)
    {
        Vector3 dir = direction.normalized;
        Ray sight = new Ray(from, dir);
        int count = Physics.OverlapCapsuleNonAlloc(
            from + dir * 1f,
            from + dir * distance,
            searchRadius,
            overlapBuffer,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < count && wantedNow.Count < maxRenderers; i++)
        {
            Collider collider = overlapBuffer[i];

            if (!collider || collider.transform.IsChildOf(player) ||
                collider.GetComponentInParent<NetworkObject>())
            {
                continue;
            }

            Transform root = collider.attachedRigidbody ? collider.attachedRigidbody.transform : collider.transform;
            root.GetComponentsInChildren(false, rendererBuffer);

            foreach (Renderer renderer in rendererBuffer)
            {
                if (!(renderer is SpriteRenderer) ||
                    !renderer.enabled ||
                    wantedNow.Contains(renderer) ||
                    !HasLitMaterial(renderer))
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;

                if (!CoversPlayer(bounds, player.position.y, side))
                    continue;

                bounds.Expand(new Vector3(2f * holeRadius, 0f, 2f * holeRadius));

                if (bounds.IntersectRay(sight, out float hit) && hit <= distance)
                    wantedNow.Add(renderer);
            }
        }
    }

    private bool CoversPlayer(Bounds cover, float playerY, Vector3 side)
    {
        if (cover.max.y < playerY + minCoverHeight)
            return false;

        // Bề rộng khung bao chiếu lên trục ngang của màn hình.
        Vector3 e = cover.extents;
        float width = 2f * (Mathf.Abs(e.x * side.x) + Mathf.Abs(e.z * side.z));

        return width >= minCoverWidth;
    }

    private static bool StillBlocks(Renderer renderer, Ray sight, float distance, float margin)
    {
        if (!renderer.enabled || distance <= 0.1f)
            return false;

        Bounds bounds = renderer.bounds;
        bounds.Expand(2f * margin);

        return bounds.IntersectRay(sight, out float hit) && hit <= distance;
    }

    private static bool HasLitMaterial(Renderer renderer)
    {
        Material[] materials = renderer.sharedMaterials;

        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];

            if (material && material.shader && material.shader.name == LitShaderName)
                return true;
        }

        return false;
    }

    // ==================================================
    // ĐỔI / TRẢ MATERIAL
    // ==================================================

    private Material GetCopy(Material material, int mode)
    {
        Dictionary<Material, Material> map = copies[mode];

        if (map.TryGetValue(material, out Material copy) && copy)
            return copy;

        copy = new Material(material)
        {
            name = material.name + " (Occluder " + mode + ")",
            shader = ditherShader,
            hideFlags = HideFlags.DontSave
        };

        copy.SetFloat(GhostId, mode);

        if (mode == ModeCut)
        {
            // Giữ đúng hàng đợi / chế độ hòa trộn của Material gốc.
            copy.renderQueue = material.renderQueue;
        }
        else if (mode == ModeGhostDepth)
        {
            // Chỉ ghi độ sâu, không ghi màu; chạy ngay trước lớp mờ.
            copy.SetFloat(SrcBlendId, (float)UnityEngine.Rendering.BlendMode.One);
            copy.SetFloat(DstBlendId, (float)UnityEngine.Rendering.BlendMode.Zero);
            copy.SetFloat(SrcBlendAlphaId, (float)UnityEngine.Rendering.BlendMode.One);
            copy.SetFloat(DstBlendAlphaId, (float)UnityEngine.Rendering.BlendMode.Zero);
            copy.SetFloat(ZWriteId, 1f);
            copy.SetFloat(ColorMaskId, 0f);
            copy.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 49;
        }
        else
        {
            // Hòa trộn alpha, vẽ sau người chơi (người chơi là sprite Transparent).
            copy.SetFloat(SrcBlendId, (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            copy.SetFloat(DstBlendId, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            copy.SetFloat(SrcBlendAlphaId, (float)UnityEngine.Rendering.BlendMode.One);
            copy.SetFloat(DstBlendAlphaId, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            copy.SetFloat(ZWriteId, 0f);
            copy.SetOverrideTag("RenderType", "Transparent");
            copy.renderQueue = mode == ModeGhost
                ? (int)UnityEngine.Rendering.RenderQueue.Transparent + 50
                : (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        map[material] = copy;
        return copy;
    }

    private Tracked Begin(Renderer renderer)
    {
        Material[] original = renderer.sharedMaterials;
        Material[] swapped = new Material[original.Length];
        bool isSprite = renderer is SpriteRenderer;
        Material[] ghosts = isSprite ? null : new Material[original.Length];
        Material[] ghostDepths = isSprite ? null : new Material[original.Length];
        bool any = false;

        for (int i = 0; i < original.Length; i++)
        {
            Material material = original[i];
            swapped[i] = material;

            if (!material || !material.shader || material.shader.name != LitShaderName)
                continue;

            swapped[i] = GetCopy(material, isSprite ? ModeSprite : ModeCut);

            if (ghosts != null)
            {
                ghosts[i] = GetCopy(material, ModeGhost);
                ghostDepths[i] = GetCopy(material, ModeGhostDepth);
            }

            any = true;
        }

        if (!any)
            return null;

        Mesh mesh = null;
        int subMeshStart = 0;
        bool staticBatched = false;

        if (!isSprite)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            mesh = filter ? filter.sharedMesh : null;
            staticBatched = renderer.isPartOfStaticBatch;
            subMeshStart = staticBatched && renderer is MeshRenderer meshRenderer ? meshRenderer.subMeshStartIndex : 0;

            // Không có Mesh để vẽ lớp mờ: giữ nguyên vật (không khoét) còn hơn để thủng lỗ.
            if (!mesh)
                return null;
        }

        bool hadBlock = renderer.HasPropertyBlock();
        renderer.sharedMaterials = swapped;
        SetFade(renderer, 1f);

        return new Tracked
        {
            renderer = renderer,
            original = original,
            hadBlock = hadBlock,
            mesh = mesh,
            subMeshStart = subMeshStart,
            staticBatched = staticBatched,
            ghosts = ghosts,
            ghostDepths = ghostDepths
        };
    }

    private void Animate(bool active)
    {
        float now = Time.unscaledTime;
        bool blocked = active && now - lastBlocked < holdTime;
        float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime);
        openAmount = Mathf.MoveTowards(openAmount, blocked ? 1f : 0f, step);

        if (!active)
            Shader.SetGlobalVector(ParamsId, BuildParams());

        if (tracked.Count == 0)
            return;

        removeBuffer.Clear();

        foreach (var pair in tracked)
        {
            Tracked t = pair.Value;

            // Trả Material khi vật đã xa đường nhìn (ngoài vòng tròn nên không thấy
            // đổi gì).
            bool far = now - t.lastNear >= holdTime;

            if (!t.renderer || far)
                removeBuffer.Add(pair.Key);
        }

        foreach (Renderer renderer in removeBuffer)
        {
            if (tracked.TryGetValue(renderer, out Tracked t))
                Restore(t);

            tracked.Remove(renderer);
        }
    }

    private void SetFade(Renderer renderer, float fade)
    {
        renderer.GetPropertyBlock(block);
        block.SetFloat(FadeId, fade);
        renderer.SetPropertyBlock(block);
    }

    private void Restore(Tracked t)
    {
        if (!t.renderer)
            return;

        // Không để lại PropertyBlock thừa (giữ SRP Batcher cho Renderer).
        if (t.hadBlock)
            SetFade(t.renderer, 0f);
        else
            t.renderer.SetPropertyBlock(null);

        t.renderer.sharedMaterials = t.original;
    }

    private void RestoreAll()
    {
        foreach (Tracked t in tracked.Values)
            Restore(t);

        tracked.Clear();
    }

    private sealed class HitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly HitDistanceComparer Instance = new HitDistanceComparer();

        public int Compare(RaycastHit a, RaycastHit b)
        {
            return a.distance.CompareTo(b.distance);
        }
    }
}
