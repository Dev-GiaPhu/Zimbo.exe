
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ZimboEnemySetupEditor
{
    private const string DataPath =
        "Assets/_Project/Data/Enemies/ZV_ZimboSmall.asset";

    private const string PrefabPath =
        "Assets/_Project/Prefabs/Enemies/PF_ZimboSmall.prefab";

    [MenuItem(
        "Tools/Zimbo/Enemies/Create Zombie Small Setup"
    )]
    public static void CreateZombieSmall()
    {
        Sprite[] downIdle = FindFrames(
            "Zombie_Small_Down_Idle-Sheet6"
        );

        Sprite[] downWalk = FindFrames(
            "Zombie_Small_Down_walk-Sheet6"
        );

        Sprite[] upIdle = FindFrames(
            "Zombie_Small_Up_Idle-Sheet6"
        );

        Sprite[] upWalk = FindFrames(
            "Zombie_Small_Up_Walk-Sheet6"
        );

        Sprite[] leftIdle = FindFrames(
            "Zombie_Small_Side-left_Idle-Sheet6"
        );

        Sprite[] leftWalk = FindFrames(
            "Zombie_Small_Side-left_Walk-Sheet6"
        );

        Sprite[] rightIdle = FindFrames(
            "Zombie_Small_Side_Idle-Sheet6"
        );

        Sprite[] rightWalk = FindFrames(
            "Zombie_Small_Side_Walk-Sheet6"
        );

        if (!HasSixFrames(downIdle) ||
            !HasSixFrames(downWalk) ||
            !HasSixFrames(upIdle) ||
            !HasSixFrames(upWalk) ||
            !HasSixFrames(leftIdle) ||
            !HasSixFrames(leftWalk) ||
            !HasSixFrames(rightIdle) ||
            !HasSixFrames(rightWalk))
        {
            Debug.LogError(
                "[Zimbo Enemy] Chưa thể tạo Zimbo.\n" +
                "Kiểm tra Console để biết sheet thiếu.\n" +
                "Mỗi sheet phải được Slice thành 6 Sprite.\n" +
                "Công cụ không thay đổi Sprite Import Settings."
            );

            return;
        }

        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Data");
        EnsureFolder("Assets/_Project/Data/Enemies");
        EnsureFolder("Assets/_Project/Prefabs");
        EnsureFolder("Assets/_Project/Prefabs/Enemies");

        ZimboEnemyVisualData data =
            AssetDatabase.LoadAssetAtPath
                <ZimboEnemyVisualData>(DataPath);

        if (!data)
        {
            data =
                ScriptableObject.CreateInstance
                    <ZimboEnemyVisualData>();

            data.down.idle = downIdle;
            data.down.walk = downWalk;

            data.up.idle = upIdle;
            data.up.walk = upWalk;

            data.left.idle = leftIdle;
            data.left.walk = leftWalk;

            data.right.idle = rightIdle;
            data.right.walk = rightWalk;

            AssetDatabase.CreateAsset(data, DataPath);

            Debug.Log(
                "[Zimbo Enemy] Đã tạo Visual Data: " +
                DataPath
            );
        }
        else
        {
            Debug.Log(
                "[Zimbo Enemy] Visual Data đã tồn tại, " +
                "giữ nguyên: " + DataPath
            );
        }

        GameObject existing =
            AssetDatabase.LoadAssetAtPath
                <GameObject>(PrefabPath);

        if (!existing)
        {
            CreatePrefab(data);
        }
        else
        {
            Debug.Log(
                "[Zimbo Enemy] Prefab đã tồn tại. " +
                "Không ghi đè: " + PrefabPath
            );
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        GameObject prefab =
            AssetDatabase.LoadAssetAtPath
                <GameObject>(PrefabPath);

        if (prefab)
        {
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }

        Debug.Log(
            "[Zimbo Enemy] Hoàn thành tạo Zombie Small.\n" +
            "Visual Data: " + DataPath + "\n" +
            "Prefab: " + PrefabPath
        );
    }

    private static void CreatePrefab(
        ZimboEnemyVisualData data)
    {
        GameObject root =
            new GameObject("PF_ZimboSmall");

        try
        {
            CharacterController controller =
                root.AddComponent<CharacterController>();

            controller.height = 1f;
            controller.radius = 0.25f;
            controller.center = new Vector3(
                0f,
                0.5f,
                0f
            );

            controller.stepOffset = 0.15f;

            root.AddComponent<ZimboEnemyMovement>();

            ZimboEnemyVisual enemyVisual =
                root.AddComponent<ZimboEnemyVisual>();

            GameObject visualObject =
                new GameObject("Visual");

            visualObject.transform.SetParent(
                root.transform,
                false
            );

            SpriteRenderer renderer =
                visualObject.AddComponent<SpriteRenderer>();

            Sprite firstSprite =
                data.down.idle.Length > 0
                    ? data.down.idle[0]
                    : null;

            renderer.sprite = firstSprite;
            renderer.sortingLayerID = 0;
            renderer.sortingOrder = 0;
            renderer.sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Project/Art/Material/M_Pixel.mat"
                );

            // Tạm căn chân sprite về cao độ root.
            // Có thể chỉnh Transform Visual trong Prefab.
            if (firstSprite)
            {
                float groundOffset = Mathf.Max(
                    0f,
                    -firstSprite.bounds.min.y
                );

                visualObject.transform.localPosition =
                    new Vector3(0f, groundOffset, 0f);
            }

            SerializedObject serialized =
                new SerializedObject(enemyVisual);

            serialized.FindProperty("visualData")
                .objectReferenceValue = data;

            serialized.FindProperty("visualRoot")
                .objectReferenceValue =
                    visualObject.transform;

            serialized.FindProperty("spriteRenderer")
                .objectReferenceValue = renderer;

            serialized.FindProperty("movement")
                .objectReferenceValue =
                    root.GetComponent<ZimboEnemyMovement>();

            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath
            );

            Debug.Log(
                "[Zimbo Enemy] Đã tạo Prefab: " +
                PrefabPath
            );
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static Sprite[] FindFrames(
        string exactSheetName)
    {
        string[] guids = AssetDatabase.FindAssets(
            exactSheetName + " t:Texture2D"
        );

        string path = null;

        foreach (string guid in guids)
        {
            string candidate =
                AssetDatabase.GUIDToAssetPath(guid);

            string actualName =
                Path.GetFileNameWithoutExtension(candidate);

            if (string.Equals(
                actualName,
                exactSheetName,
                StringComparison.OrdinalIgnoreCase))
            {
                path = candidate;
                break;
            }
        }

        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError(
                "[Zimbo Enemy] Không tìm thấy PNG: " +
                exactSheetName
            );

            return new Sprite[0];
        }

        Sprite[] sprites =
            AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(s => s.rect.x)
                .ThenByDescending(s => s.rect.y)
                .ToArray();

        if (sprites.Length != 6)
        {
            Debug.LogError(
                "[Zimbo Enemy] Sheet chưa đúng 6 Sprite:\n" +
                path + "\n" +
                "Số Sprite tìm thấy: " +
                sprites.Length + "\n" +
                "Hãy kiểm tra Sprite Mode = Multiple " +
                "và Slice đúng 6 frame."
            );
        }

        return sprites;
    }

    private static bool HasSixFrames(Sprite[] sprites)
    {
        return sprites != null && sprites.Length == 6;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent =
            Path.GetDirectoryName(path)
                .Replace("\\", "/");

        string folderName = Path.GetFileName(path);

        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(
            parent,
            folderName
        );
    }
}
