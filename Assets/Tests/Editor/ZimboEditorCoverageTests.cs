#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using U = ZimboAutoTestUtil;

public sealed class ZimboCoverageOnlyMarker : MonoBehaviour { }
public sealed class ZimboCoverageAbsentMarker : MonoBehaviour { }

public sealed class ZimboEditorCoverageTests
{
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
