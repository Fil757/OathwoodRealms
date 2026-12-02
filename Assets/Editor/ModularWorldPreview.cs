using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The preview camera, models and particle instances live in Unity's isolated preview scene.
internal sealed class ModularWorldPreview : IDisposable
{
    private readonly PreviewRenderUtility renderer = new PreviewRenderUtility();
    private readonly GameObject root;
    public Transform Root => root.transform;

    public ModularWorldPreview()
    {
        root = EditorUtility.CreateGameObjectWithHideFlags("Special Move Preview", HideFlags.HideAndDontSave);
        renderer.AddSingleGO(root);
        var camera = renderer.camera;
        camera.transform.position = new Vector3(0, -250, -1050);
        camera.transform.LookAt(Vector3.zero);
        camera.fieldOfView = 25;
        camera.aspect = 16f / 9f;
        camera.nearClipPlane = 1;
        camera.farClipPlane = 4000;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.075f, 0.095f, 0.10f);
        renderer.lights[0].intensity = 1.25f;
        renderer.lights[0].transform.rotation = Quaternion.Euler(40, -35, 0);
        renderer.lights[1].intensity = 0.8f;
        renderer.ambientColor = Color.gray;
    }

    public MoveAnchor Anchor(Vector2 screen, bool actor, Figure artwork = null)
    {
        var camera = renderer.camera;
        var world = camera.ViewportToWorldPoint(new Vector3(screen.x, 1-screen.y, camera.transform.position.magnitude));
        var point = EditorUtility.CreateGameObjectWithHideFlags("Preview anchor", HideFlags.HideAndDontSave).transform;
        SceneManager.MoveGameObjectToScene(point.gameObject, Root.gameObject.scene);
        point.SetParent(Root, false);
        point.position = world;
        if (!actor) return new MoveAnchor(screen, world, point);
        var model = EditorUtility.CreateGameObjectWithHideFlags("Model", HideFlags.HideAndDontSave).transform;
        SceneManager.MoveGameObjectToScene(model.gameObject, Root.gameObject.scene);
        model.SetParent(point, false);
        if (artwork && artwork.FIGURE_PREFAB)
        {
            var instance = Object.Instantiate(artwork.FIGURE_PREFAB, model, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            instance.transform.localScale = Vector3.one * 48;
        }
        else
        {
            var token = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            token.hideFlags = HideFlags.HideAndDontSave;
            SceneManager.MoveGameObjectToScene(token, Root.gameObject.scene);
            token.transform.SetParent(model, false);
            token.transform.localScale = new Vector3(12, 15, 12);
        }
        return new MoveAnchor(screen, world, point, point, model);
    }

    public void Draw(Rect area)
    {
        if (Event.current.type != EventType.Repaint || area.width < 2 || area.height < 2) return;
        renderer.BeginPreview(area, GUIStyle.none);
        renderer.Render(true);
        GUI.DrawTexture(area, renderer.EndPreview(), ScaleMode.StretchToFill, false);
    }

    public void PlayIntroSound(SoundProfile profile)
    {
        if (!profile || profile.layers == null) return;
        foreach (var layer in profile.layers)
        {
            if (layer == null || !layer.clip) continue;
            var source = layer.CreateSource(root, profile.masterVolume, 0);
            if (layer.startTime > 0) source.PlayDelayed(layer.startTime);
            else source.Play();
        }
    }

    public void Dispose() => renderer.Cleanup();
}
