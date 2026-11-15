
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector quản lý toàn bộ Sprite Animation của Zimbo.
///
/// Idle, Walk, First-Attack và Death được gán
/// trong cùng một Visual Data.
///
/// M04/1: bổ sung First-Attack bốn hướng
/// và Auto Find Sprite Sheet tương ứng.
///
/// Không ghi đè những mảng Sprite đã có frame.
/// </summary>
[CustomEditor(typeof(ZimboEnemyVisualData))]
public class ZimboEnemyVisualDataEditor : Editor
{
    private static readonly string[] Directions =
    {
        "down", "up", "left", "right"
    };

    private static readonly string[] Labels =
    {
        "DOWN", "UP", "LEFT", "RIGHT"
    };

    // Thứ tự các cột phải khớp FrameFields,
    // SourceFields và AnimationLabels.
    //
    // 0: Idle
    // 1: Walk
    // 2: First-Attack
    // 3: First Death
    // 4: Second Death
    private static readonly string[,] SheetNames =
    {
        {
            "Zombie_Small_Down_Idle-Sheet6",
            "Zombie_Small_Down_walk-Sheet6",
            "Zombie_Small_Down_First-Attack-Sheet4",
            null,
            null
        },
        {
            "Zombie_Small_Up_Idle-Sheet6",
            "Zombie_Small_Up_Walk-Sheet6",
            "Zombie_Small_Up_First-Attack-Sheet4",
            null,
            null
        },
        {
            "Zombie_Small_Side-left_Idle-Sheet6",
            "Zombie_Small_Side-left_Walk-Sheet6",
            "Zombie_Small_Side-left_First-Attack-Sheet4",
            "Zombie_Small_Side-left_First-Death-Sheet6",
            "Zombie_Small_Side-left_Second-Death-Sheet7"
        },
        {
            "Zombie_Small_Side_Idle-Sheet6",
            "Zombie_Small_Side_Walk-Sheet6",
            "Zombie_Small_Side_First-Attack-Sheet4",
            "Zombie_Small_Side_First-Death-Sheet6",
            "Zombie_Small_Side_Second-Death-Sheet7"
        }
    };

    private static readonly string[] FrameFields =
    {
        "idle",
        "walk",
        "firstAttack",
        "firstDeath",
        "secondDeath"
    };

    private static readonly string[] SourceFields =
    {
        "idleSource",
        "walkSource",
        "firstAttackSource",
        "firstDeathSource",
        "secondDeathSource"
    };

    private static readonly string[] AnimationLabels =
    {
        "Idle",
        "Walk",
        "First-Attack",
        "First Death",
        "Second Death"
    };

    private readonly bool[] directionOpen =
    {
        true, false, false, false
    };

    // 4 hướng, 5 nhóm animation.
    private readonly bool[,] previewOpen =
        new bool[4, 5];

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField(
            "ZIMBO - ENEMY VISUAL DATA",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(8);

        EditorGUILayout.HelpBox(
            "Nguồn Sprite Animation duy nhất của Zimbo.\n" +
            "Idle, Walk, First-Attack: 4 hướng.\n" +
            "First/Second Death: chỉ Left và Right.\n\n" +
            "Kéo Sprite Sheet vào từng ô để tự gán frame.\n" +
            "Auto Find chỉ gán phần còn thiếu.\n" +
            "Những frame đã gán trước đó được giữ nguyên.\n\n" +
            "M04/1: Zombie_Small sử dụng First-Attack.\n" +
            "Damage Frame và Attack FPS chỉnh ở " +
            "ZimboEnemyAttack, không đặt Sprite tại đó.",
            MessageType.Info
        );

        if (GUILayout.Button(
            new GUIContent(
                "AUTO FIND MISSING SPRITE SHEETS",
                "Tìm tất cả Sprite Sheet Idle, Walk, " +
                "First-Attack và Death còn thiếu.\n" +
                "Chỉ gán khi mảng Sprite tương ứng trống.\n" +
                "Không ghi đè các frame đã chỉnh thủ công."
            ),
            GUILayout.Height(32)))
        {
            int count = AutoFindMissing();

            serializedObject.ApplyModifiedProperties();

            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();

            Debug.Log(
                "[Zimbo Enemy Visual] " +
                "Đã gán thêm " + count +
                " Sprite Sheets. " +
                "Các frame cũ được giữ nguyên."
            );

            serializedObject.Update();
        }

        EditorGUILayout.Space(8);

        for (int i = 0; i < Directions.Length; i++)
            DrawDirection(i);

        if (serializedObject.ApplyModifiedProperties())
            EditorUtility.SetDirty(target);
    }

    /// <summary>
    /// Vẽ toàn bộ các animation của một hướng.
    /// Down/Up không hiển thị Death vì asset hiện tại
    /// chỉ cung cấp Death cho hướng bên.
    /// </summary>
    private void DrawDirection(int index)
    {
        EditorGUILayout.Space(5);

        directionOpen[index] = EditorGUILayout.Foldout(
            directionOpen[index],
            new GUIContent(
                Labels[index],
                "Mở nhóm Sprite Animation hướng " +
                Labels[index] + ".\n" +
                "Mọi frame thuộc hướng này " +
                "được quản lý trong cùng Visual Data."
            ),
            true
        );

        if (!directionOpen[index])
            return;

        SerializedProperty group =
            serializedObject.FindProperty(
                Directions[index]
            );

        if (group == null)
            return;

        EditorGUI.indentLevel++;

        DrawAnimation(group, index, 0);
        DrawAnimation(group, index, 1);

        // First-Attack được dùng ở cả bốn hướng.
        DrawAnimation(group, index, 2);

        // Giữ nguyên giới hạn Death của asset.
        if (index == 2 || index == 3)
        {
            EditorGUILayout.Space(4);

            DrawAnimation(group, index, 3);
            DrawAnimation(group, index, 4);
        }

        EditorGUI.indentLevel--;
    }

    /// <summary>
    /// Một nhóm gồm nguồn Sprite Sheet và các frame.
    /// Tất cả đều được ghi vào Visual Data,
    /// không ghi vào script Attack hoặc Movement.
    /// </summary>
    private void DrawAnimation(
        SerializedProperty group,
        int directionIndex,
        int animationIndex)
    {
        SerializedProperty frames =
            group.FindPropertyRelative(
                FrameFields[animationIndex]
            );

        SerializedProperty source =
            group.FindPropertyRelative(
                SourceFields[animationIndex]
            );

        if (frames == null || source == null)
            return;

        EditorGUILayout.BeginVertical(
            EditorStyles.helpBox
        );

        EditorGUILayout.LabelField(
            AnimationLabels[animationIndex],
            EditorStyles.boldLabel
        );

        EditorGUI.BeginChangeCheck();

        UnityEngine.Object selected =
            EditorGUILayout.ObjectField(
                new GUIContent(
                    "Sprite Sheet",
                    "Kéo Texture2D Sprite Sheet " +
                    "hoặc một Sprite thuộc sheet vào đây.\n" +
                    "Editor sẽ lấy tất cả các Sprite " +
                    "đã Slice trong sheet và sắp theo thứ tự.\n" +
                    "Chỉ thay đổi nhóm animation hiện tại."
                ),
                source.objectReferenceValue,
                typeof(UnityEngine.Object),
                false
            );

        if (EditorGUI.EndChangeCheck())
        {
            if (selected == null)
            {
                // Xóa tham chiếu nguồn không tự xóa
                // các frame đang được gán.
                source.objectReferenceValue = null;
            }
            else if (
                selected is Texture2D ||
                selected is Sprite)
            {
                if (FillFrames(selected, frames))
                    source.objectReferenceValue = selected;
            }
            else
            {
                Debug.LogWarning(
                    "[Zimbo Enemy Visual] " +
                    "Chỉ nhận Texture2D hoặc Sprite."
                );
            }
        }

        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField(
            "Frames: " + frames.arraySize,
            GUILayout.Width(100)
        );

        GUILayout.FlexibleSpace();

        if (source.objectReferenceValue != null)
        {
            if (GUILayout.Button(
                new GUIContent(
                    "Cập nhật",
                    "Đọc lại toàn bộ frame từ Sprite Sheet " +
                    "đang gán cho nhóm này.\n" +
                    "Có thể thay thế thứ tự frame " +
                    "đã chỉnh thủ công trong nhóm hiện tại.\n" +
                    "Không thay đổi các animation khác."
                ),
                GUILayout.Width(90)))
            {
                FillFrames(
                    source.objectReferenceValue,
                    frames
                );
            }
        }

        EditorGUILayout.EndHorizontal();

        previewOpen[
            directionIndex,
            animationIndex
        ] = EditorGUILayout.Foldout(
            previewOpen[
                directionIndex,
                animationIndex
            ],
            new GUIContent(
                "Xem / Chỉnh Frames",
                "Mở danh sách Sprite đã được gán.\n" +
                "Có thể chỉnh trực tiếp từng frame.\n" +
                "Thứ tự phần tử chính là " +
                "thứ tự phát animation."
            ),
            true
        );

        if (previewOpen[
            directionIndex,
            animationIndex])
        {
            EditorGUILayout.PropertyField(
                frames,
                new GUIContent(
                    "Sprites",
                    "Danh sách các frame trong Visual Data.\n" +
                    "Index 0 là frame đầu tiên.\n" +
                    "Thêm, xóa hoặc đổi thứ tự Sprite " +
                    "sẽ thay đổi animation tương ứng."
                ),
                true
            );
        }

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// Tự tìm các nhóm Sprite còn thiếu.
    /// Không ghi đè một mảng đã có Sprite.
    /// </summary>
    private int AutoFindMissing()
    {
        int assigned = 0;

        for (int direction = 0;
             direction < Directions.Length;
             direction++)
        {
            SerializedProperty group =
                serializedObject.FindProperty(
                    Directions[direction]
                );

            if (group == null)
                continue;

            for (int animation = 0;
                 animation < FrameFields.Length;
                 animation++)
            {
                string sheetName =
                    SheetNames[direction, animation];

                if (string.IsNullOrEmpty(sheetName))
                    continue;

                SerializedProperty frames =
                    group.FindPropertyRelative(
                        FrameFields[animation]
                    );

                SerializedProperty source =
                    group.FindPropertyRelative(
                        SourceFields[animation]
                    );

                if (frames == null || source == null)
                    continue;

                // Bảo vệ những animation đã setup.
                if (frames.arraySize > 0)
                    continue;

                Texture2D sheet =
                    FindSheet(sheetName);

                if (!sheet)
                    continue;

                if (!FillFrames(sheet, frames))
                    continue;

                source.objectReferenceValue = sheet;
                assigned++;
            }
        }

        return assigned;
    }

    /// <summary>
    /// Tìm Texture2D đúng tên.
    /// Không chọn kết quả gần đúng để tránh gán
    /// sprite thuộc animation hoặc nhân vật khác.
    /// </summary>
    private static Texture2D FindSheet(
        string exactName)
    {
        string[] guids = AssetDatabase.FindAssets(
            exactName + " t:Texture2D"
        );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            string name =
                Path.GetFileNameWithoutExtension(path);

            if (!string.Equals(
                name,
                exactName,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return AssetDatabase.LoadAssetAtPath<
                Texture2D
            >(path);
        }

        Debug.LogWarning(
            "[Zimbo Enemy Visual] Không tìm thấy: " +
            exactName
        );

        return null;
    }

    /// <summary>
    /// Lấy các Sprite đã Slice từ sheet.
    /// Sắp thứ tự theo hàng từ trên xuống,
    /// trong mỗi hàng từ trái sang phải.
    /// Giữ nguyên thuật toán sắp xếp đã có.
    /// </summary>
    private static bool FillFrames(
        UnityEngine.Object sheet,
        SerializedProperty frames)
    {
        string path = AssetDatabase.GetAssetPath(sheet);

        if (string.IsNullOrEmpty(path))
            return false;

        Sprite[] sprites =
            AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderByDescending(s => s.rect.y)
                .ThenBy(s => s.rect.x)
                .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogWarning(
                "[Zimbo Enemy Visual] " +
                "Sprite Sheet chưa Slice: " +
                path
            );

            return false;
        }

        frames.arraySize = sprites.Length;

        for (int i = 0; i < sprites.Length; i++)
        {
            frames.GetArrayElementAtIndex(i)
                .objectReferenceValue = sprites[i];
        }

        return true;
    }
}
