
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Chuyển Tilemap XZ thành MeshCollider 3D.
///
/// Hỗ trợ nhiều Chunk prefab độc lập.
/// Mỗi Tilemap có Mesh Asset riêng, tránh việc
/// nhân bản Chunk rồi vô tình ghi đè Mesh gốc.
///
/// Mesh được tạo trong Unity Editor.
/// Khi Play, các Chunk sử dụng Mesh đã lưu.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Tilemap))]
[DisallowMultipleComponent]
public class TilemapToMeshCollider : MonoBehaviour
{
    [Header("1. Settings")]

    [Tooltip(
        "Độ lệch chiều cao của MeshCollider.\n" +
        "Đơn vị: Unity unit, theo trục Y.\n" +
        "0 = cùng cao độ với Tilemap.\n" +
        "Giá trị dương nâng Collider lên.\n" +
        "Giá trị âm hạ Collider xuống."
    )]
    [SerializeField]
    private float heightOffset = 0f;

    [Tooltip(
        "Tự tạo lại Mesh khi Tilemap thay đổi\n" +
        "trong Unity Editor.\n" +
        "Chỉ áp dụng khi không Play.\n" +
        "Có thể tắt nếu đang vẽ rất nhiều Tile\n" +
        "để tránh tạo Mesh liên tục."
    )]
    [SerializeField]
    private bool autoRebuild = true;

    [Header("2. Generated")]

    [Tooltip(
        "Mesh Asset được tạo cho Tilemap này.\n" +
        "Mỗi Chunk prefab cần sở hữu Mesh riêng.\n" +
        "Khi nhân bản Chunk, hệ thống sẽ tạo\n" +
        "Mesh mới ở lần Generate đầu tiên."
    )]
    [SerializeField]
    private Mesh generatedMesh;

    [Tooltip(
        "MeshCollider 3D trên GameObject Tilemap.\n" +
        "Được tự tạo hoặc cập nhật khi Generate.\n" +
        "Không cần tạo MeshCollider thủ công."
    )]
    [SerializeField]
    private MeshCollider collider3D;

    // Khóa xác nhận chủ sở hữu của Mesh.
    // Khi nhân bản Prefab, khóa được sao chép,
    // nhưng GUID của Prefab mới sẽ khác.
    // Nhờ vậy Mesh cũ không bị ghi đè.
    [SerializeField, HideInInspector]
    private string generatedMeshOwnerKey;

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
        if (!autoRebuild ||
            Application.isPlaying ||
            changed != GetComponent<Tilemap>())
        {
            return;
        }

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

        if (!tilemap)
        {
            Debug.LogError(
                "[Zimbo Tilemap] Không tìm thấy Tilemap.",
                this
            );
            return;
        }

        List<Vector3> vertices =
            new List<Vector3>();

        List<int> triangles =
            new List<int>();

        BoundsInt bounds = tilemap.cellBounds;

        int processedTiles = 0;
        int fallbackTiles = 0;

        // Giữ nguyên thuật toán Tilemap XZ
        // đã dùng trong dự án.
        Matrix4x4 orientation =
            tilemap.orientationMatrix;

        foreach (Vector3Int cell
                 in bounds.allPositionsWithin)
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

            // Ưu tiên Physics Shape do Unity
            // cung cấp trên từng Sprite.
            int shapeCount =
                sprite.GetPhysicsShapeCount();

            if (shapeCount > 0)
            {
                List<Vector3> tileVertices =
                    new List<Vector3>();

                List<int> tileTriangles =
                    new List<int>();

                bool valid = true;

                for (int s = 0; s < shapeCount; s++)
                {
                    List<Vector2> outline =
                        new List<Vector2>();

                    sprite.GetPhysicsShape(
                        s,
                        outline
                    );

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

                if (valid && tileTriangles.Count > 0)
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

            // Nếu Physics Shape không hợp lệ,
            // dùng Sprite Mesh như bản cũ.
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
                "[Zimbo Tilemap] Không tạo được Mesh.\n" +
                "Hãy kiểm tra Tilemap có Tile hợp lệ " +
                "và các Tile có Sprite.",
                this
            );
            return;
        }

        // Chỉnh cao độ trực tiếp trên đỉnh Mesh.
        if (!Mathf.Approximately(heightOffset, 0f))
        {
            Vector3 offset =
                Vector3.up * heightOffset;

            for (int i = 0; i < vertices.Count; i++)
                vertices[i] += offset;
        }

        // Bảo đảm pháp tuyến của các tam giác
        // hướng lên phía trên theo World Y.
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

                triangles[i + 1] = triangles[i + 2];
                triangles[i + 2] = temp;
            }
        }

        Mesh mesh = new Mesh
        {
            name = gameObject.name + "_3DCollider"
        };

        if (vertices.Count > 65535)
            mesh.indexFormat = IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        // Script này được thiết kế cho XZ.
        // Tilemap XY chưa xoay sẽ tạo Mesh
        // phẳng theo Z và không dùng được.
        if (mesh.bounds.size.x < 0.001f ||
            mesh.bounds.size.z < 0.001f)
        {
            Debug.LogError(
                "[Zimbo Tilemap] Mesh không nằm " +
                "đúng trên mặt phẳng XZ.\n" +
                "Kiểm tra Grid Transform và " +
                "Tilemap Orientation.\nBounds: " +
                mesh.bounds.size,
                this
            );

            DestroyImmediate(mesh);
            return;
        }

        // ---------------------------------
        // LƯU MESH THEO CHUNK RIÊNG
        // ---------------------------------

        if (!SaveGeneratedMesh(mesh))
            return;

        // ---------------------------------
        // GẮN COLLIDER 3D
        // ---------------------------------

        Undo.RecordObject(
            this,
            "Update Tilemap Collider Reference"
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
                "Update Tilemap MeshCollider"
            );
        }

        collider3D.sharedMesh = null;
        collider3D.convex = false;
        collider3D.isTrigger = false;
        collider3D.sharedMesh = generatedMesh;
        collider3D.enabled = true;

        // ---------------------------------
        // DỌN COLLIDER CON CŨ
        // ---------------------------------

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
                MeshCollider obsolete =
                    oldChild.GetComponent<MeshCollider>();

                if (obsolete)
                {
                    Undo.RecordObject(
                        obsolete,
                        "Disable Old Tilemap Collider"
                    );

                    obsolete.enabled = false;
                    EditorUtility.SetDirty(obsolete);
                }

                Debug.LogWarning(
                    "[Zimbo Tilemap] Object Collider cũ " +
                    "chứa thành phần khác nên được giữ lại. " +
                    "Collider 3D cũ đã tắt nếu tồn tại.",
                    this
                );
            }
        }

        // ---------------------------------
        // TẮT PHYSICS 2D CŨ
        // ---------------------------------

        TilemapCollider2D oldCollider =
            GetComponent<TilemapCollider2D>();

        if (oldCollider)
        {
            Undo.RecordObject(
                oldCollider,
                "Disable TilemapCollider2D"
            );

            oldCollider.enabled = false;
            EditorUtility.SetDirty(oldCollider);
        }

        Rigidbody2D oldBody =
            GetComponent<Rigidbody2D>();

        if (oldBody)
        {
            Undo.RecordObject(
                oldBody,
                "Disable Rigidbody2D"
            );

            oldBody.simulated = false;
            EditorUtility.SetDirty(oldBody);
        }

        EditorUtility.SetDirty(this);
        EditorUtility.SetDirty(collider3D);

        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo Tilemap] Đã tạo MeshCollider 3D.\n" +
            "Tilemap: " + gameObject.name +
            "\nTiles: " + processedTiles +
            "\nFallback tiles: " + fallbackTiles +
            "\nTriangles: " + triangles.Count / 3 +
            "\nMesh Asset: " +
            AssetDatabase.GetAssetPath(generatedMesh) +
            "\nBounds: " + generatedMesh.bounds.size,
            this
        );

#endif
    }

#if UNITY_EDITOR

    /// <summary>
    /// Lưu Mesh theo chủ sở hữu thực tế.
    ///
    /// Nếu Prefab được Duplicate, GUID mới
    /// khiến khóa chủ sở hữu thay đổi.
    /// Tạo Asset mới thay vì sửa Mesh dùng chung.
    /// </summary>
    private bool SaveGeneratedMesh(Mesh mesh)
    {
        string ownerKey = GetMeshOwnerKey();

        if (string.IsNullOrEmpty(ownerKey))
        {
            Debug.LogError(
                "[Zimbo Tilemap] Không xác định được " +
                "chủ sở hữu Mesh.",
                this
            );

            DestroyImmediate(mesh);
            return false;
        }

        if (!AssetDatabase.IsValidFolder(Folder))
        {
            AssetDatabase.CreateFolder(
                "Assets",
                "GeneratedTilemapMeshes"
            );
        }

        string existingPath = generatedMesh
            ? AssetDatabase.GetAssetPath(generatedMesh)
            : "";

        // Chỉ sửa Mesh cũ khi khóa chủ sở hữu
        // trùng với Tilemap hiện tại.
        // Không cập nhật Mesh của Chunk khác.
        bool sameOwner =
            generatedMeshOwnerKey == ownerKey &&
            !string.IsNullOrEmpty(existingPath) &&
            existingPath.StartsWith(
                Folder + "/",
                StringComparison.Ordinal
            );

        if (sameOwner && generatedMesh)
        {
            Undo.RecordObject(
                generatedMesh,
                "Update Tilemap Mesh Asset"
            );

            EditorUtility.CopySerialized(
                mesh,
                generatedMesh
            );

            EditorUtility.SetDirty(generatedMesh);

            DestroyImmediate(mesh);
            return true;
        }

        // Trường hợp nhân bản Prefab hoặc
        // Mesh chưa từng được tạo.
        // Luôn cấp một Asset riêng.
        string safeName = MakeSafeAssetName(
            gameObject.name
        );

        uint hash = StableHash(ownerKey);

        string fileName =
            safeName + "_" +
            hash.ToString("X8") +
            "_3DCollider.asset";

        string path =
            AssetDatabase.GenerateUniqueAssetPath(
                Folder + "/" + fileName
            );

        Undo.RecordObject(
            this,
            "Assign Unique Tilemap Mesh"
        );

        AssetDatabase.CreateAsset(mesh, path);

        generatedMesh = mesh;
        generatedMeshOwnerKey = ownerKey;

        EditorUtility.SetDirty(this);

        return true;
    }

    /// <summary>
    /// Tạo khóa định danh theo Prefab GUID
    /// và vị trí Tilemap trong hierarchy.
    ///
    /// Scene object dùng GlobalObjectId.
    /// Nhờ vậy Scene và Prefab không ghi đè nhau.
    /// </summary>
    private string GetMeshOwnerKey()
    {
        PrefabStage stage =
            PrefabStageUtility.GetCurrentPrefabStage();

        if (stage != null &&
            stage.prefabContentsRoot != null)
        {
            Transform root =
                stage.prefabContentsRoot.transform;

            if (transform == root ||
                transform.IsChildOf(root))
            {
                string guid =
                    AssetDatabase.AssetPathToGUID(
                        stage.assetPath
                    );

                if (!string.IsNullOrEmpty(guid))
                {
                    return "prefab:" + guid + ":" +
                        GetRelativeHierarchyPath(
                            transform,
                            root
                        );
                }
            }
        }

        // Trường hợp thao tác trực tiếp trên
        // một Prefab Asset, không qua Prefab Mode.
        if (PrefabUtility.IsPartOfPrefabAsset(gameObject))
        {
            string path =
                AssetDatabase.GetAssetPath(gameObject);

            string guid =
                AssetDatabase.AssetPathToGUID(path);

            if (!string.IsNullOrEmpty(guid))
            {
                return "prefab:" + guid + ":" +
                    GetRelativeHierarchyPath(
                        transform,
                        transform.root
                    );
            }
        }

        // GameObject độc lập trong Scene.
        // Không dùng Mesh của Prefab nguồn.
        GlobalObjectId id =
            GlobalObjectId.GetGlobalObjectIdSlow(this);

        return "scene:" + id.ToString();
    }

    /// <summary>
    /// Sử dụng chỉ số sibling của từng cấp.
    /// Tránh trùng khi có nhiều Tilemap tên Grass.
    /// </summary>
    private static string GetRelativeHierarchyPath(
        Transform node,
        Transform root)
    {
        List<int> indices = new List<int>();

        Transform current = node;

        while (current && current != root)
        {
            indices.Add(current.GetSiblingIndex());
            current = current.parent;
        }

        indices.Reverse();

        return indices.Count == 0
            ? "root"
            : string.Join("_", indices);
    }

    private static string MakeSafeAssetName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "Tilemap";

        char[] chars = name.ToCharArray();

        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];

            if (!char.IsLetterOrDigit(c) &&
                c != '_' &&
                c != '-')
            {
                chars[i] = '_';
            }
        }

        return new string(chars);
    }

    /// <summary>
    /// FNV-1a: tạo mã ổn định giữa các
    /// lần mở Unity, không dùng GetHashCode().
    /// </summary>
    private static uint StableHash(string value)
    {
        unchecked
        {
            uint hash = 2166136261u;

            foreach (char c in value)
            {
                hash ^= c;
                hash *= 16777619u;
            }

            return hash;
        }
    }

#endif

    // ===================================
    // TRIANGULATE
    // ===================================

    /// <summary>
    /// Ear clipping cho Physics Shape.
    /// Giữ thuật toán từ bản gốc để không
    /// thay đổi cách tạo tam giác Collider.
    /// </summary>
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
            Vector2 b = points[(i + 1) % count];

            area +=
                a.x * b.y - b.x * a.y;
        }

        if (Mathf.Abs(area) < 0.000001f)
            return null;

        float winding = Mathf.Sign(area);

        List<int> remaining =
            new List<int>();

        List<int> result =
            new List<int>();

        for (int i = 0; i < count; i++)
            remaining.Add(i);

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
                        points[id], a, b, c))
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
