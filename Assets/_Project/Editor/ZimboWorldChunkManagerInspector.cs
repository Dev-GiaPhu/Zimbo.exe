
#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector trực quan cho luật kề Chunk.
///
/// Cho phép bật/tắt từng cặp Chunk ngay trên
/// ZimboWorldChunkManager mà không cần sửa code.
///
/// Bảng đối xứng, không phân biệt A-B và B-A.
/// Những cặp không có trong danh sách cấm
/// được phép đứng cạnh nhau.
/// </summary>
[CustomEditor(typeof(ZimboWorldChunkManager))]
public sealed class ZimboWorldChunkManagerInspector : Editor
{
    private SerializedProperty chunkPrefabs;
    private SerializedProperty enabledRules;
    private SerializedProperty connectorId;
    private SerializedProperty blockedPairs;

    private bool showMatrix = true;

    private void OnEnable()
    {
        chunkPrefabs =
            serializedObject.FindProperty("chunkPrefabs");

        enabledRules =
            serializedObject.FindProperty(
                "enableAdjacencyRules"
            );

        connectorId =
            serializedObject.FindProperty(
                "universalConnectorChunkId"
            );

        blockedPairs =
            serializedObject.FindProperty(
                "blockedNeighborPairs"
            );
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawDefaultInspector();

        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField(
            "M07/2 - QUY TẮC KỀ CHUNK",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Đánh dấu: hai loại Chunk được phép đứng cạnh nhau.\n" +
            "Bỏ dấu: cấm hai loại Chunk đứng cạnh nhau.\n\n" +
            "Chỉ tính bốn hướng X/Z, không tính đường chéo.\n" +
            "Bảng đối xứng: A-B cũng chính là B-A.\n\n" +
            "Chunk chuyển tiếp phải luôn tương thích " +
            "với tất cả các loại Chunk.",
            MessageType.Info
        );

        if (chunkPrefabs == null ||
            enabledRules == null ||
            connectorId == null ||
            blockedPairs == null)
        {
            EditorGUILayout.HelpBox(
                "Không đọc được dữ liệu luật kề. " +
                "Kiểm tra phiên bản ZimboWorldChunkManager.",
                MessageType.Error
            );

            serializedObject.ApplyModifiedProperties();
            return;
        }

        List<string> ids = ReadChunkIds();

        if (ids.Count == 0)
        {
            EditorGUILayout.HelpBox(
                "Chưa thiết lập Chunk Prefabs.",
                MessageType.Warning
            );

            serializedObject.ApplyModifiedProperties();
            return;
        }

        string connector = connectorId.stringValue.Trim();

        if (enabledRules.boolValue)
        {
            if (!ids.Contains(connector))
            {
                EditorGUILayout.HelpBox(
                    "Chunk chuyển tiếp không tồn tại trong " +
                    "danh sách Chunk Prefabs.\n" +
                    "Hãy nhập một ID hợp lệ.",
                    MessageType.Error
                );
            }
        }

        showMatrix = EditorGUILayout.Foldout(
            showMatrix,
            "Bảng tương thích (" + ids.Count + " Chunk)",
            true
        );

        if (showMatrix)
        {
            DrawLegend(ids, connector);

            EditorGUILayout.Space(5);

            DrawMatrix(ids, connector);
        }

        if (enabledRules.boolValue)
        {
            EditorGUILayout.Space(5);

            EditorGUILayout.HelpBox(
                "Quy tắc mới chỉ dùng khi sinh Chunk chưa " +
                "khám phá. Chunk đã lưu không bị thay đổi.\n" +
                "Để kiểm thử phân bố mới hoàn toàn, " +
                "hãy tạo một World mới.",
                MessageType.None
            );
        }

        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>
    /// Đọc ID theo đúng thứ tự Chunk Prefabs.
    /// </summary>
    private List<string> ReadChunkIds()
    {
        List<string> ids = new List<string>();

        for (int i = 0; i < chunkPrefabs.arraySize; i++)
        {
            SerializedProperty option =
                chunkPrefabs.GetArrayElementAtIndex(i);

            SerializedProperty idProperty =
                option.FindPropertyRelative("id");

            if (idProperty == null ||
                string.IsNullOrWhiteSpace(
                    idProperty.stringValue))
            {
                continue;
            }

            string id = idProperty.stringValue.Trim();

            if (!ids.Contains(id))
                ids.Add(id);
        }

        return ids;
    }

    /// <summary>
    /// Hiển thị số thứ tự tương ứng với ID.
    /// </summary>
    private void DrawLegend(
        List<string> ids,
        string connector)
    {
        EditorGUILayout.LabelField(
            "CHỈ MỤC CHUNK",
            EditorStyles.miniBoldLabel
        );

        for (int i = 0; i < ids.Count; i++)
        {
            string suffix = ids[i] == connector
                ? "  [Chuyển tiếp]"
                : "";

            EditorGUILayout.LabelField(
                (i + 1).ToString("D2") +
                " - " + ids[i] + suffix,
                EditorStyles.miniLabel
            );
        }
    }

    /// <summary>
    /// Hiển thị ma trận cho phép/cấm.
    /// Mỗi ô là một cặp Chunk.
    /// </summary>
    private void DrawMatrix(
        List<string> ids,
        string connector)
    {
        int count = ids.Count;

        if (count > 12)
        {
            EditorGUILayout.HelpBox(
                "Bảng có nhiều hơn 12 loại Chunk.\n" +
                "Inspector hiện tại ưu tiên tối đa 12 loại " +
                "để bảng không bị quá rộng.",
                MessageType.Warning
            );
        }

        int displayedCount = Mathf.Min(count, 12);

        EditorGUILayout.BeginHorizontal();

        GUILayout.Space(35);

        for (int i = 0; i < displayedCount; i++)
        {
            GUILayout.Label(
                (i + 1).ToString("D2"),
                EditorStyles.miniLabel,
                GUILayout.Width(31)
            );
        }

        EditorGUILayout.EndHorizontal();

        for (int row = 0; row < displayedCount; row++)
        {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(
                (row + 1).ToString("D2"),
                EditorStyles.miniBoldLabel,
                GUILayout.Width(35)
            );

            for (int col = 0; col < displayedCount; col++)
            {
                string first = ids[row];
                string second = ids[col];

                bool blocked =
                    IsPairBlocked(first, second);

                bool allowed = !blocked;

                bool connectorPair =
                    first == connector ||
                    second == connector;

                // Không cho tạo quy tắc cấm mới
                // liên quan Chunk chuyển tiếp.
                // Nếu dữ liệu cũ đang cấm thì
                // vẫn cho bật lại để sửa lỗi.
                bool locked =
                    Application.isPlaying ||
                    (connectorPair && allowed);

                GUIContent content = new GUIContent(
                    "",
                    first + " / " + second + "\n" +
                    (allowed
                        ? "Được phép đứng cạnh nhau"
                        : "Không được phép đứng cạnh nhau")
                );

                using (new EditorGUI.DisabledScope(locked))
                {
                    EditorGUI.BeginChangeCheck();

                    bool newAllowed = GUILayout.Toggle(
                        allowed,
                        content,
                        GUILayout.Width(31)
                    );

                    if (EditorGUI.EndChangeCheck())
                    {
                        SetPairAllowed(
                            first,
                            second,
                            newAllowed
                        );
                    }
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(4);

        EditorGUILayout.LabelField(
            "Có dấu tích = Cho phép  |  Trống = Cấm",
            EditorStyles.miniLabel
        );

        if (count > displayedCount)
        {
            EditorGUILayout.HelpBox(
                "Chỉ hiển thị 12 loại đầu tiên. " +
                "Các loại còn lại mặc định cho phép " +
                "nếu không có quy tắc cấm đã lưu.",
                MessageType.Info
            );
        }
    }

    /// <summary>
    /// Kiểm tra danh sách cặp bị cấm.
    /// Thứ tự ID không ảnh hưởng kết quả.
    /// </summary>
    private bool IsPairBlocked(
        string first,
        string second)
    {
        for (int i = 0; i < blockedPairs.arraySize; i++)
        {
            SerializedProperty pair =
                blockedPairs.GetArrayElementAtIndex(i);

            SerializedProperty firstProperty =
                pair.FindPropertyRelative("firstChunkId");

            SerializedProperty secondProperty =
                pair.FindPropertyRelative("secondChunkId");

            if (firstProperty == null ||
                secondProperty == null)
            {
                continue;
            }

            string a = firstProperty.stringValue.Trim();
            string b = secondProperty.stringValue.Trim();

            if ((a == first && b == second) ||
                (a == second && b == first))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Thay đổi cặp tương thích.
    /// Không tạo hai bản A-B và B-A.
    /// </summary>
    private void SetPairAllowed(
        string first,
        string second,
        bool allowed)
    {
        if (allowed)
        {
            // Xóa tất cả bản cấm của cặp,
            // kể cả dữ liệu cũ bị trùng.
            for (int i = blockedPairs.arraySize - 1;
                 i >= 0;
                 i--)
            {
                SerializedProperty pair =
                    blockedPairs.GetArrayElementAtIndex(i);

                string a =
                    pair.FindPropertyRelative(
                        "firstChunkId"
                    ).stringValue.Trim();

                string b =
                    pair.FindPropertyRelative(
                        "secondChunkId"
                    ).stringValue.Trim();

                bool match =
                    (a == first && b == second) ||
                    (a == second && b == first);

                if (match)
                {
                    blockedPairs.DeleteArrayElementAtIndex(i);
                }
            }

            return;
        }

        if (IsPairBlocked(first, second))
            return;

        int index = blockedPairs.arraySize;
        blockedPairs.InsertArrayElementAtIndex(index);

        SerializedProperty newPair =
            blockedPairs.GetArrayElementAtIndex(index);

        newPair.FindPropertyRelative(
            "firstChunkId"
        ).stringValue = first;

        newPair.FindPropertyRelative(
            "secondChunkId"
        ).stringValue = second;
    }
}

#endif
