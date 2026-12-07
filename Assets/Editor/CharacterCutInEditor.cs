using System;
using System.IO;
using System.Linq;
using TCG;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[CustomEditor(typeof(CharacterCutIn))]
public sealed class CharacterCutInInspector : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Ungeänderte Gruppen erben die globalen Vorgaben. Illustration und Taunts gehören zur Figur.",MessageType.Info);
        DrawDefaultInspector();
        if(GUILayout.Button("Cut-in-Vorschau öffnen")) CharacterCutInPreview.Open((CharacterCutIn)target);
        if(GUILayout.Button("Overrides auf globale Vorgaben zurücksetzen"))
        { Undo.RecordObject(target,"Reset cut-in overrides");((CharacterCutIn)target).InheritDefaults();EditorUtility.SetDirty(target); }
    }
}

[CustomEditor(typeof(CharacterCutInPlayer))]
public sealed class CharacterCutInPlayerInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if(GUILayout.Button("Vorschau ohne Kampf")) CharacterCutInPreview.Open(null);
        using(new EditorGUI.DisabledScope(!Application.isPlaying))
            if(GUILayout.Button("Präsentation überspringen (Move fortsetzen)")) ((CharacterCutInPlayer)target).Skip();
    }
}

public sealed class CharacterCutInPreview : EditorWindow
{
    private CharacterCutIn character;
    private CutInDefaults defaults;
    private int taunt, resolution;
    private readonly Vector2[] resolutions={new Vector2(1920,1080),new Vector2(1366,768),new Vector2(2560,1080),new Vector2(1080,1920)};
    private Scene scene;
    private Camera camera;
    private RenderTexture texture;
    private CharacterCutInPlayer player;
    private double last;
    private bool running;

    [MenuItem("Tools/Oathwood/Character Cut-in/Preview")]
    public static void ShowWindow() => Open(null);
    public static void Open(CharacterCutIn profile)
    {
        var window=GetWindow<CharacterCutInPreview>("Character Cut-in");
        window.character=profile ? profile : AssetDatabase.LoadAssetAtPath<CharacterCutIn>(CharacterCutInSetup.CharacterPath);
        window.defaults=AssetDatabase.LoadAssetAtPath<CutInDefaults>(CharacterCutInSetup.DefaultPath);
        window.Show();
    }
    private void OnEnable() { EditorApplication.update+=Tick;AssemblyReloadEvents.beforeAssemblyReload+=Cleanup; }
    private void OnDisable() { EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=Cleanup;Cleanup(); }
    private void OnGUI()
    {
        character=(CharacterCutIn)EditorGUILayout.ObjectField("Figur",character,typeof(CharacterCutIn),false);
        defaults=(CutInDefaults)EditorGUILayout.ObjectField("Globale Vorgaben",defaults,typeof(CutInDefaults),false);
        taunt=EditorGUILayout.IntField("Taunt-Index (−1 = Auswahlregel)",taunt);
        resolution=EditorGUILayout.Popup("Auflösung",resolution,new[]{"1920 × 1080","1366 × 768","2560 × 1080","1080 × 1920"});
        EditorGUILayout.BeginHorizontal();
        using(new EditorGUI.DisabledScope(!character || !defaults || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if(GUILayout.Button("Gesamt")) Begin(CutInPhase.Delay,true);
            if(GUILayout.Button("Eintritt")) Begin(CutInPhase.Entrance,false);
            if(GUILayout.Button("Taunt")) Begin(CutInPhase.Presentation,false);
            if(GUILayout.Button("Austritt")) Begin(CutInPhase.Exit,false);
        }
        if(GUILayout.Button("Stopp")) Cleanup();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox("Echte UI-Animation in isolierter Vorschau-Szene. Änderungen am Profil werden beim nächsten Start übernommen. Keine Spielregeln. Partikel-Prefabs und Battlefield-Blur bitte im Game View prüfen.",MessageType.None);
        Rect area=GUILayoutUtility.GetRect(100,100, GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
        if(texture) EditorGUI.DrawPreviewTexture(area,texture,null,ScaleMode.ScaleToFit);
        if(player) GUI.Label(new Rect(area.x+8,area.y+8,250,20),player.Phase.ToString());
    }
    private void Begin(CutInPhase phase,bool play)
    {
        Cleanup();
        var original=Object.FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(i=>i.name=="SpecialMoveArtwork" && i.gameObject.scene.IsValid());
        if(!original) { Debug.LogWarning("SpecialMoveArtwork in der geöffneten Szene fehlt.");return; }
        scene=EditorSceneManager.NewPreviewScene();
        Vector2 res=resolutions[resolution];
        texture=new RenderTexture((int)res.x,(int)res.y,24) { hideFlags=HideFlags.HideAndDontSave };
        texture.Create();
        var cameraGO=new GameObject("Cut-in preview camera",typeof(Camera));
        SceneManager.MoveGameObjectToScene(cameraGO,scene);
        camera=cameraGO.GetComponent<Camera>();camera.scene=scene;camera.orthographic=true;
        camera.orthographicSize=res.y/2;camera.transform.position=new Vector3(0,0,-10);
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(0.13f,0.12f,0.105f);
        camera.targetTexture=texture;camera.enabled=false;
        var host=new GameObject("Preview only",typeof(CharacterCutInPlayer));
        SceneManager.MoveGameObjectToScene(host,scene);player=host.GetComponent<CharacterCutInPlayer>();
        var stage=new GameObject("Reference canvas",typeof(Canvas),typeof(CanvasScaler));
        SceneManager.MoveGameObjectToScene(stage,scene);
        var canvas=stage.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        var scaler=stage.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=defaults.referenceResolution;scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var art=new GameObject("Preview artwork",typeof(RectTransform),typeof(Image));art.transform.SetParent(stage.transform,false);
        var rt=(RectTransform)art.transform;
        // Project the existing reference layout into the requested preview resolution.
        Canvas.ForceUpdateCanvases();
        var source=original.canvas;var sourceRect=(RectTransform)source.transform;
        var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(sourceRect,original.rectTransform);
        Vector2 normalized=new Vector2((bounds.center.x-sourceRect.rect.xMin)/sourceRect.rect.width,(bounds.center.y-sourceRect.rect.yMin)/sourceRect.rect.height);
        rt.anchorMin=rt.anchorMax=normalized;rt.sizeDelta=new Vector2(bounds.size.x/sourceRect.rect.width*defaults.referenceResolution.x,bounds.size.y/sourceRect.rect.height*defaults.referenceResolution.y);
        player.defaults=defaults;player.artwork=art.GetComponent<Image>();player.artwork.sprite=original.sprite;
        player.overridePlayback=true;player.playback=CutInPlayback.Normal;
        player.ConfigurePreview(camera,res);player.Play(character,character.displayName,taunt);
        if(phase!=CutInPhase.Delay) player.SeekPreview(phase);
        running=play;last=EditorApplication.timeSinceStartup;Render();
    }
    private void Tick()
    {
        if(!player) return;
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Cleanup();return; }
        double now=EditorApplication.timeSinceStartup;
        if(running) player.Tick((float)(now-last));
        last=now;Render();Repaint();
    }
    private void Render() { if(camera) { Canvas.ForceUpdateCanvases();camera.Render(); } }
    private void Cleanup()
    {
        running=false;
        if(player) { player.Skip();Object.DestroyImmediate(player.gameObject); }
        if(scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        if(texture) { texture.Release();Object.DestroyImmediate(texture); }
        player=null;camera=null;texture=null;
    }

    [MenuItem("Tools/Oathwood/Character Cut-in/Check Preview Resolutions")]
    public static void ExportChecks()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var window=GetWindow<CharacterCutInPreview>("Character Cut-in");
        window.character=AssetDatabase.LoadAssetAtPath<CharacterCutIn>(CharacterCutInSetup.CharacterPath);
        window.defaults=AssetDatabase.LoadAssetAtPath<CutInDefaults>(CharacterCutInSetup.DefaultPath);
        string output="Documentation/CharacterCutInQA";Directory.CreateDirectory(output);
        var original=Object.FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(i=>i.name=="SpecialMoveArtwork");
        string before=EditorJsonUtility.ToJson(original.rectTransform);
        var results=new System.Collections.Generic.List<string>();
        try
        {
            for(int i=0;i<window.resolutions.Length;i++)
            {
                window.resolution=i;window.Begin(CutInPhase.Presentation,false);
                window.player.Tick(0);
                window.Render();
                var atmosphere=window.player.artwork.canvas.GetComponentInChildren<CutInAtmosphere>();
                var mesh=atmosphere.canvasRenderer.GetMesh();
                results.Add((mesh.vertexCount>100?"PASS ":"FAIL ")+"atmosphere geometry at "+window.resolutions[i]);
                var previous=RenderTexture.active;RenderTexture.active=window.texture;
                var image=new Texture2D(window.texture.width,window.texture.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();
                File.WriteAllBytes($"{output}/preview-{image.width}x{image.height}.png",image.EncodeToPNG());
                RenderTexture.active=previous;Object.DestroyImmediate(image);
                results.Add("PASS rendered "+window.resolutions[i]);
                window.Cleanup();
            }
            window.resolution=0;window.Begin(CutInPhase.Presentation,false);
            var alternative=Object.Instantiate(window.character);
            alternative.overrideText=true;alternative.text=new CutInTypography { font=TMP_Settings.defaultFontAsset };
            try
            {
                window.player.Skip();window.player.Play(alternative);window.player.SeekPreview(CutInPhase.Presentation);window.Render();
                var quote=window.player.artwork.canvas.GetComponentsInChildren<TMP_Text>().First(t=>t.name=="Taunt text");
                results.Add((quote.fontSharedMaterial.GetTexture(ShaderUtilities.ID_MainTex)==alternative.text.font.atlasTexture?"PASS ":"FAIL ")+"font override uses the correct atlas");
                var material=quote.fontSharedMaterial;
                window.player.Skip();window.player.Play(alternative);window.player.SeekPreview(CutInPhase.Presentation);window.Render();
                results.Add((material==quote.fontSharedMaterial?"PASS ":"FAIL ")+"text material reused between presentations");
            }
            finally { window.Cleanup();Object.DestroyImmediate(alternative); }
            results.Add((before==EditorJsonUtility.ToJson(original.rectTransform)?"PASS ":"FAIL ")+"scene artwork unchanged by previews");
        }
        catch(Exception e) { results.Add("FAIL "+e);throw; }
        finally { window.Cleanup();File.WriteAllLines(output+"/preview-results.txt",results); }
    }
}

[InitializeOnLoad]
public static class CharacterCutInSetup
{
    public const string DefaultPath="Assets/Resources/CharacterCutInDefaults.asset";
    public const string CharacterPath="Assets/ScriptableObjects/Figures/BlargschCutIn.asset";
    static CharacterCutInSetup() { EditorApplication.update+=CheckRequest; }
    internal static bool ConsumeRequest(string path)
    {
        if(!File.Exists(path)) return false;
        try { File.Delete(path);return true; }
        catch(IOException) { return false; } // A writer may still hold the request for this editor frame.
    }
    private static void CheckRequest()
    {
        const string previewRequest="Temp/CharacterCutInPreview.request";
        if(!EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode && ConsumeRequest(previewRequest))
        { CharacterCutInPreview.ExportChecks(); }
        const string request="Temp/CharacterCutInSetup.request";
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || !ConsumeRequest(request)) return;
        try { Setup();File.WriteAllText("Temp/CharacterCutInSetup.result","OK"); }
        catch(Exception e) { File.WriteAllText("Temp/CharacterCutInSetup.result",e.ToString());Debug.LogException(e); }
    }
    [MenuItem("Tools/Oathwood/Character Cut-in/Set up Blargsch in current scene")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Setup im Edit Mode starten.");
        var controller=Object.FindFirstObjectByType<SpecialMoveController>();
        var artwork=Object.FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .FirstOrDefault(i=>i.name=="SpecialMoveArtwork" && i.transform.parent && i.transform.parent.name=="GUI-Canvas-P1");
        if(!controller || !artwork) throw new InvalidOperationException("Vorhandener SpecialMoveController oder GUI-Canvas-P1/SpecialMoveArtwork fehlt. Es wird kein Ersatzobjekt erzeugt.");
        var config=AssetDatabase.LoadAssetAtPath<CutInDefaults>(DefaultPath);
        if(!config)
        {
            config=ScriptableObject.CreateInstance<CutInDefaults>();
            var whoosh=AssetDatabase.LoadAssetAtPath<SoundProfile>("Assets/Resources/SpecialMoveIntroWhoosh.asset");
            if(whoosh && whoosh.layers!=null && whoosh.layers.Length>0)
            { config.audio.entranceSound=whoosh.layers[0].clip;config.audio.exitSound=whoosh.layers[0].clip; }
            config.text.font=AssetDatabase.FindAssets("t:TMP_FontAsset").Select(AssetDatabase.GUIDToAssetPath)
                .Where(p=>p.Contains("STIX") || p.Contains("PlayerBases")).Select(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>).FirstOrDefault();
            AssetDatabase.CreateAsset(config,DefaultPath);
        }
        var profile=AssetDatabase.LoadAssetAtPath<CharacterCutIn>(CharacterPath);
        if(!profile)
        {
            profile=ScriptableObject.CreateInstance<CharacterCutIn>();
            profile.displayName="BLARGSCH · ESSENCE HEIST";
            profile.illustration=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ArtWork/Figures/SpecialArtWork#/Gritty Goblin Warrior with Spade Armor.png");
            if(!profile.illustration) throw new InvalidOperationException("Blargsch-Artwork muss als Sprite importiert sein.");
            profile.taunts=new[]{new CutInTaunt{text="So much mana, so little talent. I'll put it to better use."}};
            AssetDatabase.CreateAsset(profile,CharacterPath);
        }
        var figure=AssetDatabase.LoadAssetAtPath<Figure>("Assets/ScriptableObjects/Figures/F0007.asset");
        if(!figure) throw new InvalidOperationException("F0007 fehlt.");
        Undo.RecordObject(figure,"Assign Blargsch cut-in");figure.characterCutIn=profile;EditorUtility.SetDirty(figure);
        var player=controller.GetComponent<CharacterCutInPlayer>();
        if(!player) player=Undo.AddComponent<CharacterCutInPlayer>(controller.gameObject);
        Undo.RecordObjects(new Object[]{controller,player,artwork},"Configure shared cut-in");
        player.defaults=config;player.artwork=artwork;controller.characterCutInPlayer=player;
        artwork.enabled=false;
        EditorUtility.SetDirty(controller);EditorUtility.SetDirty(player);EditorUtility.SetDirty(artwork);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(controller.gameObject.scene);
        Debug.Log("Character Cut-in: Blargsch konfiguriert; vorhandenes Artwork-Layout erhalten.");
    }
}
