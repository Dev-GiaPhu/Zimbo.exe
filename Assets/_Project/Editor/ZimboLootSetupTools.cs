using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Công cụ thiết lập nguồn Loot (CORE-05/M11):
/// - Tạo Loot Table mẫu từ Item Database.
/// - Gắn vật chứa phá/mở được cho đối tượng đang chọn.
/// - Thêm điểm Loot trên mặt bàn/kệ/thùng đang chọn.
/// - Kiểm tra trùng Source ID trong Chunk prefab.
///
/// Thao tác trên đối tượng trong Scene hoặc trong Prefab Mode
/// (mở Chunk prefab rồi chọn đối tượng). Hỗ trợ Undo.
/// </summary>
public static class ZimboLootSetupTools
{
    private const string DatabasePath =
        "Assets/_Project/Data/Items/ZimboItemDatabase.asset";

    private const string LootFolder =
        "Assets/_Project/Data/Loot";

    private const string DefaultTablePath =
        LootFolder + "/ZimboLootTable_Default.asset";

    // ==================================================
    // LOOT TABLE
    // ==================================================

    [MenuItem("Tools/Zimbo/Loot/Tạo Loot Table mẫu từ Item Database")]
    private static void CreateDefaultLootTable()
    {
        ZimboItemDatabase database =
            AssetDatabase.LoadAssetAtPath<ZimboItemDatabase>(
                DatabasePath
            );

        if (!database)
        {
            EditorUtility.DisplayDialog(
                "Zimbo Loot",
                "Không tìm thấy Item Database tại:\n" +
                DatabasePath,
                "OK"
            );

            return;
        }

        if (AssetDatabase.LoadAssetAtPath<ZimboLootTable>(
            DefaultTablePath))
        {
            EditorUtility.DisplayDialog(
                "Zimbo Loot",
                "Loot Table mẫu đã tồn tại, không ghi đè:\n" +
                DefaultTablePath,
                "OK"
            );

            Selection.activeObject =
                AssetDatabase.LoadAssetAtPath<ZimboLootTable>(
                    DefaultTablePath
                );

            return;
        }

        if (!Directory.Exists(LootFolder))
        {
            Directory.CreateDirectory(LootFolder);
            AssetDatabase.Refresh();
        }

        ZimboLootTable table =
            ScriptableObject.CreateInstance<ZimboLootTable>();

        AssetDatabase.CreateAsset(table, DefaultTablePath);

        SerializedObject serialized =
            new SerializedObject(table);

        SerializedProperty entries =
            serialized.FindProperty("entries");

        entries.ClearArray();

        int index = 0;

        foreach (ZimboItemDefinition item in database.Items)
        {
            if (!item)
                continue;

            entries.InsertArrayElementAtIndex(index);

            SerializedProperty entry =
                entries.GetArrayElementAtIndex(index);

            entry.FindPropertyRelative("item")
                .objectReferenceValue = item;

            // Vũ khí để trọng số 0 (tắt sẵn), chỉnh tay
            // nếu muốn vũ khí rơi từ thùng.
            entry.FindPropertyRelative("weight")
                .intValue = item.IsWeapon ? 0 : 1;

            entry.FindPropertyRelative("minAmount")
                .intValue = 1;

            entry.FindPropertyRelative("maxAmount")
                .intValue = Mathf.Clamp(item.MaxStack, 1, 3);

            index++;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(table);
        AssetDatabase.SaveAssets();

        Selection.activeObject = table;
        EditorGUIUtility.PingObject(table);

        Debug.Log(
            "[Zimbo Loot] Đã tạo Loot Table mẫu với " + index +
            " vật phẩm: " + DefaultTablePath +
            ". Vũ khí có trọng số 0, hãy chỉnh lại theo cân bằng.",
            table
        );
    }

    // ==================================================
    // VẬT CHỨA
    // ==================================================

    [MenuItem("Tools/Zimbo/Loot/Gắn vật chứa PHÁ được cho đối tượng đang chọn")]
    private static void AddBreakableContainer()
    {
        AddContainer(ZimboLootContainer.AccessMode.Break);
    }

    [MenuItem("Tools/Zimbo/Loot/Gắn vật chứa MỞ được cho đối tượng đang chọn")]
    private static void AddOpenableContainer()
    {
        AddContainer(ZimboLootContainer.AccessMode.Open);
    }

    [MenuItem("Tools/Zimbo/Loot/Gắn vật chứa PHÁ được cho đối tượng đang chọn", true)]
    [MenuItem("Tools/Zimbo/Loot/Gắn vật chứa MỞ được cho đối tượng đang chọn", true)]
    [MenuItem("Tools/Zimbo/Loot/Thêm điểm Loot trên bề mặt đối tượng đang chọn", true)]
    private static bool ValidateSceneSelection()
    {
        foreach (GameObject target in Selection.gameObjects)
        {
            if (target && !EditorUtility.IsPersistent(target))
                return true;
        }

        return false;
    }

    private static void AddContainer(
        ZimboLootContainer.AccessMode mode)
    {
        ZimboLootTable defaultTable =
            AssetDatabase.LoadAssetAtPath<ZimboLootTable>(
                DefaultTablePath
            );

        int added = 0;

        foreach (GameObject target in Selection.gameObjects)
        {
            if (!target || EditorUtility.IsPersistent(target))
                continue;

            ZimboLootContainer container =
                target.GetComponent<ZimboLootContainer>();

            if (!container)
            {
                container =
                    Undo.AddComponent<ZimboLootContainer>(target);

                added++;
            }

            SerializedObject serialized =
                new SerializedObject(container);

            serialized.FindProperty("accessMode")
                .enumValueIndex = (int)mode;

            SerializedProperty table =
                serialized.FindProperty("lootTable");

            if (!table.objectReferenceValue && defaultTable)
                table.objectReferenceValue = defaultTable;

            SerializedProperty id =
                serialized.FindProperty("sourceId");

            if (string.IsNullOrWhiteSpace(id.stringValue))
                id.stringValue = BuildSuggestedId(target, "container");

            serialized.ApplyModifiedProperties();

            EditorUtility.SetDirty(target);
        }

        Debug.Log(
            "[Zimbo Loot] Đã thiết lập vật chứa (" + mode + ")" +
            " | Thêm mới=" + added +
            ". Collider của vật chứa phải thuộc Projectile Hit " +
            "Layers (súng) và Collision Mask của đạn để phá được."
        );
    }

    // ==================================================
    // ĐIỂM LOOT BỀ MẶT
    // ==================================================

    [MenuItem("Tools/Zimbo/Loot/Thêm điểm Loot trên bề mặt đối tượng đang chọn")]
    private static void AddSurfacePoint()
    {
        ZimboLootTable defaultTable =
            AssetDatabase.LoadAssetAtPath<ZimboLootTable>(
                DefaultTablePath
            );

        List<Object> created = new List<Object>();

        foreach (GameObject target in Selection.gameObjects)
        {
            if (!target || EditorUtility.IsPersistent(target))
                continue;

            Vector3 top = GetTopCenter(target);

            GameObject point =
                new GameObject("LootSurfacePoint");

            Undo.RegisterCreatedObjectUndo(
                point,
                "Add Loot Surface Point"
            );

            point.transform.SetParent(target.transform, false);
            point.transform.position = top;

            ZimboLootSurfacePoint surface =
                point.AddComponent<ZimboLootSurfacePoint>();

            SerializedObject serialized =
                new SerializedObject(surface);

            if (defaultTable)
            {
                serialized.FindProperty("lootTable")
                    .objectReferenceValue = defaultTable;
            }

            serialized.FindProperty("sourceId").stringValue =
                BuildSuggestedId(target, "surface");

            serialized.ApplyModifiedPropertiesWithoutUndo();

            created.Add(point);
        }

        if (created.Count > 0)
            Selection.objects = created.ToArray();

        Debug.Log(
            "[Zimbo Loot] Đã thêm " + created.Count +
            " điểm Loot bề mặt tại đỉnh Renderer/Collider. " +
            "Kéo điểm tới vị trí đẹp trên mặt bàn/kệ nếu cần."
        );
    }

    /// <summary>
    /// Đỉnh giữa của Collider (ưu tiên) hoặc Renderer.
    /// </summary>
    private static Vector3 GetTopCenter(GameObject target)
    {
        bool hasBounds = false;
        Bounds bounds = default;

        foreach (Collider collider in
            target.GetComponentsInChildren<Collider>())
        {
            if (collider.isTrigger)
                continue;

            if (!hasBounds)
            {
                bounds = collider.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(collider.bounds);
            }
        }

        if (!hasBounds)
        {
            foreach (Renderer renderer in
                target.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
        }

        if (!hasBounds)
            return target.transform.position;

        return new Vector3(
            bounds.center.x,
            bounds.max.y,
            bounds.center.z
        );
    }

    /// <summary>
    /// Gợi ý ID dễ đọc, không trùng với nguồn khác
    /// trong cùng gốc (Chunk prefab hoặc Scene root).
    /// </summary>
    private static string BuildSuggestedId(
        GameObject target,
        string kind)
    {
        Transform root = target.transform.root;

        HashSet<string> used = new HashSet<string>();

        foreach (ZimboLootSourceBase source in
            root.GetComponentsInChildren<ZimboLootSourceBase>(true))
        {
            string id =
                ZimboLootSourceBase.SanitizeId(
                    source.ManualSourceId
                );

            if (!string.IsNullOrEmpty(id))
                used.Add(id);
        }

        string baseName =
            kind + "_" +
            target.name.ToLowerInvariant().Replace(' ', '_');

        string candidate = baseName;
        int suffix = 1;

        while (used.Contains(candidate))
        {
            suffix++;
            candidate = baseName + "_" + suffix.ToString("00");
        }

        return ZimboLootSourceBase.SanitizeId(candidate) ??
               kind + "_" + suffix;
    }

    // ==================================================
    // KIỂM TRA TRÙNG ID
    // ==================================================

    [MenuItem("Tools/Zimbo/Loot/Kiểm tra trùng Source ID (Chunk đang chọn hoặc đang mở)")]
    private static void CheckDuplicateIds()
    {
        List<Transform> roots = new List<Transform>();

        UnityEditor.SceneManagement.PrefabStage stage =
            UnityEditor.SceneManagement.PrefabStageUtility
                .GetCurrentPrefabStage();

        if (stage != null && stage.prefabContentsRoot)
        {
            roots.Add(stage.prefabContentsRoot.transform);
        }
        else
        {
            foreach (GameObject selected in Selection.gameObjects)
            {
                if (selected && !roots.Contains(selected.transform))
                    roots.Add(selected.transform);
            }
        }

        if (roots.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Zimbo Loot",
                "Hãy mở Chunk prefab (Prefab Mode) hoặc chọn " +
                "gốc Chunk trong Hierarchy / Project.",
                "OK"
            );

            return;
        }

        int problems = 0;
        int checkedCount = 0;

        foreach (Transform root in roots)
        {
            Dictionary<string, ZimboLootSourceBase> seen =
                new Dictionary<string, ZimboLootSourceBase>();

            foreach (ZimboLootSourceBase source in
                root.GetComponentsInChildren<ZimboLootSourceBase>(true))
            {
                checkedCount++;

                string localId =
                    source.GetEditorLocalId(root);

                if (string.IsNullOrEmpty(localId))
                {
                    problems++;

                    Debug.LogError(
                        "[Zimbo Loot] Source ID quá dài hoặc " +
                        "không hợp lệ: " + source.name,
                        source
                    );

                    continue;
                }

                if (seen.TryGetValue(
                    localId,
                    out ZimboLootSourceBase other))
                {
                    problems++;

                    Debug.LogError(
                        "[Zimbo Loot] Trùng Source ID '" + localId +
                        "' giữa " + other.name + " và " +
                        source.name + " trong " + root.name,
                        source
                    );

                    continue;
                }

                seen.Add(localId, source);
            }
        }

        string message =
            "Đã kiểm tra " + checkedCount + " nguồn Loot.\n" +
            (problems == 0
                ? "Không có Source ID bị trùng."
                : "Có " + problems + " lỗi, xem Console.");

        Debug.Log("[Zimbo Loot] " + message.Replace('\n', ' '));

        EditorUtility.DisplayDialog(
            "Zimbo Loot",
            message,
            "OK"
        );
    }
}
