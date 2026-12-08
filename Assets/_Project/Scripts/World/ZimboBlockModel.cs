using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dựng mô hình 3D khối hộp kiểu Blockbench lúc chạy (bàn chế tạo, máy bán hàng...).
///
/// - Mỗi khối là Cube có sẵn của Unity, tô một màu phẳng.
/// - Mỗi màu dùng chung một vật liệu (nhân bản từ vật liệu URP Lit gốc,
///   bỏ texture) để SRP Batcher gộp lệnh vẽ.
/// - Không tạo Collider (vật thể chủ tự có Collider tổng).
/// </summary>
public static class ZimboBlockModel
{
    private static readonly Dictionary<long, Material> materials = new Dictionary<long, Material>();
    private static Mesh cubeMesh;

    public static Mesh CubeMesh => cubeMesh ? cubeMesh : (cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx"));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        materials.Clear();
        cubeMesh = null;
    }

    /// <summary>Tạo nút gốc rỗng cho mô hình.</summary>
    public static Transform CreateRoot(Transform parent, string name = "Model3D")
    {
        Transform root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.gameObject.layer = parent.gameObject.layer;
        return root;
    }

    /// <summary>Thêm một khối (tâm + kích thước theo mét, toạ độ cục bộ).</summary>
    public static Transform Box(Transform parent, Vector3 center, Vector3 size, Color color, Material baseMaterial, bool emissive = false)
    {
        GameObject cube = new GameObject("Cube");
        cube.layer = parent.gameObject.layer;
        Transform t = cube.transform;
        t.SetParent(parent, false);
        t.localPosition = center;
        t.localScale = size;
        cube.AddComponent<MeshFilter>().sharedMesh = CubeMesh;
        MeshRenderer renderer = cube.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = MaterialFor(baseMaterial, color, emissive);

        if (emissive)
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return t;
    }

    public static Material MaterialFor(Material baseMaterial, Color color, bool emissive = false)
    {
        Color32 c = color;
        long key = ((long)(baseMaterial ? baseMaterial.GetInstanceID() : 0) << 33) ^
                   ((long)c.r << 24 | (long)c.g << 16 | (long)c.b << 8 | (emissive ? 1L : 0L));

        if (materials.TryGetValue(key, out Material material) && material)
            return material;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        material = baseMaterial ? new Material(baseMaterial) : new Material(lit ? lit : Shader.Find("Standard"));
        material.name = "Block_" + ColorUtility.ToHtmlStringRGB(color) + (emissive ? "_Glow" : string.Empty);

        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", null);

        if (material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", null);

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        if (emissive && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.6f);
        }

        materials[key] = material;
        return material;
    }
}
