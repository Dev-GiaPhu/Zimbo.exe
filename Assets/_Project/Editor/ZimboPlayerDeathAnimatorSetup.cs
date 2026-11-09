
#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Tạo 12 AnimationClip/Animator state trên Body.controller:
/// Death1/Death2/Death3 × Armed/Unarmed × Left/Right.
///
/// Không xóa Idle/Run.
/// Không thay thế Animator Controller.
/// Không phải gán Sprite trong Inspector.
/// </summary>
public static class ZimboPlayerDeathAnimatorSetup
{
    private const string AnimationRoot =
        "Assets/_Project/Art/Animation";

    private const string OutputFolder =
        AnimationRoot + "/Death";

    private const string ControllerPath =
        AnimationRoot + "/Body.controller";

    private const string DeathSheetFolder =
        "Assets/_Project/Art/" +
        "PostApocalypse_AssetPack_v1.1.2/" +
        "Character/Main/Death/";

    private const float FramesPerSecond = 12f;

    private struct ClipDefinition
    {
        public string stateName;
        public Sprite[] frames;
    }

    [MenuItem(
        "Tools/Zimbo/Player/Generate Death Animations"
    )]
    public static void Generate()
    {
        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(
                ControllerPath
            );

        if (!controller ||
            controller.layers == null ||
            controller.layers.Length == 0)
        {
            Debug.LogError(
                "[Zimbo Death Setup] Không tìm thấy " +
                "Animator Controller: " + ControllerPath
            );
            return;
        }

        List<ClipDefinition> clips =
            new List<ClipDefinition>(12);

        // Kiểm tra đủ 12 bộ sprite trước khi
        // tạo hoặc cập nhật AnimationClip.
        for (int variant = 1; variant <= 3; variant++)
        {
            for (int armedIndex = 0;
                 armedIndex <= 1;
                 armedIndex++)
            {
                bool armed = armedIndex == 1;

                for (int sideIndex = 0;
                     sideIndex <= 1;
                     sideIndex++)
                {
                    bool left = sideIndex == 1;

                    string stateName =
                        StateName(variant, armed, left);

                    string filePath =
                        SheetPath(variant, armed, left);

                    Sprite[] frames =
                        ReadSprites(filePath);

                    int expectedFrames =
                        variant == 1 ? 6 : 7;

                    // Death2/3 hướng phải tên Sheet6
                    // nhưng thực tế có 7 sprite.
                    if (frames.Length != expectedFrames)
                    {
                        Debug.LogError(
                            "[Zimbo Death Setup] Sai số frame: " +
                            filePath +
                            " (cần " + expectedFrames +
                            ", hiện có " + frames.Length +
                            "). Kiểm tra Sprite Mode = Multiple " +
                            "và Sprite Editor.",
                            controller
                        );

                        return;
                    }

                    clips.Add(new ClipDefinition
                    {
                        stateName = stateName,
                        frames = frames
                    });
                }
            }
        }

        if (!AssetDatabase.IsValidFolder(OutputFolder))
        {
            AssetDatabase.CreateFolder(
                AnimationRoot,
                "Death"
            );
        }

        AnimatorStateMachine machine =
            controller.layers[0].stateMachine;

        Undo.RecordObject(
            machine,
            "Cập nhật Zimbo Player Death states"
        );

        int created = 0;
        int updated = 0;

        for (int i = 0; i < clips.Count; i++)
        {
            ClipDefinition item = clips[i];

            AnimationClip clip = CreateOrUpdateClip(
                item.stateName,
                item.frames
            );

            if (!clip)
            {
                Debug.LogError(
                    "[Zimbo Death Setup] Không tạo được clip: " +
                    item.stateName
                );
                return;
            }

            AnimatorState state =
                FindState(machine, item.stateName);

            if (!state)
            {
                // Chỉ tạo state khi chưa có.
                // Chạy lại menu không tạo state trùng.
                state = machine.AddState(
                    item.stateName,
                    new Vector3(
                        650f + (i / 4) * 250f,
                        80f + (i % 4) * 85f,
                        0f
                    )
                );

                created++;
            }
            else
            {
                updated++;
            }

            Undo.RecordObject(
                state,
                "Gán clip Death cho Animator state"
            );

            state.motion = clip;
            state.speed = 1f;
            state.cycleOffset = 0f;

            EditorUtility.SetDirty(state);

            if (state.transitions != null &&
                state.transitions.Length > 0)
            {
                Debug.LogWarning(
                    "[Zimbo Death Setup] " +
                    item.stateName +
                    " có transition đi ra. " +
                    "Bỏ transition nếu muốn giữ frame cuối.",
                    controller
                );
            }
        }

        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = controller;

        Debug.Log(
            "[Zimbo Death Setup] Đã thiết lập " +
            clips.Count + " clip/state (thêm " +
            created + ", cập nhật " + updated +
            "). Death1: 6 frame; Death2/Death3: 7 frame. " +
            "Idle/Run và AnimatorOverrideController giữ nguyên.",
            controller
        );
    }

    private static string StateName(
        int variant,
        bool armed,
        bool left)
    {
        // Giữ tên Death1 của bản trước.
        string prefix = variant == 1
            ? "Death"
            : "Death" + variant;

        return prefix +
               (armed ? "_Armed_" : "_Unarmed_") +
               (left ? "Left" : "Right");
    }

    private static string SheetPath(
        int variant,
        bool armed,
        bool left)
    {
        string side =
            left ? "side-left" : "side";

        string hands =
            armed ? "_NoHands" : "";

        // Asset trái Death2/3 là Sheet7.
        // Asset phải Death2/3 tên Sheet6,
        // dù thực tế vẫn có 7 sprite.
        string sheet =
            variant > 1 && left
                ? "Sheet7"
                : "Sheet6";

        return DeathSheetFolder +
               "Character_" + side +
               "_death" + variant +
               hands + "-" +
               sheet + ".png";
    }

    private static Sprite[] ReadSprites(string assetPath)
    {
        UnityEngine.Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath(assetPath);

        List<Sprite> sprites =
            new List<Sprite>();

        foreach (UnityEngine.Object asset in assets)
        {
            if (asset is Sprite sprite)
                sprites.Add(sprite);
        }

        // Sắp xếp theo tên _00 ... _06.
        sprites.Sort(
            (a, b) => string.CompareOrdinal(
                a.name,
                b.name
            )
        );

        return sprites.ToArray();
    }

    private static AnimationClip CreateOrUpdateClip(
        string stateName,
        Sprite[] frames)
    {
        string assetPath =
            OutputFolder + "/" + stateName + ".anim";

        AnimationClip clip =
            AssetDatabase.LoadAssetAtPath<AnimationClip>(
                assetPath
            );

        if (!clip)
        {
            clip = new AnimationClip();

            AssetDatabase.CreateAsset(
                clip,
                assetPath
            );
        }

        Undo.RecordObject(
            clip,
            "Cập nhật frame Death Player"
        );

        clip.frameRate = FramesPerSecond;

        // Thêm key cuối giữ nguyên sprite cuối
        // đủ thời lượng một frame.
        ObjectReferenceKeyframe[] keys =
            new ObjectReferenceKeyframe[frames.Length + 1];

        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / FramesPerSecond,
                value = frames[i]
            };
        }

        keys[frames.Length] =
            new ObjectReferenceKeyframe
            {
                time = frames.Length / FramesPerSecond,
                value = frames[frames.Length - 1]
            };

        // SpriteRenderer và Animator ở cùng
        // GameObject: Player/Visual/Body.
        EditorCurveBinding binding =
            EditorCurveBinding.PPtrCurve(
                "",
                typeof(SpriteRenderer),
                "m_Sprite"
            );

        AnimationUtility.SetObjectReferenceCurve(
            clip,
            binding,
            keys
        );

        var settings =
            AnimationUtility.GetAnimationClipSettings(clip);

        settings.loopTime = false;

        AnimationUtility.SetAnimationClipSettings(
            clip,
            settings
        );

        EditorUtility.SetDirty(clip);

        return clip;
    }

    private static AnimatorState FindState(
        AnimatorStateMachine machine,
        string stateName)
    {
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state &&
                child.state.name == stateName)
            {
                return child.state;
            }
        }

        return null;
    }
}

#endif
