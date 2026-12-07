
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

public sealed class ZimboWorldNavigationBaker : EditorWindow
{
    private const string OutputFolder =
        "Assets/_Project/Navigation/Generated";

    private ZimboWorldChunkManager manager;
    private ZimboWorldNavigation navigation;

    // Bake từ công cụ khác (không hiện hộp thoại).
    private bool silent;

    /// <summary>
    /// Bake lại Navigation bằng Chunk Manager và World Navigation
    /// trong Scene đang mở, dùng thông số mặc định của cửa sổ.
    /// Trả về false nếu Scene đang mở không có hai đối tượng này.
    /// </summary>
    public static bool BakeWithOpenScene()
    {
        ZimboWorldChunkManager sceneManager =
            FindFirstObjectByType<ZimboWorldChunkManager>();

        ZimboWorldNavigation sceneNavigation =
            FindFirstObjectByType<ZimboWorldNavigation>();

        if (!sceneManager || !sceneNavigation)
            return false;

        ZimboWorldNavigationBaker baker =
            CreateInstance<ZimboWorldNavigationBaker>();

        baker.hideFlags = HideFlags.HideAndDontSave;
        baker.manager = sceneManager;
        baker.navigation = sceneNavigation;
        baker.silent = true;

        try
        {
            baker.BakeAll();
        }
        finally
        {
            DestroyImmediate(baker);
        }

        return true;
    }

    private float cellSize = 0.5f;
    private float agentRadius = 0.25f;
    private float agentHeight = 1.2f;

    [MenuItem(
        "Tools/Zimbo/World Navigation Baker"
    )]
    private static void OpenWindow()
    {
        GetWindow<ZimboWorldNavigationBaker>(
            "Zimbo Navigation Baker"
        );
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(
            "Zimbo World Navigation Baker",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space();

        manager = (ZimboWorldChunkManager)
            EditorGUILayout.ObjectField(
                new GUIContent(
                    "Chunk Manager",
                    "Chunk Manager dùng để lấy " +
                    "danh sách prefab và kích thước Chunk."
                ),
                manager,
                typeof(ZimboWorldChunkManager),
                true
            );

        navigation = (ZimboWorldNavigation)
            EditorGUILayout.ObjectField(
                new GUIContent(
                    "World Navigation",
                    "Component nhận dữ liệu điều hướng " +
                    "được Bake từ các prefab Chunk."
                ),
                navigation,
                typeof(ZimboWorldNavigation),
                true
            );

        EditorGUILayout.Space();

        EditorGUILayout.LabelField(
            "Thông số Bake",
            EditorStyles.boldLabel
        );

        cellSize = EditorGUILayout.FloatField(
            new GUIContent(
                "Cell Size",
                "Kích thước mỗi ô điều hướng.\n" +
                "Giá trị nhỏ giúp tăng độ chính xác " +
                "nhưng tăng dung lượng và chi phí A*."
            ),
            cellSize
        );

        agentRadius = EditorGUILayout.FloatField(
            new GUIContent(
                "Zimbo Radius",
                "Bán kính tránh vật cản của Zimbo.\n" +
                "Mặc định: 0.25."
            ),
            agentRadius
        );

        agentHeight = EditorGUILayout.FloatField(
            new GUIContent(
                "Zimbo Height",
                "Chiều cao kiểm tra vật cản.\n" +
                "Mặc định: 1.2."
            ),
            agentHeight
        );

        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Baker đọc Collider trong prefab Chunk, " +
            "xuất bitset điều hướng và đăng ký dữ liệu " +
            "vào ZimboWorldNavigation.\n\n" +
            "Dữ liệu được tạo một lần cho mỗi loại " +
            "Chunk, không phải mỗi tọa độ World.\n\n" +
            "Không chạy khi đang Play Mode.\n" +
            "Cần Bake lại nếu prefab hoặc Collider " +
            "thay đổi.",
            MessageType.Info
        );

        EditorGUILayout.Space();

        bool validConfiguration =
            manager != null &&
            navigation != null &&
            !EditorApplication.isPlaying;

        using (new EditorGUI.DisabledScope(
            !validConfiguration))
        {
            if (GUILayout.Button(
                "Bake All Chunk Navigation",
                GUILayout.Height(38)))
            {
                BakeAll();
            }
        }

        if (!manager)
        {
            EditorGUILayout.HelpBox(
                "Chưa chọn ZimboWorldChunkManager.",
                MessageType.Warning
            );
        }

        if (!navigation)
        {
            EditorGUILayout.HelpBox(
                "Chưa chọn ZimboWorldNavigation.",
                MessageType.Warning
            );
        }
    }

    private void OnEnable()
    {
        if (!manager)
        {
            manager =
                FindFirstObjectByType<
                    ZimboWorldChunkManager>();
        }

        if (!navigation)
        {
            navigation =
                FindFirstObjectByType<
                    ZimboWorldNavigation>();
        }
    }

    private void BakeAll()
    {
        if (!manager || !navigation)
        {
            Debug.LogError(
                "[Zimbo Baker] Thiếu Chunk Manager " +
                "hoặc World Navigation."
            );

            return;
        }

        cellSize = Mathf.Max(0.2f, cellSize);
        agentRadius = Mathf.Max(0f, agentRadius);
        agentHeight = Mathf.Max(0.1f, agentHeight);

        Vector2 size =
            manager.NavigationChunkSize;

        Vector2 localMinimum =
            manager.NavigationChunkLocalMinimum;

        if (size.x <= 0f || size.y <= 0f)
        {
            Debug.LogError(
                "[Zimbo Baker] Kích thước Chunk " +
                "không hợp lệ.",
                manager
            );

            return;
        }

        int columns = Mathf.Max(
            1,
            Mathf.CeilToInt(size.x / cellSize)
        );

        int rows = Mathf.Max(
            1,
            Mathf.CeilToInt(size.y / cellSize)
        );

        EnsureFolder(OutputFolder);

        SerializedObject serialized =
            new SerializedObject(manager);

        SerializedProperty prefabs =
            serialized.FindProperty("chunkPrefabs");

        if (prefabs == null || !prefabs.isArray)
        {
            Debug.LogError(
                "[Zimbo Baker] Không tìm thấy " +
                "danh sách chunkPrefabs.",
                manager
            );

            return;
        }

        if (prefabs.arraySize == 0)
        {
            Debug.LogError(
                "[Zimbo Baker] Chunk Manager " +
                "chưa có prefab Chunk.",
                manager
            );

            return;
        }

        List<ZimboChunkNavigationEntry> generated =
            new List<ZimboChunkNavigationEntry>();

        HashSet<string> usedIds =
            new HashSet<string>(
                StringComparer.Ordinal
            );

        for (int i = 0; i < prefabs.arraySize; i++)
        {
            SerializedProperty option =
                prefabs.GetArrayElementAtIndex(i);

            SerializedProperty idProperty =
                option.FindPropertyRelative("id");

            SerializedProperty prefabProperty =
                option.FindPropertyRelative("prefab");

            if (idProperty == null ||
                prefabProperty == null)
            {
                Debug.LogError(
                    "[Zimbo Baker] Dữ liệu Chunk " +
                    "không đúng định dạng tại vị trí " + i,
                    manager
                );

                return;
            }

            string id =
                idProperty.stringValue.Trim();

            GameObject prefab =
                prefabProperty.objectReferenceValue
                as GameObject;

            if (string.IsNullOrWhiteSpace(id) ||
                !prefab)
            {
                Debug.LogError(
                    "[Zimbo Baker] Chunk số " + i +
                    " thiếu ID hoặc Prefab.",
                    manager
                );

                return;
            }

            if (!usedIds.Add(id))
            {
                Debug.LogError(
                    "[Zimbo Baker] Trùng Chunk ID: " +
                    id,
                    manager
                );

                return;
            }

            // FIX CS0120:
            // TryBakePrefab là instance method.
            // Có thể sử dụng agentRadius và agentHeight
            // được cấu hình trong EditorWindow.
            if (!TryBakePrefab(
                id,
                prefab,
                size,
                localMinimum,
                columns,
                rows,
                out byte[] bits,
                out float groundHeight))
            {
                Debug.LogError(
                    "[Zimbo Baker] Bake thất bại: " +
                    id,
                    prefab
                );

                return;
            }

            string safeName =
                MakeSafeFileName(id);

            string path =
                OutputFolder + "/" +
                safeName + ".asset";

            ZimboChunkNavigationData data =
                AssetDatabase.LoadAssetAtPath<
                    ZimboChunkNavigationData>(path);

            if (!data)
            {
                data =
                    CreateInstance<
                        ZimboChunkNavigationData>();

                AssetDatabase.CreateAsset(
                    data,
                    path
                );
            }

            string hash = BuildHash(
                id,
                size,
                columns,
                rows,
                groundHeight,
                bits
            );

            data.SetBakedData(
                id,
                columns,
                rows,
                size.x,
                size.y,
                groundHeight,
                bits,
                hash
            );

            generated.Add(
                new ZimboChunkNavigationEntry
                {
                    chunkId = id,
                    data = data
                }
            );

            Debug.Log(
                "[Zimbo Baker] Baked: " + id +
                " | Grid: " +
                columns + "x" + rows +
                " | Size: " +
                bits.Length + " bytes" +
                " | Hash: " + hash,
                data
            );
        }

        // Chỉ cập nhật Navigation Catalog
        // khi mọi prefab đều Bake thành công.
        SerializedObject navSerialized =
            new SerializedObject(navigation);

        SerializedProperty entries =
            navSerialized.FindProperty("entries");

        if (entries == null || !entries.isArray)
        {
            Debug.LogError(
                "[Zimbo Baker] Không tìm thấy " +
                "Navigation Entries.",
                navigation
            );

            return;
        }

        entries.arraySize = generated.Count;

        for (int i = 0; i < generated.Count; i++)
        {
            SerializedProperty element =
                entries.GetArrayElementAtIndex(i);

            SerializedProperty entryId =
                element.FindPropertyRelative(
                    "chunkId"
                );

            SerializedProperty entryData =
                element.FindPropertyRelative(
                    "data"
                );

            entryId.stringValue =
                generated[i].chunkId;

            entryData.objectReferenceValue =
                generated[i].data;
        }

        navSerialized.ApplyModifiedProperties();

        EditorUtility.SetDirty(navigation);

        navigation.RebuildLookup();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[Zimbo Baker] Hoàn thành Bake " +
            generated.Count +
            " loại Chunk Navigation.",
            navigation
        );

        if (silent)
            return;

        EditorUtility.DisplayDialog(
            "Zimbo Navigation",
            "Đã Bake " +
            generated.Count +
            " loại Chunk.\n\n" +
            "Dữ liệu đã được đăng ký vào " +
            "ZimboWorldNavigation.",
            "OK"
        );
    }

    /// <summary>
    /// Xuất dữ liệu vật cản từ một Chunk prefab.
    ///
    /// KHÔNG STATIC:
    /// Cần truy cập các thông số được chỉnh
    /// trực tiếp trong EditorWindow:
    ///
    /// - agentRadius
    /// - agentHeight
    ///
    /// Đây là thay đổi chính sửa lỗi CS0120.
    /// </summary>
    private bool TryBakePrefab(
        string id,
        GameObject prefab,
        Vector2 chunkSize,
        Vector2 localMinimum,
        int columns,
        int rows,
        out byte[] bits,
        out float floorHeight)
    {
        bits = null;
        floorHeight = 0f;

        string path =
            AssetDatabase.GetAssetPath(prefab);

        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError(
                "[Zimbo Baker] Không tìm thấy " +
                "đường dẫn prefab: " + id
            );

            return false;
        }

        GameObject root = null;

        try
        {
            root =
                PrefabUtility.LoadPrefabContents(path);

            if (!root)
                return false;

            // Hệ thống Chunk hiện tại dùng lưới
            // XZ không xoay.
            // Không Bake sai dữ liệu khi prefab
            // có Rotation không tương thích.
            if (Quaternion.Angle(
                root.transform.rotation,
                Quaternion.identity
            ) > 0.01f)
            {
                Debug.LogError(
                    "[Zimbo Baker] Chunk có Rotation " +
                    "khác 0: " + id,
                    root
                );

                return false;
            }

            Collider[] colliders =
                root.GetComponentsInChildren<Collider>(
                    false
                );

            int groundLayer =
                LayerMask.NameToLayer("NavGround");

            if (groundLayer < 0)
            {
                Debug.LogError(
                    "[Zimbo Baker] Thiếu layer NavGround."
                );

                return false;
            }

            List<Collider> groundColliders =
                new List<Collider>();

            List<Collider> obstacles =
                new List<Collider>();

            float bestGroundArea = -1f;

            Collider mainGround = null;

            foreach (Collider collider in colliders)
            {
                if (!collider ||
                    !collider.enabled ||
                    collider.isTrigger)
                {
                    continue;
                }

                if (collider.gameObject.layer ==
                    groundLayer)
                {
                    groundColliders.Add(collider);

                    float area =
                        collider.bounds.size.x *
                        collider.bounds.size.z;

                    if (area > bestGroundArea)
                    {
                        bestGroundArea = area;
                        mainGround = collider;
                    }
                }
                else
                {
                    obstacles.Add(collider);
                }
            }

            if (!mainGround)
            {
                Debug.LogError(
                    "[Zimbo Baker] Không có Collider " +
                    "NavGround trong prefab: " +
                    id,
                    root
                );

                return false;
            }

            floorHeight =
                mainGround.bounds.max.y -
                root.transform.position.y;

            int count =
                columns * rows;

            bits =
                new byte[(count + 7) / 8];

            float stepX =
                chunkSize.x / columns;

            float stepZ =
                chunkSize.y / rows;

            // FIX CS0120:
            // agentRadius truy cập trực tiếp từ
            // instance của EditorWindow.
            float padding =
                agentRadius +
                Mathf.Sqrt(
                    stepX * stepX +
                    stepZ * stepZ
                ) * 0.5f +
                0.02f;

            for (int z = 0; z < rows; z++)
            {
                for (int x = 0; x < columns; x++)
                {
                    float px =
                        root.transform.position.x +
                        localMinimum.x +
                        (x + 0.5f) * stepX;

                    float pz =
                        root.transform.position.z +
                        localMinimum.y +
                        (z + 0.5f) * stepZ;

                    bool hasGround = false;

                    foreach (Collider ground
                             in groundColliders)
                    {
                        Bounds bounds =
                            ground.bounds;

                        if (px >= bounds.min.x &&
                            px <= bounds.max.x &&
                            pz >= bounds.min.z &&
                            pz <= bounds.max.z)
                        {
                            hasGround = true;
                            break;
                        }
                    }

                    bool blocked =
                        !hasGround;

                    if (!blocked)
                    {
                        foreach (Collider obstacle
                                 in obstacles)
                        {
                            Bounds bounds =
                                obstacle.bounds;

                            if (bounds.max.y <=
                                mainGround.bounds.max.y +
                                0.04f)
                            {
                                continue;
                            }

                            // FIX CS0120:
                            // agentHeight truy cập trực tiếp
                            // từ instance của EditorWindow.
                            if (bounds.min.y >=
                                mainGround.bounds.max.y +
                                agentHeight)
                            {
                                continue;
                            }

                            if (px <
                                    bounds.min.x - padding ||
                                px >
                                    bounds.max.x + padding ||
                                pz <
                                    bounds.min.z - padding ||
                                pz >
                                    bounds.max.z + padding)
                            {
                                continue;
                            }

                            Vector3 probe =
                                new Vector3(
                                    px,
                                    Mathf.Clamp(
                                        mainGround.bounds.max.y +
                                        0.5f,
                                        bounds.min.y,
                                        bounds.max.y
                                    ),
                                    pz
                                );

                            Vector3 nearest =
                                obstacle.ClosestPoint(probe);

                            float dx =
                                nearest.x - px;

                            float dz =
                                nearest.z - pz;

                            if (dx * dx + dz * dz <=
                                padding * padding)
                            {
                                blocked = true;
                                break;
                            }
                        }
                    }

                    if (!blocked)
                        continue;

                    int index =
                        z * columns + x;

                    bits[index >> 3] |=
                        (byte)(1 << (index & 7));
                }
            }

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo Baker] Exception: " +
                id + "\n" + exception
            );

            return false;
        }
        finally
        {
            if (root)
            {
                PrefabUtility.UnloadPrefabContents(
                    root
                );
            }
        }
    }

    /// <summary>
    /// Tạo SHA-256 cho dữ liệu điều hướng.
    ///
    /// Mã không phụ thuộc GetHashCode
    /// hoặc phiên làm việc Unity hiện tại.
    /// </summary>
    private static string BuildHash(
        string id,
        Vector2 size,
        int columns,
        int rows,
        float floorHeight,
        byte[] bits)
    {
        StringBuilder builder =
            new StringBuilder();

        builder.Append(id).Append('|');
        builder.Append(columns).Append('|');
        builder.Append(rows).Append('|');

        builder.Append(
            size.x.ToString(
                "R",
                System.Globalization.CultureInfo.InvariantCulture
            )
        ).Append('|');

        builder.Append(
            size.y.ToString(
                "R",
                System.Globalization.CultureInfo.InvariantCulture
            )
        ).Append('|');

        builder.Append(
            floorHeight.ToString(
                "R",
                System.Globalization.CultureInfo.InvariantCulture
            )
        );

        byte[] header =
            Encoding.UTF8.GetBytes(
                builder.ToString()
            );

        byte[] input =
            new byte[
                header.Length + bits.Length
            ];

        Buffer.BlockCopy(
            header,
            0,
            input,
            0,
            header.Length
        );

        Buffer.BlockCopy(
            bits,
            0,
            input,
            header.Length,
            bits.Length
        );

        using (SHA256 sha = SHA256.Create())
        {
            byte[] result =
                sha.ComputeHash(input);

            return BitConverter.ToString(result)
                .Replace("-", "")
                .ToLowerInvariant();
        }
    }

    private static string MakeSafeFileName(
        string name)
    {
        foreach (char invalid
                 in Path.GetInvalidFileNameChars())
        {
            name =
                name.Replace(invalid, '_');
        }

        return name;
    }

    /// <summary>
    /// Tạo các thư mục còn thiếu trong Assets.
    /// </summary>
    private static void EnsureFolder(
        string folder)
    {
        string[] parts =
            folder.Split('/');

        string current =
            parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next =
                current + "/" + parts[i];

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(
                    current,
                    parts[i]
                );
            }

            current = next;
        }
    }
}
#endif
