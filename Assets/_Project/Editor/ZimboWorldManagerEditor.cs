
#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Cửa sổ quản lý World trong quá trình phát triển.
/// Sử dụng hệ Save thật, không tạo Save giả.
///
/// Các thao tác tạo/chọn/xóa World yêu cầu Play Mode
/// vì SaveSystem tồn tại ở runtime.
///
/// Cửa sổ này không thay thế Main Menu của Game V1.
/// </summary>
public class ZimboWorldManagerEditor : EditorWindow
{
    private string newWorldName = "New World";
    private Vector2 scrollPosition;

    private string pendingDeleteWorldId = "";
    private bool confirmDelete;

    [MenuItem("Tools/Zimbo/World/Open World Manager")]
    public static void OpenWindow()
    {
        GetWindow<ZimboWorldManagerEditor>(
            "Zimbo World Manager"
        );
    }

    private void OnEnable()
    {
        EditorApplication.update += RefreshWindow;
    }

    private void OnDisable()
    {
        EditorApplication.update -= RefreshWindow;
    }

    private void RefreshWindow()
    {
        if (this != null && Application.isPlaying)
            Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "ZIMBO.EXE — WORLD MANAGER",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Công cụ điều hành World thật trong Play Mode. " +
            "Save được lưu tại Application.persistentDataPath. " +
            "Mỗi World có ID, Seed và dữ liệu độc lập.",
            MessageType.Info
        );

        ZimboWorldSaveSystem save =
            ZimboWorldSaveSystem.Instance;

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox(
                "Nhấn Play để khởi tạo World Save System.",
                MessageType.Warning
            );

            return;
        }

        if (save == null)
        {
            EditorGUILayout.HelpBox(
                "Không tìm thấy ZimboWorldSaveSystem. " +
                "Hãy gắn script vào ZimboWorldSystems.",
                MessageType.Error
            );

            return;
        }

        if (!save.IsReady)
        {
            EditorGUILayout.HelpBox(
                "World Save chưa sẵn sàng. " +
                "Kiểm tra lỗi Console và dữ liệu Save.",
                MessageType.Error
            );

            return;
        }

        DrawCurrentWorld(save);

        EditorGUILayout.Space(10);
        DrawCreateWorld(save);

        EditorGUILayout.Space(10);
        DrawWorldList(save);
    }

    private void DrawCurrentWorld(
        ZimboWorldSaveSystem save)
    {
        EditorGUILayout.LabelField(
            "1. WORLD HIỆN TẠI",
            EditorStyles.boldLabel
        );

        EditorGUILayout.LabelField(
            "Tên World",
            save.WorldName
        );

        EditorGUILayout.SelectableLabel(
            save.WorldId,
            EditorStyles.textField,
            GUILayout.Height(20)
        );

        EditorGUILayout.LabelField(
            "Seed",
            save.WorldSeed.ToString()
        );

        ZimboWorldTime clock = ZimboWorldTime.Instance;

        if (clock != null && clock.IsInitialized)
        {
            EditorGUILayout.LabelField(
                "Ngày và giờ",
                clock.FormattedTime
            );

            EditorGUILayout.LabelField(
                "Trạng thái",
                clock.IsBloodMoonNight
                    ? "BLOOD MOON"
                    : clock.IsDaytime
                        ? "Ban ngày"
                        : "Ban đêm"
            );

            EditorGUILayout.LabelField(
                "Ngày Blood Moon tháng này",
                clock.BloodMoonDay.ToString()
            );
        }

        if (GUILayout.Button(
            new GUIContent(
                "Save World Now",
                "Lưu ngay World đang chạy. " +
                "Sử dụng SaveSystem thật và file JSON thật."
            ),
            GUILayout.Height(28)))
        {
            bool success = save.SaveNow();

            Debug.Log(
                success
                    ? "[Zimbo Editor] Đã lưu World."
                    : "[Zimbo Editor] Lưu World thất bại."
            );
        }

        EditorGUILayout.SelectableLabel(
            save.WorldsDirectory,
            EditorStyles.textField,
            GUILayout.Height(35)
        );
    }

    private void DrawCreateWorld(
        ZimboWorldSaveSystem save)
    {
        EditorGUILayout.LabelField(
            "2. TẠO WORLD MỚI",
            EditorStyles.boldLabel
        );

        newWorldName = EditorGUILayout.TextField(
            new GUIContent(
                "World Name",
                "Tên hiển thị của World mới. " +
                "ID và Seed sẽ được tạo độc lập."
            ),
            newWorldName
        );

        if (GUILayout.Button(
            new GUIContent(
                "Create & Activate New World",
                "Lưu World hiện tại, tạo World mới " +
                "và chuyển các hệ thống đã đăng ký."
            ),
            GUILayout.Height(28)))
        {
            if (!EditorUtility.DisplayDialog(
                "Tạo World mới",
                "Lưu World hiện tại và tạo World mới?",
                "Tạo",
                "Hủy"))
            {
                return;
            }

            if (!save.CreateNewWorld(newWorldName))
            {
                Debug.LogError(
                    "[Zimbo Editor] Tạo World thất bại."
                );
            }
        }
    }

    private void DrawWorldList(
        ZimboWorldSaveSystem save)
    {
        EditorGUILayout.LabelField(
            "3. DANH SÁCH WORLD",
            EditorStyles.boldLabel
        );

        List<ZimboWorldInfo> worlds =
            save.GetWorlds();

        EditorGUILayout.LabelField(
            "Số World",
            worlds.Count.ToString()
        );

        scrollPosition = EditorGUILayout.BeginScrollView(
            scrollPosition,
            GUILayout.MinHeight(140)
        );

        foreach (ZimboWorldInfo world in worlds)
        {
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.LabelField(
                world.worldName,
                EditorStyles.boldLabel
            );

            EditorGUILayout.LabelField(
                "Seed: " + world.worldSeed
            );

            EditorGUILayout.LabelField(
                "ID: " + world.worldId,
                EditorStyles.miniLabel
            );

            bool active =
                save.WorldId == world.worldId;

            if (active)
            {
                EditorGUILayout.LabelField(
                    "World đang hoạt động",
                    EditorStyles.miniBoldLabel
                );
            }
            else
            {
                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button(
                    new GUIContent(
                        "Load World",
                        "Lưu World hiện tại và tải World này."
                    )))
                {
                    if (!save.LoadWorld(world.worldId))
                    {
                        Debug.LogError(
                            "[Zimbo Editor] Load thất bại."
                        );
                    }
                }

                if (GUILayout.Button(
                    new GUIContent(
                        "Delete",
                        "Xóa World không đang hoạt động. " +
                        "Phải xác nhận trước khi xóa."
                    )))
                {
                    pendingDeleteWorldId = world.worldId;
                    confirmDelete = true;
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.EndScrollView();

        if (confirmDelete &&
            !string.IsNullOrEmpty(pendingDeleteWorldId))
        {
            bool approved = EditorUtility.DisplayDialog(
                "Xác nhận xóa World",
                "Thao tác sẽ xóa Save World đã chọn " +
                "và không thể hoàn tác bằng công cụ này.",
                "Xóa World",
                "Hủy"
            );

            if (approved)
            {
                if (!save.DeleteWorld(pendingDeleteWorldId))
                {
                    Debug.LogError(
                        "[Zimbo Editor] Xóa World thất bại."
                    );
                }
            }

            pendingDeleteWorldId = "";
            confirmDelete = false;
        }
    }
}

#endif
