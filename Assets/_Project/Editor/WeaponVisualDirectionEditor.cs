
using System.IO;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WeaponVisualDirection))]
public class WeaponVisualDirectionEditor : Editor
{
    private const string DatabasePath =
        "Assets/_Project/Resources/ZimboWeaponMuzzles.asset";

    private bool editMuzzlePoint = true;
    private bool editFireRotation = true;
    private bool showFirePreview = true;

    private Vector3 fireRotation;

    private WeaponData editingWeapon;
    private string editingDirection;

    private ZimboMuzzleFlash previewFlash;
    private Transform previewMuzzle;

    private void OnEnable()
    {
        EditorApplication.update += Repaint;
    }

    private void OnDisable()
    {
        EditorApplication.update -= Repaint;
        DestroyPreview();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        WeaponVisualDirection visual =
            (WeaponVisualDirection)target;

        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField(
            "ZIMBO - WEAPON / MUZZLE / FIRE",
            EditorStyles.boldLabel
        );

        if (!Application.isPlaying)
        {
            DestroyPreview();
            ResetEditingContext();

            EditorGUILayout.HelpBox(
                "1. Nhấn Play.\n" +
                "2. Hướng chuột về Up, Down, Left hoặc Right.\n" +
                "3. Nhấn F7 để khóa hướng.\n" +
                "4. Chỉnh Weapon, MuzzlePoint hoặc Fire Rotation.\n" +
                "5. Nhấn LƯU để giữ thông số sau Stop Play.\n\n" +
                "Fire Rotation được lưu riêng theo từng " +
                "WeaponData và từng hướng.",
                MessageType.Info
            );

            return;
        }

        WeaponData weapon = visual.EquippedWeapon;

        if (!weapon)
        {
            DestroyPreview();

            EditorGUILayout.HelpBox(
                "Weapon hiện tại chưa có WeaponData.",
                MessageType.Warning
            );

            return;
        }

        EditorGUILayout.LabelField(
            "Vũ khí",
            weapon.name
        );

        EditorGUILayout.LabelField(
            "Hướng hiện tại",
            visual.CurrentFacingDirection
        );

        if (!visual.IsPoseEditing)
        {
            DestroyPreview();
            ResetEditingContext();

            EditorGUILayout.HelpBox(
                "Trong Game View, hướng chuột về tư thế " +
                "muốn căn rồi nhấn F7.\n\n" +
                "Khi khóa hướng, Fire sẽ xuất hiện liên tục " +
                "ở MuzzlePoint để bạn căn rotation.",
                MessageType.Info
            );

            if (GUILayout.Button(
                "BẮT ĐẦU CĂN CHỈNH (F7)",
                GUILayout.Height(34)))
            {
                visual.BeginPoseEditing();
            }

            return;
        }

        string direction = visual.PoseEditingDirection;

        PrepareEditingContext(weapon, direction);

        EditorGUILayout.Space(6);

        EditorGUILayout.LabelField(
            "ĐANG CĂN",
            weapon.name + " / " + direction,
            EditorStyles.boldLabel
        );

        DrawWeaponSection(visual);
        DrawMuzzleSection(visual);
        DrawFireSection(visual, weapon, direction);
        DrawSaveSection(visual, weapon, direction);
    }

    // =====================================
    // A. WEAPON POSITION / ROTATION X
    // =====================================

    private void DrawWeaponSection(
        WeaponVisualDirection visual)
    {
        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "A. Weapon Position / Rotation X",
            EditorStyles.boldLabel
        );

        EditorGUI.BeginChangeCheck();

        Vector3 position =
            EditorGUILayout.Vector3Field(
                new GUIContent(
                    "Weapon Position",
                    "Vị trí local của Weapon so với Visual.\n" +
                    "Chỉ chỉnh hướng đã khóa bằng F7."
                ),
                visual.PoseEditingPosition
            );

        float rotationX =
            EditorGUILayout.FloatField(
                new GUIContent(
                    "Weapon Rotation X",
                    "Góc nghiêng mặt phẳng sprite súng " +
                    "quanh trục X, tính bằng độ.\n" +
                    "Được lưu trong WeaponData."
                ),
                visual.PoseEditingRotationX
            );

        if (EditorGUI.EndChangeCheck())
        {
            visual.SetPoseEditingValues(
                position,
                rotationX
            );

            SceneView.RepaintAll();
        }
    }

    // =====================================
    // B. MUZZLE POSITION
    // =====================================

    private void DrawMuzzleSection(
        WeaponVisualDirection visual)
    {
        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "B. MuzzlePoint",
            EditorStyles.boldLabel
        );

        if (!visual.SupportsMuzzlePoint)
        {
            EditorGUILayout.HelpBox(
                "Vũ khí Melee không dùng MuzzlePoint.",
                MessageType.Info
            );

            return;
        }

        editMuzzlePoint = EditorGUILayout.ToggleLeft(
            new GUIContent(
                "Chỉnh Muzzle Position",
                "Bật để chỉnh vị trí đầu nòng.\n" +
                "Có thể nhập X/Y/Z hoặc kéo trong Scene View.\n" +
                "Tắt không xóa dữ liệu đã lưu."
            ),
            editMuzzlePoint
        );

        if (!editMuzzlePoint)
            return;

        EditorGUI.BeginChangeCheck();

        Vector3 position =
            EditorGUILayout.Vector3Field(
                new GUIContent(
                    "Muzzle Position",
                    "Tọa độ local của MuzzlePoint so với Weapon.\n" +
                    "Mỗi WD và mỗi hướng có vị trí riêng."
                ),
                visual.PoseEditingMuzzlePosition
            );

        if (EditorGUI.EndChangeCheck())
        {
            visual.SetPoseEditingMuzzlePosition(position);
            SceneView.RepaintAll();
        }
    }

    // =====================================
    // C. FIRE ROTATION
    // =====================================

    private void DrawFireSection(
        WeaponVisualDirection visual,
        WeaponData weapon,
        string direction)
    {
        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "C. Muzzle Flash Rotation",
            EditorStyles.boldLabel
        );

        if (!visual.SupportsMuzzlePoint)
        {
            editFireRotation = false;
            DestroyPreview();

            EditorGUILayout.HelpBox(
                "Bat không dùng Muzzle Flash.",
                MessageType.Info
            );

            return;
        }

        editFireRotation = EditorGUILayout.ToggleLeft(
            new GUIContent(
                "Chỉnh Fire Rotation",
                "Bật để căn góc Fire theo 3 trục X/Y/Z.\n" +
                "Góc được lưu riêng theo WD và hướng."
            ),
            editFireRotation
        );

        if (!editFireRotation)
        {
            DestroyPreview();
            return;
        }

        showFirePreview = EditorGUILayout.ToggleLeft(
            new GUIContent(
                "Hiển thị Fire mẫu khi căn",
                "Bật để tạo một Fire Prefab tại MuzzlePoint.\n" +
                "Fire chạy lặp animation để bạn nhìn rõ.\n" +
                "Tắt chỉ ẩn mẫu, không xóa rotation."
            ),
            showFirePreview
        );

        if (showFirePreview)
        {
            EnsurePreview(
                visual,
                weapon,
                direction
            );
        }
        else
        {
            DestroyPreview();
        }

        EditorGUILayout.HelpBox(
            "Chỉ chỉnh GÓC XOAY của Fire.\n\n" +
            "Rotation X: nghiêng trước/sau.\n" +
            "Rotation Y: xoay trái/phải trong 3D.\n" +
            "Rotation Z: xoay trên mặt phẳng sprite.\n\n" +
            "Có thể nhập số hoặc dùng Rotation Handle " +
            "trong Scene View.\n\n" +
            "Các góc này được cộng tương đối với " +
            "rotation gốc của Fire Prefab.",
            MessageType.Info
        );

        EditorGUI.BeginChangeCheck();

        Vector3 newRotation =
            EditorGUILayout.Vector3Field(
                new GUIContent(
                    "Fire Rotation",
                    "Rotation X/Y/Z của Muzzle Flash " +
                    "ở hướng đang khóa.\n" +
                    "Đơn vị: độ.\n" +
                    "Lưu vào ZimboWeaponMuzzles.asset."
                ),
                fireRotation
            );

        if (EditorGUI.EndChangeCheck())
        {
            SetFireRotation(newRotation);
        }

        if (previewFlash)
        {
            EditorGUILayout.LabelField(
                "Prefab đang hiển thị",
                previewFlash.name
            );
        }
        else if (showFirePreview)
        {
            EditorGUILayout.HelpBox(
                "Không tạo được Fire mẫu.\n" +
                "Kiểm tra ZimboWeaponCombat đã gán " +
                "Flash Prefab cho hướng " + direction + " chưa.\n" +
                "Các ô Rotation vẫn có thể chỉnh và lưu.",
                MessageType.Warning
            );
        }

        if (GUILayout.Button(
            "ĐẶT FIRE ROTATION VỀ 0 / 0 / 0"))
        {
            SetFireRotation(Vector3.zero);
        }
    }

    // =====================================
    // D. SAVE
    // =====================================

    private void DrawSaveSection(
        WeaponVisualDirection visual,
        WeaponData weapon,
        string direction)
    {
        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField(
            "D. Lưu thông số",
            EditorStyles.boldLabel
        );

        Color previousColor = GUI.backgroundColor;

        GUI.backgroundColor =
            new Color(0.55f, 0.85f, 0.65f);

        if (GUILayout.Button(
            "LƯU WEAPON + MUZZLE + FIRE / " + direction,
            GUILayout.Height(38)))
        {
            SaveData(
                visual,
                weapon,
                direction,
                true,
                editMuzzlePoint && visual.SupportsMuzzlePoint,
                editFireRotation && visual.SupportsMuzzlePoint
            );
        }

        GUI.backgroundColor = previousColor;

        if (editFireRotation && visual.SupportsMuzzlePoint)
        {
            if (GUILayout.Button(
                "CHỈ LƯU FIRE ROTATION / " + direction,
                GUILayout.Height(30)))
            {
                SaveData(
                    visual,
                    weapon,
                    direction,
                    false,
                    false,
                    true
                );
            }
        }

        if (GUILayout.Button(
            "KHÔI PHỤC THÔNG SỐ TỪ ASSET"))
        {
            visual.ReloadPoseEditingFromData();

            LoadFireRotation(weapon, direction);
            ApplyFireRotationToPreview();
        }

        if (GUILayout.Button(
            "KẾT THÚC CĂN CHỈNH (F7)"))
        {
            DestroyPreview();
            visual.EndPoseEditing();
            ResetEditingContext();
        }
    }

    private void SaveData(
        WeaponVisualDirection visual,
        WeaponData weapon,
        string direction,
        bool saveWeapon,
        bool saveMuzzle,
        bool saveFire)
    {
        if (!weapon || !AssetDatabase.Contains(weapon))
        {
            Debug.LogError(
                "[Zimbo] WeaponData phải là asset " +
                "trong Project mới có thể lưu."
            );

            return;
        }

        if (saveWeapon)
        {
            Undo.RecordObject(
                weapon,
                "Save Zimbo Weapon Pose"
            );

            weapon.useCustomWeaponPositions = true;
            weapon.useCustomWeaponRotationX = true;

            Vector3 position =
                visual.PoseEditingPosition;

            float rotationX =
                visual.PoseEditingRotationX;

            switch (direction)
            {
                case "Up":
                    weapon.upPosition = position;
                    weapon.upRotationX = rotationX;
                    break;

                case "Down":
                    weapon.downPosition = position;
                    weapon.downRotationX = rotationX;
                    break;

                case "Left":
                    weapon.leftPosition = position;
                    weapon.leftRotationX = rotationX;
                    break;

                case "Right":
                    weapon.rightPosition = position;
                    weapon.rightRotationX = rotationX;
                    break;

                default:
                    Debug.LogError(
                        "[Zimbo] Hướng không hợp lệ: " +
                        direction
                    );
                    return;
            }

            EditorUtility.SetDirty(weapon);
        }

        if (saveMuzzle || saveFire)
        {
            WeaponMuzzleDatabase database =
                GetOrCreateDatabase();

            if (!database)
            {
                Debug.LogError(
                    "[Zimbo] Không thể tạo/tìm " +
                    "ZimboWeaponMuzzles.asset."
                );

                return;
            }

            Undo.RecordObject(
                database,
                "Save Zimbo Muzzle And Fire"
            );

            if (saveMuzzle)
            {
                database.SetPosition(
                    weapon,
                    direction,
                    visual.PoseEditingMuzzlePosition
                );
            }

            if (saveFire)
            {
                database.SetFlashRotation(
                    weapon,
                    direction,
                    fireRotation
                );
            }

            EditorUtility.SetDirty(database);

            // Giữ tham chiếu database cho
            // WeaponVisualDirection đang chạy.
            visual.SetMuzzleDatabase(database);
        }

        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo] ĐÃ LƯU\n" +
            "Weapon: " + weapon.name + "\n" +
            "Direction: " + direction + "\n" +
            "Weapon: " + saveWeapon + "\n" +
            "Muzzle Position: " + saveMuzzle + "\n" +
            "Fire Rotation: " + saveFire +
            (saveFire
                ? "\nRotation: " + fireRotation
                : ""),
            weapon
        );
    }

    // =====================================
    // LOAD ROTATION THEO WD + DIRECTION
    // =====================================

    private void PrepareEditingContext(
        WeaponData weapon,
        string direction)
    {
        if (editingWeapon == weapon &&
            editingDirection == direction)
        {
            return;
        }

        DestroyPreview();

        editingWeapon = weapon;
        editingDirection = direction;

        LoadFireRotation(weapon, direction);
    }

    private void LoadFireRotation(
        WeaponData weapon,
        string direction)
    {
        fireRotation = Vector3.zero;

        WeaponMuzzleDatabase database =
            AssetDatabase.LoadAssetAtPath
                <WeaponMuzzleDatabase>(DatabasePath);

        if (database)
        {
            database.TryGetFlashRotation(
                weapon,
                direction,
                out fireRotation
            );
        }
    }

    private void SetFireRotation(Vector3 rotation)
    {
        fireRotation = rotation;

        ApplyFireRotationToPreview();

        SceneView.RepaintAll();
        Repaint();
    }

    private void ApplyFireRotationToPreview()
    {
        if (!previewFlash)
            return;

        previewFlash.ApplyManualRotation(fireRotation);
    }

    // =====================================
    // FIRE PREVIEW KHI PLAY
    // =====================================

    private void EnsurePreview(
        WeaponVisualDirection visual,
        WeaponData weapon,
        string direction)
    {
        Transform muzzle = visual.MuzzlePoint;

        if (!muzzle || !muzzle.gameObject.activeInHierarchy)
        {
            DestroyPreview();
            return;
        }

        if (previewFlash &&
            previewMuzzle == muzzle)
        {
            return;
        }

        DestroyPreview();

        ZimboMuzzleFlash prefab =
            GetFlashPrefab(visual, direction);

        if (!prefab)
            return;

        previewFlash = Object.Instantiate(
            prefab,
            muzzle,
            false
        );

        if (!previewFlash)
            return;

        previewFlash.name =
            "Zimbo_FireRotationPreview_DEBUG";

        previewMuzzle = muzzle;

        SpriteRenderer weaponRenderer =
            visual.GetComponent<SpriteRenderer>();

        int layer = weaponRenderer
            ? weaponRenderer.sortingLayerID
            : 0;

        int order = weaponRenderer
            ? weaponRenderer.sortingOrder + 6
            : 106;

        previewFlash.InitializePreview(
            layer,
            order
        );

        previewFlash.ApplyManualRotation(
            fireRotation
        );
    }

    private static ZimboMuzzleFlash GetFlashPrefab(
        WeaponVisualDirection visual,
        string direction)
    {
        ZimboWeaponCombat combat =
            visual.GetComponentInParent<ZimboWeaponCombat>();

        if (!combat)
            return null;

        // Đọc prefab Combat hiện có mà không
        // phải sửa ZimboWeaponCombat.cs.
        SerializedObject serialized =
            new SerializedObject(combat);

        string propertyName;

        switch (direction)
        {
            case "Up":
                propertyName = "flashUpPrefab";
                break;

            case "Left":
                propertyName = "flashLeftPrefab";
                break;

            case "Right":
                propertyName = "flashRightPrefab";
                break;

            default:
                propertyName = "flashDownPrefab";
                break;
        }

        SerializedProperty property =
            serialized.FindProperty(propertyName);

        return property != null
            ? property.objectReferenceValue as ZimboMuzzleFlash
            : null;
    }

    private void DestroyPreview()
    {
        if (previewFlash)
        {
            Object.DestroyImmediate(
                previewFlash.gameObject
            );
        }

        previewFlash = null;
        previewMuzzle = null;
    }

    private void ResetEditingContext()
    {
        editingWeapon = null;
        editingDirection = null;
        fireRotation = Vector3.zero;
    }

    // =====================================
    // SCENE VIEW GIZMOS
    // =====================================

    private void OnSceneGUI()
    {
        if (!Application.isPlaying)
            return;

        WeaponVisualDirection visual =
            (WeaponVisualDirection)target;

        if (!visual ||
            !visual.IsPoseEditing ||
            !visual.SupportsMuzzlePoint)
        {
            return;
        }

        Transform muzzle = visual.MuzzlePoint;

        if (!muzzle)
            return;

        // Tay nắm kéo MuzzlePoint như bản cũ.
        if (editMuzzlePoint)
        {
            Handles.color = Color.red;

            Vector3 muzzleWorld = muzzle.position;

            float size =
                HandleUtility.GetHandleSize(
                    muzzleWorld
                ) * 0.12f;

            Handles.SphereHandleCap(
                0,
                muzzleWorld,
                Quaternion.identity,
                size,
                EventType.Repaint
            );

            Handles.Label(
                muzzleWorld + Vector3.up * size,
                "MUZZLE - " + visual.PoseEditingDirection
            );

            EditorGUI.BeginChangeCheck();

            Vector3 newWorld =
                Handles.PositionHandle(
                    muzzleWorld,
                    Quaternion.identity
                );

            if (EditorGUI.EndChangeCheck())
            {
                Vector3 localPosition =
                    visual.transform.InverseTransformPoint(
                        newWorld
                    );

                visual.SetPoseEditingMuzzlePosition(
                    localPosition
                );

                Repaint();
            }
        }

        // Tay nắm XOAY Fire, không kéo Position Fire.
        if (editFireRotation &&
            showFirePreview &&
            previewFlash)
        {
            Transform flashTransform =
                previewFlash.transform;

            Handles.color = Color.cyan;

            Handles.Label(
                flashTransform.position + Vector3.up * 0.3f,
                "FIRE ROTATION - " +
                visual.PoseEditingDirection
            );

            EditorGUI.BeginChangeCheck();

            Quaternion newWorldRotation =
                Handles.RotationHandle(
                    flashTransform.rotation,
                    flashTransform.position
                );

            if (EditorGUI.EndChangeCheck())
            {
                Transform parent = flashTransform.parent;

                Quaternion parentRotation = parent
                    ? parent.rotation
                    : Quaternion.identity;

                Quaternion localRotation =
                    Quaternion.Inverse(parentRotation) *
                    newWorldRotation;

                // Loại phần rotation gốc của Prefab,
                // chỉ giữ góc chỉnh thêm từ F7.
                Quaternion offset =
                    Quaternion.Inverse(
                        previewFlash.BaseLocalRotation
                    ) * localRotation;

                Vector3 euler = offset.eulerAngles;

                euler.x = Mathf.DeltaAngle(0f, euler.x);
                euler.y = Mathf.DeltaAngle(0f, euler.y);
                euler.z = Mathf.DeltaAngle(0f, euler.z);

                SetFireRotation(euler);
            }
        }
    }

    // =====================================
    // DATABASE ASSET
    // =====================================

    private static WeaponMuzzleDatabase GetOrCreateDatabase()
    {
        WeaponMuzzleDatabase database =
            AssetDatabase.LoadAssetAtPath
                <WeaponMuzzleDatabase>(DatabasePath);

        if (database)
            return database;

        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Resources");

        database = ScriptableObject.CreateInstance
            <WeaponMuzzleDatabase>();

        AssetDatabase.CreateAsset(
            database,
            DatabasePath
        );

        AssetDatabase.SaveAssets();

        return database;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent =
            Path.GetDirectoryName(path).Replace("\\", "/");

        string folderName = Path.GetFileName(path);

        AssetDatabase.CreateFolder(
            parent,
            folderName
        );
    }
}
