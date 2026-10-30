
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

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

    private static readonly string[,] SheetNames =
    {
        {
            "Zombie_Small_Down_Idle-Sheet6",
            "Zombie_Small_Down_walk-Sheet6",
            null,
            null
        },
        {
            "Zombie_Small_Up_Idle-Sheet6",
            "Zombie_Small_Up_Walk-Sheet6",
            null,
            null
        },
        {
            "Zombie_Small_Side-left_Idle-Sheet6",
            "Zombie_Small_Side-left_Walk-Sheet6",
            "Zombie_Small_Side-left_First-Death-Sheet6",
            "Zombie_Small_Side-left_Second-Death-Sheet7"
        },
        {
            "Zombie_Small_Side_Idle-Sheet6",
            "Zombie_Small_Side_Walk-Sheet6",
            "Zombie_Small_Side_First-Death-Sheet6",
            "Zombie_Small_Side_Second-Death-Sheet7"
        }
    };

    private static readonly string[] FrameFields =
    {
        "idle",
        "walk",
        "firstDeath",
        "secondDeath"
    };

    private static readonly string[] SourceFields =
    {
        "idleSource",
        "walkSource",
        "firstDeathSource",
        "secondDeathSource"
    };

    private static readonly string[] AnimationLabels =
    {
        "Idle",
        "Walk",
        "First Death",
        "Second Death"
    };

    private readonly bool[] directionOpen =
    {
        true, false, false, false
    };

    private readonly bool[,] previewOpen =
        new bool[4, 4];

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField(
            "ZIMBO - ENEMY VISUAL DATA",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(8);

        EditorGUILayout.HelpBox(
            "Idle/Walk: 4 huong.\n" +
            "First/Second Death: chi Left va Right.\n\n" +
            "Keo Sprite Sheet vao o tuong ung " +
            "de gan frame tu dong.\n" +
            "Cac animation da gan se duoc giu nguyen " +
            "khi su dung Auto Find.",
            MessageType.Info
        );

        if (GUILayout.Button(
            "AUTO FIND MISSING SPRITE SHEETS",
            GUILayout.Height(32)))
        {
            int count = AutoFindMissing();

            serializedObject.ApplyModifiedProperties();

            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();

            Debug.Log(
                "[Zimbo Enemy Visual] " +
                "Da gan them " + count +
                " Sprite Sheets. " +
                "Cac frame cu duoc giu nguyen."
            );

            serializedObject.Update();
        }

        EditorGUILayout.Space(8);

        for (int i = 0; i < Directions.Length; i++)
            DrawDirection(i);

        if (serializedObject.ApplyModifiedProperties())
            EditorUtility.SetDirty(target);
    }

    private void DrawDirection(int index)
    {
        EditorGUILayout.Space(5);

        directionOpen[index] = EditorGUILayout.Foldout(
            directionOpen[index],
            Labels[index],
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

        // Chỉ Left và Right mới có Death.
        if (index == 2 || index == 3)
        {
            EditorGUILayout.Space(4);

            DrawAnimation(group, index, 2);
            DrawAnimation(group, index, 3);
        }

        EditorGUI.indentLevel--;
    }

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
                "Sprite Sheet",
                source.objectReferenceValue,
                typeof(UnityEngine.Object),
                false
            );

        if (EditorGUI.EndChangeCheck())
        {
            if (selected == null)
            {
                // Xóa nguồn không tự xóa các frame
                // đã được gán trước đây.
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
                    "Chi nhan Texture2D hoac Sprite."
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
                "Cap nhat",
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
            "Xem / Chinh Frames",
            true
        );

        if (previewOpen[
            directionIndex,
            animationIndex])
        {
            EditorGUILayout.PropertyField(
                frames,
                new GUIContent("Sprites"),
                true
            );
        }

        EditorGUILayout.EndVertical();
    }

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
                 animation < 4;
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

                // Không thay đổi animation đã có frame.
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
            "[Zimbo Enemy Visual] Khong tim thay: " +
            exactName
        );

        return null;
    }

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
                "Sprite Sheet chua Slice: " +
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
