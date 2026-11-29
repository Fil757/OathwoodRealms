using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TCG;

public static class InstallJumpCube
{
    public static object Main()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/Scenes/SampleScene.unity")
            throw new InvalidOperationException("Install only in the stopped SampleScene.");
        if (GameObject.Find("TestJumpCube") != null)
            throw new InvalidOperationException("TestJumpCube already exists; leave it unchanged.");

        const string materialPath = "Assets/Materials/TestJumpCube_Red.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(materialPath) != null)
            throw new InvalidOperationException("Material already exists; leave it unchanged.");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new InvalidOperationException("URP Lit shader not found.");
        var material = new Material(shader) { name = "TestJumpCube_Red" };
        material.SetColor("_BaseColor", new Color(1f, 0.012f, 0.008f, 1f));
        material.SetFloat("_Smoothness", 0.25f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", new Color(0.35f, 0.002f, 0.001f));
        AssetDatabase.CreateAsset(material, materialPath);

        var point = GameObject.Find("PointZero").transform;
        var normal = point.TransformDirection(Vector3.back).normalized;
        var anchor = new GameObject("TestJumpCubeAnchor");
        Undo.RegisterCreatedObjectUndo(anchor, "Create test jump cube");
        // Keep the cube in the central circle, clear of the starting figures.
        anchor.transform.position = point.position + normal * 18f + Vector3.right * 75f;
        anchor.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
        anchor.transform.localScale = Vector3.one * 40f;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(cube, "Create test jump cube");
        cube.name = "TestJumpCube";
        cube.transform.SetParent(anchor.transform, false);
        cube.transform.localPosition = Vector3.zero;
        cube.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
        cube.transform.localScale = Vector3.one * 0.8f;
        cube.GetComponent<Collider>().enabled = false;
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        cube.AddComponent<TestJumpCube>();
        Selection.activeGameObject = cube;
        SceneView.lastActiveSceneView?.Frame(new Bounds(cube.transform.position, Vector3.one * 230f), false);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Scene save failed.");
        return new { scene = scene.path, cube = cube.name, material = materialPath,
            localHeight = 0.7f, worldHeight = 28f, duration = 0.5f,
            position = cube.transform.position.ToString(), worldSize = cube.transform.lossyScale.ToString() };
    }
}
