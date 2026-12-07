using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Reproducible, opt-in local Play Mode check; all gameplay mutations disappear on exit.
[InitializeOnLoad]
public static class BlargschCinematicQA
{
    private const string Output = "Documentation/BlargschQA_v2";
    private static double next;
    private static int stage, run, shot;
    private static bool active;
    private static Display_Figure caster;
    private static Vector3 position,scale;
    private static Quaternion rotation,camRotation;
    private static Camera cam;
    private static float fov,ortho;
    private static double began;
    private static double completed;
    private static bool earlyChecked, seamChecked, interrupted;
    private static int introInstance;
    private static SpecialMove testMove, originalMove;
    private static Figure testFigure, originalFigure;
    private static Display_Figure[] opponents;
    private static UnityEditor.Recorder.RecorderController recorder;
    private static UnityEditor.Recorder.RecorderControllerSettings recorderSettings;
    private static UnityEditor.Recorder.MovieRecorderSettings movie;
    private static readonly List<string> report=new();
    private static readonly List<string> errors=new();
    private static readonly float[] shots={0.35f,0.80f,1.20f,1.90f,2.70f,3.37f,3.55f,4.0f,4.70f};

    static BlargschCinematicQA()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(message,trace,type)=> { if(active && (type==LogType.Error || type==LogType.Exception || type==LogType.Assert)) errors.Add(message); };
        EditorApplication.playModeStateChanged+=s=>
        {
            if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("BlargschQA",false))
            { active=true; stage=0;run=0;next=EditorApplication.timeSinceStartup+6; report.Clear();errors.Clear(); }
        };
    }
    [MenuItem("Tools/Oathwood/Blargsch/Run Play Mode Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Start these checks outside Play Mode.");return; }
        Directory.CreateDirectory(Output);
        Inspect();
        SessionState.SetBool("BlargschQA",true);
        EditorApplication.isPlaying=true;
    }
    [MenuItem("Tools/Oathwood/Blargsch/Select Cinematic Profile")]
    public static void SelectProfile() => Selection.activeObject=AssetDatabase.LoadAssetAtPath<TCG.EssenceHeistProfile>("Assets/Resources/BlargschEssenceHeist.asset");

    private static void Inspect()
    {
        var lines=new List<string>();
        var process=Object.FindFirstObjectByType<GameProcessController>();
        if(process && process.Initial_P1_Figure)
        {
            var card=process.Initial_P1_Figure.GetComponent<TCG.DeckCardDisplay>();
            lines.Add("Initial P1: "+(card && card.card?card.card.Figure_ID:"unknown"));
        }
        foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            lines.Add($"Camera {c.name}: enabled={c.enabled} depth={c.depth} ortho={c.orthographic} fov={c.fieldOfView} position={c.transform.position} rotation={c.transform.eulerAngles}");
        var library=Object.FindObjectsByType<Display_Figure>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(f=>f.FIGURE && f.FIGURE.FIGURE_ID=="F0007");
        if(library) for(Transform t=library.MeshAnchor;t;t=t.parent) lines.Add($"Transform {t.name}: local={t.localPosition} rot={t.localEulerAngles} scale={t.localScale}");
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/EssenceHeist.shader");
        if(shader) foreach(var message in ShaderUtil.GetShaderMessages(shader)) lines.Add("Shader "+message.message);
        File.WriteAllLines(Output+"/inspection.txt",lines);
    }
    private static void Tick()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if(!active || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup<next) return;
        try { Advance(); }
        catch(Exception e) {errors.Add(e.ToString());Finish();}
    }
    private static void Advance()
    {
        if(stage==0)
        {
            var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
            var fc=Object.FindFirstObjectByType<TCG.FigureCaster>();
            foreach(string side in new[]{"P1","P2"})
                foreach(string id in new[]{"F0008","F0007","F0009"})
                {
                    var root=GameObject.Find("Game-Canvas/"+side+"_Figures").transform;
                    if(root.GetComponentsInChildren<Display_Figure>().Any(f=>f.FIGURE_ID==id)) continue;
                    var card=AssetDatabase.LoadAssetAtPath<TCG.DeckCard>($"Assets/ScriptableObjects/DeckCards/Figure-DeckCards/{id} - DC.asset");
                    fc.CastFigureFromScratch(card,side);
                }
            stage=1; next=EditorApplication.timeSinceStartup+5;return;
        }
        if(stage==1)
        {
            string side=run==2?"P2":"P1";
            string id=run==5?"F0008":run==6?"F0009":"F0007";
            caster=GameObject.Find("Game-Canvas/"+side+"_Figures").GetComponentsInChildren<Display_Figure>().First(f=>f.FIGURE_ID==id);
            foreach(var rootName in new[]{"P1_Figures","P2_Figures"})
                foreach(var f in GameObject.Find("Game-Canvas/"+rootName).GetComponentsInChildren<Display_Figure>()) { f.FIGURE_HEALTH=f.FIGURE_MAX_HEALTH;f.FIGURE_LOAD=100; }
            position=caster.MeshAnchor.localPosition;rotation=caster.MeshAnchor.localRotation;scale=caster.MeshAnchor.localScale;
            cam=caster.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            if(!cam) cam=Camera.main;
            if(cam) {fov=cam.fieldOfView;ortho=cam.orthographicSize;camRotation=cam.transform.localRotation;}
            TCG.EssenceHeistMotion.Center(caster,caster.GetComponentInParent<Canvas>().rootCanvas.transform,out float size);
            report.Add($"Run {run+1} {side}: figure size {size}; model {caster.MeshAnchor.name}");
            opponents=GameObject.Find("Game-Canvas/"+(run==2?"P1":"P2")+"_Figures").GetComponentsInChildren<Display_Figure>();
            originalMove=caster.SPECIAL_A;
            if(run>=5)
            {
                testMove=Object.Instantiate(AssetDatabase.LoadAssetAtPath<SpecialMove>("Assets/ScriptableObjects/Figure - SpecialMoves/SM0007.asset"));
                testMove.name="Generic field intro QA";testMove.essenceHeist=null;
                testMove.SPECIALMOVE_TITLE=id+" FIELD INTRO";testMove.SPECIALMOVE_SOUND=null;testMove.Stats=Array.Empty<SpecialMoveStats>();
                originalFigure=caster.FIGURE;testFigure=Object.Instantiate(originalFigure);
                testFigure.SPECIAL_A=testMove;caster.FIGURE=testFigure;
            }
            if(run==0) StartRecording();
            SpecialMoveController.current.PlaySpecialMoveFromFigure(caster.gameObject);
            began=Time.unscaledTimeAsDouble;shot=0;stage=2;completed=-1;earlyChecked=seamChecked=interrupted=false;
            var intro=Object.FindFirstObjectByType<TCG.FigureCinematicStage>();
            Check("field intro attached",intro);
            introInstance=intro?intro.GetInstanceID():0;
            Check("individual animation waits for intro",!Object.FindFirstObjectByType<TCG.EssenceHeistMotion>());
            return;
        }
        if(stage==2)
        {
            double elapsed=Time.unscaledTimeAsDouble-began;
            if(shot<shots.Length && elapsed>=shots[shot])
            { ScreenCapture.CaptureScreenshot($"{Output}/run{run+1}-{shot+1}.png");shot++; }
            if(!earlyChecked && elapsed>0.28)
            {
                earlyChecked=true;
                Check("intro changes camera",!cam || Mathf.Abs(fov-cam.fieldOfView)>0.01f);
                Check("intro does not commit damage",opponents.All(f=>f.FIGURE_HEALTH==f.FIGURE_MAX_HEALTH && f.FIGURE_LOAD==100));
            }
            if(run<3 && !seamChecked && elapsed>1.0)
            {
                seamChecked=true;
                var intro=Object.FindFirstObjectByType<TCG.FigureCinematicStage>();
                Check("same atmosphere across intro seam",intro && intro.GetInstanceID()==introInstance);
                Check("individual animation started",Object.FindFirstObjectByType<TCG.EssenceHeistMotion>());
                Check("rules still wait for main impact",opponents.All(f=>f.FIGURE_HEALTH==f.FIGURE_MAX_HEALTH && f.FIGURE_LOAD==100));
            }
            if(!interrupted && ((run==3 && elapsed>0.40) || (run==4 && elapsed>1.70)))
            {
                var owner=Object.FindFirstObjectByType<TCG.FigureCinematicStage>();
                if(owner) {owner.gameObject.SetActive(false);Object.Destroy(owner.gameObject);interrupted=true;report.Add(run==3?"Interrupted during intro.":"Interrupted during siphon.");}
            }
            if(completed<0 && !Object.FindFirstObjectByType<SpecialMoveRunner>()) completed=elapsed;
            if(elapsed<5.4) return;
            if(run<3) Check($"total duration 4–5 seconds ({completed:F3}s)",completed>=4 && completed<=5);
            if(run>=5) Check("general intro completes without individual profile",completed>=1 && completed<1.8);
            if(run>=3 && run<5) Check("abort commits no damage",opponents.All(f=>f.FIGURE_HEALTH==f.FIGURE_MAX_HEALTH && f.FIGURE_LOAD==100));
            Check("model position restored",Vector3.Distance(position,caster.MeshAnchor.localPosition)<0.001f);
            Check("model rotation restored",Quaternion.Angle(rotation,caster.MeshAnchor.localRotation)<0.01f);
            Check("model scale restored",Vector3.Distance(scale,caster.MeshAnchor.localScale)<0.001f);
            Check("caster unlocked",!caster.GetComponent<FigureActionLock>().IsLocked);
            Check("cost applied once",caster.FIGURE_LOAD==89);
            if(cam) Check("camera restored",Mathf.Abs(fov-cam.fieldOfView)<0.001f && Mathf.Abs(ortho-cam.orthographicSize)<0.001f && Quaternion.Angle(camRotation,cam.transform.localRotation)<0.01f);
            Check("temporary energy removed",Object.FindObjectsByType<TCG.EssenceHeistInk>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==0);
            Check("runner removed",Object.FindObjectsByType<SpecialMoveRunner>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==0);
            Check("screen atmosphere removed",Object.FindObjectsByType<TCG.FigureCinematicFrame>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==0);
            Check("local light removed",!Object.FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(l=>l.name=="Special — local key light"));
            if(run<3) Check("original rule payload preserved",opponents.All(f=>f.FIGURE_HEALTH==f.FIGURE_MAX_HEALTH-5 && f.FIGURE_LOAD==(f.FIGURE_ID=="F0008"?80:90)));
            if(testMove) {caster.FIGURE=originalFigure;Object.Destroy(testFigure);Object.Destroy(testMove);testMove=null;}
            report.Add("Opponent stats: "+string.Join("; ",GameObject.Find("Game-Canvas/"+(run==2?"P1":"P2")+"_Figures").GetComponentsInChildren<Display_Figure>().Select(f=>$"{f.FIGURE_ID}: HP {f.FIGURE_HEALTH}, mana {f.FIGURE_LOAD}")));
            if(++run<7) {stage=1;next=EditorApplication.timeSinceStartup+0.5;} else Finish();
        }
    }
    private static void Check(string label,bool pass) {report.Add((pass?"PASS ":"FAIL ")+label);}

    private static BattlefieldPreviewRoot PreviewRoot() => Resources.FindObjectsOfTypeAll<BattlefieldPreviewRoot>().FirstOrDefault(m=>m.gameObject.scene.IsValid());

    private static void StartRecording()
    {
        recorderSettings=ScriptableObject.CreateInstance<UnityEditor.Recorder.RecorderControllerSettings>();
        movie=ScriptableObject.CreateInstance<UnityEditor.Recorder.MovieRecorderSettings>();
        movie.name="Blargsch cinematic review";movie.Enabled=true;movie.CaptureAudio=true;movie.CaptureAlpha=false;
        movie.EncoderSettings=new UnityEditor.Recorder.Encoder.CoreEncoderSettings
        {
            EncodingQuality=UnityEditor.Recorder.Encoder.CoreEncoderSettings.VideoEncodingQuality.High,
            Codec=UnityEditor.Recorder.Encoder.CoreEncoderSettings.OutputCodec.MP4
        };
        movie.ImageInputSettings=new UnityEditor.Recorder.Input.GameViewInputSettings {OutputWidth=1920,OutputHeight=1080};
        movie.OutputFile=Path.GetFullPath(Output+"/Blargsch-PlayMode");
        recorderSettings.AddRecorderSettings(movie);recorderSettings.SetRecordModeToManual();recorderSettings.FrameRate=30;
        recorder=new UnityEditor.Recorder.RecorderController(recorderSettings);
        recorder.PrepareRecording();recorder.StartRecording();
    }

    [MenuItem("Tools/Oathwood/Blargsch/Check Battlefield Preview")]
    public static void PreviewChecks()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(Output);report.Clear();
        BattlefieldPreviewWindow.Clear(false);
        var sentinel=new GameObject("Preview QA unrelated object");sentinel.hideFlags=HideFlags.DontSave;
        BattlefieldPreviewWindow.Populate();
        var marker=PreviewRoot();
        Check("preview root created",marker);
        if(marker)
        {
            Check("six figure slots",marker.transform.Cast<Transform>().Sum(row=>row.childCount)==6);
            Check("rendered models present",marker.GetComponentsInChildren<MeshRenderer>().Length>=6);
            Check("no gameplay behaviours",marker.GetComponentsInChildren<MonoBehaviour>(true).Length==1);
            Check("excluded from save and build",marker.GetComponentsInChildren<Transform>(true).All(t=>
                (t.gameObject.hideFlags & (HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild))==(HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild) && t.CompareTag("EditorOnly")));
            int rootCount=Resources.FindObjectsOfTypeAll<BattlefieldPreviewRoot>().Length;
            BattlefieldPreviewWindow.Populate();
            Check("populate is idempotent",Resources.FindObjectsOfTypeAll<BattlefieldPreviewRoot>().Length==rootCount);
            Undo.PerformUndo();Check("populate Undo",!PreviewRoot());
            Undo.PerformRedo();Check("populate Redo",PreviewRoot());
            string copy=Output+"/PreviewSceneCopy.unity";
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),copy,true);
            Check("preview absent from saved scene",!File.ReadAllText(copy).Contains("Battlefield Preview (editor only)"));
            BattlefieldPreviewWindow.Clear(true);
            Check("clear preserves unrelated object",sentinel && !PreviewRoot());
            Undo.PerformUndo();Check("clear Undo",PreviewRoot());
            BattlefieldPreviewWindow.Clear(false);BattlefieldPreviewWindow.Populate();
            Check("refresh recreates preview",PreviewRoot());
        }
        Object.DestroyImmediate(sentinel);
        File.WriteAllLines(Output+"/preview-results.txt",report);
    }
    private static void Finish()
    {
        recorder?.StopRecording();recorder=null;
        if(movie) Object.DestroyImmediate(movie);
        if(recorderSettings) Object.DestroyImmediate(recorderSettings);
        report.Add("Captured errors: "+errors.Count);report.AddRange(errors);
        File.WriteAllLines(Output+"/results.txt",report);
        active=false;SessionState.SetBool("BlargschQA",false);EditorApplication.isPlaying=false;
    }
}
