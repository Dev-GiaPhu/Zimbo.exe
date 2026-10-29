
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(Tilemap))]
public class TilemapToMeshCollider : MonoBehaviour
{
    [Header("Settings")]

    [Tooltip(
        "Độ lệch chiều cao Y của MeshCollider " +
        "so với Grass, tính bằng Unity unit."
    )]
    [SerializeField] private float heightOffset = 0f;

    [Tooltip(
        "Tự tạo lại MeshCollider khi các ô Tile " +
        "trong Grass được thay đổi ở Editor."
    )]
    [SerializeField] private bool autoRebuild = true;

    [Header("Generated")]

    [Tooltip(
        "Mesh Asset đã tạo từ Grass Tilemap. " +
        "Script sẽ cập nhật lại Asset này."
    )]
    [SerializeField] private Mesh generatedMesh;

    [Tooltip(
        "MeshCollider 3D gắn trực tiếp " +
        "trên chính GameObject Grass."
    )]
    [SerializeField] private MeshCollider collider3D;

    private const string LegacyChildName =
        "Grass_3DCollider";

    private const string Folder =
        "Assets/GeneratedTilemapMeshes";

#if UNITY_EDITOR
    private bool rebuildQueued;

    private void OnEnable()
    {
        Tilemap.tilemapTileChanged += OnTilesChanged;
    }

    private void OnDisable()
    {
        Tilemap.tilemapTileChanged -= OnTilesChanged;
        EditorApplication.delayCall -= DelayedRebuild;
        rebuildQueued = false;
    }

    private void OnTilesChanged(
        Tilemap changed,
        Tilemap.SyncTile[] changes)
    {
        if (!autoRebuild || Application.isPlaying)
            return;

        if (changed != GetComponent<Tilemap>())
            return;

        if (rebuildQueued)
            return;

        rebuildQueued = true;
        EditorApplication.delayCall += DelayedRebuild;
    }

    private void DelayedRebuild()
    {
        rebuildQueued = false;

        if (!this || Application.isPlaying)
            return;

        Generate3DCollider();
    }
#endif

    [ContextMenu("Generate 3D Collider")]
    public void Generate3DCollider()
    {
#if UNITY_EDITOR
        if (Application.isPlaying)
            return;

        Tilemap tilemap = GetComponent<Tilemap>();

        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        BoundsInt bounds = tilemap.cellBounds;

        int processedTiles = 0;
        int fallbackTiles = 0;

        // Giữ nguyên cách đọc Tilemap Orientation XZ.
        Matrix4x4 orientation =
            tilemap.orientationMatrix;

        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            if (!tilemap.HasTile(cell))
                continue;

            Sprite sprite = tilemap.GetSprite(cell);

            if (!sprite)
                continue;

            Vector3 center =
                tilemap.GetCellCenterLocal(cell);

            Matrix4x4 tileMatrix =
                tilemap.GetTransformMatrix(cell);

            Matrix4x4 spriteMatrix =
                orientation * tileMatrix;

            bool added = false;

            // Ưu tiên Physics Shape của Sprite.
            int shapeCount =
                sprite.GetPhysicsShapeCount();

            if (shapeCount > 0)
            {
                var tileVertices =
                    new List<Vector3>();

                var tileTriangles =
                    new List<int>();

                bool valid = true;

                for (int s = 0; s < shapeCount; s++)
                {
                    var outline =
                        new List<Vector2>();

                    sprite.GetPhysicsShape(s, outline);

                    if (outline.Count < 3)
                        continue;

                    List<int> indices =
                        Triangulate(outline);

                    if (indices == null)
                    {
                        valid = false;
                        break;
                    }

                    int offset = tileVertices.Count;

                    foreach (Vector2 point in outline)
                    {
                        Vector3 p = new Vector3(
                            point.x,
                            point.y,
                            0f
                        );

                        tileVertices.Add(
                            center +
                            spriteMatrix.MultiplyPoint3x4(p)
                        );
                    }

                    foreach (int index in indices)
                    {
                        tileTriangles.Add(
                            offset + index
                        );
                    }
                }

                if (valid &&
                    tileTriangles.Count > 0)
                {
                    int offset = vertices.Count;

                    vertices.AddRange(tileVertices);

                    foreach (int index in tileTriangles)
                    {
                        triangles.Add(
                            offset + index
                        );
                    }

                    added = true;
                }
            }

            // Giữ cách dự phòng từ Sprite Mesh.
            if (!added)
            {
                Vector2[] spriteVertices =
                    sprite.vertices;

                ushort[] spriteTriangles =
                    sprite.triangles;

                if (spriteVertices.Length < 3 ||
                    spriteTriangles.Length < 3)
                {
                    continue;
                }

                int offset = vertices.Count;

                foreach (Vector2 point in spriteVertices)
                {
                    Vector3 p = new Vector3(
                        point.x,
                        point.y,
                        0f
                    );

                    vertices.Add(
                        center +
                        spriteMatrix.MultiplyPoint3x4(p)
                    );
                }

                foreach (ushort index in spriteTriangles)
                {
                    triangles.Add(
                        offset + index
                    );
                }

                fallbackTiles++;
            }

            processedTiles++;
        }

        if (triangles.Count < 3)
        {
            Debug.LogError(
                "Không tạo được Mesh. " +
                "Kiểm tra Sprite của Grass Tilemap.",
                this
            );

            return;
        }

        // MeshCollider giờ nằm ngay trên Grass.
        // Cộng Height Offset trực tiếp vào các đỉnh
        // để giữ vị trí va chạm như object con cũ.
        if (!Mathf.Approximately(heightOffset, 0f))
        {
            Vector3 offset =
                Vector3.up * heightOffset;

            for (int i = 0; i < vertices.Count; i++)
            {
                vertices[i] += offset;
            }
        }

        // Giữ nguyên cách chỉnh hướng tam giác.
        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector3 a = vertices[triangles[i]];
            Vector3 b = vertices[triangles[i + 1]];
            Vector3 c = vertices[triangles[i + 2]];

            Vector3 normal = Vector3.Cross(
                b - a,
                c - a
            );

            Vector3 worldNormal =
                transform.TransformVector(normal);

            if (worldNormal.y < 0f)
            {
                int temp = triangles[i + 1];

                triangles[i + 1] =
                    triangles[i + 2];

                triangles[i + 2] = temp;
            }
        }

        Mesh mesh = new Mesh();

        mesh.name =
            gameObject.name + "_3DCollider";

        if (vertices.Count > 65535)
        {
            mesh.indexFormat = IndexFormat.UInt32;
        }

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (mesh.bounds.size.x < 0.001f ||
            mesh.bounds.size.z < 0.001f)
        {
            Debug.LogError(
                "Mesh vẫn bị ép phẳng. " +
                "Kiểm tra Grid Transform và " +
                "Tilemap Orientation. Bounds: " +
                mesh.bounds.size,
                this
            );

            DestroyImmediate(mesh);
            return;
        }

        // ===================================
        // LƯU / CẬP NHẬT MESH ASSET
        // ===================================

        if (!AssetDatabase.IsValidFolder(Folder))
        {
            AssetDatabase.CreateFolder(
                "Assets",
                "GeneratedTilemapMeshes"
            );
        }

        string path = generatedMesh
            ? AssetDatabase.GetAssetPath(generatedMesh)
            : "";

        if (!string.IsNullOrEmpty(path) &&
            path.StartsWith(Folder + "/"))
        {
            // Cập nhật Asset hiện tại thay vì
            // tạo file Mesh mới mỗi lần vẽ Tile.
            EditorUtility.CopySerialized(
                mesh,
                generatedMesh
            );

            EditorUtility.SetDirty(generatedMesh);

            DestroyImmediate(mesh);
        }
        else
        {
            path = AssetDatabase.GenerateUniqueAssetPath(
                Folder + "/" + mesh.name + ".asset"
            );

            AssetDatabase.CreateAsset(mesh, path);

            generatedMesh = mesh;
        }

        // ===================================
        // GẮN MESHCOLLIDER TRỰC TIẾP LÊN GRASS
        // ===================================

        Undo.RecordObject(
            this,
            "Update Grass Collider Reference"
        );

        collider3D = GetComponent<MeshCollider>();

        if (!collider3D)
        {
            collider3D =
                Undo.AddComponent<MeshCollider>(
                    gameObject
                );
        }
        else
        {
            Undo.RecordObject(
                collider3D,
                "Update Grass MeshCollider"
            );
        }

        collider3D.sharedMesh = null;
        collider3D.convex = false;
        collider3D.isTrigger = false;
        collider3D.sharedMesh = generatedMesh;
        collider3D.enabled = true;

        // ===================================
        // DỌN OBJECT CON CŨ
        // ===================================

        Transform oldChild =
            transform.Find(LegacyChildName);

        if (oldChild)
        {
            bool hasOldCollider =
                oldChild.GetComponent<MeshCollider>() != null;

            bool onlyGeneratedComponents = true;

            Component[] components =
                oldChild.GetComponents<Component>();

            foreach (Component component in components)
            {
                if (component != null &&
                    !(component is Transform) &&
                    !(component is MeshCollider))
                {
                    onlyGeneratedComponents = false;
                    break;
                }
            }

            // Chỉ xóa object cũ nếu nó
            // không chứa nội dung do bạn thêm.
            if (hasOldCollider &&
                oldChild.childCount == 0 &&
                onlyGeneratedComponents)
            {
                Undo.DestroyObjectImmediate(
                    oldChild.gameObject
                );
            }
            else
            {
                // Giữ object nếu có thành phần riêng,
                // nhưng tắt MeshCollider cũ để
                // không trùng Collider với Grass.
                MeshCollider obsolete =
                    oldChild.GetComponent<MeshCollider>();

                if (obsolete)
                {
                    Undo.RecordObject(
                        obsolete,
                        "Disable Old Grass Collider"
                    );

                    obsolete.enabled = false;

                    EditorUtility.SetDirty(obsolete);
                }

                Debug.LogWarning(
                    "Grass_3DCollider cũ có nội dung " +
                    "khác nên không tự xóa. " +
                    "Đã tắt Collider cũ nếu có. " +
                    "Hãy kiểm tra trước khi xóa thủ công.",
                    this
                );
            }
        }

        // ===================================
        // XỬ LÝ PHYSICS 2D CŨ
        // ===================================

        TilemapCollider2D oldCollider =
            GetComponent<TilemapCollider2D>();

        if (oldCollider)
        {
            oldCollider.enabled = false;
        }

        Rigidbody2D oldBody =
            GetComponent<Rigidbody2D>();

        if (oldBody)
        {
            oldBody.simulated = false;
        }

        EditorUtility.SetDirty(this);
        EditorUtility.SetDirty(collider3D);

        AssetDatabase.SaveAssets();

        Debug.Log(
            "Grass MeshCollider generated on Grass!" +
            "\nTiles: " + processedTiles +
            "\nFallback tiles: " + fallbackTiles +
            "\nTriangles: " + triangles.Count / 3 +
            "\nBounds: " + generatedMesh.bounds.size,
            this
        );
#endif
    }

    // ===================================
    // TRIANGULATE - THUẬT TOÁN CŨ
    // ===================================

    private static List<int> Triangulate(
        List<Vector2> points)
    {
        int count = points.Count;

        if (count < 3)
            return null;

        float area = 0f;

        for (int i = 0; i < count; i++)
        {
            Vector2 a = points[i];
            Vector2 b =
                points[(i + 1) % count];

            area += a.x * b.y - b.x * a.y;
        }

        if (Mathf.Abs(area) < 0.000001f)
            return null;

        float winding = Mathf.Sign(area);

        var remaining = new List<int>();
        var result = new List<int>();

        for (int i = 0; i < count; i++)
        {
            remaining.Add(i);
        }

        int safety = count * count;

        while (remaining.Count > 3 &&
               safety-- > 0)
        {
            bool foundEar = false;

            for (int i = 0; i < remaining.Count; i++)
            {
                int ia = remaining[
                    (i - 1 + remaining.Count) %
                    remaining.Count
                ];

                int ib = remaining[i];

                int ic = remaining[
                    (i + 1) % remaining.Count
                ];

                Vector2 a = points[ia];
                Vector2 b = points[ib];
                Vector2 c = points[ic];

                float cross =
                    Cross(b - a, c - b);

                if (cross * winding <= 0.000001f)
                    continue;

                bool containsPoint = false;

                foreach (int id in remaining)
                {
                    if (id == ia ||
                        id == ib ||
                        id == ic)
                    {
                        continue;
                    }

                    if (PointInTriangle(
                        points[id],
                        a,
                        b,
                        c
                    ))
                    {
                        containsPoint = true;
                        break;
                    }
                }

                if (containsPoint)
                    continue;

                result.Add(ia);
                result.Add(ib);
                result.Add(ic);

                remaining.RemoveAt(i);

                foundEar = true;
                break;
            }

            if (!foundEar)
                return null;
        }

        if (remaining.Count != 3)
            return null;

        result.Add(remaining[0]);
        result.Add(remaining[1]);
        result.Add(remaining[2]);

        return result;
    }

    private static float Cross(
        Vector2 a,
        Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    private static bool PointInTriangle(
        Vector2 p,
        Vector2 a,
        Vector2 b,
        Vector2 c)
    {
        float d1 = Cross(b - a, p - a);
        float d2 = Cross(c - b, p - b);
        float d3 = Cross(a - c, p - c);

        bool hasNeg =
            d1 < -0.000001f ||
            d2 < -0.000001f ||
            d3 < -0.000001f;

        bool hasPos =
            d1 > 0.000001f ||
            d2 > 0.000001f ||
            d3 > 0.000001f;

        return !(hasNeg && hasPos);
    }

    // ===================================
    // DEBUG GIZMO
    // ===================================

    private void OnDrawGizmosSelected()
    {
        if (!generatedMesh || !collider3D)
            return;

        Gizmos.color = Color.green;

        Gizmos.matrix =
            collider3D.transform.localToWorldMatrix;

        Gizmos.DrawWireMesh(generatedMesh);
    }
}
