
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WeaponVisualDirection))]
public class WeaponVisualDirectionEditor : Editor
{
    // Checkbox chi dieu khien viec hien thi
    // va chinh MuzzlePoint trong cong cu debug.
    private bool editMuzzlePoint = true;

    private const string DatabasePath =
        "Assets/_Project/Resources/ZimboWeaponMuzzles.asset";

    private void OnEnable()
    {
        EditorApplication.update += Repaint;
    }

    private void OnDisable()
    {
        EditorApplication.update -= Repaint;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        WeaponVisualDirection weaponVisual =
            (WeaponVisualDirection)target;

        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField(
            "ZIMBO - CAN CHINH WEAPON & MUZZLE",
            EditorStyles.boldLabel
        );

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox(
                "CACH SU DUNG:\n" +
                "1. Nhan Play.\n" +
                "2. Huong chuot ve Up, Down, Left hoac Right.\n" +
                "3. Nhan F7 de khoa tu the.\n" +
                "4. Chinh Position, Rotation X va MuzzlePoint.\n" +
                "5. Nhan LUU de ghi thong so vao asset.\n\n" +
                "Position/Rotation X luu trong WD.\n" +
                "MuzzlePoint luu trong ZimboWeaponMuzzles.asset.",
                MessageType.Info
            );

            return;
        }

        WeaponData data =
            weaponVisual.EquippedWeapon;

        if (!data)
        {
            EditorGUILayout.HelpBox(
                "Chua co WD duoc trang bi. " +
                "Hay gan Equipped Weapon.",
                MessageType.Warning
            );

            return;
        }

        EditorGUILayout.LabelField(
            "Vu khi hien tai",
            data.name
        );

        EditorGUILayout.LabelField(
            "Huong hien tai",
            weaponVisual.CurrentFacingDirection
        );

        if (!weaponVisual.IsPoseEditing)
        {
            EditorGUILayout.Space(6);

            EditorGUILayout.HelpBox(
                "Di chuot trong Game View den huong " +
                "muon can, roi nhan F7.\n\n" +
                "Player se khoa huong ngam va vi tri " +
                "de ban chinh trong Inspector.",
                MessageType.Info
            );

            if (GUILayout.Button(
                "BAT DAU CAN CHINH (F7)",
                GUILayout.Height(34)))
            {
                weaponVisual.BeginPoseEditing();
            }

            return;
        }

        string direction =
            weaponVisual.PoseEditingDirection;

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "DANG CAN",
            data.name + " / " + direction,
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(6);

        // =====================================
        // A. CHINH POSITION / ROTATION X CUA SUNG
        // =====================================

        EditorGUILayout.LabelField(
            "A. Vi tri va goc xoay sung",
            EditorStyles.boldLabel
        );

        EditorGUI.BeginChangeCheck();

        Vector3 weaponPosition =
            EditorGUILayout.Vector3Field(
                new GUIContent(
                    "Weapon Position",
                    "Vi tri local cua Weapon so voi Visual.\n\n" +
                    "X: trai/phai.\n" +
                    "Y: cao/thap.\n" +
                    "Z: truoc/sau.\n\n" +
                    "Chi sua huong dang khoa."
                ),
                weaponVisual.PoseEditingPosition
            );

        float weaponRotationX =
            EditorGUILayout.FloatField(
                new GUIContent(
                    "Weapon Rotation X",
                    "Goc nghieng mat phang sprite sung, " +
                    "tinh bang do.\n\n" +
                    "Chi sua huong dang khoa."
                ),
                weaponVisual.PoseEditingRotationX
            );

        if (EditorGUI.EndChangeCheck())
        {
            weaponVisual.SetPoseEditingValues(
                weaponPosition,
                weaponRotationX
            );

            SceneView.RepaintAll();
        }

        EditorGUILayout.Space(12);

        // =====================================
        // B. CHINH MUZZLE POINT
        // =====================================

        EditorGUILayout.LabelField(
            "B. MuzzlePoint - Dau nong",
            EditorStyles.boldLabel
        );

        if (!weaponVisual.SupportsMuzzlePoint)
        {
            editMuzzlePoint = false;

            EditorGUILayout.HelpBox(
                "Vu khi Melee khong can MuzzlePoint. " +
                "Ban van co the can Weapon Position " +
                "va Rotation X nhu binh thuong.",
                MessageType.Info
            );
        }
        else
        {
            editMuzzlePoint = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    "Chinh MuzzlePoint",
                    "BAT: hien o nhap Muzzle Position " +
                    "va tay nam trong Scene View.\n" +
                    "TAT: chi chinh vi tri/goc xoay sung.\n\n" +
                    "Du lieu MuzzlePoint cu khong bi xoa."
                ),
                editMuzzlePoint
            );

            if (editMuzzlePoint)
            {
                EditorGUILayout.HelpBox(
                    "MuzzlePoint la diem dau nong, " +
                    "di chuyen cung Weapon.\n\n" +
                    "Co the nhap X/Y/Z ben duoi HOAC " +
                    "keo tay nam MuzzlePoint trong Scene View.\n\n" +
                    "Toa do la LOCAL so voi Weapon, " +
                    "khong phai toa do World.",
                    MessageType.Info
                );

                EditorGUI.BeginChangeCheck();

                Vector3 muzzlePosition =
                    EditorGUILayout.Vector3Field(
                        new GUIContent(
                            "Muzzle Position",
                            "Vi tri local cua MuzzlePoint " +
                            "so voi Weapon.\n\n" +
                            "X: theo be ngang sprite.\n" +
                            "Y: theo chieu doc sprite.\n" +
                            "Z: khoang cach ra khoi mat sprite.\n\n" +
                            "Gia tri luu rieng cho tung WD " +
                            "va tung huong Up/Down/Left/Right."
                        ),
                        weaponVisual.PoseEditingMuzzlePosition
                    );

                if (EditorGUI.EndChangeCheck())
                {
                    weaponVisual.SetPoseEditingMuzzlePosition(
                        muzzlePosition
                    );

                    SceneView.RepaintAll();
                }

                Transform muzzle =
                    weaponVisual.MuzzlePoint;

                if (muzzle)
                {
                    EditorGUILayout.Vector3Field(
                        new GUIContent(
                            "World Position",
                            "Toa do thuc te cua dau nong " +
                            "trong the gioi 3D. Chi de xem."
                        ),
                        muzzle.position
                    );
                }
            }
        }

        EditorGUILayout.Space(12);

        // =====================================
        // C. LUU DU LIEU
        // =====================================

        EditorGUILayout.LabelField(
            "C. Luu thong so",
            EditorStyles.boldLabel
        );

        bool saveMuzzle =
            editMuzzlePoint &&
            weaponVisual.SupportsMuzzlePoint;

        string saveLabel = saveMuzzle
            ? "LUU WEAPON + MUZZLE / " + direction
            : "LUU WEAPON / " + direction;

        Color previousColor = GUI.backgroundColor;

        GUI.backgroundColor =
            new Color(0.55f, 0.85f, 0.65f);

        if (GUILayout.Button(
            saveLabel,
            GUILayout.Height(38)))
        {
            SavePose(
                weaponVisual,
                data,
                direction,
                saveMuzzle
            );
        }

        GUI.backgroundColor = previousColor;

        EditorGUILayout.Space(3);

        if (GUILayout.Button(
            "KHOI PHUC THONG SO TU ASSET"))
        {
            weaponVisual.ReloadPoseEditingFromData();
        }

        if (GUILayout.Button(
            "KET THUC CAN CHINH (F7)"))
        {
            weaponVisual.EndPoseEditing();
        }
    }

    // =========================================
    // KEO MUZZLE TRONG SCENE VIEW
    // =========================================

    private void OnSceneGUI()
    {
        if (!Application.isPlaying)
            return;

        WeaponVisualDirection weaponVisual =
            (WeaponVisualDirection)target;

        if (!weaponVisual ||
            !weaponVisual.IsPoseEditing ||
            !weaponVisual.SupportsMuzzlePoint ||
            !editMuzzlePoint)
        {
            return;
        }

        Transform muzzle =
            weaponVisual.MuzzlePoint;

        if (!muzzle)
            return;

        Vector3 currentWorldPosition =
            muzzle.position;

        Handles.color = Color.red;

        float handleSize =
            HandleUtility.GetHandleSize(
                currentWorldPosition
            ) * 0.12f;

        Handles.SphereHandleCap(
            0,
            currentWorldPosition,
            Quaternion.identity,
            handleSize,
            EventType.Repaint
        );

        Handles.Label(
            currentWorldPosition + Vector3.up * handleSize,
            "MUZZLE - " +
            weaponVisual.PoseEditingDirection
        );

        EditorGUI.BeginChangeCheck();

        // Tay nam di chuyen trong World.
        // Ket qua duoc doi ve toa do local cua Weapon.
        Vector3 newWorldPosition =
            Handles.PositionHandle(
                currentWorldPosition,
                Quaternion.identity
            );

        if (EditorGUI.EndChangeCheck())
        {
            Vector3 newLocalPosition =
                weaponVisual.transform.InverseTransformPoint(
                    newWorldPosition
                );

            weaponVisual.SetPoseEditingMuzzlePosition(
                newLocalPosition
            );

            Repaint();
        }
    }

    // =========================================
    // LUU WEAPON + MUZZLE
    // =========================================

    private static void SavePose(
        WeaponVisualDirection visual,
        WeaponData data,
        string direction,
        bool saveMuzzle)
    {
        if (!visual || !data)
            return;

        if (!AssetDatabase.Contains(data))
        {
            Debug.LogError(
                "[Zimbo Pose] WD khong phai " +
                "asset trong Project. Khong the luu."
            );

            return;
        }

        WeaponMuzzleDatabase database = null;

        // Tim hoac tao database TRUOC khi sua WD,
        // tranh truong hop luu duoc mot nua.
        if (saveMuzzle)
        {
            database = GetOrCreateMuzzleDatabase();

            if (!database)
            {
                Debug.LogError(
                    "[Zimbo Pose] Khong the tao " +
                    "database MuzzlePoint."
                );

                return;
            }
        }

        Vector3 position =
            visual.PoseEditingPosition;

        float rotationX =
            visual.PoseEditingRotationX;

        Undo.RecordObject(
            data,
            "Save Zimbo Weapon Pose " + direction
        );

        // Bao dam WD su dung gia tri custom
        // vua duoc luu.
        data.useCustomWeaponPositions = true;
        data.useCustomWeaponRotationX = true;

        switch (direction)
        {
            case "Up":
                data.upPosition = position;
                data.upRotationX = rotationX;
                break;

            case "Down":
                data.downPosition = position;
                data.downRotationX = rotationX;
                break;

            case "Left":
                data.leftPosition = position;
                data.leftRotationX = rotationX;
                break;

            case "Right":
                data.rightPosition = position;
                data.rightRotationX = rotationX;
                break;

            default:
                Debug.LogError(
                    "[Zimbo Pose] Huong khong hop le: " +
                    direction
                );

                return;
        }

        EditorUtility.SetDirty(data);

        if (saveMuzzle && database)
        {
            Undo.RecordObject(
                database,
                "Save Zimbo Muzzle " + direction
            );

            database.SetPosition(
                data,
                direction,
                visual.PoseEditingMuzzlePosition
            );

            EditorUtility.SetDirty(database);

            // Cap nhat tham chieu cho Player dang Play.
            visual.SetMuzzleDatabase(database);
        }

        // Luu asset that tren o dia.
        // Thong so van ton tai sau Stop Play.
        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo Pose] DA LUU THANH CONG\n" +
            "Weapon: " + data.name + "\n" +
            "Direction: " + direction + "\n" +
            "Weapon Position: " + position + "\n" +
            "Weapon Rotation X: " + rotationX + "\n" +
            (saveMuzzle
                ? "Muzzle Position: " +
                  visual.PoseEditingMuzzlePosition + "\n"
                : "Muzzle: Khong thay doi\n"),
            visual
        );
    }

    private static WeaponMuzzleDatabase
        GetOrCreateMuzzleDatabase()
    {
        WeaponMuzzleDatabase existing =
            AssetDatabase.LoadAssetAtPath
                <WeaponMuzzleDatabase>(DatabasePath);

        if (existing)
            return existing;

        // Tao thu muc neu chua ton tai.
        if (!AssetDatabase.IsValidFolder(
            "Assets/_Project"))
        {
            AssetDatabase.CreateFolder(
                "Assets",
                "_Project"
            );
        }

        if (!AssetDatabase.IsValidFolder(
            "Assets/_Project/Resources"))
        {
            AssetDatabase.CreateFolder(
                "Assets/_Project",
                "Resources"
            );
        }

        WeaponMuzzleDatabase database =
            ScriptableObject.CreateInstance
                <WeaponMuzzleDatabase>();

        AssetDatabase.CreateAsset(
            database,
            DatabasePath
        );

        AssetDatabase.SaveAssets();

        return database;
    }
}
