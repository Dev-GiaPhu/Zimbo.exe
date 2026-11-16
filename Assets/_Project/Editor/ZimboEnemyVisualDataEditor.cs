
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom Inspector cho ZimboEnemyVisualData.
///
/// Tên nhân vật trong game:
/// - Zimbo Small
/// - Zimbo Big
/// - Zimbo Axe
///
/// Prefix của Sprite Sheet gốc trong asset pack:
/// - Zombie_Small
/// - Zombie_Big
/// - Zombie_Axe
///
/// Không đổi prefix asset gốc vì Auto Find dùng tên thật.
///
/// Auto Find:
/// - Điền animation còn thiếu.
/// - Sửa Sprite nhầm loại sau khi duplicate Visual Data.
/// - Không ghi đè frame hợp lệ hoặc Sprite tùy chỉnh.
/// - Không lấy Sprite loại khác làm fallback.
/// - Giữ nguyên thứ tự animation và khả năng chỉnh tay.
///
/// Zimbo Axe:
/// - Tìm animation cầm rìu ở thư mục gốc.
/// - Tìm animation không cầm rìu ở No-Axe.
/// - Tìm animation của vật thể rìu ở Axe.
/// - Dùng đúng Sheet Vertical cho Thrown Up/Down.
/// - Không tự gán Landing Up khi asset không cung cấp.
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

    // Các tên hướng thực tế trong Sprite Sheet gốc.
    private static readonly string[] DirectionSheetTokens =
    {
        "Down",
        "Up",
        "Side-left",
        "Side"
    };

    // Tên SerializedProperty của dữ liệu No-Axe.
    private static readonly string[] NoAxeDirectionFields =
    {
        "noAxeDown",
        "noAxeUp",
        "noAxeLeft",
        "noAxeRight"
    };

    // Tên SerializedProperty của vật thể rìu.
    private static readonly string[] AxeProjectileFields =
    {
        "axeDown",
        "axeUp",
        "axeLeft",
        "axeRight"
    };

    // Bộ animation cầm rìu, Small hoặc Big.
    // Giữ thứ tự và tên field của Editor hiện tại.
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

    // Animation khi Zimbo Axe không cầm rìu.
    private static readonly AnimationDefinition[] NoAxeAnimations =
    {
        new AnimationDefinition(
            "No-Axe Idle",
            "idle",
            "idleSource",
            "Idle"
        ),

        new AnimationDefinition(
            "No-Axe Walk",
            "walk",
            "walkSource",
            "Walk"
        ),

        new AnimationDefinition(
            "No-Axe First-Attack",
            "firstAttack",
            "firstAttackSource",
            "First-Attack"
        ),

        new AnimationDefinition(
            "Taking-Axe",
            "takingAxe",
            "takingAxeSource",
            "Taking-Axe"
        ),

        new AnimationDefinition(
            "No-Axe First Death",
            "firstDeath",
            "firstDeathSource",
            "First-Death"
        ),

        new AnimationDefinition(
            "No-Axe Second Death",
            "secondDeath",
            "secondDeathSource",
            "Second-Death"
        )
    };

    // Animation của chiếc rìu bay/tiếp đất.
    private static readonly AnimationDefinition[] AxeAnimations =
    {
        new AnimationDefinition(
            "Axe Thrown",
            "thrown",
            "thrownSource",
            "Thrown"
        ),

        new AnimationDefinition(
            "Axe Landing",
            "landing",
            "landingSource",
            "Landing"
        ),

        new AnimationDefinition(
            "Axe Landed",
            "landed",
            "landedSource",
            "Landed"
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

    private readonly bool[,] noAxePreviewOpen =
        new bool[4, 6];

    private readonly bool[,] axePreviewOpen =
        new bool[4, 3];

    private readonly bool[] noAxeOpen =
    {
        false, false, false, false
    };

    private readonly bool[] axeProjectileOpen =
    {
        false, false, false, false
    };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField(
            "ZIMBO - ENEMY VISUAL DATA",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(8);

        string enemyType = ResolveEnemyType(target.name);
        string displayName = GetDisplayEnemyName(enemyType);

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
                "Loại Zimbo: " + displayName + "\n\n" +
                "Auto Find tự tìm đúng Sheet theo loại, " +
                "hướng và animation.\n" +
                "Có thể sửa các Sprite nhầm loại " +
                "do nhân bản từ Visual Data khác.\n" +
                "Frame hợp lệ và Sprite tùy chỉnh " +
                "được giữ nguyên.",
                MessageType.Info
            );

            if (enemyType == "Zombie_Axe")
            {
                EditorGUILayout.HelpBox(
                    "Zimbo Axe có ba bộ dữ liệu:\n" +
                    "1. Cầm rìu: thư mục gốc.\n" +
                    "2. Không cầm rìu: No-Axe.\n" +
                    "3. Rìu đã ném: Axe.\n\n" +
                    "Auto Find xử lý cả ba bộ khi nhấn một lần.\n" +
                    "Tên file Sprite gốc không bị thay đổi.",
                    MessageType.Info
                );
            }

            if (GUILayout.Button(
                new GUIContent(
                    "AUTO FIND / SYNC " +
                    displayName.ToUpperInvariant(),
                    "Tự tìm Sprite Sheet theo đúng loại Zimbo.\n" +
                    "Điền các animation đang trống.\n" +
                    "Thay những frame lấy nhầm từ loại khác.\n" +
                    "Không ghi đè frame hợp lệ hoặc tùy chỉnh.\n" +
                    "Zimbo Axe: hỗ trợ cả No-Axe và Axe.\n" +
                    "Chỉ sửa Visual Data đang được chọn."
                ),
                GUILayout.Height(36)))
            {
                AutoFindAndSynchronize(enemyType);
            }
        }

        EditorGUILayout.Space(10);

        // Giữ Inspector quản lý từng hướng.
        for (int i = 0; i < DirectionFields.Length; i++)
        {
            DrawDirection(i, enemyType);
        }

        if (serializedObject.ApplyModifiedProperties())
        {
            EditorUtility.SetDirty(target);
        }
    }

    /// <summary>
    /// Tên game hiển thị cho người chỉnh Inspector.
    /// Không dùng prefix của Sprite Sheet làm tên nhân vật.
    /// </summary>
    private static string GetDisplayEnemyName(
        string enemyType)
    {
        switch (enemyType)
        {
            case "Zombie_Small":
                return "Zimbo Small";

            case "Zombie_Big":
                return "Zimbo Big";

            case "Zombie_Axe":
                return "Zimbo Axe";

            default:
                return "Zimbo";
        }
    }

    /// <summary>
    /// Xác định loại từ tên asset Visual Data.
    ///
    /// StartsWith hỗ trợ asset có hậu tố,
    /// ví dụ ZV_ZimboAxe_Test.
    ///
    /// Trả về prefix THỰC TẾ trong asset pack,
    /// không phải tên nhân vật trong game.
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
    /// Small và Big giữ nguyên các mục đang có.
    /// Zimbo Axe có thêm nhóm No-Axe và Axe.
    /// </summary>
    private void DrawDirection(
        int directionIndex,
        string enemyType)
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

        EditorGUILayout.LabelField(
            enemyType == "Zombie_Axe"
                ? "ZIMBO AXE — CẦM RÌU"
                : "ANIMATION CHÍNH",
            EditorStyles.boldLabel
        );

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

        if (enemyType == "Zombie_Axe")
        {
            DrawNoAxeDirection(directionIndex);
            DrawAxeProjectileDirection(directionIndex);
        }

        EditorGUI.indentLevel--;
    }

    /// <summary>
    /// Death chỉ dùng hướng Left và Right.
    /// Second-Attack không áp dụng cho Small V1.
    ///
    /// Điều kiện của các animation cũ được giữ nguyên.
    /// </summary>
    private bool IsSupportedDirection(
        int directionIndex,
        int animationIndex)
    {
        bool isDeath = animationIndex >= 4;
        bool isSecond = animationIndex == 3;

        bool isSmall =
            ResolveEnemyType(target.name) ==
            "Zombie_Small";

        return (!isDeath || directionIndex >= 2) &&
               (!isSecond || !isSmall);
    }

    /// <summary>
    /// Hiển thị animation khi Zimbo Axe đã ném rìu.
    ///
    /// Không cho Death Up/Down vì asset không có.
    /// </summary>
    private void DrawNoAxeDirection(
        int directionIndex)
    {
        EditorGUILayout.Space(8);

        noAxeOpen[directionIndex] =
            EditorGUILayout.Foldout(
                noAxeOpen[directionIndex],
                new GUIContent(
                    "ZIMBO AXE — KHÔNG CẦM RÌU",
                    "Nhóm Idle, Walk, First-Attack,\n" +
                    "Taking-Axe và Death của trạng thái No-Axe.\n" +
                    "Sprite chỉ lấy từ thư mục No-Axe."
                ),
                true
            );

        if (!noAxeOpen[directionIndex])
            return;

        SerializedProperty group =
            serializedObject.FindProperty(
                NoAxeDirectionFields[directionIndex]
            );

        if (group == null)
            return;

        EditorGUI.indentLevel++;

        for (int i = 0; i < NoAxeAnimations.Length; i++)
        {
            bool isDeath = i >= 4;

            if (isDeath && directionIndex < 2)
                continue;

            DrawAnimation(
                group,
                directionIndex,
                i,
                NoAxeAnimations,
                noAxePreviewOpen
            );
        }

        EditorGUI.indentLevel--;
    }

    /// <summary>
    /// Sprite của vật thể rìu.
    /// Không gắn chung với Renderer cơ thể Zimbo.
    /// </summary>
    private void DrawAxeProjectileDirection(
        int directionIndex)
    {
        EditorGUILayout.Space(8);

        axeProjectileOpen[directionIndex] =
            EditorGUILayout.Foldout(
                axeProjectileOpen[directionIndex],
                new GUIContent(
                    "ZIMBO AXE — RÌU BAY / TIẾP ĐẤT",
                    "Dữ liệu hình ảnh của rìu được ném ra.\n" +
                    "Thrown: bay.\n" +
                    "Landing: đang tiếp đất.\n" +
                    "Landed: đã nằm trên đất."
                ),
                true
            );

        if (!axeProjectileOpen[directionIndex])
            return;

        SerializedProperty group =
            serializedObject.FindProperty(
                AxeProjectileFields[directionIndex]
            );

        if (group == null)
            return;

        EditorGUI.indentLevel++;

        for (int i = 0; i < AxeAnimations.Length; i++)
        {
            // Asset thực tế không có Axe_Up_Landing-Sheet.
            // Không tạo dữ liệu giả hoặc lấy nhầm hướng Down.
            if (directionIndex == 1 && i == 1)
                continue;

            DrawAnimation(
                group,
                directionIndex,
                i,
                AxeAnimations,
                axePreviewOpen
            );
        }

        if (directionIndex == 1)
        {
            EditorGUILayout.HelpBox(
                "Asset gốc không cung cấp animation " +
                "Landing hướng Up.\n" +
                "Trường Landing Up được để trống.\n" +
                "M06/2 sẽ xử lý trường hợp này.",
                MessageType.Info
            );
        }

        EditorGUI.indentLevel--;
    }

    /// <summary>
    /// Wrapper giữ nguyên lệnh gọi của Editor cũ.
    /// </summary>
    private void DrawAnimation(
        SerializedProperty group,
        int directionIndex,
        int animationIndex)
    {
        DrawAnimation(
            group,
            directionIndex,
            animationIndex,
            Animations,
            previewOpen
        );
    }

    /// <summary>
    /// Hiển thị nguồn Sprite Sheet và mảng frame.
    /// Giữ thao tác kéo thả, cập nhật và chỉnh tay.
    ///
    /// Dùng chung cho bộ chính, No-Axe và Axe Projectile.
    /// </summary>
    private void DrawAnimation(
        SerializedProperty group,
        int directionIndex,
        int animationIndex,
        AnimationDefinition[] definitions,
        bool[,] previewState)
    {
        AnimationDefinition definition =
            definitions[animationIndex];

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
                    "Có thể kéo Texture2D hoặc Sprite thuộc Sheet.\n" +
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

        previewState[
            directionIndex,
            animationIndex
        ] = EditorGUILayout.Foldout(
            previewState[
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

        if (previewState[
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
    /// Giữ quy trình đã có:
    /// - Điền frame trống.
    /// - Sửa frame nhầm loại.
    /// - Giữ Sprite custom hợp lệ.
    ///
    /// Zimbo Axe sẽ quét thêm No-Axe và Axe.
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

        // Chỉ quét thư mục chính một lần mỗi lần nhấn.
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

                // Prefix THỰC TẾ của Sprite Sheet.
                // Không thay bằng tên game Zimbo.
                //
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
                    // trong Visual Data của Zimbo khác.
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

        // Chỉ mở rộng dữ liệu Zimbo Axe.
        // Không sửa cách Auto Find của Small và Big.
        if (enemyType == "Zombie_Axe")
        {
            SynchronizeAxeAdditionalAnimations(
                folder,
                ref assignedCount,
                ref repairedCount,
                ref sourceUpdatedCount,
                ref missingCount
            );
        }

        serializedObject.ApplyModifiedProperties();

        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo Visual Data] " +
            target.name + " / " +
            GetDisplayEnemyName(enemyType) +
            "\nGán mới: " + assignedCount +
            "\nSửa frame nhầm loại: " + repairedCount +
            "\nCập nhật nguồn: " + sourceUpdatedCount +
            "\nKhông tìm thấy Sheet: " + missingCount,
            target
        );

        serializedObject.Update();
    }

    /// <summary>
    /// Đồng bộ bộ No-Axe và hình ảnh của rìu bay.
    ///
    /// Không sửa animation cầm rìu vốn đã đồng bộ
    /// trong AutoFindAndSynchronize.
    /// </summary>
    private void SynchronizeAxeAdditionalAnimations(
        string axeRootFolder,
        ref int assignedCount,
        ref int repairedCount,
        ref int sourceUpdatedCount,
        ref int missingCount)
    {
        string noAxeFolder =
            axeRootFolder + "/No-Axe";

        string projectileFolder =
            axeRootFolder + "/Axe";

        if (!AssetDatabase.IsValidFolder(noAxeFolder))
        {
            Debug.LogError(
                "[Zimbo Axe] Thiếu thư mục: " +
                noAxeFolder,
                target
            );

            return;
        }

        if (!AssetDatabase.IsValidFolder(projectileFolder))
        {
            Debug.LogError(
                "[Zimbo Axe] Thiếu thư mục: " +
                projectileFolder,
                target
            );

            return;
        }

        // Quét chính xác hai thư mục bổ sung.
        // Không lấy Sprite từ Gif hoặc loại Zimbo khác.
        List<Texture2D> noAxeSheets =
            CollectSpriteSheets(noAxeFolder);

        List<Texture2D> projectileSheets =
            CollectSpriteSheets(projectileFolder);

        for (int directionIndex = 0;
             directionIndex < DirectionFields.Length;
             directionIndex++)
        {
            SerializedProperty noAxeGroup =
                serializedObject.FindProperty(
                    NoAxeDirectionFields[directionIndex]
                );

            if (noAxeGroup != null)
            {
                for (int animationIndex = 0;
                     animationIndex < NoAxeAnimations.Length;
                     animationIndex++)
                {
                    // No-Axe Death chỉ có Left và Right.
                    if (animationIndex >= 4 &&
                        directionIndex < 2)
                    {
                        continue;
                    }

                    AnimationDefinition definition =
                        NoAxeAnimations[animationIndex];

                    string expectedPrefix =
                        "Zombie_Axe_No-axe_" +
                        DirectionSheetTokens[directionIndex] +
                        "_" +
                        definition.sheetToken +
                        "-Sheet";

                    SyncAxeAnimation(
                        noAxeGroup,
                        definition,
                        noAxeSheets,
                        expectedPrefix,
                        false,
                        ref assignedCount,
                        ref repairedCount,
                        ref sourceUpdatedCount,
                        ref missingCount
                    );
                }
            }

            SerializedProperty projectileGroup =
                serializedObject.FindProperty(
                    AxeProjectileFields[directionIndex]
                );

            if (projectileGroup == null)
                continue;

            for (int animationIndex = 0;
                 animationIndex < AxeAnimations.Length;
                 animationIndex++)
            {
                // Asset gốc không có Landing hướng Up.
                if (directionIndex == 1 &&
                    animationIndex == 1)
                {
                    continue;
                }

                AnimationDefinition definition =
                    AxeAnimations[animationIndex];

                string expectedName;
                bool exactFilename = false;

                if (animationIndex == 0)
                {
                    // Down/Up dùng cùng Sheet Vertical.
                    expectedName = directionIndex <= 1
                        ? "Axe_Vertical_Thrown-Sheet"
                        : "Axe_" +
                          DirectionSheetTokens[directionIndex] +
                          "_Thrown-Sheet";
                }
                else if (animationIndex == 1)
                {
                    expectedName =
                        "Axe_" +
                        DirectionSheetTokens[directionIndex] +
                        "_Landing-Sheet";
                }
                else
                {
                    // Sprite Landed là PNG một hình.
                    expectedName =
                        "Axe_" +
                        DirectionSheetTokens[directionIndex] +
                        "_Landed";

                    exactFilename = true;
                }

                SyncAxeAnimation(
                    projectileGroup,
                    definition,
                    projectileSheets,
                    expectedName,
                    exactFilename,
                    ref assignedCount,
                    ref repairedCount,
                    ref sourceUpdatedCount,
                    ref missingCount
                );
            }
        }
    }

    /// <summary>
    /// Đồng bộ một animation thuộc No-Axe hoặc Axe.
    ///
    /// Dùng cùng nguyên tắc an toàn như Auto Find cũ:
    /// - Gán khi trống.
    /// - Sửa Sprite thuộc Sheet sai đã biết.
    /// - Giữ Sprite tùy chỉnh hợp lệ.
    /// - Không lấy Sheet gần giống khi không có bản đúng.
    /// </summary>
    private static void SyncAxeAnimation(
        SerializedProperty group,
        AnimationDefinition definition,
        List<Texture2D> sheets,
        string expectedName,
        bool exactFilename,
        ref int assignedCount,
        ref int repairedCount,
        ref int sourceUpdatedCount,
        ref int missingCount)
    {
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

        bool hasFrames = frames.arraySize > 0;
        bool needsRepair = !hasFrames;
        bool hasKnownWrongFrame = false;

        for (int i = 0; i < frames.arraySize; i++)
        {
            UnityEngine.Object sprite =
                frames.GetArrayElementAtIndex(i)
                    .objectReferenceValue;

            if (!sprite)
            {
                needsRepair = true;
                continue;
            }

            if (IsKnownWrongAxeSource(
                sprite,
                expectedName,
                exactFilename))
            {
                needsRepair = true;
                hasKnownWrongFrame = true;
            }
        }

        bool needsSourceUpdate =
            !source.objectReferenceValue ||
            IsKnownWrongAxeSource(
                source.objectReferenceValue,
                expectedName,
                exactFilename
            );

        if (!needsRepair && !needsSourceUpdate)
            return;

        Texture2D correctSheet = exactFilename
            ? FindExactTexture(sheets, expectedName)
            : FindMatchingSheet(sheets, expectedName);

        if (!correctSheet)
        {
            // Xóa dữ liệu thuộc Sheet sai đã biết.
            // Không xóa Sprite tùy chỉnh khi thiếu Sheet.
            if (hasKnownWrongFrame)
            {
                frames.ClearArray();
                source.objectReferenceValue = null;
            }

            missingCount++;
            return;
        }

        if (needsRepair)
        {
            if (!FillFrames(correctSheet, frames))
            {
                missingCount++;
                return;
            }

            source.objectReferenceValue = correctSheet;

            if (hasFrames)
                repairedCount++;
            else
                assignedCount++;
        }
        else if (needsSourceUpdate)
        {
            // Giữ nguyên các Sprite đang đúng/custom.
            source.objectReferenceValue = correctSheet;
            sourceUpdatedCount++;
        }
    }

    /// <summary>
    /// Nhận diện nguồn sai trong hai thư mục Axe/No-Axe.
    ///
    /// Các nguồn có tên Axe_* hoặc Zombie_* được xem là
    /// Sprite của asset pack, có thể kiểm tra chặt chẽ.
    /// Các Sprite custom tên khác được giữ nguyên.
    /// </summary>
    private static bool IsKnownWrongAxeSource(
        UnityEngine.Object source,
        string expectedName,
        bool exactFilename)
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
                "Axe_",
                StringComparison.OrdinalIgnoreCase) &&
            !currentName.StartsWith(
                "Zombie_",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        bool matching = exactFilename
            ? string.Equals(
                currentName,
                expectedName,
                StringComparison.OrdinalIgnoreCase)
            : MatchesExpectedSheet(
                currentName,
                expectedName
            );

        return !matching;
    }

    /// <summary>
    /// Tìm Texture PNG có tên chính xác.
    /// Dùng cho Axe_*_Landed.png, không có hậu tố Sheet.
    /// </summary>
    private static Texture2D FindExactTexture(
        List<Texture2D> sheets,
        string expectedName)
    {
        Texture2D found = null;

        foreach (Texture2D sheet in sheets)
        {
            if (!sheet)
                continue;

            if (!string.Equals(
                sheet.name,
                expectedName,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (found)
            {
                Debug.LogWarning(
                    "[Zimbo Axe] Có nhiều Texture trùng tên: " +
                    expectedName
                );

                return null;
            }

            found = sheet;
        }

        return found;
    }

    /// <summary>
    /// Đọc toàn bộ Texture2D PNG của đúng thư mục.
    ///
    /// Không quét thư mục của loại Zimbo khác.
    /// Không lấy GIF hoặc Texture ngoài thư mục
    /// Sprite Sheet đã chọn.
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

            // Chỉ nhận PNG nằm trực tiếp trong thư mục.
            // Loại trừ Gif và các thư mục lồng nhau.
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
    /// Tìm đúng Sheet dựa trên prefix.
    /// Không trả về kết quả gần đúng.
    ///
    /// Nếu có nhiều Sheet cùng khớp một animation,
    /// từ chối tự gán để tránh nhầm.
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
    /// Đọc các Sprite đã Slice từ Sheet.
    ///
    /// Thứ tự:
    /// - Hàng phía trên trước.
    /// - Trong mỗi hàng, trái sang phải.
    ///
    /// Giữ thuật toán sắp xếp đã sử dụng trước đây.
    ///
    /// Riêng Axe_*_Landed.png:
    /// nếu Texture đang Sprite Multiple mà chưa có Slice,
    /// chuyển sang Sprite Single để lấy một frame.
    /// Không chỉnh các Sheet nhiều frame khác.
    /// </summary>
    private static bool FillFrames(
        UnityEngine.Object sheet,
        SerializedProperty frames)
    {
        string path =
            AssetDatabase.GetAssetPath(sheet);

        if (string.IsNullOrEmpty(path))
            return false;

        Sprite[] sprites = LoadOrderedSprites(path);

        if (sprites.Length == 0 &&
            Path.GetFileNameWithoutExtension(path)
                .EndsWith(
                    "_Landed",
                    StringComparison.OrdinalIgnoreCase))
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(path)
                    as TextureImporter;

            if (importer &&
                importer.textureType ==
                    TextureImporterType.Sprite &&
                importer.spriteImportMode ==
                    SpriteImportMode.Multiple)
            {
                // Sprite Landed của asset là một PNG đơn.
                // Chỉ sửa import khi chưa có Sprite nào.
                importer.spriteImportMode =
                    SpriteImportMode.Single;

                importer.SaveAndReimport();

                sprites = LoadOrderedSprites(path);
            }
        }

        if (sprites.Length == 0)
        {
            Debug.LogWarning(
                "[Zimbo Visual Data] " +
                "Sprite Sheet chưa Slice hoặc chưa " +
                "đặt Texture Type = Sprite: " + path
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

    /// <summary>
    /// Lấy Sprite theo thứ tự Y giảm, X tăng.
    /// Cùng thứ tự với Auto Find hiện tại.
    /// </summary>
    private static Sprite[] LoadOrderedSprites(
        string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .OrderByDescending(sprite => sprite.rect.y)
            .ThenBy(sprite => sprite.rect.x)
            .ToArray();
    }
}
