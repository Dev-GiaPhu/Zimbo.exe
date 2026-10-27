
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WeaponVisualData))]
public class WeaponVisualDataEditor : Editor
{
    private static readonly string[] DirectionNames =
    {
        "down", "up", "left", "right"
    };

    private static readonly string[] DirectionLabels =
    {
        "DOWN", "UP", "LEFT", "RIGHT"
    };

    private static readonly WeaponAnimationType[] GunAnimations =
    {
        WeaponAnimationType.Shoot,
        WeaponAnimationType.Reload
    };

    private static readonly WeaponAnimationType[] ShotgunAnimations =
    {
        WeaponAnimationType.Shoot,
        WeaponAnimationType.Racking,
        WeaponAnimationType.ReloadFirstPart,
        WeaponAnimationType.ReloadSecondPart,
        WeaponAnimationType.ReloadThirdPart
    };

    private static readonly WeaponAnimationType[] BatAnimations =
    {
        WeaponAnimationType.Attack
    };

    private readonly bool[] directionOpen =
    {
        true, false, false, false
    };

    private readonly Dictionary<string, bool> previewOpen =
        new Dictionary<string, bool>();

    private void OnEnable()
    {
        serializedObject.Update();

        SerializedProperty initialized =
            serializedObject.FindProperty("presetInitialized");

        SerializedProperty preset =
            serializedObject.FindProperty("weaponPreset");

        if (!initialized.boolValue)
        {
            string name = target.name.ToLowerInvariant();

            if (name.Contains("shotgun"))
            {
                preset.enumValueIndex =
                    (int)WeaponVisualPreset.Shotgun;
            }
            else if (name.Contains("pistol"))
            {
                preset.enumValueIndex =
                    (int)WeaponVisualPreset.Pistol;
            }
            else if (name.Contains("bat"))
            {
                preset.enumValueIndex =
                    (int)WeaponVisualPreset.Bat;
            }
            else
            {
                preset.enumValueIndex =
                    (int)WeaponVisualPreset.AK;
            }

            initialized.boolValue = true;
        }

        SyncAnimations();
        serializedObject.ApplyModifiedProperties();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField(
            "ZIMBO - WEAPON VISUAL DATA",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(8);

        DrawWeaponPreset();

        EditorGUILayout.Space(8);

        DrawGlobalFPS();

        EditorGUILayout.Space(8);

        EditorGUILayout.HelpBox(
            "Keo spritesheet goc vao tung animation. " +
            "Frame duoc gan tu dong va anh goc duoc giu lai.",
            MessageType.Info
        );

        for (int i = 0; i < DirectionNames.Length; i++)
        {
            DrawDirection(i);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawWeaponPreset()
    {
        SerializedProperty preset =
            serializedObject.FindProperty("weaponPreset");

        EditorGUI.BeginChangeCheck();

        EditorGUILayout.PropertyField(
            preset,
            new GUIContent("Weapon Type")
        );

        if (EditorGUI.EndChangeCheck())
        {
            SyncAnimations();
        }
    }

    private void DrawGlobalFPS()
    {
        SerializedProperty globalFPS =
            serializedObject.FindProperty(
                "globalFramesPerSecond"
            );

        EditorGUI.BeginChangeCheck();

        float fps = EditorGUILayout.FloatField(
            "Global FPS",
            globalFPS.floatValue
        );

        if (EditorGUI.EndChangeCheck())
        {
            globalFPS.floatValue = Mathf.Max(0.1f, fps);
            ApplyGlobalFPS();
        }

        if (GUILayout.Button("APPLY FPS TO ALL ANIMATIONS"))
        {
            ApplyGlobalFPS();
        }
    }

    private void ApplyGlobalFPS()
    {
        float fps = Mathf.Max(
            0.1f,
            serializedObject.FindProperty(
                "globalFramesPerSecond"
            ).floatValue
        );

        foreach (string directionName in DirectionNames)
        {
            SerializedProperty direction =
                serializedObject.FindProperty(directionName);

            SerializedProperty animations =
                direction.FindPropertyRelative("animations");

            for (int i = 0; i < animations.arraySize; i++)
            {
                SerializedProperty animation =
                    animations.GetArrayElementAtIndex(i);

                animation.FindPropertyRelative(
                    "framesPerSecond"
                ).floatValue = fps;
            }
        }
    }

    private void DrawDirection(int index)
    {
        EditorGUILayout.Space(6);

        directionOpen[index] = EditorGUILayout.Foldout(
            directionOpen[index],
            DirectionLabels[index],
            true
        );

        if (!directionOpen[index])
            return;

        EditorGUI.indentLevel++;

        string directionName = DirectionNames[index];

        SerializedProperty direction =
            serializedObject.FindProperty(directionName);

        DrawSheet(
            "Idle / Run",
            directionName + "_idle",
            direction.FindPropertyRelative("idleRunSource"),
            direction.FindPropertyRelative("idleRun"),
            null
        );

        SerializedProperty animations =
            direction.FindPropertyRelative("animations");

        WeaponAnimationType[] required =
            GetRequiredAnimations(index >= 2);

        foreach (WeaponAnimationType type in required)
        {
            SerializedProperty animation =
                FindAnimation(animations, type);

            if (animation == null)
                continue;

            DrawSheet(
                GetAnimationLabel(type),
                directionName + "_" + type,
                animation.FindPropertyRelative("sourceSheet"),
                animation.FindPropertyRelative("frames"),
                animation.FindPropertyRelative("framesPerSecond")
            );
        }

        EditorGUILayout.Space(4);

        EditorGUILayout.PropertyField(
            direction.FindPropertyRelative(
                "muzzleLocalPosition"
            ),
            new GUIContent("Muzzle Position")
        );

        EditorGUI.indentLevel--;
    }

    private void DrawSheet(
        string label,
        string key,
        SerializedProperty source,
        SerializedProperty frames,
        SerializedProperty fps)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.LabelField(
            label,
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
                source.objectReferenceValue = null;
                frames.ClearArray();
            }
            else if (
                selected is Sprite ||
                selected is Texture2D)
            {
                if (FillFrames(selected, frames))
                {
                    source.objectReferenceValue = selected;
                }
            }
            else
            {
                Debug.LogWarning(
                    "[Zimbo] Chi nhan Sprite hoac Texture2D."
                );
            }
        }

        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField(
            "Frames: " + frames.arraySize,
            GUILayout.Width(95)
        );

        if (fps != null)
        {
            EditorGUILayout.LabelField(
                "FPS",
                GUILayout.Width(25)
            );

            fps.floatValue = Mathf.Max(
                0.1f,
                EditorGUILayout.FloatField(
                    fps.floatValue,
                    GUILayout.Width(55)
                )
            );
        }

        GUILayout.FlexibleSpace();

        if (source.objectReferenceValue != null)
        {
            if (GUILayout.Button(
                "Cap nhat",
                GUILayout.Width(75)))
            {
                FillFrames(
                    source.objectReferenceValue,
                    frames
                );
            }
        }

        EditorGUILayout.EndHorizontal();

        if (!previewOpen.ContainsKey(key))
        {
            previewOpen[key] = false;
        }

        previewOpen[key] = EditorGUILayout.Foldout(
            previewOpen[key],
            "Xem Frames (" + frames.arraySize + ")",
            true
        );

        if (previewOpen[key])
        {
            EditorGUILayout.PropertyField(
                frames,
                new GUIContent("Sprites"),
                true
            );
        }

        EditorGUILayout.EndVertical();
    }

    private bool FillFrames(
        UnityEngine.Object source,
        SerializedProperty frames)
    {
        string path = AssetDatabase.GetAssetPath(source);

        if (string.IsNullOrEmpty(path))
            return false;

        UnityEngine.Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath(path);

        List<Sprite> sprites = new List<Sprite>();

        foreach (UnityEngine.Object asset in assets)
        {
            if (asset is Sprite sprite)
            {
                sprites.Add(sprite);
            }
        }

        if (sprites.Count == 0)
        {
            Debug.LogWarning(
                "[Zimbo] Chua tim thay Sprite da Slice: " +
                path
            );

            return false;
        }

        // Thu tu: tren xuong duoi, trai sang phai.
        sprites.Sort((a, b) =>
        {
            int row = b.rect.y.CompareTo(a.rect.y);

            if (row != 0)
                return row;

            return a.rect.x.CompareTo(b.rect.x);
        });

        frames.arraySize = sprites.Count;

        for (int i = 0; i < sprites.Count; i++)
        {
            frames.GetArrayElementAtIndex(i)
                .objectReferenceValue = sprites[i];
        }

        return true;
    }

    private void SyncAnimations()
    {
        float globalFPS = Mathf.Max(
            0.1f,
            serializedObject.FindProperty(
                "globalFramesPerSecond"
            ).floatValue
        );

        for (int d = 0; d < DirectionNames.Length; d++)
        {
            SerializedProperty direction =
                serializedObject.FindProperty(
                    DirectionNames[d]
                );

            SerializedProperty animations =
                direction.FindPropertyRelative("animations");

            WeaponAnimationType[] required =
                GetRequiredAnimations(d >= 2);

            // Xoa animation khong dung,
            // bao gom Reload1-4 cua Shotgun.
            HashSet<int> seen = new HashSet<int>();

            for (int i = animations.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty animation =
                    animations.GetArrayElementAtIndex(i);

                int typeIndex =
                    animation.FindPropertyRelative(
                        "type"
                    ).enumValueIndex;

                bool requiredType = false;

                foreach (WeaponAnimationType type in required)
                {
                    if ((int)type == typeIndex)
                    {
                        requiredType = true;
                        break;
                    }
                }

                if (!requiredType || !seen.Add(typeIndex))
                {
                    int oldSize = animations.arraySize;

                    animations.DeleteArrayElementAtIndex(i);

                    if (animations.arraySize == oldSize)
                    {
                        animations.DeleteArrayElementAtIndex(i);
                    }
                }
            }

            // Tu tao nhung animation con thieu.
            foreach (WeaponAnimationType type in required)
            {
                if (FindAnimation(animations, type) != null)
                    continue;

                int index = animations.arraySize;
                animations.arraySize++;

                SerializedProperty newAnimation =
                    animations.GetArrayElementAtIndex(index);

                newAnimation.FindPropertyRelative(
                    "type"
                ).enumValueIndex = (int)type;

                newAnimation.FindPropertyRelative(
                    "frames"
                ).ClearArray();

                newAnimation.FindPropertyRelative(
                    "sourceSheet"
                ).objectReferenceValue = null;

                newAnimation.FindPropertyRelative(
                    "framesPerSecond"
                ).floatValue = globalFPS;
            }
        }
    }

    private SerializedProperty FindAnimation(
        SerializedProperty animations,
        WeaponAnimationType type)
    {
        for (int i = 0; i < animations.arraySize; i++)
        {
            SerializedProperty animation =
                animations.GetArrayElementAtIndex(i);

            int value = animation.FindPropertyRelative(
                "type"
            ).enumValueIndex;

            if (value == (int)type)
                return animation;
        }

        return null;
    }

    private WeaponAnimationType[] GetRequiredAnimations(
        bool isSide)
    {
        WeaponVisualPreset preset =
            (WeaponVisualPreset)
            serializedObject.FindProperty(
                "weaponPreset"
            ).enumValueIndex;

        WeaponAnimationType[] baseTypes;

        switch (preset)
        {
            case WeaponVisualPreset.Shotgun:
                baseTypes = ShotgunAnimations;
                break;

            case WeaponVisualPreset.Bat:
                baseTypes = BatAnimations;
                break;

            default:
                baseTypes = GunAnimations;
                break;
        }

        if (!isSide)
            return baseTypes;

        // Death chi co Left va Right.
        WeaponAnimationType[] result =
            new WeaponAnimationType[baseTypes.Length + 1];

        baseTypes.CopyTo(result, 0);

        result[result.Length - 1] =
            WeaponAnimationType.Death;

        return result;
    }

    private string GetAnimationLabel(
        WeaponAnimationType type)
    {
        switch (type)
        {
            case WeaponAnimationType.ReloadFirstPart:
                return "Reload First Part";

            case WeaponAnimationType.ReloadSecondPart:
                return "Reload Second Part";

            case WeaponAnimationType.ReloadThirdPart:
                return "Reload Third Part";

            default:
                return type.ToString();
        }
    }
}
