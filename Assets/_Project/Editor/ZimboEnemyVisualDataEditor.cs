
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom Inspector cho ZimboEnemyVisualData.
///
/// Mọi Sprite Animation được lưu trong Visual Data.
/// Tự xác định loại Zimbo dựa trên tên Visual Data:
/// - ZV_ZimboSmall -> Zombie_Small
/// - ZV_ZimboBig   -> Zombie_Big
/// - ZV_ZimboAxe   -> Zombie_Axe
///
/// Auto Find:
/// - Điền animation còn thiếu.
/// - Sửa Sprite nhầm loại sau khi duplicate Visual Data.
/// - Không ghi đè frame hợp lệ hoặc Sprite tùy chỉnh.
/// - Không lấy Sprite loại khác làm fallback.
/// - Giữ nguyên thứ tự animation và khả năng chỉnh tay.
/// </summary>
[CustomEditor(typeof(ZimboEnemyVisualData))]
public class ZimboEnemyVisualDataEditor : Editor
{
    private const string EnemyArtFolder =
        "Assets/_Project/Art/" +
        "PostApocalypse_AssetPack_v1.1.2/Enemies";

    /// <summary>
    /// Định nghĩa một animation trong Visual Data.
    /// Không lưu Sprite thật trong Editor.
    /// </summary>
    private struct AnimationDefinition
    {
        public string label;
        public string framesField;
        public string sourceField;
        public string sheetToken;

        public AnimationDefinition(
            string label,
            string framesField,
            string sourceField,
            string sheetToken)
        {
            this.label = label;
            this.framesField = framesField;
            this.sourceField = sourceField;
            this.sheetToken = sheetToken;
        }
    }

    private static readonly string[] DirectionFields =
    {
        "down",
        "up",
        "left",
        "right"
    };

    private static readonly string[] DirectionLabels =
    {
        "DOWN",
        "UP",
        "LEFT",
        "RIGHT"
    };

    // Tên hướng chính xác trong các Sprite Sheet.
    private static readonly string[] DirectionSheetTokens =
    {
        "Down",
        "Up",
        "Side-left",
        "Side"
    };

    private static readonly AnimationDefinition[] Animations =
    {
        new AnimationDefinition(
            "Idle",
            "idle",
            "idleSource",
            "Idle"
        ),

        new AnimationDefinition(
            "Walk",
            "walk",
            "walkSource",
            "Walk"
        ),

        new AnimationDefinition(
            "First-Attack",
            "firstAttack",
            "firstAttackSource",
            "First-Attack"
        ),

        new AnimationDefinition(
            "Second-Attack",
            "secondAttack",
            "secondAttackSource",
            "Second-Attack"
        ),

        new AnimationDefinition(
            "First Death",
            "firstDeath",
            "firstDeathSource",
            "First-Death"
        ),

        new AnimationDefinition(
            "Second Death",
            "secondDeath",
            "secondDeathSource",
            "Second-Death"
        )
    };

    // Lưu trạng thái đóng/mở Inspector.
    private readonly bool[] directionOpen =
    {
        true,
        false,
        false,
        false
    };

    private readonly bool[,] previewOpen =
        new bool[4, 6];

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField(
            "ZIMBO - ENEMY VISUAL DATA",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(8);

        string enemyType = ResolveEnemyType(
            target.name
        );

        if (string.IsNullOrEmpty(enemyType))
        {
            EditorGUILayout.HelpBox(
                "Không nhận diện được loại Zimbo.\n\n" +
                "Đặt tên Visual Data theo một trong ba dạng:\n" +
                "ZV_ZimboSmall\n" +
                "ZV_ZimboBig\n" +
                "ZV_ZimboAxe\n\n" +
                "Auto Find sẽ không hoạt động khi " +
                "chưa xác định được loại.",
                MessageType.Error
            );
        }
        else
        {
            EditorGUILayout.HelpBox(
                "Visual Data: " + target.name + "\n" +
                "Loại Sprite: " + enemyType + "\n\n" +
                "Auto Find tự tìm đúng sheet theo loại, " +
                "hướng và animation.\n" +
                "Có thể sửa các Sprite nhầm loại " +
                "do nhân bản từ Visual Data khác.\n" +
                "Frame hợp lệ và Sprite tùy chỉnh " +
                "được giữ nguyên.",
                MessageType.Info
            );

            if (GUILayout.Button(
                new GUIContent(
                    "AUTO FIND / SYNC " + enemyType.ToUpperInvariant(),
                    "Tự tìm Sprite Sheet theo đúng loại Zimbo.\n" +
                    "Điền các animation đang trống.\n" +
                    "Thay những frame lấy nhầm từ loại khác.\n" +
                    "Không ghi đè frame hợp lệ hoặc tùy chỉnh.\n" +
                    "Chỉ sửa Visual Data đang được chọn."
                ),
                GUILayout.Height(36)))
            {
                AutoFindAndSynchronize(enemyType);
            }
        }

        EditorGUILayout.Space(10);

        // Giữ nguyên Inspector quản lý từng hướng.
        for (int i = 0; i < DirectionFields.Length; i++)
        {
            DrawDirection(i);
        }

        if (serializedObject.ApplyModifiedProperties())
        {
            EditorUtility.SetDirty(target);
        }
    }

    /// <summary>
    /// Xác định loại từ tên asset.
    ///
    /// StartsWith cũng hỗ trợ tên có hậu tố,
    /// ví dụ ZV_ZimboBig_Test.
    ///
    /// Không mặc định Small khi tên không hợp lệ,
    /// vì làm vậy sẽ gán nhầm dữ liệu.
    /// </summary>
    private static string ResolveEnemyType(
        string visualDataName)
    {
        if (visualDataName.StartsWith(
            "ZV_ZimboSmall",
            StringComparison.OrdinalIgnoreCase))
        {
            return "Zombie_Small";
        }

        if (visualDataName.StartsWith(
            "ZV_ZimboBig",
            StringComparison.OrdinalIgnoreCase))
        {
            return "Zombie_Big";
        }

        if (visualDataName.StartsWith(
            "ZV_ZimboAxe",
            StringComparison.OrdinalIgnoreCase))
        {
            return "Zombie_Axe";
        }

        return null;
    }

    /// <summary>
    /// Hiển thị một hướng animation.
    ///
    /// Idle, Walk và Attack dùng 4 hướng.
    /// Death của asset hiện tại chỉ có Left và Right.
    /// </summary>
    private void DrawDirection(int directionIndex)
    {
        EditorGUILayout.Space(5);

        directionOpen[directionIndex] =
            EditorGUILayout.Foldout(
                directionOpen[directionIndex],
                new GUIContent(
                    DirectionLabels[directionIndex],
                    "Mở nhóm Sprite Animation hướng " +
                    DirectionLabels[directionIndex] + "."
                ),
                true
            );

        if (!directionOpen[directionIndex])
            return;

        SerializedProperty group =
            serializedObject.FindProperty(
                DirectionFields[directionIndex]
            );

        if (group == null)
            return;

        EditorGUI.indentLevel++;

        for (int animationIndex = 0;
             animationIndex < Animations.Length;
             animationIndex++)
        {
            if (!IsSupportedDirection(
                directionIndex,
                animationIndex))
            {
                continue;
            }

            DrawAnimation(
                group,
                directionIndex,
                animationIndex
            );
        }

        EditorGUI.indentLevel--;
    }

    /// <summary>
    /// Death chỉ dùng hướng Left và Right.
    /// Second-Attack không áp dụng cho Small V1.
    /// </summary>
    private bool IsSupportedDirection(
        int directionIndex,
        int animationIndex)
    {
        bool isDeath = animationIndex >= 4;
        bool isSecond = animationIndex == 3;
        bool isSmall =
            ResolveEnemyType(target.name) == "Zombie_Small";

        return (!isDeath || directionIndex >= 2) &&
               (!isSecond || !isSmall);
    }

    /// <summary>
    /// Hiển thị nguồn Sprite Sheet và mảng frame.
    /// Giữ thao tác kéo thả, cập nhật và chỉnh tay.
    /// </summary>
    private void DrawAnimation(
        SerializedProperty group,
        int directionIndex,
        int animationIndex)
    {
        AnimationDefinition definition =
            Animations[animationIndex];

        SerializedProperty frames =
            group.FindPropertyRelative(
                definition.framesField
            );

        SerializedProperty source =
            group.FindPropertyRelative(
                definition.sourceField
            );

        if (frames == null || source == null)
            return;

        EditorGUILayout.BeginVertical(
            EditorStyles.helpBox
        );

        EditorGUILayout.LabelField(
            definition.label,
            EditorStyles.boldLabel
        );

        EditorGUI.BeginChangeCheck();

        UnityEngine.Object selected =
            EditorGUILayout.ObjectField(
                new GUIContent(
                    "Sprite Sheet",
                    "Nguồn Sprite Sheet của animation này.\n" +
                    "Có thể kéo Texture2D hoặc Sprite thuộc sheet.\n" +
                    "Kéo thủ công sẽ cập nhật frame của nhóm này.\n" +
                    "Không sửa các animation khác."
                ),
                source.objectReferenceValue,
                typeof(UnityEngine.Object),
                false
            );

        if (EditorGUI.EndChangeCheck())
        {
            if (selected == null)
            {
                // Xóa nguồn nhưng giữ frame đã gán.
                source.objectReferenceValue = null;
            }
            else if (
                selected is Texture2D ||
                selected is Sprite)
            {
                if (FillFrames(selected, frames))
                {
                    source.objectReferenceValue =
                        selected;
                }
            }
            else
            {
                Debug.LogWarning(
                    "[Zimbo Visual Data] " +
                    "Chỉ nhận Texture2D hoặc Sprite.",
                    target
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
                    "Đọc lại frame từ Sprite Sheet đã gán.\n" +
                    "Thay thế frame trong nhóm hiện tại.\n" +
                    "Không ảnh hưởng các nhóm khác."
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
                "Xem và chỉnh danh sách Sprite.\n" +
                "Thứ tự phần tử quyết định thứ tự phát.\n" +
                "Frame đầu tiên có Index = 0."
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
                    "Danh sách Sprite của animation.\n" +
                    "Có thể thay đổi từng frame thủ công.\n" +
                    "Auto Find sẽ giữ nguyên frame " +
                    "hợp lệ và Sprite tùy chỉnh."
                ),
                true
            );
        }

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// Tìm và đồng bộ Sprite của đúng loại Zimbo.
    ///
    /// Khi duplicate Visual Data Small thành Big:
    /// - Frame Small bị nhận diện là sai loại.
    /// - Frame Big tương ứng được tự động thay thế.
    ///
    /// Những frame đúng loại hoặc Sprite tùy chỉnh
    /// không bị ghi đè.
    /// </summary>
    private void AutoFindAndSynchronize(
        string enemyType)
    {
        string folder =
            EnemyArtFolder + "/" + enemyType;

        if (!AssetDatabase.IsValidFolder(folder))
        {
            Debug.LogError(
                "[Zimbo Visual Data] " +
                "Không tồn tại thư mục Sprite: " +
                folder,
                target
            );

            return;
        }

        // Chỉ quét AssetDatabase một lần mỗi lần nhấn.
        List<Texture2D> sheets =
            CollectSpriteSheets(folder);

        int assignedCount = 0;
        int repairedCount = 0;
        int sourceUpdatedCount = 0;
        int missingCount = 0;

        for (int directionIndex = 0;
             directionIndex < DirectionFields.Length;
             directionIndex++)
        {
            SerializedProperty group =
                serializedObject.FindProperty(
                    DirectionFields[directionIndex]
                );

            if (group == null)
                continue;

            for (int animationIndex = 0;
                 animationIndex < Animations.Length;
                 animationIndex++)
            {
                if (!IsSupportedDirection(
                    directionIndex,
                    animationIndex))
                {
                    continue;
                }

                AnimationDefinition definition =
                    Animations[animationIndex];

                SerializedProperty frames =
                    group.FindPropertyRelative(
                        definition.framesField
                    );

                SerializedProperty source =
                    group.FindPropertyRelative(
                        definition.sourceField
                    );

                if (frames == null || source == null)
                    continue;

                // Ví dụ:
                // Zombie_Big_Down_Idle-Sheet6
                // Zombie_Axe_Side_First-Attack-Sheet7
                string expectedPrefix =
                    enemyType + "_" +
                    DirectionSheetTokens[directionIndex] +
                    "_" +
                    definition.sheetToken +
                    "-Sheet";

                bool hasFrames = frames.arraySize > 0;

                bool needsRepair =
                    HasMissingOrWrongFrames(
                        frames,
                        expectedPrefix
                    );

                bool needsSourceUpdate =
                    source.objectReferenceValue == null ||
                    IsKnownWrongSource(
                        source.objectReferenceValue,
                        expectedPrefix
                    );

                // Đã có frame đúng loại và nguồn đúng:
                // tuyệt đối không ghi đè dữ liệu.
                if (!needsRepair &&
                    !needsSourceUpdate)
                {
                    continue;
                }

                Texture2D correctSheet =
                    FindMatchingSheet(
                        sheets,
                        expectedPrefix
                    );

                if (!correctSheet)
                {
                    // Nếu có Sprite chắc chắn sai loại,
                    // xóa chúng thay vì giữ Sprite Small
                    // trong Visual Data Big.
                    if (hasFrames && needsRepair &&
                        HasKnownWrongFrames(
                            frames,
                            expectedPrefix))
                    {
                        frames.ClearArray();
                        source.objectReferenceValue = null;
                    }

                    missingCount++;
                    continue;
                }

                if (needsRepair)
                {
                    bool success = FillFrames(
                        correctSheet,
                        frames
                    );

                    if (!success)
                    {
                        missingCount++;
                        continue;
                    }

                    source.objectReferenceValue =
                        correctSheet;

                    if (hasFrames)
                        repairedCount++;
                    else
                        assignedCount++;
                }
                else if (needsSourceUpdate)
                {
                    // Mảng frame đang hợp lệ.
                    // Chỉ sửa nguồn bị trống hoặc nhầm.
                    source.objectReferenceValue =
                        correctSheet;

                    sourceUpdatedCount++;
                }
            }
        }

        serializedObject.ApplyModifiedProperties();

        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo Visual Data] " +
            target.name + " / " + enemyType +
            "\nGán mới: " + assignedCount +
            "\nSửa frame nhầm loại: " + repairedCount +
            "\nCập nhật nguồn: " + sourceUpdatedCount +
            "\nKhông tìm thấy sheet: " + missingCount,
            target
        );

        serializedObject.Update();
    }

    /// <summary>
    /// Đọc toàn bộ Texture2D PNG của đúng thư mục Zimbo.
    ///
    /// Không quét thư mục Zombie khác.
    /// Không lấy GIF hoặc Texture ngoài thư mục
    /// Sprite Sheet của loại đã chọn.
    /// </summary>
    private static List<Texture2D> CollectSpriteSheets(
        string folder)
    {
        List<Texture2D> results =
            new List<Texture2D>();

        string[] guids = AssetDatabase.FindAssets(
            "t:Texture2D",
            new[] { folder }
        );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            if (!string.Equals(
                Path.GetExtension(path),
                ".png",
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string directory =
                Path.GetDirectoryName(path);

            if (string.IsNullOrEmpty(directory))
                continue;

            directory =
                directory.Replace('\\', '/');

            // Chỉ nhận PNG nằm trực tiếp trong
            // thư mục của loại Zimbo.
            if (!string.Equals(
                directory,
                folder,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Texture2D texture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    path
                );

            if (texture)
                results.Add(texture);
        }

        return results;
    }

    /// <summary>
    /// Kiểm tra tên Sheet chính xác theo loại,
    /// hướng và animation.
    ///
    /// Không phân biệt chữ hoa/chữ thường:
    /// hỗ trợ tên "walk" trong asset Small.
    ///
    /// Phần sau "-Sheet" bắt buộc là số frame.
    /// </summary>
    private static bool MatchesExpectedSheet(
        string actualName,
        string expectedPrefix)
    {
        if (!actualName.StartsWith(
            expectedPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string frameCountText =
            actualName.Substring(
                expectedPrefix.Length
            );

        return int.TryParse(
            frameCountText,
            out int frameCount
        ) && frameCount > 0;
    }

    /// <summary>
    /// Tìm đúng sheet dựa trên prefix.
    /// Không trả về kết quả gần đúng.
    ///
    /// Nếu tồn tại nhiều sheet cùng khớp một
    /// animation, từ chối tự gán để tránh nhầm.
    /// </summary>
    private static Texture2D FindMatchingSheet(
        List<Texture2D> sheets,
        string expectedPrefix)
    {
        Texture2D found = null;

        foreach (Texture2D sheet in sheets)
        {
            if (!sheet)
                continue;

            if (!MatchesExpectedSheet(
                sheet.name,
                expectedPrefix))
            {
                continue;
            }

            if (found)
            {
                Debug.LogWarning(
                    "[Zimbo Visual Data] " +
                    "Có nhiều Sprite Sheet khớp " +
                    expectedPrefix +
                    ". Không tự chọn để tránh gán nhầm."
                );

                return null;
            }

            found = sheet;
        }

        return found;
    }

    /// <summary>
    /// Kiểm tra mảng frame đang trống,
    /// có phần tử null hoặc chứa Sprite thuộc
    /// sai loại/sai hướng/sai animation.
    ///
    /// Sprite tùy chỉnh không mang tên Zombie_*
    /// được giữ nguyên.
    /// </summary>
    private static bool HasMissingOrWrongFrames(
        SerializedProperty frames,
        string expectedPrefix)
    {
        if (frames.arraySize == 0)
            return true;

        for (int i = 0; i < frames.arraySize; i++)
        {
            Sprite sprite =
                frames.GetArrayElementAtIndex(i)
                    .objectReferenceValue as Sprite;

            if (!sprite)
                return true;

            if (IsKnownWrongSource(
                sprite,
                expectedPrefix))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Xác định có ít nhất một frame từ
    /// sai loại hoặc sai animation đã biết.
    /// </summary>
    private static bool HasKnownWrongFrames(
        SerializedProperty frames,
        string expectedPrefix)
    {
        for (int i = 0; i < frames.arraySize; i++)
        {
            UnityEngine.Object sprite =
                frames.GetArrayElementAtIndex(i)
                    .objectReferenceValue;

            if (sprite &&
                IsKnownWrongSource(
                    sprite,
                    expectedPrefix))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Chỉ coi nguồn là sai khi nó rõ ràng
    /// thuộc một Sprite Sheet Zombie_* khác
    /// với animation đang cần.
    ///
    /// Không tự coi Sprite tùy chỉnh là sai.
    /// </summary>
    private static bool IsKnownWrongSource(
        UnityEngine.Object source,
        string expectedPrefix)
    {
        if (!source)
            return false;

        string path =
            AssetDatabase.GetAssetPath(source);

        if (string.IsNullOrEmpty(path))
            return false;

        string currentName =
            Path.GetFileNameWithoutExtension(path);

        if (!currentName.StartsWith(
            "Zombie_",
            StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !MatchesExpectedSheet(
            currentName,
            expectedPrefix
        );
    }

    /// <summary>
    /// Đọc các Sprite đã Slice từ sheet.
    ///
    /// Thứ tự:
    /// - Hàng phía trên trước.
    /// - Trong mỗi hàng, trái sang phải.
    ///
    /// Giữ nguyên thuật toán sắp xếp của Editor cũ.
    /// </summary>
    private static bool FillFrames(
        UnityEngine.Object sheet,
        SerializedProperty frames)
    {
        string path =
            AssetDatabase.GetAssetPath(sheet);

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
                "[Zimbo Visual Data] " +
                "Sprite Sheet chưa Slice: " + path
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
