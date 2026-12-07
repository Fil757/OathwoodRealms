using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TCG;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;

// Opt-in integration checks. Only runtime copies are modified; Play Mode exit restores the scene.
[InitializeOnLoad]
public static class CharacterCutInQA
{
    private const string Output="Documentation/CharacterCutInQA";
    private static readonly List<string> report=new List<string>();
    private static readonly List<string> errors=new List<string>();
    private static bool active, early, screenshot, skipped;
    private static int stage, run;
    private static double next, began;
    private static CharacterCutInPlayer player;
    private static CharacterCutIn profile, originalProfile;
    private static Figure originalFigure, testFigure;
    private static Display_Figure caster;
    private static Display_Figure[] opponents;
    private static Transform artParent;
    private static Vector3 artPosition, artScale;
    private static Vector2 artSize,artMin,artMax,artPivot;
    private static UnityEditor.Recorder.RecorderController recorder;
    private static UnityEditor.Recorder.RecorderControllerSettings recorderSettings;
    private static UnityEditor.Recorder.MovieRecorderSettings movie;

    static CharacterCutInQA()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(message,trace,type)=> { if(active && (type==LogType.Error || type==LogType.Exception || type==LogType.Assert)) errors.Add(message); };
        EditorApplication.playModeStateChanged+=s=>
        {
            if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CharacterCutInQA",false))
            { active=true;stage=run=0;next=EditorApplication.timeSinceStartup+6;report.Clear();errors.Clear(); }
            if(s==PlayModeStateChange.ExitingPlayMode && active) Finish();
        };
    }
    [MenuItem("Tools/Oathwood/Character Cut-in/Run Play Mode Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(Output);SessionState.SetBool("CharacterCutInQA",true);EditorApplication.isPlaying=true;
    }
    private static void Tick()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        const string request="Temp/CharacterCutInQA.request";
        if(!active && !EditorApplication.isPlayingOrWillChangePlaymode && CharacterCutInSetup.ConsumeRequest(request)) { Run();return; }
        if(!active || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup<next) return;
        try { Advance(); }
        catch(Exception exception) { errors.Add(exception.ToString());Finish(); }
    }
    private static void Check(string label,bool success) => report.Add((success?"PASS ":"FAIL ")+label);
    private static void Advance()
    {
        if(stage==0)
        {
            var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
            player=SpecialMoveController.current.characterCutInPlayer;
            Check("scene presenter and existing artwork assigned",player && player.artwork && player.defaults);
            var art=player.artwork.rectTransform;
            artParent=art.parent;artPosition=art.anchoredPosition3D;artScale=art.localScale;artSize=art.sizeDelta;
            artMin=art.anchorMin;artMax=art.anchorMax;artPivot=art.pivot;
            originalProfile=AssetDatabase.LoadAssetAtPath<CharacterCutIn>(CharacterCutInSetup.CharacterPath);
            profile=Object.Instantiate(originalProfile);
            ContractChecks();
            var fc=Object.FindFirstObjectByType<FigureCaster>();
            foreach(string side in new[]{"P1","P2"})
                foreach(string id in new[]{"F0008","F0007","F0009"})
                {
                    var root=GameObject.Find("Game-Canvas/"+side+"_Figures").transform;
                    if(root.GetComponentsInChildren<Display_Figure>().Any(f=>f.FIGURE_ID==id)) continue;
                    fc.CastFigureFromScratch(AssetDatabase.LoadAssetAtPath<DeckCard>($"Assets/ScriptableObjects/DeckCards/Figure-DeckCards/{id} - DC.asset"),side);
                }
            stage=1;next=EditorApplication.timeSinceStartup+4;return;
        }
        if(stage==1)
        {
            string side=run==2 ? "P2" : "P1";
            caster=GameObject.Find("Game-Canvas/"+side+"_Figures").GetComponentsInChildren<Display_Figure>().First(f=>f.FIGURE_ID=="F0007");
            foreach(var root in new[]{"P1","P2"})
                foreach(var f in GameObject.Find("Game-Canvas/"+root+"_Figures").GetComponentsInChildren<Display_Figure>()) { f.FIGURE_HEALTH=f.FIGURE_MAX_HEALTH;f.FIGURE_LOAD=100; }
            opponents=GameObject.Find("Game-Canvas/"+(run==2 ? "P1" : "P2")+"_Figures").GetComponentsInChildren<Display_Figure>();
            originalFigure=caster.FIGURE;testFigure=Object.Instantiate(originalFigure);testFigure.characterCutIn=profile;caster.FIGURE=testFigure;
            profile.illustration=run==5 ? null : originalProfile.illustration;
            profile.overrideEffects=run==7;profile.effects.backgroundBlur=run==7;
            player.overridePlayback=true;player.playback=run==0 ? CutInPlayback.Disabled : run==4 ? CutInPlayback.Shortened : CutInPlayback.Normal;
            if(run==1) StartRecording();
            report.Add($"Run {run}: {side}, {player.playback}, missing sprite={run==5}");
            SpecialMoveController.current.PlaySpecialMoveFromFigure(caster.gameObject);
            // Same caster cannot pay twice while a cut-in is running.
            SpecialMoveController.current.PlaySpecialMoveFromFigure(caster.gameObject);
            Check("cost paid once",caster.FIGURE_LOAD==89);
            if(run!=0 && run!=5) Check("cut-in precedes existing field intro",player.IsPlaying && !Object.FindFirstObjectByType<FigureCinematicStage>() && !Object.FindFirstObjectByType<EssenceHeistMotion>());
            stage=2;began=EditorApplication.timeSinceStartup;early=screenshot=skipped=false;return;
        }
        if(stage==2)
        {
            double elapsed=EditorApplication.timeSinceStartup-began;
            if(!early && elapsed>0.2)
            {
                early=true;
                Check("no premature rule payload",opponents.All(f=>f.FIGURE_HEALTH==f.FIGURE_MAX_HEALTH && f.FIGURE_LOAD==100));
                if(run==1 || run==2 || run==7)
                {
                    var hits=new List<RaycastResult>();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=new Vector2(Screen.width*0.5f,Screen.height*0.5f)},hits);
                    Check("pointer input intercepted after canvas render",hits.Count>0 && hits[0].gameObject.GetComponent<CutInAtmosphere>());
                    report.Add("Pointer hits: "+string.Join(", ",hits.Take(4).Select(h=>h.gameObject.name)));
                }
                if(run==1) ScreenCapture.CaptureScreenshot(Output+"/entrance.png");
            }
            if(!screenshot && elapsed>1.3)
            {
                screenshot=true;
                if(run==1 || run==2) ScreenCapture.CaptureScreenshot(Output+$"/presentation-{(run==2?"P2":"P1")}.png");
                if(run==7) ScreenCapture.CaptureScreenshot(Output+"/optional-blur.png");
            }
            if(!skipped && elapsed>0.7 && (run==3 || run==6))
            {
                skipped=true;
                if(run==3) player.Skip();
                else { var runner=Object.FindFirstObjectByType<SpecialMoveRunner>();runner.gameObject.SetActive(false);Object.Destroy(runner.gameObject); }
            }
            if(Object.FindFirstObjectByType<SpecialMoveRunner>())
            {
                if(elapsed>20) throw new Exception("Runner timeout in run "+run);
                return;
            }
            if(elapsed<1) return;
            Check("presenter completed",!player.IsPlaying);
            Check("caster unlocked",!caster.GetComponent<FigureActionLock>().IsLocked);
            Check("final cost unchanged",caster.FIGURE_LOAD==89);
            if(run==6) Check("interruption commits no payload",opponents.All(f=>f.FIGURE_HEALTH==f.FIGURE_MAX_HEALTH && f.FIGURE_LOAD==100));
            else Check("existing mana drain payload preserved",opponents.All(f=>f.FIGURE_HEALTH==f.FIGURE_MAX_HEALTH-5 && f.FIGURE_LOAD==(f.FIGURE_ID=="F0008" ? 80 : 90)));
            Restored();
            report.Add($"Elapsed {elapsed:F3}s");
            caster.FIGURE=originalFigure;Object.Destroy(testFigure);testFigure=null;
            if(run==2 && recorder!=null) { recorder.StopRecording();recorder=null; }
            if(++run<8) { stage=1;next=EditorApplication.timeSinceStartup+0.5; } else Finish();
        }
    }
    private static void ContractChecks()
    {
        player.overridePlayback=true;player.playback=CutInPlayback.Normal;
        var rng=UnityEngine.Random.state;
        float volume=AudioManager.Instance && AudioManager.Instance.musicSource ? AudioManager.Instance.musicSource.volume : 0;
        bool navigation=EventSystem.current.sendNavigationEvents;
        var ticket=player.Play(profile);
        Check("valid profile starts",ticket!=null && !ticket.Complete);
        Check("same artwork object reused",player.artwork.rectTransform.parent!=artParent);
        Check("duplicate rejected",player.Play(profile)==null);
        Check("gameplay random state untouched",JsonUtility.ToJson(rng)==JsonUtility.ToJson(UnityEngine.Random.state));
        Check("navigation blocked",!EventSystem.current.sendNavigationEvents && CharacterCutInPlayer.BlocksInput);
        player.Tick(0.8f);
        Canvas.ForceUpdateCanvases();
        var graphic=Object.FindFirstObjectByType<CutInAtmosphere>();
        var mesh=graphic.canvasRenderer.GetMesh();Check("atmosphere mesh rendered",mesh && mesh.vertexCount>100);
        Check("music ducking applied",!player.music || player.music.volume<volume || volume==0);
        player.Skip();Check("skip releases ticket",ticket.Ready && ticket.Complete);
        Check("music volume restored",!player.music || Mathf.Approximately(player.music.volume,volume));
        Check("navigation restored",EventSystem.current.sendNavigationEvents==navigation);Restored();
        var next=player.Play(profile);player.Cancel(ticket);Check("stale owner cannot cancel next presentation",!next.Complete);
        player.enabled=false;Check("disable releases ticket",next.Complete && next.Ready);Restored();player.enabled=true;
        profile.enabled=false;Check("disabled character bypasses",player.Play(profile)==null);profile.enabled=true;
        player.playback=CutInPlayback.Disabled;Check("disabled globally bypasses",player.Play(profile)==null);player.playback=CutInPlayback.Normal;
        Sprite sprite=profile.illustration;profile.illustration=null;Check("missing artwork bypasses",player.Play(profile)==null);profile.illustration=sprite;
        var taunts=profile.taunts;profile.taunts=null;next=player.Play(profile);Check("missing taunt is valid",next!=null);player.Skip();profile.taunts=taunts;
        // Zero durations, huge frame steps and voice/curve absence cannot leave a presentation stuck.
        profile.overrideTiming=true;profile.timing=new CutInTiming { entrance=0,presentation=0,exit=0,minimumPresentation=0,maximumPresentation=0 };
        next=player.Play(profile);player.Tick(100);Check("large frame completes zero-duration configuration",next.Complete && next.Ready);Restored();
        profile.overrideTiming=false;
        profile.taunts=new[]{new CutInTaunt{text="First"},new CutInTaunt{text="Second"}};profile.sequentialTaunts=true;
        player.Play(profile);Check("sequential first taunt",Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t=>t.name=="Taunt text" && t.text=="First"));player.Skip();
        player.Play(profile);Check("sequential second taunt",Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t=>t.name=="Taunt text" && t.text=="Second"));player.Skip();
        profile.taunts=taunts;profile.sequentialTaunts=false;
        profile.overrideTiming=true;profile.timing=new CutInTiming { entrance=0,presentation=0,exit=0,minimumPresentation=0,maximumPresentation=10,speed=2 };
        var clip=AudioClip.Create("QA silence",48000*3,1,48000,false);
        profile.taunts=new[]{new CutInTaunt{text="Voice length check",voice=clip}};
        next=player.Play(profile);player.Tick(2);Check("voice length extends hold at accelerated animation speed",!next.Ready);player.Tick(10);Check("voice eventually completes",next.Ready && next.Complete);
        Object.Destroy(clip);profile.taunts=taunts;profile.overrideTiming=false;
        var prefabGO=new GameObject("QA particle prefab");prefabGO.SetActive(false);
        var prefab=prefabGO.AddComponent<ParticleSystem>();var emission=prefab.emission;emission.rateOverTime=10;
        profile.overrideEffects=true;profile.effects=new CutInEffects { particlePrefab=prefab, particles=0.2f };
        player.Play(profile);var pooled=player.GetComponentInChildren<ParticleSystem>(true);
        Check("prefab particle intensity applied",pooled && Mathf.Approximately(pooled.emission.rateOverTimeMultiplier,2));player.Skip();
        profile.effects.particles=0.5f;player.Play(profile);
        Check("reused prefab receives next intensity",pooled && Mathf.Approximately(pooled.emission.rateOverTimeMultiplier,5));player.Skip();
        Object.Destroy(prefabGO);profile.overrideEffects=false;profile.effects=new CutInEffects();
    }
    private static void Restored()
    {
        var rt=player.artwork.rectTransform;
        Check("artwork hidden and parent restored",!player.artwork.enabled && rt.parent==artParent);
        Check("layout restored exactly",rt.anchoredPosition3D==artPosition && rt.localScale==artScale && rt.sizeDelta==artSize && rt.anchorMin==artMin && rt.anchorMax==artMax && rt.pivot==artPivot);
    }
    private static void StartRecording()
    {
        recorderSettings=ScriptableObject.CreateInstance<UnityEditor.Recorder.RecorderControllerSettings>();
        movie=ScriptableObject.CreateInstance<UnityEditor.Recorder.MovieRecorderSettings>();
        movie.name="Character Cut-in Review";movie.Enabled=true;movie.CaptureAudio=true;movie.CaptureAlpha=false;
        movie.EncoderSettings=new UnityEditor.Recorder.Encoder.CoreEncoderSettings { EncodingQuality=UnityEditor.Recorder.Encoder.CoreEncoderSettings.VideoEncodingQuality.High,Codec=UnityEditor.Recorder.Encoder.CoreEncoderSettings.OutputCodec.MP4 };
        movie.ImageInputSettings=new UnityEditor.Recorder.Input.GameViewInputSettings {OutputWidth=1920,OutputHeight=1080};
        movie.OutputFile=Path.GetFullPath(Output+"/Blargsch-CutIn");
        recorderSettings.AddRecorderSettings(movie);recorderSettings.SetRecordModeToManual();recorderSettings.FrameRate=30;
        recorder=new UnityEditor.Recorder.RecorderController(recorderSettings);recorder.PrepareRecording();recorder.StartRecording();
    }
    private static void Finish()
    {
        if(!active) return;active=false;
        if(recorder!=null) { recorder.StopRecording();recorder=null; }
        if(player) player.Skip();
        report.Add("Errors: "+errors.Count);report.AddRange(errors);
        Directory.CreateDirectory(Output);File.WriteAllLines(Output+"/results.txt",report);
        SessionState.SetBool("CharacterCutInQA",false);EditorApplication.isPlaying=false;
    }
}
