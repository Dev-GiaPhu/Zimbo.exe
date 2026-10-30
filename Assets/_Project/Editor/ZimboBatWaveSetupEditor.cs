
#if UNITY_EDITOR

using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Cài đặt hệ thống Bat Pixel Arc Wave.
///
/// Tạo:
/// - PF_BatArcWave.prefab
/// - M_BatArcWave.mat
/// - MESH_BatArcPreview.asset
///
/// Cài vào Player/Visual/Weapon.
///
/// Tắt hệ thống Melee Hits cũ trong
/// ZimboWeaponCombat để chỉ sóng mới gây damage.
///
/// Không sửa AK, Pistol, Shotgun hoặc Reload.
///
/// Nếu prefab đã tồn tại, mặc định giữ nguyên
/// những chỉnh sửa thủ công của người dùng.
/// </summary>
public class ZimboBatWaveSetupEditor : EditorWindow
{
    private const string OutputFolder =
        "Assets/_Project/Prefabs/Combat/Bat";

    private const string WavePrefabPath =
        OutputFolder + "/PF_BatArcWave.prefab";

    private const string WaveMaterialPath =
        OutputFolder + "/M_BatArcWave.mat";

    private const string WaveMeshPath =
        OutputFolder + "/MESH_BatArcPreview.asset";

    private const string PlayerPrefabPath =
        "Assets/_Project/Prefabs/Player.prefab";

    [SerializeField]
    private Color waveColor =
        new Color(0.94f, 0.9f, 0.78f, 1f);

    [SerializeField]
    private float previewRadius = 0.9f;

    [SerializeField]
    private float previewThickness = 0.18f;

    [SerializeField]
    private float previewAngle = 110f;

    [SerializeField]
    private float pixelStep = 0.045f;

    [SerializeField]
    private bool rebuildWaveAssets = false;

    [SerializeField]
    private bool installOnPlayerPrefab = true;

    [SerializeField]
    private bool updateScenePlayers = true;

    [SerializeField]
    private bool disableOldMeleeHits = true;

    // ==========================================
    // MENU
    // ==========================================

    [MenuItem(
        "Tools/Zimbo/Particles/Generate Bat Pixel Arc Wave"
    )]
    private static void Open()
    {
        ZimboBatWaveSetupEditor window =
            GetWindow<ZimboBatWaveSetupEditor>();

        window.titleContent =
            new GUIContent("Bat Pixel Arc Wave");

        window.minSize =
            new Vector2(450f, 490f);

        window.Show();
    }

    // ==========================================
    // EDITOR INTERFACE
    // ==========================================

    private void OnGUI()
    {
        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "BAT - PIXEL ARC WAVE",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Tạo sóng tấn công dạng vệt cung pixel.\n\n" +
            "Sóng lan từ Min Range đến Max Range.\n" +
            "Damage xảy ra khi vệt sóng chạm mục tiêu.\n\n" +
            "Góc, tầm đánh và tốc độ sóng chỉnh trên " +
            "ZimboBatWaveAttack của Weapon.",
            MessageType.Info
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "1. Wave Material",
            EditorStyles.boldLabel
        );

        waveColor = EditorGUILayout.ColorField(
            new GUIContent(
                "Wave Color",
                "Màu vệt sóng pixel.\n" +
                "Material dùng URP/Simple Lit, không Unlit.\n" +
                "Màu còn chịu ảnh hưởng ánh sáng trong Scene."
            ),
            waveColor
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "2. Prefab Preview Shape",
            EditorStyles.boldLabel
        );

        previewRadius = EditorGUILayout.Slider(
            new GUIContent(
                "Preview Radius",
                "Bán kính dùng cho Mesh mẫu trong Prefab Mode.\n" +
                "Không phải Max Range của damage.\n\n" +
                "Khi Play, bán kính được cập nhật " +
                "theo sóng tấn công."
            ),
            previewRadius,
            0.2f,
            2.5f
        );

        previewThickness = EditorGUILayout.Slider(
            new GUIContent(
                "Preview Thickness",
                "Độ dày vệt cung trong Prefab Mode.\n" +
                "Trong Game sử dụng Wave Width từ " +
                "ZimboBatWaveAttack."
            ),
            previewThickness,
            0.03f,
            0.6f
        );

        previewAngle = EditorGUILayout.Slider(
            new GUIContent(
                "Preview Angle",
                "Góc mở của Mesh mẫu trong Prefab Mode.\n" +
                "Trong Game sử dụng Arc Angle " +
                "của vùng damage."
            ),
            previewAngle,
            5f,
            180f
        );

        pixelStep = EditorGUILayout.Slider(
            new GUIContent(
                "Pixel Step",
                "Kích thước bậc pixel của Mesh mẫu.\n" +
                "Giảm để nét mịn hơn, tăng để nét pixel rõ hơn."
            ),
            pixelStep,
            0.01f,
            0.15f
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "3. Installation",
            EditorStyles.boldLabel
        );

        installOnPlayerPrefab = EditorGUILayout.Toggle(
            new GUIContent(
                "Install On Player Prefab",
                "Tự gắn ZimboBatWaveAttack lên\n" +
                "Player/Visual/Weapon và gán prefab sóng."
            ),
            installOnPlayerPrefab
        );

        updateScenePlayers = EditorGUILayout.Toggle(
            new GUIContent(
                "Update Scene Players",
                "Cập nhật các Player đang có trong Scene.\n" +
                "Hữu ích nếu Player đã có component override " +
                "hoặc không còn liên kết prefab."
            ),
            updateScenePlayers
        );

        disableOldMeleeHits = EditorGUILayout.Toggle(
            new GUIContent(
                "Disable Old Melee Hits",
                "BẮT BUỘC để tránh gây Damage hai lần.\n\n" +
                "Tắt enableMeleeHits trong ZimboWeaponCombat.\n" +
                "Sóng mới sẽ đảm nhiệm Damage của Bat.\n\n" +
                "Không ảnh hưởng súng hoặc Reload."
            ),
            disableOldMeleeHits
        );

        rebuildWaveAssets = EditorGUILayout.Toggle(
            new GUIContent(
                "Rebuild Wave Assets",
                "OFF: Giữ các prefab/material/mesh " +
                "đã chỉnh thủ công.\n\n" +
                "ON: Ghi lại hình và Material " +
                "theo thông số cửa sổ này."
            ),
            rebuildWaveAssets
        );

        EditorGUILayout.Space(12);

        EditorGUI.BeginDisabledGroup(
            EditorApplication.isPlayingOrWillChangePlaymode
        );

        if (GUILayout.Button(
            "GENERATE & INSTALL BAT WAVE",
            GUILayout.Height(40f)
        ))
        {
            GenerateAndInstall();
        }

        EditorGUI.EndDisabledGroup();
    }

    // ==========================================
    // GENERATE ASSETS
    // ==========================================

    private void GenerateAndInstall()
    {
        EnsureFolder(OutputFolder);

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Simple Lit"
        );

        if (!shader)
        {
            Debug.LogError(
                "[Bat Wave] Không tìm thấy " +
                "Universal Render Pipeline/Simple Lit."
            );
            return;
        }

        Material material =
            GetOrCreateMaterial(shader);

        Mesh previewMesh =
            GetOrCreatePreviewMesh();

        if (!material || !previewMesh)
            return;

        ZimboBatArcWaveVisual prefab =
            GetOrCreateWavePrefab(
                previewMesh,
                material
            );

        if (!prefab)
            return;

        if (installOnPlayerPrefab)
            InstallOnPlayerPrefab(prefab);

        if (updateScenePlayers)
            InstallOnScenePlayers(prefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = prefab.gameObject;

        EditorUtility.DisplayDialog(
            "Bat Pixel Arc Wave",
            "Đã tạo hoặc cập nhật PF_BatArcWave.\n\n" +
            "Mở Player/Visual/Weapon để chỉnh:\n" +
            "- Min Range\n" +
            "- Max Range\n" +
            "- Arc Angle\n" +
            "- Wave Width\n" +
            "- Travel Time\n\n" +
            "Lưu Scene rồi Play để kiểm tra.",
            "OK"
        );
    }

    // ==========================================
    // MATERIAL
    // ==========================================

    private Material GetOrCreateMaterial(Shader shader)
    {
        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(
                WaveMaterialPath
            );

        if (material && !rebuildWaveAssets)
            return material;

        if (!material)
        {
            material = new Material(shader);
            material.name = "M_BatArcWave";

            AssetDatabase.CreateAsset(
                material,
                WaveMaterialPath
            );
        }

        material.shader = shader;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", waveColor);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", waveColor);

        // Dùng mặt đặc, không bị mờ do Alpha Blend.
        // Mesh có hình cung riêng, không cần Alpha Clip.
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 0f);

        if (material.HasProperty("_AlphaClip"))
            material.SetFloat("_AlphaClip", 0f);

        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 1f);

        if (material.HasProperty("_ZTest"))
        {
            material.SetFloat(
                "_ZTest",
                (float)CompareFunction.LessEqual
            );
        }

        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", 0f);

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.08f);

        material.renderQueue =
            (int)RenderQueue.Geometry + 10;

        EditorUtility.SetDirty(material);
        return material;
    }

    // ==========================================
    // SAVE MESH TO PROJECT
    // ==========================================

    private Mesh GetOrCreatePreviewMesh()
    {
        Mesh mesh =
            AssetDatabase.LoadAssetAtPath<Mesh>(
                WaveMeshPath
            );

        if (mesh && !rebuildWaveAssets)
            return mesh;

        if (!mesh)
        {
            mesh = new Mesh
            {
                name = "MESH_BatArcPreview"
            };

            AssetDatabase.CreateAsset(
                mesh,
                WaveMeshPath
            );
        }

        // Lưu hình cung ngay trong Mesh asset.
        // Mở prefab sẽ nhìn thấy hình dạng thật,
        // không cần chạy Game.
        ZimboBatArcWaveVisual.BuildArcMesh(
            mesh,
            previewRadius,
            previewThickness,
            previewAngle,
            pixelStep,
            64
        );

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // ==========================================
    // PREFAB
    // ==========================================

    private ZimboBatArcWaveVisual GetOrCreateWavePrefab(
        Mesh mesh,
        Material material)
    {
        GameObject existing =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                WavePrefabPath
            );

        if (existing && !rebuildWaveAssets)
        {
            return existing.GetComponent<
                ZimboBatArcWaveVisual>();
        }

        GameObject root =
            new GameObject("PF_BatArcWave");

        try
        {
            MeshFilter filter =
                root.AddComponent<MeshFilter>();

            MeshRenderer renderer =
                root.AddComponent<MeshRenderer>();

            filter.sharedMesh = mesh;
            renderer.sharedMaterial = material;

            renderer.shadowCastingMode =
                ShadowCastingMode.Off;

            renderer.receiveShadows = false;

            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = 0;

            root.AddComponent<ZimboBatArcWaveVisual>();

            GameObject saved =
                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    WavePrefabPath
                );

            return saved
                ? saved.GetComponent<
                    ZimboBatArcWaveVisual>()
                : null;
        }
        finally
        {
            DestroyImmediate(root);
        }
    }

    // ==========================================
    // INSTALL ON PLAYER PREFAB
    // ==========================================

    private void InstallOnPlayerPrefab(
        ZimboBatArcWaveVisual wave)
    {
        GameObject asset =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PlayerPrefabPath
            );

        if (!asset)
        {
            Debug.LogWarning(
                "[Bat Wave] Không thấy Player.prefab."
            );
            return;
        }

        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                PlayerPrefabPath
            );

            Transform weapon =
                root.transform.Find("Visual/Weapon");

            if (!weapon)
                return;

            InstallOnWeapon(weapon, wave, false);

            if (disableOldMeleeHits)
            {
                ZimboWeaponCombat combat =
                    root.GetComponentInChildren<
                        ZimboWeaponCombat>(true);

                DisableOldMelee(combat);
            }

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PlayerPrefabPath
            );
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Bat Wave] Player Prefab: " + ex
            );
        }
        finally
        {
            if (root)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ==========================================
    // INSTALL ON OPEN SCENES
    // ==========================================

    private void InstallOnScenePlayers(
        ZimboBatArcWaveVisual wave)
    {
        ZimboWeaponCombat[] combats =
            UnityEngine.Object.FindObjectsByType<
                ZimboWeaponCombat>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                );

        foreach (ZimboWeaponCombat combat in combats)
        {
            if (!combat ||
                !combat.gameObject.scene.IsValid() ||
                !combat.gameObject.scene.isLoaded)
            {
                continue;
            }

            Transform weapon =
                combat.transform.Find("Visual/Weapon");

            if (!weapon)
                continue;

            InstallOnWeapon(weapon, wave, true);

            if (disableOldMeleeHits)
                DisableOldMelee(combat);

            EditorSceneManager.MarkSceneDirty(
                combat.gameObject.scene
            );
        }
    }

    // ==========================================
    // INSTALL WAVE COMPONENT
    // ==========================================

    private static void InstallOnWeapon(
        Transform weapon,
        ZimboBatArcWaveVisual wave,
        bool useUndo)
    {
        // Gỡ component Bat FX cũ để không
        // sinh hai loại Swing chồng lên nhau.
        Component previous =
            weapon.GetComponent(
                "ZimboBatAttackParticles"
            );

        if (previous)
        {
            if (useUndo)
                Undo.DestroyObjectImmediate(previous);
            else
                DestroyImmediate(previous, true);
        }

        ZimboBatWaveAttack component =
            weapon.GetComponent<ZimboBatWaveAttack>();

        if (!component)
        {
            component = useUndo
                ? Undo.AddComponent<ZimboBatWaveAttack>(
                    weapon.gameObject
                )
                : weapon.gameObject.AddComponent<
                    ZimboBatWaveAttack>();
        }

        SerializedObject serialized =
            new SerializedObject(component);

        SerializedProperty prefabProperty =
            serialized.FindProperty("wavePrefab");

        if (prefabProperty != null)
        {
            prefabProperty.objectReferenceValue = wave;
        }

        // Nếu trước đó đã tạo PF_BatHit,
        // giữ nó làm hiệu ứng dự phòng.
        SerializedProperty fallback =
            serialized.FindProperty("fallbackHitPrefab");

        if (fallback != null &&
            fallback.objectReferenceValue == null)
        {
            GameObject hitAsset =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    OutputFolder + "/PF_BatHit.prefab"
                );

            if (hitAsset)
            {
                fallback.objectReferenceValue =
                    hitAsset.GetComponent<ParticleSystem>();
            }
        }

        serialized.ApplyModifiedProperties();

        if (useUndo)
        {
            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    component
                );
        }

        EditorUtility.SetDirty(component);
    }

    // ==========================================
    // DISABLE ORIGINAL MELEE DAMAGE
    // ==========================================

    private static void DisableOldMelee(
        ZimboWeaponCombat combat)
    {
        if (!combat)
            return;

        SerializedObject serialized =
            new SerializedObject(combat);

        SerializedProperty property =
            serialized.FindProperty("enableMeleeHits");

        if (property == null)
        {
            Debug.LogWarning(
                "[Bat Wave] Không tìm thấy " +
                "enableMeleeHits trong Combat."
            );
            return;
        }

        // Không sửa code Combat, chỉ tắt
        // hệ thống Melee Damage tức thời cũ.
        property.boolValue = false;

        serialized.ApplyModifiedProperties();

        if (combat.gameObject.scene.IsValid())
        {
            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    combat
                );
        }

        EditorUtility.SetDirty(combat);
    }

    // ==========================================
    // CREATE FOLDER
    // ==========================================

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');

        string current = "Assets";

        for (int i = 1; i < parts.Length; i++)
        {
            string next =
                current + "/" + parts[i];

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(
                    current,
                    parts[i]
                );
            }

            current = next;
        }
    }
}

#endif
