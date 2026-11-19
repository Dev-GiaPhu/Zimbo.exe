
#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class ZimboNavMeshMeshScanner
{
    [MenuItem(
        "Tools/Zimbo/NavMesh/Find Unreadable Meshes"
    )]
    private static void Scan()
    {
        NavMeshSurface[] surfaces =
            Object.FindObjectsByType<NavMeshSurface>(
                FindObjectsSortMode.None
            );

        int problemCount = 0;

        foreach (NavMeshSurface surface in surfaces)
        {
            if (!surface.isActiveAndEnabled)
                continue;

            if (surface.useGeometry ==
                NavMeshCollectGeometry.PhysicsColliders)
            {
                MeshCollider[] colliders =
                    Object.FindObjectsByType<MeshCollider>(
                        FindObjectsSortMode.None
                    );

                foreach (MeshCollider collider in colliders)
                {
                    if (!collider.enabled ||
                        !Included(surface, collider.gameObject))
                        continue;

                    Mesh mesh = collider.sharedMesh;

                    if (!mesh || mesh.isReadable)
                        continue;

                    Report(
                        surface,
                        collider.gameObject,
                        mesh,
                        ref problemCount
                    );
                }
            }
            else
            {
                MeshFilter[] filters =
                    Object.FindObjectsByType<MeshFilter>(
                        FindObjectsSortMode.None
                    );

                foreach (MeshFilter filter in filters)
                {
                    if (!Included(surface, filter.gameObject))
                        continue;

                    Renderer renderer =
                        filter.GetComponent<Renderer>();

                    if (!renderer || !renderer.enabled)
                        continue;

                    Mesh mesh = filter.sharedMesh;

                    if (!mesh || mesh.isReadable)
                        continue;

                    Report(
                        surface,
                        filter.gameObject,
                        mesh,
                        ref problemCount
                    );
                }
            }
        }

        if (problemCount == 0)
        {
            Debug.Log(
                "[Zimbo NavMesh] Không tìm thấy Mesh " +
                "không thể đọc trong các nguồn đang quét. " +
                "Hãy chạy khi những Chunk gây cảnh báo " +
                "đã được tải."
            );
        }
        else
        {
            Debug.LogWarning(
                "[Zimbo NavMesh] Tìm thấy " +
                problemCount +
                " nguồn Mesh cần kiểm tra."
            );
        }
    }

    private static bool Included(
        NavMeshSurface surface,
        GameObject target)
    {
        return
            (surface.layerMask.value &
             (1 << target.layer)) != 0;
    }

    private static void Report(
        NavMeshSurface surface,
        GameObject target,
        Mesh mesh,
        ref int count)
    {
        count++;

        string assetPath =
            AssetDatabase.GetAssetPath(mesh);

        if (string.IsNullOrEmpty(assetPath))
            assetPath = "(Built-in hoặc Runtime Mesh)";

        Debug.LogWarning(
            "[Zimbo NavMesh] UNREADABLE MESH\n" +
            "Mesh: " + mesh.name + "\n" +
            "Object: " + GetPath(target.transform) + "\n" +
            "Layer: " +
            LayerMask.LayerToName(target.layer) + "\n" +
            "Asset: " + assetPath + "\n" +
            "NavMeshSurface: " + surface.name,
            target
        );
    }

    private static string GetPath(Transform target)
    {
        string path = target.name;

        while (target.parent)
        {
            target = target.parent;
            path = target.name + "/" + path;
        }

        return path;
    }
}

#endif
