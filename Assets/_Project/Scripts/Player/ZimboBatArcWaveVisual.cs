
using UnityEngine;

/// <summary>
/// BAT PIXEL ARC WAVE VISUAL
///
/// Chức năng:
/// - Dựng hình cung trên mặt phẳng XZ.
/// - Pixel Snap theo Sprite PPU hoặc Camera.
/// - Gradient Color Over Lifetime trên Prefab.
/// - Không tính Damage.
/// - Không thay Material gốc khi Play.
///
/// Material cần dùng chế độ TRANSPARENT
/// để Gradient Alpha có thể fade đúng.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ZimboBatArcWaveVisual : MonoBehaviour
{
    public enum PixelSnapMode
    {
        None,
        ManualWorldStep,
        MatchSpritePPU,
        CameraScreenPixels
    }

    [Header("1. Color Over Lifetime")]

    [Tooltip(
        "Bật/tắt Gradient màu theo thời gian sống.\n\n" +
        "ON: Vệt cung đổi màu và alpha từ đầu tới cuối.\n" +
        "OFF: Giữ nguyên màu Material trong cả đòn đánh.\n\n" +
        "Giá trị này được lưu trực tiếp trong Prefab."
    )]
    [SerializeField]
    private bool enableColorOverLifetime = true;

    [Tooltip(
        "GRADIENT COLOR OVER LIFETIME.\n\n" +
        "Phía trái = Khi sóng vừa xuất hiện (0%).\n" +
        "Giữa = Khi sóng đang lan (50%).\n" +
        "Phía phải = Khi sóng tới Max Range (100%).\n\n" +
        "Thanh trên chỉnh ALPHA (độ trong suốt).\n" +
        "Thanh dưới chỉnh MÀU SẮC.\n\n" +
        "Màu Gradient được nhân với Base Color của Material.\n" +
        "Muốn alpha hoạt động, Material phải Transparent."
    )]
    [SerializeField]
    private Gradient colorOverLifetime = new Gradient();

    [Header("2. Debug")]

    [Tooltip(
        "Bật để in cảnh báo nếu Prefab thiếu " +
        "MeshRenderer hoặc Material."
    )]
    [SerializeField]
    private bool logMaterialWarnings = false;

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    // Mỗi sóng có mesh riêng.
    private Mesh runtimeMesh;

    // Khởi tạo trong Awake, không phải
    // field initializer của MonoBehaviour.
    private MaterialPropertyBlock propertyBlock;

    private Color materialBaseColor = Color.white;

    // ==========================================
    // PREFAB DEFAULT
    // ==========================================

    private void Reset()
    {
        SetDefaultGradient();
    }

    [ContextMenu("Reset Color Over Lifetime to Default")]
    private void SetDefaultGradient()
    {
        if (colorOverLifetime == null)
            colorOverLifetime = new Gradient();

        colorOverLifetime.SetKeys(
            new[]
            {
                new GradientColorKey(
                    Color.white, 0f),

                new GradientColorKey(
                    new Color(1f, 0.94f, 0.78f), 0.5f),

                new GradientColorKey(
                    Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.25f, 0f),
                new GradientAlphaKey(1f, 0.18f),
                new GradientAlphaKey(1f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            }
        );
    }

    // ==========================================
    // LIFECYCLE
    // ==========================================

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        // Tạo mesh riêng, không thay asset Mesh
        // dùng để xem trước trong Prefab Mode.
        runtimeMesh = new Mesh
        {
            name = "Bat Arc Runtime Mesh"
        };

        runtimeMesh.MarkDynamic();

        meshFilter.sharedMesh = runtimeMesh;

        propertyBlock = new MaterialPropertyBlock();

        Material material = meshRenderer
            ? meshRenderer.sharedMaterial
            : null;

        if (material &&
            material.HasProperty("_BaseColor"))
        {
            materialBaseColor =
                material.GetColor("_BaseColor");
        }

        if (logMaterialWarnings && !material)
        {
            Debug.LogWarning(
                "[Bat Wave] Prefab chưa có Material.",
                this
            );
        }

        if (colorOverLifetime == null ||
            colorOverLifetime.colorKeys.Length == 0)
        {
            SetDefaultGradient();
        }

        SetNormalizedLifetime(0f);
    }

    // ==========================================
    // COLOR OVER LIFETIME
    // ==========================================

    /// <summary>
    /// Nhận progress từ WaveAttack:
    ///
    /// 0 = mới xuất hiện.
    /// 0.5 = đi nửa quãng đường.
    /// 1 = tới Max Range.
    ///
    /// Chỉ đổi màu trên instance, không làm
    /// bẩn Material asset trong Project.
    /// </summary>
    public void SetNormalizedLifetime(float progress)
    {
        if (!meshRenderer || propertyBlock == null)
            return;

        progress = Mathf.Clamp01(progress);

        Color gradientColor =
            enableColorOverLifetime &&
            colorOverLifetime != null
                ? colorOverLifetime.Evaluate(progress)
                : Color.white;

        Color result = new Color(
            materialBaseColor.r * gradientColor.r,
            materialBaseColor.g * gradientColor.g,
            materialBaseColor.b * gradientColor.b,
            materialBaseColor.a * gradientColor.a
        );

        propertyBlock.Clear();

        // URP Simple Lit / Lit đọc _BaseColor.
        // Alpha phải được Material Transparent
        // sử dụng mới có hiệu ứng fade.
        propertyBlock.SetColor(
            BaseColorID,
            result
        );

        meshRenderer.SetPropertyBlock(
            propertyBlock
        );
    }

    // ==========================================
    // UPDATE ARC WITH PIXEL SNAP
    // ==========================================

    public void SetArc(
        float radius,
        float width,
        float angle,
        float pixelStep,
        int segments,
        PixelSnapMode snapMode,
        Camera camera,
        int screenPixelsPerStep)
    {
        if (!runtimeMesh)
            return;

        BuildArcMeshInternal(
            runtimeMesh,
            radius,
            width,
            angle,
            pixelStep,
            segments,
            snapMode,
            camera,
            screenPixelsPerStep,
            transform
        );
    }

    // ==========================================
    // API CŨ - CHO EDITOR TOOL
    // ==========================================

    /// <summary>
    /// Giữ hàm cũ để ZimboBatWaveSetupEditor
    /// tiếp tục tạo Mesh Preview trong Prefab.
    /// </summary>
    public static void BuildArcMesh(
        Mesh mesh,
        float radius,
        float width,
        float angle,
        float pixelStep,
        int segments)
    {
        BuildArcMeshInternal(
            mesh,
            radius,
            width,
            angle,
            pixelStep,
            segments,
            PixelSnapMode.ManualWorldStep,
            null,
            1,
            null
        );
    }

    // ==========================================
    // MESH GENERATION
    // ==========================================

    private static void BuildArcMeshInternal(
        Mesh mesh,
        float radius,
        float width,
        float angle,
        float pixelStep,
        int segments,
        PixelSnapMode snapMode,
        Camera camera,
        int screenPixelsPerStep,
        Transform waveTransform)
    {
        if (!mesh)
            return;

        radius = Mathf.Max(0f, radius);
        width = Mathf.Max(0.01f, width);

        pixelStep =
            Mathf.Max(0.001f, pixelStep);

        segments =
            Mathf.Clamp(segments, 12, 128);

        angle =
            Mathf.Clamp(angle, 5f, 180f);

        float innerRadius =
            Mathf.Max(0f, radius - width * 0.5f);

        float outerRadius =
            radius + width * 0.5f;

        Vector3[] vertices =
            new Vector3[(segments + 1) * 2];

        Vector2[] uvs =
            new Vector2[vertices.Length];

        int[] triangles =
            new int[segments * 6];

        float halfAngle = angle * 0.5f;

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;

            float degrees =
                Mathf.Lerp(-halfAngle, halfAngle, t);

            float radians =
                degrees * Mathf.Deg2Rad;

            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);

            Vector3 inner = new Vector3(
                sin * innerRadius,
                0f,
                cos * innerRadius
            );

            Vector3 outer = new Vector3(
                sin * outerRadius,
                0f,
                cos * outerRadius
            );

            // Hai đầu của đoạn cung đều dùng
            // cùng Pixel Snap Mode.
            inner = SnapVertex(
                inner,
                pixelStep,
                snapMode,
                camera,
                screenPixelsPerStep,
                waveTransform
            );

            outer = SnapVertex(
                outer,
                pixelStep,
                snapMode,
                camera,
                screenPixelsPerStep,
                waveTransform
            );

            int vertex = i * 2;

            vertices[vertex] = inner;
            vertices[vertex + 1] = outer;

            uvs[vertex] =
                new Vector2(t, 0f);

            uvs[vertex + 1] =
                new Vector2(t, 1f);
        }

        // Hai tam giác cho mỗi đoạn cung.
        // Mặt phẳng ở XZ, normal hướng +Y.
        for (int i = 0; i < segments; i++)
        {
            int v = i * 2;
            int index = i * 6;

            triangles[index] = v;
            triangles[index + 1] = v + 1;
            triangles[index + 2] = v + 3;

            triangles[index + 3] = v;
            triangles[index + 4] = v + 3;
            triangles[index + 5] = v + 2;
        }

        mesh.Clear();

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    // ==========================================
    // PIXEL SNAP
    // ==========================================

    private static Vector3 SnapVertex(
        Vector3 localVertex,
        float worldStep,
        PixelSnapMode mode,
        Camera camera,
        int screenStep,
        Transform waveTransform)
    {
        if (mode == PixelSnapMode.None)
            return localVertex;

        // -------------------------------------
        // SCREEN PIXEL SNAP
        // -------------------------------------

        if (mode == PixelSnapMode.CameraScreenPixels &&
            camera &&
            waveTransform)
        {
            Vector3 world =
                waveTransform.TransformPoint(localVertex);

            Vector3 screen =
                camera.WorldToScreenPoint(world);

            if (screen.z > 0f)
            {
                int block = Mathf.Max(1, screenStep);

                Rect rect = camera.pixelRect;

                screen.x = rect.xMin +
                    Mathf.Round(
                        (screen.x - rect.xMin) / block
                    ) * block;

                screen.y = rect.yMin +
                    Mathf.Round(
                        (screen.y - rect.yMin) / block
                    ) * block;

                Vector3 snappedWorld =
                    camera.ScreenToWorldPoint(screen);

                return waveTransform.InverseTransformPoint(
                    snappedWorld
                );
            }

            return localVertex;
        }

        // -------------------------------------
        // WORLD GRID SNAP
        // -------------------------------------

        // MatchSpritePPU và ManualWorldStep
        // đều đã nhận worldStep từ WaveAttack.
        //
        // Làm tròn theo lưới local XZ.
        // Với Sprite 16 PPU, step=0.0625
        // tương ứng một pixel theo thế giới.
        localVertex.x =
            Mathf.Round(localVertex.x / worldStep) *
            worldStep;

        localVertex.z =
            Mathf.Round(localVertex.z / worldStep) *
            worldStep;

        return localVertex;
    }

    // ==========================================
    // CLEANUP
    // ==========================================

    private void OnDestroy()
    {
        if (!runtimeMesh)
            return;

        if (Application.isPlaying)
            Destroy(runtimeMesh);
        else
            DestroyImmediate(runtimeMesh);
    }

    private void OnValidate()
    {
        if (colorOverLifetime == null)
            colorOverLifetime = new Gradient();
    }
}
