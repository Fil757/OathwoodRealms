using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Reproducible tests in the real sample scene. Never saves test mutations.</summary>
[InitializeOnLoad]
public static class ArcaneSiegeQA
{
    const string Key = "Oathwood.ArcaneSiegeQA";
    static IEnumerator tests;
    static double deadline;
    static float waitUntil;
    static readonly List<string> passed = new List<string>();
    static readonly List<string> errors = new List<string>();
    static string Output => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "ArcaneSiegeQA");

    static ArcaneSiegeQA()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false)) StartPlayTests();
        };
    }

    [MenuItem("Oathwood/Arcane Siege/Select configuration")]
    public static void Install()
    {
        const string path = "Assets/Resources/ArcaneSiegeConfig.asset";
        var config = AssetDatabase.LoadAssetAtPath<ArcaneSiegeConfig>(path);
        if (!config)
        {
            config = ScriptableObject.CreateInstance<ArcaneSiegeConfig>();
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
        }
        Selection.activeObject = config;
    }

    [MenuItem("Oathwood/Arcane Siege/Run gameplay verification")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave Play Mode before testing.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Output);
        Install();
        TestRules();
        File.WriteAllLines(Path.Combine(Output, "rules.txt"), passed);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.isPlaying = true;
    }

    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception("FAILED: " + label);
        passed.Add("PASS: " + label);
        Debug.Log("[ArcaneSiegeQA] PASS: " + label);
    }

    public static void TestRules()
    {
        passed.Clear();
        var rules = new ArcaneSiegeRules(); rules.BeginTurn(0);
        Check(!rules.CanFire(0, 35, 1, 1, true, false, false), "Enemy creature blocks siege");
        Check(!rules.CanFire(0, 0, 1, 1, false, false, false), "Zero mana blocks siege");
        Check(!rules.CanFire(1, 35, 1, 1, false, false, false), "Wrong turn blocks siege");
        Check(!rules.CanFire(0, 35, 1, 1, false, true, false), "Concurrent action blocks siege");
        Check(rules.TryFire(0, 35, 1, 1, 1, false, false, false, out var shot) && shot.mana == 35 && shot.damage == 35, "35 player mana snapshots exactly 35 damage");
        Check(!rules.TryFire(0, 35, 1, 1, 1, false, false, false, out _), "Double click rejected");
        Check(!rules.TryImpact(shot.sequence + 1, out _), "Stale/future impact rejected");
        Check(rules.TryImpact(shot.sequence, out _) && !rules.TryImpact(shot.sequence, out _), "Impact applied at most once");
        rules.Finish();
        Check(!rules.CanFire(0, 100, 1, 1, false, false, false), "Mana refill cannot bypass turn limit");
        rules.BeginTurn(0);
        Check(rules.Used(0) == 1, "Duplicate begin-turn does not reset usage");
        rules.BeginTurn(1);
        Check(rules.CanFire(1, 35, 1, 1, false, false, false) && rules.Used(0) == 1, "P2 has independent usage");
        rules.BeginTurn(0);
        Check(rules.CanFire(0, 35, 1, 1, false, false, false), "Next own turn resets usage");
        Check(rules.TryFire(0, 35, 1, 1, 1, false, false, false, out shot), "New turn accepts attack");
        rules.Finish();
        Check(!rules.TryImpact(shot.sequence, out _), "Abort invalidates delayed impact");
        var cfg = ScriptableObject.CreateInstance<ArcaneSiegeConfig>();
        Check(cfg.Intensity(5) < cfg.Intensity(50) && cfg.Intensity(int.MaxValue) == cfg.Intensity(50), "Mana intensity scales and clamps");
        Check(Mathf.Approximately(cfg.TotalTime, 5f) && Mathf.Approximately(cfg.FireTime, 2.1f) && Mathf.Approximately(cfg.ImpactTime, 2.3f) && Mathf.Approximately(cfg.ExplosionTime, 3.5f), "Cinematic timeline: launch 2.1, impact 2.3, finale 3.5, end 5.0 seconds");
        UnityEngine.Object.DestroyImmediate(cfg);
    }

    static void StartPlayTests()
    {
        passed.Clear(); errors.Clear();
        Application.logMessageReceived += Log;
        tests = PlayTests(); waitUntil = 0;
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
    }
    static void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) errors.Add(message + "\n" + stack);
    }
    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Play Mode test timeout");
            if (Time.time < waitUntil) return;
            if (tests.MoveNext()) { waitUntil = Time.time + (tests.Current is float duration ? duration : 0); return; }
            Complete(null);
        }
        catch (Exception e) { Complete(e); }
    }
    static void Complete(Exception failure)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Log;
        SessionState.SetBool(Key, false);
        if (failure != null) errors.Add(failure.ToString());
        File.WriteAllLines(Path.Combine(Output, "playmode.txt"), passed);
        File.WriteAllLines(Path.Combine(Output, "errors.txt"), errors);
        Debug.Log("[ArcaneSiegeQA] COMPLETE: " + passed.Count + " checks; errors=" + errors.Count);
        if (Application.isBatchMode) EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }

    static void SetMana(PlayerBaseController b, int side, int value)
    {
        (side == 0 ? b.P1_Base_P1_View : b.P2_Base_P2_View).GetComponent<Display_Figure>().FIGURE_LOAD = value;
        (side == 0 ? b.P1_Base_P2_View : b.P2_Base_P1_View).GetComponent<Display_Figure>().FIGURE_LOAD = value;
    }
    static void SetHP(PlayerBaseController b, int side, int value)
    {
        (side == 0 ? b.P1_Base_P1_View : b.P2_Base_P2_View).GetComponent<Display_Figure>().FIGURE_HEALTH = value;
        (side == 0 ? b.P1_Base_P2_View : b.P2_Base_P1_View).GetComponent<Display_Figure>().FIGURE_HEALTH = value;
    }
    static int HP(GameObject root) => root.GetComponent<Display_Figure>().FIGURE_HEALTH;
    static void Field(Transform root, bool active) { foreach (Transform child in root) child.gameObject.SetActive(active); }
    static void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png"));

    static IEnumerator PlayTests()
    {
        yield return 12f; // actual scene startup and initial card dealing
        var siege = ArcaneSiegeController.Current;
        var b = PlayerBaseController.current;
        var tm = TurnManager.current;
        Check(siege && b && tm && siege.config, "Scene bootstraps siege and serialized configuration");
        var cfg = siege.config;
        var view = UnityEngine.Object.FindFirstObjectByType<ArcaneSiegePresentation>();
        Check(cfg.plasmaMaterial && cfg.plasmaMaterial.shader.isSupported, "Plasma material is assigned and shader is supported");
        Check(cfg.beamWidth >= 34 * 4, "Beam envelope is at least four times the original width");
        Check(cfg.chargeClip && cfg.dischargeClip && cfg.impactClip && cfg.beamClip && cfg.finaleClip, "All five cinematic audio layers are assigned");
        foreach (var bot in UnityEngine.Object.FindObjectsByType<BotRunner>(FindObjectsSortMode.None)) bot.enabled = false;
        var f1 = GameObject.Find("Game-Canvas/P1_Figures").transform;
        var f2 = GameObject.Find("Game-Canvas/P2_Figures").transform;
        Check(f1.childCount > 0 && f2.childCount > 0, "Real initial creatures present");
        SetHP(b, 0, 200); SetHP(b, 1, 200); SetMana(b, 0, 35); SetMana(b, 1, 35);
        Check(!siege.CanFire(0), "Living opponent creature rejects attack in scene");
        Field(f2, false); yield return .3f;
        Check(siege.CanFire(0), "Removing last opponent creature unlocks siege");
        Field(f2, true); yield return .1f;
        Check(!siege.CanFire(0), "Returning creature disables readiness");
        Field(f2, false); SetMana(b, 0, 0); yield return .1f;
        Check(!siege.TryFire(0), "Scene rejects zero-mana attack");
        SetMana(b, 0, 35); tm.LockActions();
        Check(!siege.TryFire(0), "Scene action lock rejects siege"); tm.UnlockActions();
        yield return .2f;
        view.Announce(0); yield return .24f;
        var banner = view.transform.Find("Ready announcement • YOUR TURN template").GetComponent<TMPro.TextMeshProUGUI>();
        var original = YourTurnTextAnimator.current_yt.targetObject.GetComponentInChildren<TMPro.TMP_Text>(true);
        Check(banner.font == original.font && banner.fontSharedMaterial == original.fontSharedMaterial && Mathf.Approximately(banner.fontSize, original.fontSize) && !banner.enableAutoSizing, "Ready clones actual YOUR TURN font, material and font size without shrinking");
        banner.ForceMeshUpdate();
        Check(banner.margin == Vector4.zero && Mathf.Abs(banner.textBounds.center.x) < banner.fontSize * .2f, "Ready text and its energy effects share the same horizontal center");
        Capture("ready"); yield return .3f;
        b.Damaging_P2(45); b.Damaging_P2_quiet(45);
        b.Damaging_Player_Base(b.P2_Base_P2_View, 45, "P2-GUI-Layer");
        b.SpecialMove_PlayerStatChange(b.P2_Base_P2_View, "Damage", 45);
        DamageToFigure.current.ApplyDamage(b.P2_Base_P2_View, 45);
        Check(HP(b.P2_Base_P2_View) == 200, "Legacy damage/spell/direct figure routes cannot damage bases");
        int started = 0, impacts = 0;
        siege.ShotStarted += _ => started++;
        siege.ShotImpacted += _ => impacts++;
        var input = b.P1_Base_P1_View.GetComponentInChildren<ArcaneSiegeInput>(true);
        Check(input, "Own portrait has click handler");
        var anchor = b.p1EffectAnchor.GetComponent<BasePortraitAnchor>();
        var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, anchor.primaryPortrait.position) };
        var raycasts = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, raycasts);
        Check(raycasts.Count > 0 && raycasts[0].gameObject.GetComponentInParent<ArcaneSiegeInput>() == input,
            "Real UI raycast reaches own portrait siege input");
        var evt = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        var sourceFrame = input.transform as RectTransform;
        Vector3 sourceRest = sourceFrame.localPosition; Quaternion sourceRotation = sourceFrame.localRotation;
        Camera shakeCamera = anchor.reverseCamera && anchor.reverseCamera.isActiveAndEnabled ? anchor.reverseCamera : anchor.primaryCamera;
        Check(shakeCamera, "Actual gameplay camera available for screen shake verification");
        Quaternion cameraRest = shakeCamera.transform.localRotation;
        Transform hudRoot = b.P1_Base_P1_View.transform;
        Vector3 hudRest = hudRoot.localPosition;
        Vector3 cameraProbe = shakeCamera.ViewportToWorldPoint(new Vector3(.5f, .5f, 10));
        Vector2 probeRest = shakeCamera.WorldToScreenPoint(cameraProbe);
        float attackStart = Time.time;
        input.OnPointerClick(evt); input.OnPointerClick(evt);
        Check(ArcaneSiegeController.IsBusy && started == 1, "Repeated portrait clicks accept one command");
        Check(siege.Mana(0) == 0 && b.P1_Base_P2_View.GetComponent<Display_Figure>().FIGURE_LOAD == 0, "All player mana consumed in both views");
        Check(!siege.TryFire(0) && !siege.TryFire(1), "Concurrent siege rejected for both players");
        GameProcessController.instance.EndTurnFor_P1(); tm.SwitchPlayerToTwo();
        Check(tm.activePlayer == "P1", "Both turn entry points blocked during siege");
        yield return cfg.convergence * .78f; Capture("charge");
        Check(HP(b.P2_Base_P2_View) == 200, "No early damage while charging");
        SetMana(b, 0, 75); // cannot alter accepted damage
        yield return Mathf.Max(.01f, attackStart + cfg.convergence + cfg.maximumCharge * .5f - Time.time); Capture("compression");
        yield return Mathf.Max(.01f, attackStart + cfg.FireTime + cfg.discharge * .25f - Time.time); Capture("discharge");
        Check(HP(b.P2_Base_P2_View) == 200, "Launch visual does not apply damage before impact");
        var sourceCanvas = sourceFrame.GetComponentInParent<Canvas>();
        Camera sourceProjection = sourceCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : sourceCanvas.worldCamera;
        float recoilPixels = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(sourceProjection, sourceFrame.position),
            RectTransformUtility.WorldToScreenPoint(sourceProjection, sourceFrame.parent.TransformPoint(sourceRest)));
        Check(recoilPixels > 45 * view.GetComponent<Canvas>().scaleFactor, "Launch recoil exceeds 45 reference pixels, not a barely visible nudge");
        yield return Mathf.Max(.01f, attackStart + cfg.ImpactTime + .12f - Time.time); Capture("impact");
        Check(HP(b.P2_Base_P2_View) == 165 && HP(b.P2_Base_P1_View) == 165 && impacts == 1, "35 HP applied once at impact to both enemy views");
        int samples = 0, moving = 0, lastFrame = -1;
        float cameraPixelsMax = 0, hudPixelsMax = 0;
        var motion = new List<string> { "seconds,cameraScreenPixels,hudScreenPixels,cameraDegrees" };
        while (Time.time < attackStart + cfg.ExplosionTime - .35f)
        {
            if (Time.frameCount != lastFrame)
            {
                lastFrame = Time.frameCount;
                float cameraPixels = Vector2.Distance(shakeCamera.WorldToScreenPoint(cameraProbe), probeRest);
                float hudPixels = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, hudRoot.position),
                    RectTransformUtility.WorldToScreenPoint(null, hudRoot.parent.TransformPoint(hudRest)));
                cameraPixelsMax = Mathf.Max(cameraPixelsMax, cameraPixels); hudPixelsMax = Mathf.Max(hudPixelsMax, hudPixels);
                samples++; if (cameraPixels > 3 && hudPixels > 3) moving++;
                motion.Add(FormattableString.Invariant($"{Time.time-attackStart:F3},{cameraPixels:F3},{hudPixels:F3},{Quaternion.Angle(shakeCamera.transform.localRotation,cameraRest):F3}"));
                if (samples == 5 || samples == 10) Capture("shake-" + samples);
            }
            yield return null;
        }
        File.WriteAllLines(Path.Combine(Output, "screen-shake.csv"), motion);
        Check(samples >= 8 && moving >= samples * .8f, "Camera AND HUD keep shaking across sustained impact, not only its first frame");
        Check(cameraPixelsMax > 12 && hudPixelsMax > 12, "Actual rendered camera projection and HUD both move by more than 12 pixels");
        Capture("beam");
        yield return Mathf.Max(.01f, attackStart + cfg.ExplosionTime + .22f - Time.time); Capture("finale");
        Check(impacts == 1 && HP(b.P2_Base_P2_View) == 165, "Continuous impact and final explosion are presentation only");
        yield return Mathf.Max(.01f, attackStart + cfg.ImpactTime + cfg.impact + .35f - Time.time); Capture("afterglow");
        yield return Mathf.Max(.01f, attackStart + cfg.TotalTime + .2f - Time.time);
        Check(!ArcaneSiegeController.IsBusy && !siege.TryFire(0), "Aftermath releases lock; mana refill cannot fire twice");
        Check(Vector3.Distance(sourceFrame.localPosition, sourceRest) < .001f && Quaternion.Angle(sourceFrame.localRotation, sourceRotation) < .01f, "Base recoil restores original pose after sequence");
        Check(Quaternion.Angle(shakeCamera.transform.localRotation, cameraRest) < .05f && Vector3.Distance(hudRoot.localPosition, hudRest) < .001f, "Camera and HUD restore their exact rest poses after aftermath");
        bool shaderErrors = false;
        foreach (var message in ShaderUtil.GetShaderMessages(cfg.plasmaMaterial.shader)) if (message.severity.ToString() == "Error") shaderErrors = true;
        Check(!shaderErrors, "Plasma shader renders without shader compiler errors");
        tm.SwitchPlayerToTwo(); Field(f1, false); yield return .4f;
        Check(siege.CanFire(1), "P2 independently ready on own turn");
        Check(siege.TryFire(1), "P2 command accepted");
        yield return cfg.convergence * .78f; Capture("charge-p2");
        yield return cfg.ImpactTime - cfg.convergence * .78f + .2f; Capture("impact-p2");
        yield return cfg.impact + cfg.aftermath + .1f;
        Check(HP(b.P1_Base_P1_View) == 165 && HP(b.P1_Base_P2_View) == 165, "P2 siege deals identical damage in both views");
        tm.SwitchPlayerToOne(); SetMana(b, 0, 35); yield return 1.5f;
        Check(siege.CanFire(0), "Next actual own turn resets siege limit");
        Check(siege.TryFire(0), "Abort case starts"); yield return cfg.FireTime + cfg.discharge * .25f;
        siege.enabled = false; yield return .1f;
        Check(!ArcaneSiegeController.IsBusy && HP(b.P2_Base_P2_View) == 165, "Disabling controller aborts without delayed damage or stuck lock");
        Check(Vector3.Distance(sourceFrame.localPosition, sourceRest) < .001f && Quaternion.Angle(sourceFrame.localRotation, sourceRotation) < .01f, "Abort restores source base pose");
        Check(Quaternion.Angle(shakeCamera.transform.localRotation, cameraRest) < .05f && Vector3.Distance(hudRoot.localPosition, hudRest) < .001f, "Abort during cannon recoil restores camera and HUD without drift");
        siege.enabled = true;
        Check(!siege.TryFire(0), "Abort keeps mana/usage committed");
        tm.SwitchPlayerToTwo(); tm.SwitchPlayerToOne(); SetMana(b, 0, 35); SetHP(b, 1, 20);
        yield return 1.6f;
        Check(siege.TryFire(0), "Lethal siege starts");
        yield return cfg.ImpactTime + .15f;
        Check(HP(b.P2_Base_P2_View) == 0, "Lethal HP applied at impact");
        yield return cfg.impact + cfg.aftermath + .3f;
        Check(!ArcaneSiegeController.IsBusy && (bool)typeof(GameOverController).GetProperty("HasEnded", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(GameOverController.current), "Lethal siege releases input lock and triggers game over");
    }
}
