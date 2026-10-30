
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// BAT ARC WAVE VISUAL - PIXEL CELLS
/// ============================================================
///
/// NHIỆM VỤ:
/// - Hiển thị sóng Bat trên mặt phẳng XZ.
/// - Dựng từng ô Pixel Cells khi dùng World Pixel Mode.
/// - Hỗ trợ hình quạt từ 0 đến 360 độ.
/// - Hỗ trợ Color Over Lifetime bằng Gradient.
/// - Giữ API SetArc tương thích với BatWaveAttack.
/// - Không xử lý Attack, Damage hoặc Physics.
///
/// SỬA LỖI:
/// Các ô Pixel Cells trước đây có mặt tam giác hướng -Y.
/// Trong hệ tọa độ Unity của dự án, camera nhìn chủ yếu
/// từ phía trên nên mặt sóng phải hướng +Y.
///
/// Phiên bản này đảo winding của Pixel Cells để normal
/// hướng +Y và nhận ánh sáng đúng.
///
/// QUY TẮC:
/// - Material và Gradient thuộc Prefab.
/// - Mỗi instance có Mesh riêng.
/// - Không sửa sharedMaterial.
/// - Không tự thay đổi thông số Inspector của người dùng.
/// ============================================================
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ZimboBatArcWaveVisual : MonoBehaviour
{
    // ========================================================
    // 1. PIXEL MODES
    // ========================================================

    public enum PixelSnapMode
    {
        None,
        ManualWorldStep,
        MatchSpritePPU,
        CameraScreenPixels
    }

    // ========================================================
    // 2. COLOR OVER LIFETIME
    // ========================================================

    [Header("1. Color Over Lifetime")]

    [Tooltip(
        "ENABLE COLOR OVER LIFETIME\n\n" +
        "Bật hoặc tắt hiệu ứng đổi màu theo thời gian.\n\n" +
        "ON:\n" +
        "Sóng đổi RGB và Alpha theo Gradient.\n\n" +
        "OFF:\n" +
        "Sóng giữ nguyên Base Color của Material.\n\n" +
        "Gradient được điều khiển bằng tiến độ 0-1 " +
        "do ZimboBatWaveAttack cung cấp.\n\n" +
        "Material cần sử dụng Transparent để " +
        "phần Alpha có tác dụng."
    )]
    [SerializeField]
    private bool enableColorOverLifetime = true;

    [Tooltip(
        "COLOR OVER LIFETIME\n\n" +
        "Gradient quyết định màu và độ trong suốt " +
        "của sóng trong suốt quá trình lan.\n\n" +
        "0% = Khi sóng vừa xuất hiện.\n" +
        "50% = Khi sóng đi được nửa hành trình.\n" +
        "100% = Khi sóng tới Max Range.\n\n" +
        "Thanh dưới của Gradient chỉnh màu RGB.\n" +
        "Thanh trên chỉnh Alpha.\n\n" +
        "Alpha 0 = Trong suốt hoàn toàn.\n" +
        "Alpha 1 = Màu đầy đủ.\n\n" +
        "Màu Gradient nhân với Base Color Material.\n\n" +
        "Bạn có thể chỉnh trực tiếp trên Live Preview " +
        "khi Play để quan sát thay đổi."
    )]
    [SerializeField]
    private Gradient colorOverLifetime = new Gradient();

    // ========================================================
    // 3. PIXEL CELL MESH
    // ========================================================

    [Header("2. Pixel Cell Mesh")]

    [Tooltip(
        "BUILD REAL PIXEL CELLS\n\n" +
        "ON:\n" +
        "Dựng sóng bằng các ô vuông thật trên lưới XZ " +
        "khi Pixel Snap Mode là MatchSpritePPU " +
        "hoặc ManualWorldStep.\n\n" +
        "OFF:\n" +
        "Dùng Mesh hình cung đa giác truyền thống.\n\n" +
        "Các chế độ None và CameraScreenPixels " +
        "vẫn sử dụng Mesh đa giác.\n\n" +
        "Bật để có hình dạng răng cưa từng pixel " +
        "thay vì chỉ làm tròn vertex của đa giác."
    )]
    [SerializeField]
    private bool buildRealPixelCells = true;

    [Tooltip(
        "MAX PIXEL CELLS\n\n" +
        "Ngân sách số ô Pixel tối đa của một Mesh.\n\n" +
        "2048 = Phù hợp hiệu ứng nhỏ.\n" +
        "4096 = Mức mặc định.\n" +
        "8192 = Cho phép thêm ô, tốn tài nguyên hơn.\n\n" +
        "Khi số ô cần dựng vượt quá ngân sách, " +
        "Mesh có thể bị thiếu một phần.\n\n" +
        "Đây là thông số bảo vệ hiệu năng.\n" +
        "Ô nhập Inspector không có giới hạn Slider.\n" +
        "Runtime giới hạn tối đa 32768 ô để tránh " +
        "cấp phát Mesh quá lớn."
    )]
    [SerializeField]
    private int maxPixelCells = 4096;

    // ========================================================
    // 4. DEBUG
    // ========================================================

    [Header("3. Debug")]

    [Tooltip(
        "LOG MATERIAL WARNINGS\n\n" +
        "Bật để nhận cảnh báo trong Console khi:\n" +
        "- Prefab chưa có Material.\n" +
        "- Material thiếu thuộc tính màu tương thích.\n" +
        "- Material không ở Transparent Render Queue.\n\n" +
        "Không ảnh hưởng đến hiệu ứng trong Game."
    )]
    [SerializeField]
    private bool logMaterialWarnings = false;

    [Tooltip(
        "LOG PIXEL MESH WARNINGS\n\n" +
        "Bật để nhận cảnh báo nếu số ô Pixel " +
        "chạm Max Pixel Cells.\n\n" +
        "Dùng khi một phần vòng sóng bị thiếu " +
        "hoặc muốn kiểm tra cỡ pixel quá nhỏ.\n\n" +
        "Tắt trong gameplay bình thường " +
        "để tránh nhiều log không cần thiết."
    )]
    [SerializeField]
    private bool logPixelMeshWarnings = false;

    // ========================================================
    // 5. RUNTIME REFERENCES
    // ========================================================

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ColorID =
        Shader.PropertyToID("_Color");

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Mesh runtimeMesh;

    // Tạo trong Awake theo yêu cầu vòng đời Unity.
    private MaterialPropertyBlock propertyBlock;

    private Color materialBaseColor = Color.white;

    private bool hasBaseColorProperty;
    private bool hasColorProperty;

    // ========================================================
    // 6. DEFAULT GRADIENT
    // ========================================================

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
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(
                    new Color(1f, 0.93f, 0.70f), 0.45f
                ),
                new GradientColorKey(
                    new Color(1f, 0.98f, 0.86f), 0.75f
                ),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.12f, 0f),
                new GradientAlphaKey(0.95f, 0.15f),
                new GradientAlphaKey(1f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            }
        );
    }

    // ========================================================
    // 7. INITIALIZATION
    // ========================================================

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        // Không chỉnh Mesh Preview đã lưu trên Prefab.
        // Mỗi instance phải sở hữu một Mesh riêng.
        runtimeMesh = new Mesh
        {
            name = "Bat Arc Runtime Mesh"
        };

        runtimeMesh.MarkDynamic();
        meshFilter.sharedMesh = runtimeMesh;

        propertyBlock = new MaterialPropertyBlock();

        Material material =
            meshRenderer ? meshRenderer.sharedMaterial : null;

        if (material)
        {
            hasBaseColorProperty =
                material.HasProperty(BaseColorID);

            hasColorProperty =
                material.HasProperty(ColorID);

            if (hasBaseColorProperty)
            {
                materialBaseColor =
                    material.GetColor(BaseColorID);
            }
            else if (hasColorProperty)
            {
                materialBaseColor =
                    material.GetColor(ColorID);
            }

            if (logMaterialWarnings)
            {
                if (!hasBaseColorProperty &&
                    !hasColorProperty)
                {
                    Debug.LogWarning(
                        "[Bat Wave] Material thiếu " +
                        "thuộc tính màu được hỗ trợ.",
                        this
                    );
                }

                if (material.renderQueue <
                    (int)RenderQueue.Transparent)
                {
                    Debug.LogWarning(
                        "[Bat Wave] Material chưa ở " +
                        "Transparent Render Queue. " +
                        "Gradient Alpha có thể không hoạt động.",
                        this
                    );
                }
            }
        }
        else if (logMaterialWarnings)
        {
            Debug.LogWarning(
                "[Bat Wave] Chưa gán Material.",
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

    // ========================================================
    // 8. COLOR OVER LIFETIME
    // ========================================================

    /// <summary>
    /// Áp dụng Gradient vào riêng instance đang hiển thị.
    ///
    /// Không sửa sharedMaterial trong Project.
    ///
    /// progress:
    /// 0 = Bắt đầu sóng.
    /// 1 = Kết thúc sóng.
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

        Color finalColor = new Color(
            materialBaseColor.r * gradientColor.r,
            materialBaseColor.g * gradientColor.g,
            materialBaseColor.b * gradientColor.b,
            materialBaseColor.a * gradientColor.a
        );

        propertyBlock.Clear();

        if (hasBaseColorProperty)
            propertyBlock.SetColor(BaseColorID, finalColor);

        if (hasColorProperty)
            propertyBlock.SetColor(ColorID, finalColor);

        meshRenderer.SetPropertyBlock(propertyBlock);
    }

    // ========================================================
    // 9. PUBLIC VISUAL API
    // ========================================================

    /// <summary>
    /// Điều khiển hình dạng sóng.
    ///
    /// Được dùng cho cả Attack thật và Live Preview.
    /// Không phụ thuộc trạng thái bật/tắt Preview.
    ///
    /// radius = Bán kính hiện tại của dải sóng.
    /// width = Độ dày.
    /// angle = Góc từ 0 đến 360.
    /// pixelStep = Kích thước ô pixel thế giới.
    /// segments = Chi tiết của Mesh đa giác dự phòng.
    /// snapMode = Phương pháp Pixel Snap.
    /// camera = Camera dùng trong Screen Pixel Mode.
    /// </summary>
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

        bool useCells =
            buildRealPixelCells &&
            (snapMode == PixelSnapMode.ManualWorldStep ||
             snapMode == PixelSnapMode.MatchSpritePPU);

        if (useCells)
        {
            bool hitLimit = BuildPixelCellArcMeshInternal(
                runtimeMesh,
                radius,
                width,
                angle,
                pixelStep,
                Mathf.Clamp(maxPixelCells, 1, 32768)
            );

            if (hitLimit && logPixelMeshWarnings)
            {
                Debug.LogWarning(
                    "[Bat Wave] Đã đạt Max Pixel Cells. " +
                    "Vòng sóng có thể bị thiếu một phần.",
                    this
                );
            }

            return;
        }

        BuildArcStripMeshInternal(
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

    // ========================================================
    // 10. EDITOR TOOL COMPATIBILITY
    // ========================================================

    /// <summary>
    /// Giữ nguyên API phục vụ Editor tạo Mesh Preview.
    /// Editor không cần thay đổi chữ ký lời gọi.
    /// </summary>
    public static void BuildArcMesh(
        Mesh mesh,
        float radius,
        float width,
        float angle,
        float pixelStep,
        int segments)
    {
        if (!mesh)
            return;

        if (pixelStep > 0f)
        {
            BuildPixelCellArcMeshInternal(
                mesh,
                radius,
                width,
                angle,
                pixelStep,
                4096
            );
        }
        else
        {
            BuildArcStripMeshInternal(
                mesh,
                radius,
                width,
                angle,
                0.0625f,
                segments,
                PixelSnapMode.None,
                null,
                1,
                null
            );
        }
    }

    // ========================================================
    // 11. REAL PIXEL CELLS MESH
    // ========================================================

    /// <summary>
    /// Dựng sóng từ các ô vuông trên lưới XZ.
    ///
    /// Mỗi ô:
    /// - Có tâm nằm trong vùng vành khăn/hình quạt.
    /// - Có 4 vertex.
    /// - Có 2 tam giác.
    /// - Có mặt trước hướng lên +Y.
    ///
    /// Mesh được dùng chung cách dựng giữa
    /// Attack thật và Live Preview.
    ///
    /// true = Chạm ngân sách ô pixel.
    /// </summary>
    private static bool BuildPixelCellArcMeshInternal(
        Mesh mesh,
        float radius,
        float width,
        float angle,
        float cellSize,
        int maxCells)
    {
        if (!mesh)
            return false;

        radius = Mathf.Max(0f, radius);
        width = Mathf.Max(0.0001f, width);
        angle = Mathf.Clamp(angle, 0f, 360f);
        cellSize = Mathf.Max(0.000001f, cellSize);
        maxCells = Mathf.Clamp(maxCells, 1, 32768);

        mesh.Clear();

        if (angle <= 0f)
            return false;

        float innerRadius =
            Mathf.Max(0f, radius - width * 0.5f);

        float outerRadius =
            radius + width * 0.5f;

        if (outerRadius <= 0f)
            return false;

        // Bảo vệ trường hợp nhập pixel quá nhỏ
        // so với radius, khiến lưới khổng lồ.
        //
        // Không làm thay đổi giá trị Inspector.
        double gridRadius =
            (double)outerRadius / cellSize;

        if (double.IsNaN(gridRadius) ||
            double.IsInfinity(gridRadius) ||
            gridRadius > 4096.0)
        {
            return false;
        }

        int extent =
            Mathf.CeilToInt((float)gridRadius) + 1;

        float halfCell = cellSize * 0.5f;
        float halfAngle = angle * 0.5f;

        bool fullCircle = angle >= 359.999f;

        List<Vector3> vertices =
            new List<Vector3>();

        List<Vector2> uvs =
            new List<Vector2>();

        List<int> triangles =
            new List<int>();

        int cellCount = 0;
        bool hitLimit = false;

        // Quét từ hàng Z thấp lên hàng Z cao.
        // Chỉ nhận những ô nằm trong dải sóng.
        for (int iz = -extent; iz <= extent; iz++)
        {
            float centerZ = iz * cellSize;

            for (int ix = -extent; ix <= extent; ix++)
            {
                float centerX = ix * cellSize;

                float distance = Mathf.Sqrt(
                    centerX * centerX +
                    centerZ * centerZ
                );

                if (distance < innerRadius ||
                    distance > outerRadius)
                {
                    continue;
                }

                // Góc 360 không cần kiểm tra hướng.
                if (!fullCircle)
                {
                    // 0 độ hướng về trục local +Z.
                    float degrees =
                        Mathf.Atan2(centerX, centerZ) *
                        Mathf.Rad2Deg;

                    if (Mathf.Abs(degrees) > halfAngle)
                        continue;
                }

                AddPixelCell(
                    centerX,
                    centerZ,
                    halfCell,
                    outerRadius,
                    vertices,
                    uvs,
                    triangles
                );

                cellCount++;

                if (cellCount >= maxCells)
                {
                    hitLimit = true;
                    break;
                }
            }

            if (hitLimit)
                break;
        }

        if (vertices.Count == 0)
            return hitLimit;

        mesh.indexFormat = vertices.Count > 65535
            ? IndexFormat.UInt32
            : IndexFormat.UInt16;

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0, true);

        // Các ô phải có normal +Y để nhận
        // ánh sáng đúng từ phía trên.
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return hitLimit;
    }

    // ========================================================
    // 12. PIXEL CELL QUAD - FIX NORMAL
    // ========================================================

    /// <summary>
    /// Dựng một ô pixel hình vuông trên XZ.
    ///
    /// THỨ TỰ ĐỈNH:
    ///
    ///    3 -------- 2
    ///    |          |
    ///    |          |
    ///    0 -------- 1
    ///
    /// Hướng nhìn là từ +Y xuống mặt phẳng XZ.
    ///
    /// Tam giác mới:
    /// - 0, 2, 1
    /// - 0, 3, 2
    ///
    /// Winding này tạo normal +Y.
    ///
    /// Bản cũ dùng 0,1,2 và 0,2,3,
    /// khiến normal hướng -Y.
    /// </summary>
    private static void AddPixelCell(
        float centerX,
        float centerZ,
        float halfCell,
        float outerRadius,
        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> triangles)
    {
        int start = vertices.Count;

        float x0 = centerX - halfCell;
        float x1 = centerX + halfCell;
        float z0 = centerZ - halfCell;
        float z1 = centerZ + halfCell;

        vertices.Add(new Vector3(x0, 0f, z0));
        vertices.Add(new Vector3(x1, 0f, z0));
        vertices.Add(new Vector3(x1, 0f, z1));
        vertices.Add(new Vector3(x0, 0f, z1));

        // Giữ UV theo vị trí trong vùng sóng.
        float u0 =
            Mathf.InverseLerp(-outerRadius, outerRadius, x0);

        float u1 =
            Mathf.InverseLerp(-outerRadius, outerRadius, x1);

        float v0 =
            Mathf.InverseLerp(-outerRadius, outerRadius, z0);

        float v1 =
            Mathf.InverseLerp(-outerRadius, outerRadius, z1);

        uvs.Add(new Vector2(u0, v0));
        uvs.Add(new Vector2(u1, v0));
        uvs.Add(new Vector2(u1, v1));
        uvs.Add(new Vector2(u0, v1));

        // QUAN TRỌNG:
        // Đảo chiều tam giác để mặt trước hướng +Y.
        triangles.Add(start + 0);
        triangles.Add(start + 2);
        triangles.Add(start + 1);

        triangles.Add(start + 0);
        triangles.Add(start + 3);
        triangles.Add(start + 2);
    }

    // ========================================================
    // 13. POLYGON STRIP FALLBACK
    // ========================================================

    /// <summary>
    /// Dựng Mesh đa giác truyền thống.
    ///
    /// Giữ lại vì:
    /// - PixelSnapMode.None vẫn sử dụng.
    /// - CameraScreenPixels vẫn sử dụng.
    /// - API Editor có thể dùng fallback.
    ///
    /// Không tạo thông số Arc Segments thừa
    /// trên ZimboBatWaveAttack Inspector.
    /// </summary>
    private static void BuildArcStripMeshInternal(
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
        width = Mathf.Max(0.0001f, width);
        pixelStep = Mathf.Max(0.000001f, pixelStep);

        angle = Mathf.Clamp(angle, 0f, 360f);
        segments = Mathf.Clamp(segments, 3, 8192);

        mesh.Clear();

        if (angle <= 0f)
            return;

        float innerRadius =
            Mathf.Max(0f, radius - width * 0.5f);

        float outerRadius =
            radius + width * 0.5f;

        int vertexCount = (segments + 1) * 2;

        Vector3[] vertices =
            new Vector3[vertexCount];

        Vector2[] uvs =
            new Vector2[vertexCount];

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

            uvs[vertex] = new Vector2(t, 0f);
            uvs[vertex + 1] = new Vector2(t, 1f);
        }

        if (angle >= 359.999f)
        {
            int last = segments * 2;

            vertices[last] = vertices[0];
            vertices[last + 1] = vertices[1];
        }

        // Giữ chiều mặt +Y của Mesh cung cũ.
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

        mesh.indexFormat = vertexCount > 65535
            ? IndexFormat.UInt32
            : IndexFormat.UInt16;

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    // ========================================================
    // 14. PIXEL SNAP
    // ========================================================

    /// <summary>
    /// Pixel Snap cho Mesh polygon dự phòng.
    ///
    /// Real Pixel Cells không cần hàm này vì
    /// mỗi ô đã được đặt sẵn trên lưới XZ.
    /// </summary>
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

        worldStep = Mathf.Max(0.000001f, worldStep);

        localVertex.x =
            Mathf.Round(localVertex.x / worldStep) *
            worldStep;

        localVertex.z =
            Mathf.Round(localVertex.z / worldStep) *
            worldStep;

        return localVertex;
    }

    // ========================================================
    // 15. CLEANUP
    // ========================================================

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
        // Chỉ bảo đảm Gradient tồn tại.
        // Không ép các giá trị Inspector.
        if (colorOverLifetime == null)
            colorOverLifetime = new Gradient();
    }
}
