using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TCG;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class FigureArtworkBatch
{
    private const string FigureFolder = "Assets/ScriptableObjects/Figures";
    private const string ArtFolder = "Assets/ArtWork/Figures";
    private const string ReferenceSprite = ArtFolder + "/F0007-Blargsch-ModelRender.png";
    private const string ReferenceId = "F0007";
    private const string Request = "Temp/FigureArtworkBatch.request";
    private const string Result = "Temp/FigureArtworkBatch.result";
    private const int Width = 2048;
    private const int Height = 3072;
    private const string PlayModeFolderKey = "FigureArtworkBatch.PlayModeFolder";
    private static readonly string[] PlayModeIds = { "F0007", "F0001" };
    private static readonly List<string> playModeChecks = new();
    private static string playModeFolder;
    private static int playModeCase;
    private static double playModeReadyAt;
    private static double playModeDeadline;
    private static Display_Figure playModeCaster;
    private static string requestedFolder;

    static FigureArtworkBatch()
    {
        EditorApplication.update += RunPendingRequest;
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    private static void RunPendingRequest()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request))
            return;

        try
        {
            string[] request = File.ReadAllLines(Request);
            File.Delete(Request);
            if (request.Length != 2)
                throw new InvalidOperationException("Expected an action and an output path.");
            requestedFolder = request[1];
            switch (request[0])
            {
                case "proofs":
                    RenderProofs();
                    break;
                case "approved":
                    RenderApproved();
                    break;
                case "integrate":
                    ApplyApproved();
                    break;
                case "validate":
                    Validate();
                    break;
                case "playmode":
                    if (SceneManager.GetActiveScene().path != "Assets/Scenes/SampleScene.unity")
                        throw new InvalidOperationException("Open SampleScene to test both starting figures.");
                    SessionState.SetString(PlayModeFolderKey, OutputFolder());
                    EditorApplication.isPlaying = true;
                    return;
                default:
                    throw new InvalidOperationException("Unknown artwork action: " + request[0]);
            }
            File.WriteAllText(Result, "OK: " + request[0]);
        }
        catch (Exception error)
        {
            File.WriteAllText(Result, error.ToString());
            Debug.LogException(error);
        }
        finally
        {
            requestedFolder = null;
        }
    }

    private static void PlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            playModeFolder = SessionState.GetString(PlayModeFolderKey, null);
            if (string.IsNullOrEmpty(playModeFolder)) return;
            playModeChecks.Clear();
            playModeCase = 0;
            playModeCaster = null;
            playModeReadyAt = EditorApplication.timeSinceStartup + 6;
            playModeDeadline = playModeReadyAt + 20;
            EditorApplication.update += CheckPlayMode;
        }
        else if (state == PlayModeStateChange.ExitingPlayMode && !string.IsNullOrEmpty(playModeFolder))
        {
            EndPlayMode("Interrupted before the figure checks completed.");
        }
    }

    private static void CheckPlayMode()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < playModeReadyAt) return;
        string side = playModeCase == 0 ? "P1" : "P2";
        string id = PlayModeIds[playModeCase];
        try
        {
            var controller = SpecialMoveController.current;
            if (now > playModeDeadline)
                throw new InvalidOperationException($"Timed out for {side} {id}. " +
                    $"Controller ready: {controller != null}; special launched: {playModeCaster != null}.");
            if (!controller || !controller.characterCutInPlayer) return;
            var player = controller.characterCutInPlayer;

            if (!playModeCaster)
            {
                var row = GameObject.Find("Game-Canvas/" + side + "_Figures");
                if (!row || player.IsPlaying) return;
                playModeCaster = row.GetComponentsInChildren<Display_Figure>()
                    .FirstOrDefault(candidate => candidate.FIGURE_ID == id);
                if (!playModeCaster) return;

                int cost = playModeCaster.FIGURE.SPECIAL_A.SPECIALMOVE_LOAD_COST;
                playModeCaster.FIGURE_LOAD = 100;
                controller.PlaySpecialMoveFromFigure(playModeCaster.gameObject);
                if (!player.IsPlaying || player.artwork.sprite != playModeCaster.FIGURE.FigurePortraitSprite ||
                    playModeCaster.FIGURE_LOAD != 100 - cost)
                    throw new InvalidOperationException($"{side} {id} did not select its artwork and pay its normal move cost.");

                playModeReadyAt = now + .5;
                playModeDeadline = now + 20;
                return;
            }

            var actionLock = playModeCaster.GetComponent<FigureActionLock>();
            if (player.IsPlaying || (actionLock && actionLock.IsLocked)) return;
            if (player.artwork.enabled)
                throw new InvalidOperationException($"{side} {id} did not restore its UI.");
            playModeChecks.Add($"{side} {id} | Special A selected its portrait, paid its move cost and completed.");
            playModeCaster = null;
            playModeReadyAt = now + .5;
            playModeDeadline = now + 20;
            if (++playModeCase == PlayModeIds.Length)
                EndPlayMode();
        }
        catch (Exception error)
        {
            EndPlayMode(error.ToString());
        }
    }

    private static void EndPlayMode(string error = null)
    {
        EditorApplication.update -= CheckPlayMode;
        SessionState.EraseString(PlayModeFolderKey);
        if (error != null) playModeChecks.Add(error);
        File.WriteAllLines(Path.Combine(playModeFolder, "Unity-PlayMode.txt"), playModeChecks);
        playModeFolder = null;
        File.WriteAllText(Result, error ?? "OK: playmode");
        if (error != null) Debug.LogError(error);
        EditorApplication.isPlaying = false;
    }

    public static void RenderProofs()
    {
        string folder = Path.Combine(OutputFolder(), "Proofs");
        Directory.CreateDirectory(folder);
        foreach (Figure figure in Figures())
        {
            float[] views = figure.FIGURE_ID is "F0019" or "F0020" or "F0021"
                ? new[] { 135f, 225f, 180f, 110f, 250f }
                : new[] { 165f, 195f, 0f, 90f, 270f };
            foreach (float yaw in views)
                Render(figure, yaw, 384, 576, Path.Combine(folder, $"{figure.FIGURE_ID}-{yaw:0}.png"));
        }
    }

    public static void RenderApproved()
    {
        string folder = OutputFolder();
        var choices = File.ReadAllLines(Path.Combine(folder, "Views.tsv"))
            .Select(line => line.Split('\t'))
            .ToDictionary(fields => fields[0], fields => float.Parse(fields[1], CultureInfo.InvariantCulture));
        Figure[] figures = Figures().Where(figure => figure.FIGURE_ID != ReferenceId).ToArray();
        if (figures.Length != choices.Count || figures.Any(figure => !choices.ContainsKey(figure.FIGURE_ID)))
            throw new InvalidOperationException("Views.tsv must contain one approved yaw for each figure except F0007.");

        string renders = Path.Combine(folder, "Renders");
        Directory.CreateDirectory(renders);
        foreach (Figure figure in figures)
            Render(figure, choices[figure.FIGURE_ID], Width, Height,
                Path.Combine(renders, $"{figure.FIGURE_ID}-ModelRender.png"));
    }

    public static void ApplyApproved()
    {
        string folder = OutputFolder();
        string originals = Path.Combine(folder, "Originals");
        Figure[] figures = Figures();
        var cardsByFigure = FindCards(figures);
        var template = (TextureImporter)AssetImporter.GetAtPath(ReferenceSprite);
        var textureSettings = new TextureImporterSettings();
        template.ReadTextureSettings(textureSettings);

        foreach (Figure figure in figures.Where(figure => figure.FIGURE_ID != ReferenceId))
        {
            string path = SpritePath(figure);
            string render = Path.Combine(folder, "Renders", Path.GetFileName(path));
            if (!File.Exists(render))
                throw new InvalidOperationException("Approved render is missing: " + render);
            if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(render)))
                throw new InvalidOperationException("A different project image already exists: " + path);
            if (!figure.characterCutIn && File.Exists(ProfilePath(figure)))
                throw new InvalidOperationException("An unassigned profile already exists: " + ProfilePath(figure));

            Backup(figure, originals);
            foreach (DeckCard card in cardsByFigure[figure])
                Backup(card, originals);
            if (figure.characterCutIn)
                Backup(figure.characterCutIn, originals);
        }

        foreach (Figure figure in figures.Where(figure => figure.FIGURE_ID != ReferenceId))
        {
            string path = SpritePath(figure);
            if (!File.Exists(path))
            {
                string render = Path.Combine(folder, "Renders", Path.GetFileName(path));
                File.Copy(render, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.SetTextureSettings(textureSettings);
                importer.SetPlatformTextureSettings(template.GetDefaultPlatformTextureSettings());
                importer.SaveAndReimport();
            }

            Sprite sprite = LoadSprite(figure);
            CharacterCutIn profile = figure.characterCutIn;
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<CharacterCutIn>();
                profile.illustration = sprite;
                profile.offset = InitialCutInOffset(figure.FIGURE_ID);
                AssetDatabase.CreateAsset(profile, ProfilePath(figure));
            }
            else if (profile.illustration != sprite)
            {
                profile.illustration = sprite;
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssetIfDirty(profile);
            }

            if (figure.FigurePortraitSprite != sprite || figure.characterCutIn != profile)
            {
                figure.FigurePortraitSprite = sprite;
                figure.characterCutIn = profile;
                EditorUtility.SetDirty(figure);
                AssetDatabase.SaveAssetIfDirty(figure);
            }

            foreach (DeckCard card in cardsByFigure[figure])
            {
                if (card.ArtworkSprite == sprite) continue;
                card.ArtworkSprite = sprite;
                EditorUtility.SetDirty(card);
                AssetDatabase.SaveAssetIfDirty(card);
            }
        }
    }

    public static void Validate()
    {
        Figure[] figures = Figures();
        var cardsByFigure = FindCards(figures);
        var lines = new List<string>();
        Scene matchScene = SceneManager.GetSceneByPath("Assets/Scenes/SampleScene.unity");
        bool openedMatch = !matchScene.IsValid() || !matchScene.isLoaded;
        if (openedMatch)
            matchScene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        Scene testScene = EditorSceneManager.NewPreviewScene();
        try
        {
            var sourcePlayer = matchScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpecialMoveController>(true))
                .Select(controller => controller.characterCutInPlayer)
                .FirstOrDefault(player => player && player.artwork && player.defaults);
            if (!sourcePlayer)
                throw new InvalidOperationException("SampleScene is missing its configured cut-in player.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/DeckCard.prefab");
            var cardObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab, testScene);
            var display = cardObject.GetComponentInChildren<DeckCardDisplay>(true);
            if (!display || !display.artworkImage)
                throw new InvalidOperationException("DeckCard prefab is missing its artwork display.");

            var resultCamera = new GameObject("Artwork review camera", typeof(Camera)).GetComponent<Camera>();
            SceneManager.MoveGameObjectToScene(resultCamera.gameObject, testScene);
            resultCamera.enabled = false;
            resultCamera.scene = testScene;
            resultCamera.orthographic = true;
            resultCamera.orthographicSize = 270;
            resultCamera.transform.position = new Vector3(0, 0, -10);
            resultCamera.clearFlags = CameraClearFlags.SolidColor;
            resultCamera.backgroundColor = new Color(.13f, .12f, .105f);
            var target = new RenderTexture(960, 540, 24);
            resultCamera.targetTexture = target;
            try
            {
                ValidateDisplays(testScene, sourcePlayer, display, resultCamera, figures, cardsByFigure, lines);
            }
            finally
            {
                resultCamera.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(target);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(testScene);
            if (openedMatch)
                EditorSceneManager.ClosePreviewScene(matchScene);
        }
        File.WriteAllLines(Path.Combine(OutputFolder(), "Unity-Validation.txt"), lines);
    }

    private static void ValidateDisplays(Scene testScene, CharacterCutInPlayer sourcePlayer,
        DeckCardDisplay display, Camera camera, Figure[] figures,
        Dictionary<Figure, DeckCard[]> cardsByFigure, List<string> lines)
    {
        var stage = new GameObject("Reference canvas", typeof(Canvas), typeof(CanvasScaler));
        SceneManager.MoveGameObjectToScene(stage, testScene);
        Canvas canvas = stage.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        var scaler = stage.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = sourcePlayer.defaults.referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var art = new GameObject("Preview artwork", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        art.transform.SetParent(stage.transform, false);
        Canvas.ForceUpdateCanvases();
        var referenceRect = (RectTransform)sourcePlayer.artwork.canvas.transform;
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(referenceRect, sourcePlayer.artwork.rectTransform);
        Rect rect = referenceRect.rect;
        art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(
            (bounds.center.x - rect.xMin) / rect.width, (bounds.center.y - rect.yMin) / rect.height);
        art.rectTransform.sizeDelta = new Vector2(bounds.size.x / rect.width * scaler.referenceResolution.x,
            bounds.size.y / rect.height * scaler.referenceResolution.y);

        var host = new GameObject("Cut-in review", typeof(CharacterCutInPlayer));
        SceneManager.MoveGameObjectToScene(host, testScene);
        var player = host.GetComponent<CharacterCutInPlayer>();
        player.defaults = sourcePlayer.defaults;
        player.artwork = art;
        player.overridePlayback = true;
        player.playback = CutInPlayback.Normal;
        player.ConfigurePreview(camera, new Vector2(camera.targetTexture.width, camera.targetTexture.height));

        display.transform.SetParent(stage.transform, false);
        var cardRect = (RectTransform)display.transform;
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(.19f, .5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.localScale = Vector3.one * 1.5f;

        string captures = Path.Combine(OutputFolder(), "Unity-Previews");
        Directory.CreateDirectory(captures);
        var imageBounds = File.ReadAllLines(Path.Combine(OutputFolder(), "Opaque-Bounds.tsv"))
            .Select(line => line.Split('\t'))
            .ToDictionary(fields => fields[0], fields => Rect.MinMaxRect(
                float.Parse(fields[1], CultureInfo.InvariantCulture), float.Parse(fields[2], CultureInfo.InvariantCulture),
                float.Parse(fields[3], CultureInfo.InvariantCulture), float.Parse(fields[4], CultureInfo.InvariantCulture)));
        foreach (Figure figure in figures)
        {
            Sprite sprite = LoadSprite(figure);
            CharacterCutIn profile = figure.characterCutIn;
            if (figure.FigurePortraitSprite != sprite || !profile || profile.illustration != sprite)
                throw new InvalidOperationException($"Portrait and cut-in must share the approved sprite: {figure.FIGURE_ID}.");

            foreach (DeckCard card in cardsByFigure[figure])
            {
                display.SetCard(card);
                if (display.artworkImage.sprite != sprite)
                    throw new InvalidOperationException($"DeckCard display selected the wrong sprite: {card.name}.");
            }

            Sprite originalSprite = art.sprite;
            bool originalAspect = art.preserveAspect;
            var ticket = player.Play(profile, figure.FIGURE_NAME);
            player.SeekPreview(CutInPhase.Presentation);
            if (ticket == null || !player.IsPlaying || !art.enabled || art.sprite != sprite || !art.preserveAspect)
                throw new InvalidOperationException($"Cut-in player failed to present {figure.FIGURE_ID}.");
            Canvas.ForceUpdateCanvases();
            VerifyInsideFrame(art, camera, imageBounds[figure.FIGURE_ID], figure.FIGURE_ID);
            SavePreview(camera, Path.Combine(captures, figure.FIGURE_ID + ".png"));
            player.Skip();
            if (player.IsPlaying || art.enabled || art.sprite != originalSprite || art.preserveAspect != originalAspect)
                throw new InvalidOperationException($"Cut-in player did not restore its UI for {figure.FIGURE_ID}.");

            lines.Add($"{figure.FIGURE_ID}\t{figure.FIGURE_NAME}\t{cardsByFigure[figure].Length} DeckCard(s)\t" +
                "portrait, deckcard sprite, cut-in presentation, frame bounds and restoration passed");
        }
    }

    private static void VerifyInsideFrame(Image image, Camera camera, Rect opaquePixels, string id)
    {
        Rect drawing = image.GetPixelAdjustedRect();
        float scale = Mathf.Min(drawing.width / Width, drawing.height / Height);
        Vector2 min = drawing.center + (opaquePixels.min - new Vector2(Width / 2f, Height / 2f)) * scale;
        Vector2 max = drawing.center + (opaquePixels.max - new Vector2(Width / 2f, Height / 2f)) * scale;
        Vector3 screenMin = camera.WorldToScreenPoint(image.rectTransform.TransformPoint(min));
        Vector3 screenMax = camera.WorldToScreenPoint(image.rectTransform.TransformPoint(max));
        const float margin = 3;
        if (screenMin.x < margin || screenMin.y < margin ||
            screenMax.x > camera.targetTexture.width - margin || screenMax.y > camera.targetTexture.height - margin)
            throw new InvalidOperationException($"{id} cut-in exceeds the preview frame: {screenMin} to {screenMax}.");
    }

    private static Vector2 InitialCutInOffset(string id)
    {
        // The goblin and winged silhouettes fit the scene's lower screen position.
        // Taller portraits need extra headroom above the bottom edge.
        return id is "F0008" or "F0009" or "F0019" or "F0020" or "F0021"
            ? Vector2.zero : new Vector2(0, 112);
    }

    private static void SavePreview(Camera camera, string path)
    {
        Canvas.ForceUpdateCanvases();
        camera.Render();
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = camera.targetTexture;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
        }
    }

    private static Dictionary<Figure, DeckCard[]> FindCards(Figure[] figures)
    {
        var cards = AssetDatabase.FindAssets("t:DeckCard", new[] { "Assets/ScriptableObjects/DeckCards" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<DeckCard>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(card => card && card.IsFigure)
            .ToLookup(card => card.Figure_ID, StringComparer.Ordinal);
        return figures.ToDictionary(figure => figure, figure =>
        {
            DeckCard[] matching = cards[figure.FIGURE_ID].ToArray();
            if (matching.Length == 0 || matching.Any(card => card.Figure_SO_Data != figure))
                throw new InvalidOperationException($"Could not resolve every DeckCard variant for {figure.FIGURE_ID}.");
            return matching;
        });
    }

    private static string SpritePath(Figure figure) => figure.FIGURE_ID == ReferenceId
        ? ReferenceSprite : $"{ArtFolder}/{figure.FIGURE_ID}-ModelRender.png";

    private static string ProfilePath(Figure figure) => $"{FigureFolder}/{figure.FIGURE_ID}-CutIn.asset";

    private static Sprite LoadSprite(Figure figure)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath(figure));
        if (!sprite || sprite.rect.width != Width || sprite.rect.height != Height)
            throw new InvalidOperationException($"Expected a {Width} × {Height} sprite: {SpritePath(figure)}.");
        return sprite;
    }

    private static void Backup(Object asset, string folder)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        string destination = Path.Combine(folder, path);
        if (File.Exists(destination)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(path, destination);
    }

    private static Figure[] Figures()
    {
        Figure[] figures = AssetDatabase.FindAssets("t:Figure", new[] { FigureFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<Figure>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(figure => figure && System.Text.RegularExpressions.Regex.IsMatch(figure.FIGURE_ID ?? "", "^F[0-9]{4}$"))
            .OrderBy(figure => figure.FIGURE_ID, StringComparer.Ordinal)
            .ToArray();
        if (figures.Length == 0 || figures.Select(figure => figure.FIGURE_ID).Distinct().Count() != figures.Length)
            throw new InvalidOperationException("Expected unique figure IDs in " + FigureFolder);
        return figures;
    }

    private static void Render(Figure figure, float yaw, int width, int height, string path)
    {
        if (!figure.FIGURE_PREFAB)
            throw new InvalidOperationException($"Missing model for {figure.FIGURE_ID}.");

        var preview = new PreviewRenderUtility();
        Texture2D output = null;
        RenderTexture previousTarget = RenderTexture.active;
        try
        {
            Transform root = CopyMeshes(figure.FIGURE_PREFAB.transform, null);
            preview.AddSingleGO(root.gameObject);
            root.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
            root.localScale = Vector3.one;
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
                throw new InvalidOperationException($"No visible model meshes for {figure.FIGURE_ID}.");

            Bounds bounds = renderers[0].bounds;
            foreach (MeshRenderer renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            // Same orthographic framing and two-light studio as the approved Blargsch render.
            preview.ambientColor = new Color(.55f, .57f, .60f);
            preview.lights[0].intensity = 1.5f;
            preview.lights[0].transform.rotation = Quaternion.Euler(30, -30, 0);
            preview.lights[1].intensity = 1.15f;
            preview.lights[1].transform.rotation = Quaternion.Euler(10, 30, 0);
            Camera camera = preview.camera;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.orthographic = true;
            camera.nearClipPlane = .001f;
            camera.farClipPlane = 1000;
            camera.allowHDR = false;
            camera.transform.position = bounds.center + Vector3.back * (bounds.size.magnitude * 3);
            camera.transform.LookAt(bounds.center);
            camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x * height / width) * 1.08f;

            preview.BeginPreview(new Rect(0, 0, width, height), GUIStyle.none);
            preview.Render(true);
            var rendered = (RenderTexture)preview.EndPreview();
            RenderTexture.active = rendered;
            output = new Texture2D(rendered.width, rendered.height, TextureFormat.RGBA32, false);
            output.ReadPixels(new Rect(0, 0, rendered.width, rendered.height), 0, 0);
            output.Apply();
            File.WriteAllBytes(path, output.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previousTarget;
            if (output) Object.DestroyImmediate(output);
            preview.Cleanup();
        }
    }

    private static Transform CopyMeshes(Transform source, Transform parent)
    {
        var copy = new GameObject(source.name).transform;
        copy.SetParent(parent, false);
        copy.localPosition = source.localPosition;
        copy.localRotation = source.localRotation;
        copy.localScale = source.localScale;

        MeshFilter filter = source.GetComponent<MeshFilter>();
        MeshRenderer renderer = source.GetComponent<MeshRenderer>();
        // Some rigs parent the whole figure under Base. Suppress only the pedestal mesh.
        if (source.name != "Base" && filter && filter.sharedMesh && renderer && renderer.enabled)
        {
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            MeshRenderer copyRenderer = copy.gameObject.AddComponent<MeshRenderer>();
            copyRenderer.sharedMaterials = renderer.sharedMaterials;
        }

        foreach (Transform child in source)
            CopyMeshes(child, copy);
        copy.gameObject.SetActive(source.gameObject.activeSelf);
        return copy;
    }

    private static string OutputFolder()
    {
        if (requestedFolder != null)
            return Path.GetFullPath(requestedFolder);
        string[] arguments = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(arguments, "-owrArtworkDirectory");
        if (index < 0 || index + 1 >= arguments.Length)
            throw new InvalidOperationException("Pass -owrArtworkDirectory with a separate output folder.");
        return Path.GetFullPath(arguments[index + 1]);
    }
}
