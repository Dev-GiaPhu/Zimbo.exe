
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ZimboWeaponCombat))]
public class ZimboWeaponCombatEditor : Editor
{
    private const string PrefabFolder =
        "Assets/_Project/Prefabs/Combat";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField(
            "ZIMBO - COMBAT PREFAB SETUP",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Prefab chưa có: tạo mới.\n\n" +
            "Prefab đã có: chỉ cập nhật Sprite.\n\n" +
            "Đối với Muzzle Flash:\n" +
            "- Một bộ Frames dùng chung.\n" +
            "- TẤT CẢ SpriteRenderer nhận cùng Sprite.\n\n" +
            "Không thay đổi Transform, Light, Material, " +
            "Color, Rotation, Scale hay Hierarchy.",
            MessageType.Info
        );

        using (new EditorGUI.DisabledScope(
            Application.isPlaying))
        {
            if (GUILayout.Button(
                "TẠO PREFAB / CẬP NHẬT SPRITES",
                GUILayout.Height(38)))
            {
                CreateOrUpdateAll();
            }
        }
    }

    private void CreateOrUpdateAll()
    {
        EnsureFolders();

        SerializedObject combat =
            new SerializedObject(target);

        combat.Update();

        int success = 0;

        if (Assign(
            combat,
            "akProjectilePrefab",
            GetOrUpdateProjectile(
                combat,
                "akProjectilePrefab",
                "PF_AK_Projectile",
                "Gun-bullet_Bullet")))
        {
            success++;
        }

        if (Assign(
            combat,
            "pistolProjectilePrefab",
            GetOrUpdateProjectile(
                combat,
                "pistolProjectilePrefab",
                "PF_Pistol_Projectile",
                "Pistol-bullet_Bullet")))
        {
            success++;
        }

        if (Assign(
            combat,
            "shotgunProjectilePrefab",
            GetOrUpdateProjectile(
                combat,
                "shotgunProjectilePrefab",
                "PF_Shotgun_Projectile",
                "Shotgun-bullet")))
        {
            success++;
        }

        if (Assign(
            combat,
            "flashDownPrefab",
            GetOrUpdateFlash(
                combat,
                "flashDownPrefab",
                "PF_MuzzleFlash_Down",
                "Fire_Down-Sheet3")))
        {
            success++;
        }

        if (Assign(
            combat,
            "flashUpPrefab",
            GetOrUpdateFlash(
                combat,
                "flashUpPrefab",
                "PF_MuzzleFlash_Up",
                "Fire_Up-Sheet3")))
        {
            success++;
        }

        if (Assign(
            combat,
            "flashLeftPrefab",
            GetOrUpdateFlash(
                combat,
                "flashLeftPrefab",
                "PF_MuzzleFlash_Left",
                "Fire_side-left-Sheet3")))
        {
            success++;
        }

        if (Assign(
            combat,
            "flashRightPrefab",
            GetOrUpdateFlash(
                combat,
                "flashRightPrefab",
                "PF_MuzzleFlash_Right",
                "Fire_side-Sheet3")))
        {
            success++;
        }

        combat.ApplyModifiedProperties();

        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo Combat] Hoàn tất: " +
            success + "/7 Prefab.\n" +
            "Tất cả SpriteRenderer của Fire " +
            "dùng chung bộ Frames.",
            target
        );
    }

    // ======================================
    // XÁC ĐỊNH PREFAB
    // ======================================

    private static string ResolvePrefabPath(
        SerializedObject combat,
        string propertyName,
        string prefabName)
    {
        SerializedProperty property =
            combat.FindProperty(propertyName);

        if (property != null &&
            property.objectReferenceValue)
        {
            string assignedPath =
                AssetDatabase.GetAssetPath(
                    property.objectReferenceValue
                );

            if (!string.IsNullOrEmpty(assignedPath) &&
                assignedPath.EndsWith(
                    ".prefab",
                    StringComparison.OrdinalIgnoreCase))
            {
                // Ưu tiên Prefab người dùng đã gán.
                return assignedPath;
            }
        }

        return PrefabFolder + "/" +
               prefabName + ".prefab";
    }

    // ======================================
    // PROJECTILE PREFAB
    // ======================================

    private static ZimboProjectile GetOrUpdateProjectile(
        SerializedObject combat,
        string propertyName,
        string prefabName,
        string spriteName)
    {
        string path = ResolvePrefabPath(
            combat,
            propertyName,
            prefabName
        );

        Sprite sprite = FindSingleSprite(spriteName);

        GameObject existing =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                path
            );

        if (existing)
        {
            if (sprite)
                UpdateProjectileSprite(path, sprite);

            GameObject updated =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    path
                );

            return updated
                ? updated.GetComponent<ZimboProjectile>()
                : null;
        }

        if (!sprite)
            return null;

        GameObject root = new GameObject(prefabName);

        try
        {
            ZimboProjectile projectile =
                root.AddComponent<ZimboProjectile>();

            GameObject visual =
                new GameObject("Visual");

            visual.transform.SetParent(
                root.transform,
                false
            );

            SpriteRenderer renderer =
                visual.AddComponent<SpriteRenderer>();

            renderer.sprite = sprite;

            visual.transform.localScale =
                Vector3.one * 1.5f;

            GameObject lightAnchor =
                new GameObject("LightAnchor");

            lightAnchor.transform.SetParent(
                root.transform,
                false
            );

            SerializedObject serialized =
                new SerializedObject(projectile);

            serialized.FindProperty("visualRoot")
                .objectReferenceValue =
                    visual.transform;

            serialized.FindProperty("spriteRenderer")
                .objectReferenceValue =
                    renderer;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(
                root,
                path
            );
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }

        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                path
            );

        return prefab
            ? prefab.GetComponent<ZimboProjectile>()
            : null;
    }

    private static void UpdateProjectileSprite(
        string path,
        Sprite sprite)
    {
        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(path);

            ZimboProjectile projectile =
                root.GetComponent<ZimboProjectile>();

            if (!projectile)
                return;

            SerializedObject serialized =
                new SerializedObject(projectile);

            SerializedProperty property =
                serialized.FindProperty("spriteRenderer");

            SpriteRenderer renderer =
                property != null
                    ? property.objectReferenceValue
                        as SpriteRenderer
                    : null;

            if (!renderer)
            {
                renderer =
                    root.GetComponentInChildren<SpriteRenderer>(
                        true
                    );
            }

            if (renderer && renderer.sprite != sprite)
            {
                renderer.sprite = sprite;

                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    path
                );
            }
        }
        finally
        {
            if (root)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ======================================
    // MUZZLE FLASH PREFAB
    // ======================================

    private static ZimboMuzzleFlash GetOrUpdateFlash(
        SerializedObject combat,
        string propertyName,
        string prefabName,
        string spriteSheetName)
    {
        string path = ResolvePrefabPath(
            combat,
            propertyName,
            prefabName
        );

        GameObject existing =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                path
            );

        Sprite[] frames =
            FindFireFrames(spriteSheetName);

        if (existing)
        {
            if (frames != null)
                UpdateFlashSprites(path, frames);

            GameObject updated =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    path
                );

            return updated
                ? updated.GetComponent<ZimboMuzzleFlash>()
                : null;
        }

        if (frames == null)
            return null;

        GameObject root = new GameObject(prefabName);

        try
        {
            ZimboMuzzleFlash flash =
                root.AddComponent<ZimboMuzzleFlash>();

            GameObject visual =
                new GameObject("Visual");

            visual.transform.SetParent(
                root.transform,
                false
            );

            SpriteRenderer renderer =
                visual.AddComponent<SpriteRenderer>();

            renderer.sprite = frames[0];

            GameObject lightAnchor =
                new GameObject("LightAnchor");

            lightAnchor.transform.SetParent(
                root.transform,
                false
            );

            SerializedObject serialized =
                new SerializedObject(flash);

            SerializedProperty list =
                serialized.FindProperty("spriteRenderers");

            list.arraySize = 1;

            list.GetArrayElementAtIndex(0)
                .objectReferenceValue = renderer;

            SerializedProperty oldRenderer =
                serialized.FindProperty("spriteRenderer");

            if (oldRenderer != null)
            {
                oldRenderer.objectReferenceValue =
                    renderer;
            }

            SerializedProperty visualRoot =
                serialized.FindProperty("visualRoot");

            if (visualRoot != null)
            {
                visualRoot.objectReferenceValue =
                    visual.transform;
            }

            SetFrames(
                serialized.FindProperty("frames"),
                frames
            );

            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(
                root,
                path
            );
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }

        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                path
            );

        return prefab
            ? prefab.GetComponent<ZimboMuzzleFlash>()
            : null;
    }

    // ======================================
    // CHỈ CẬP NHẬT SPRITES CỦA PREFAB CŨ
    // ======================================

    private static void UpdateFlashSprites(
        string path,
        Sprite[] frames)
    {
        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(path);

            ZimboMuzzleFlash flash =
                root.GetComponent<ZimboMuzzleFlash>();

            if (!flash)
            {
                Debug.LogError(
                    "[Zimbo Fire] Prefab thiếu " +
                    "ZimboMuzzleFlash: " + path
                );

                return;
            }

            SerializedObject serialized =
                new SerializedObject(flash);

            SerializedProperty framesProperty =
                serialized.FindProperty("frames");

            if (framesProperty == null)
            {
                Debug.LogError(
                    "[Zimbo Fire] Không tìm thấy " +
                    "trường Frames trong " + path
                );

                return;
            }

            bool changed = SetFrames(
                framesProperty,
                frames
            );

            // Danh sách này do người dùng tự gán.
            // KHÔNG thay đổi số lượng hoặc thứ tự.
            SerializedProperty rendererList =
                serialized.FindProperty("spriteRenderers");

            bool foundRenderer = false;

            if (rendererList != null &&
                rendererList.isArray)
            {
                for (int i = 0;
                    i < rendererList.arraySize;
                    i++)
                {
                    SpriteRenderer renderer =
                        rendererList
                            .GetArrayElementAtIndex(i)
                            .objectReferenceValue
                            as SpriteRenderer;

                    if (!renderer)
                        continue;

                    foundRenderer = true;

                    // CÙNG 1 SPRITE cho tất cả
                    // Renderer trong danh sách.
                    if (renderer.sprite != frames[0])
                    {
                        renderer.sprite = frames[0];
                        changed = true;
                    }
                }
            }

            // Prefab cũ chưa có danh sách.
            if (!foundRenderer)
            {
                SerializedProperty legacy =
                    serialized.FindProperty(
                        "spriteRenderer"
                    );

                SpriteRenderer renderer =
                    legacy != null
                        ? legacy.objectReferenceValue
                            as SpriteRenderer
                        : null;

                if (!renderer)
                {
                    renderer =
                        root.GetComponentInChildren
                            <SpriteRenderer>(true);
                }

                if (renderer &&
                    renderer.sprite != frames[0])
                {
                    renderer.sprite = frames[0];
                    changed = true;
                }
            }

            if (!changed)
                return;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Chỉ các trường Sprite và Frames
            // đã được thay đổi.
            // Không tạo lại Prefab.
            PrefabUtility.SaveAsPrefabAsset(
                root,
                path
            );
        }
        finally
        {
            if (root)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ======================================
    // SPRITE HELPERS
    // ======================================

    private static bool SetFrames(
        SerializedProperty array,
        Sprite[] sprites)
    {
        if (array == null || sprites == null)
            return false;

        bool changed =
            array.arraySize != sprites.Length;

        if (!changed)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                if (array.GetArrayElementAtIndex(i)
                    .objectReferenceValue != sprites[i])
                {
                    changed = true;
                    break;
                }
            }
        }

        if (!changed)
            return false;

        array.arraySize = sprites.Length;

        for (int i = 0; i < sprites.Length; i++)
        {
            array.GetArrayElementAtIndex(i)
                .objectReferenceValue = sprites[i];
        }

        return true;
    }

    private static Sprite FindSingleSprite(
        string textureName)
    {
        string path = FindTexturePath(textureName);

        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning(
                "[Zimbo Combat] Không tìm thấy: " +
                textureName
            );

            return null;
        }

        Sprite[] sprites =
            AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogWarning(
                "[Zimbo Combat] PNG chưa import Sprite: " +
                path
            );

            return null;
        }

        return sprites[0];
    }

    private static Sprite[] FindFireFrames(
        string textureName)
    {
        string path = FindTexturePath(textureName);

        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning(
                "[Zimbo Fire] Không tìm thấy sheet: " +
                textureName
            );

            return null;
        }

        Sprite[] sprites =
            AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(s => s.rect.x)
                .ThenByDescending(s => s.rect.y)
                .ThenBy(s => s.name)
                .ToArray();

        if (sprites.Length != 3)
        {
            Debug.LogWarning(
                "[Zimbo Fire] Sheet phải có " +
                "đúng 3 Sprite: " +
                path + "\n" +
                "Hiện tại: " + sprites.Length
            );

            return null;
        }

        return sprites;
    }

    private static string FindTexturePath(
        string textureName)
    {
        string[] guids =
            AssetDatabase.FindAssets(
                textureName + " t:Texture2D"
            );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            if (string.Equals(
                Path.GetFileNameWithoutExtension(path),
                textureName,
                StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }
        }

        return null;
    }

    private static bool Assign(
        SerializedObject serialized,
        string propertyName,
        UnityEngine.Object value)
    {
        if (!value)
            return false;

        SerializedProperty property =
            serialized.FindProperty(propertyName);

        if (property == null)
            return false;

        property.objectReferenceValue = value;
        return true;
    }

    // ======================================
    // FOLDERS
    // ======================================

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Prefabs");
        EnsureFolder("Assets/_Project/Prefabs/Combat");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent =
            Path.GetDirectoryName(path).Replace("\\", "/");

        AssetDatabase.CreateFolder(
            parent,
            Path.GetFileName(path)
        );
    }
}
