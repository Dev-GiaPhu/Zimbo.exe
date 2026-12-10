#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using U = ZimboAutoTestUtil;

public sealed class ZimboCoverageOnlyMarker : MonoBehaviour { }
public sealed class ZimboCoverageAbsentMarker : MonoBehaviour { }

public sealed class ZimboEditorCoverageTests
{
    [Test]
    public void TilemapGenerator_BuildsAndAssignsAnOwnedMeshCollider()
    {
        GameObject gridObject = new GameObject("Coverage Tilemap Grid", typeof(Grid));
        GameObject tilemapObject = new GameObject("Coverage Tilemap", typeof(Tilemap));
        tilemapObject.transform.SetParent(gridObject.transform, false);
        Tilemap tilemap = tilemapObject.GetComponent<Tilemap>();
        tilemap.orientation = Tilemap.Orientation.XZ;
        Component generator = tilemapObject.AddComponent(U.GameType("TilemapToMeshCollider"));
        Texture2D texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        U.Set(generator, "autoRebuild", false);
        U.Set(generator, "heightOffset", 0f);

        try
        {
            tilemap.SetTile(Vector3Int.zero, tile);
            tilemap.CompressBounds();

            U.Call(generator, "Generate3DCollider");

            Mesh mesh = U.Get(generator, "generatedMesh") as Mesh;
            Assert.IsNotNull(mesh, "The editor generator should create a mesh asset for valid XZ tiles.");
            Vector3[] baselineVertices = mesh.vertices;
            U.Set(generator, "heightOffset", 0.25f);
            U.Call(generator, "Generate3DCollider");

            MeshCollider collider = tilemapObject.GetComponent<MeshCollider>();
            Assert.AreSame(mesh, U.Get(generator, "generatedMesh"),
                "Rebuilding a Tilemap must update its owned mesh asset instead of creating a duplicate.");
            Assert.IsTrue(AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/GeneratedTilemapMeshes/"));
            Assert.IsNotNull(collider);
            Assert.AreSame(mesh, collider.sharedMesh);
            Assert.IsTrue(collider.enabled);
            Assert.That(mesh.bounds.size.z, Is.GreaterThan(0.001f));
            Vector3[] offsetVertices = mesh.vertices;
            Assert.AreEqual(baselineVertices.Length, offsetVertices.Length);
            for (int i = 0; i < offsetVertices.Length; i++)
                Assert.That(offsetVertices[i].y - baselineVertices[i].y,
                    Is.EqualTo(0.25f).Within(0.0001f));
        }
        finally
        {
            string meshPath = U.Get(generator, "generatedMesh") is Mesh generated
                ? AssetDatabase.GetAssetPath(generated)
                : string.Empty;
            UnityEngine.Object.DestroyImmediate(gridObject);
            UnityEngine.Object.DestroyImmediate(tile);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
            if (!string.IsNullOrEmpty(meshPath))
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.SaveAssets();
        }
    }

    [Test]
    public void EditorHelpers_FindSceneRemoveObjectsAndReadSerializedReferences()
    {
        GameObject canvasObject = new GameObject("Editor helper coverage canvas", typeof(RectTransform));
        GameObject hudObject = new GameObject("Editor helper coverage HUD", typeof(RectTransform));
        GameObject markerObject = new GameObject("Editor helper coverage marker");
        hudObject.transform.SetParent(canvasObject.transform, false);
        Component hud = hudObject.AddComponent(U.GameType("ZimboProgressionHUD"));
        markerObject.AddComponent<ZimboCoverageOnlyMarker>();

        try
        {
            Type hudTools = U.GameType("ZimboHudSceneTools");
            MethodInfo sceneHas = hudTools.GetMethod("SceneHas",
                BindingFlags.NonPublic | BindingFlags.Static);
            UnityEngine.SceneManagement.Scene scene = canvasObject.scene;
            Assert.IsTrue((bool)sceneHas.MakeGenericMethod(U.GameType("ZimboProgressionHUD"))
                .Invoke(null, new object[] { scene }));
            Assert.IsFalse((bool)sceneHas.MakeGenericMethod(typeof(ZimboCoverageAbsentMarker))
                .Invoke(null, new object[] { scene }));

            Type serializedObjectType = U.GameType("UnityEditor.SerializedObject");
            object serialized = Activator.CreateInstance(serializedObjectType, new object[] { hud });
            Component group = hudObject.AddComponent(U.GameType("UnityEngine.CanvasGroup"));
            object property = U.Call(serialized, "FindProperty", "rootGroup");
            property.GetType().GetProperty("objectReferenceValue").SetValue(property, group, null);
            U.Call(serialized, "ApplyModifiedProperties");

            MethodInfo getReference = U.GameType("ZimboInventoryUIPrefabTools").GetMethod(
                "GetReference", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreSame(group, getReference.MakeGenericMethod(group.GetType())
                .Invoke(null, new object[] { serialized, "rootGroup" }));
            TargetInvocationException missing = Assert.Throws<TargetInvocationException>(() =>
                getReference.MakeGenericMethod(group.GetType())
                    .Invoke(null, new object[] { serialized, "missingField" }));
            Assert.IsInstanceOf<InvalidOperationException>(missing.InnerException);

            MethodInfo readReference = U.GameType("ZimboNearbyUIPrefabTools").GetMethod(
                "ReadReference", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreSame(group, readReference.MakeGenericMethod(group.GetType())
                .Invoke(null, new object[] { serialized, "rootGroup" }));
            missing = Assert.Throws<TargetInvocationException>(() =>
                readReference.MakeGenericMethod(group.GetType())
                    .Invoke(null, new object[] { serialized, "missingField" }));
            Assert.IsInstanceOf<InvalidOperationException>(missing.InnerException);

            MethodInfo remove = hudTools.GetMethod("Remove",
                BindingFlags.NonPublic | BindingFlags.Static)
                .MakeGenericMethod(U.GameType("ZimboProgressionHUD"));
            Assert.IsTrue((bool)remove.Invoke(null, new object[] { canvasObject.transform }));
            Assert.IsFalse((bool)remove.Invoke(null, new object[] { canvasObject.transform }));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasObject);
            UnityEngine.Object.DestroyImmediate(markerObject);
        }
    }
}
#endif
