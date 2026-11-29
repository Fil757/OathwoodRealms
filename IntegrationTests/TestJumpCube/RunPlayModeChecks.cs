using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TCG;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Run through the existing Pipeline package. This file stays outside Assets:
// no test component, dependency or fixture is included in the shipped scene.
public static class RunPlayModeChecks
{
    [Serializable] public class Check { public string name; public bool passed; public string evidence; }
    [Serializable] public class Report
    {
        public bool completed, passed;
        public string utc, error;
        public int firstFrame, lastFrame, acceptedP1, acceptedP2;
        public List<Check> checks = new List<Check>();
        public List<string> errors = new List<string>();
    }
    private class Motion
    {
        public float peak, landingSeconds;
        public int jumps, samples;
    }
    private static readonly string Folder = Path.GetFullPath("IntegrationTests/TestJumpCube");
    private static Report report;
    private static TestJumpCube cube;
    private static Vector3 rest;
    private static Motion motion;

    public static object Main()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Play Mode required.");
        cube = GameObject.Find("TestJumpCube").GetComponent<TestJumpCube>();
        rest = cube.transform.localPosition;
        report = new Report { utc = DateTime.UtcNow.ToString("O"), firstFrame = Time.frameCount };
        Directory.CreateDirectory(Folder);
        DeckCardDisplay.OnCardPlayedVisual += CountAccepted;
        Application.logMessageReceived += CaptureError;
        cube.StartCoroutine(Guard(Run()));
        return new { started = true, result = Path.Combine(Folder, "playmode-results.json") };
    }

    private static IEnumerator Guard(IEnumerator run)
    {
        while (true)
        {
            bool next = false;
            object instruction = null;
            Exception failure = null;
            try { next = run.MoveNext(); if (next) instruction = run.Current; }
            catch (Exception ex) { failure = ex; }
            if (failure != null) { report.error = failure.ToString(); Finish(); yield break; }
            if (!next) yield break;
            yield return instruction;
        }
    }

    private static IEnumerator Run()
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        while (GameObject.Find("P1-Hand").transform.childCount < 4 && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return new WaitForSecondsRealtime(1f);
        var process = GameProcessController.instance;
        var skip = process.TutorialSlides.GetComponentsInChildren<Button>(true).Single(b => b.name == "Skip");
        if (process.TutorialSlides.activeSelf) skip.onClick.Invoke();
        var hand = GameObject.Find("P1-Hand").transform;
        var cards = hand.GetComponentsInChildren<DeckCardDisplay>();
        Require(cards.Length == 4, "Initial hand contains four cards");
        Require(GameObject.Find("P1_Figures").transform.childCount == 1 &&
                GameObject.Find("P2_Figures").transform.childCount == 1, "Both starting figures spawned");
        var viewport = Camera.main.WorldToViewportPoint(cube.transform.position);
        CheckThat("Cube inside game camera", viewport.z > 0 && viewport.x > 0 && viewport.x < 1 &&
            viewport.y > 0 && viewport.y < 1, viewport.ToString());
        CheckThat("No automatic jump during initial spawning", report.acceptedP1 == 0 && AtRest(), "P1 paid-card events = " + report.acceptedP1);

        // Deterministic test fixtures replace only the four live hand displays and
        // their live mirrors, using unmodified existing assets. Nothing is saved.
        var data = new[] {
            Load("Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0002 - DC.asset"),
            Load("Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart A.asset"),
            Load("Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/DeckCard - Hearts Healing Advantage.asset"),
            Load("Assets/ScriptableObjects/Traps/Heart Energy Failure/DeckCard - Heart Energy Failure.asset")
        };
        var relay = UnityEngine.Object.FindFirstObjectByType<MirrorCardRelay>();
        var mirror = (RectTransform)typeof(MirrorCardRelay).GetField("handP1_mirrored", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(relay);
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].SetCard(data[i]);
            mirror.GetChild(i).GetComponent<DeckCardDisplay>().SetCard(data[i]);
        }
        var bases = PlayerBaseController.current;
        int initialMana = bases.current_P1_Load;
        SetP1Mana(0);
        cards[0].button.onClick.Invoke();
        yield return Observe(0.65f, null);
        CheckThat("Unaffordable card rejected without jump", report.acceptedP1 == 0 && motion.jumps == 0 && AtRest() &&
            hand.childCount == 4 && bases.current_P1_Load == 0, "events=0, jumps=" + motion.jumps + ", hand=" + hand.childCount);
        SetP1Mana(initialMana);

        // Invoke the real serialized card Button, including a duplicate click.
        cards[0].button.onClick.Invoke();
        cards[0].button.onClick.Invoke();
        yield return Observe(1.3f, "figure-jump-apex.png");
        CheckThat("Paid figure card triggers exactly one jump", report.acceptedP1 == 1 && motion.jumps == 1,
            "events=" + report.acceptedP1 + ", jumps=" + motion.jumps);
        CheckThat("Jump height and duration", motion.peak >= 0.65f && motion.peak <= 0.701f &&
            motion.landingSeconds >= 0.4f && motion.landingSeconds <= 0.65f,
            "peak=" + motion.peak + " local units, landing=" + motion.landingSeconds + " s, samples=" + motion.samples);
        CheckThat("Figure cast and mirrored mana payment", GameObject.Find("P1_Figures").transform.Find("F0002") != null &&
            bases.current_P1_Load == initialMana - data[0].PlayerLoadCost &&
            bases.P1_Base_P2_View.GetComponent<Display_Figure>().FIGURE_LOAD == bases.current_P1_Load,
            "P1 mana=" + bases.current_P1_Load + ", hand=" + hand.childCount);
        CheckThat("Exact return after first jump", AtRest(), cube.transform.localPosition.ToString("F8"));

        var heart = GameObject.Find("P1_Figures").transform.Find("F0002").GetComponent<Display_Figure>();
        int heartMax = heart.FIGURE_MAX_HEALTH;
        heart.FIGURE_HEALTH = heartMax - 10;
        cards[1].button.onClick.Invoke();
        yield return Observe(2f, "spell-jump-apex.png");
        CheckThat("Spell heals through existing runner and jumps", heart.FIGURE_HEALTH == heartMax &&
            report.acceptedP1 == 2 && motion.jumps == 1 && AtRest(),
            "heart HP=" + heart.FIGURE_HEALTH + "/" + heartMax + ", events=" + report.acceptedP1);

        cards[2].button.onClick.Invoke();
        cards[3].button.onClick.Invoke();
        yield return Observe(1.5f, "queued-jumps-apex.png");
        CheckThat("Rapid artifact and trap queue two complete jumps", report.acceptedP1 == 4 && motion.jumps == 2 && AtRest(),
            "events=" + report.acceptedP1 + ", jumps=" + motion.jumps + ", peak=" + motion.peak);
        CheckThat("Artifact and trap really installed", FieldCardController.instance.ActiveFieldCard.Contains(data[2].FieldCardData) &&
            FieldCardController.instance.ActiveTrapCard.Contains(data[3].FieldCardData), "Existing field-controller lists contain both payloads");
        int expectedMana = initialMana - data.Sum(c => c.PlayerLoadCost);
        CheckThat("All four cards paid once and removed from hand", hand.childCount == 0 && bases.current_P1_Load == expectedMana &&
            bases.P1_Base_P2_View.GetComponent<Display_Figure>().FIGURE_LOAD == expectedMana,
            "expected/actual mana=" + expectedMana + "/" + bases.current_P1_Load + ", hand=" + hand.childCount);
        ScreenCapture.CaptureScreenshot(Path.Combine(Folder, "playmode-p1-complete.png"));

        // Switch through the existing game process and run the actual bot.
        process.EndTurnFor_P1();
        float ready = Time.realtimeSinceStartup + 12f;
        while (GameObject.Find("P2-Hand").transform.childCount < 4 && Time.realtimeSinceStartup < ready)
            yield return null;
        var bot = UnityEngine.Object.FindFirstObjectByType<BotRunner>();
        bot.Trigger_StartBotTurn();
        float botDeadline = Time.realtimeSinceStartup + 70f;
        bool sawBotJump = false;
        float botPeak = 0f;
        while (Time.realtimeSinceStartup < botDeadline && (TurnManager.current.activePlayer != "P1" || report.acceptedP2 == 0))
        {
            float height = cube.transform.localPosition.y - rest.y;
            botPeak = Mathf.Max(botPeak, height);
            if (report.acceptedP2 > 0 && height > 0.1f) sawBotJump = true;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(2f);
        CheckThat("Actual P2 bot cards trigger jumps", report.acceptedP2 > 0 && sawBotJump,
            "P2 paid-card events=" + report.acceptedP2 + ", observed peak=" + botPeak);
        CheckThat("Bot turn returns to P1 and cube rests", TurnManager.current.activePlayer == "P1" && AtRest(),
            "active=" + TurnManager.current.activePlayer + ", position=" + cube.transform.localPosition.ToString("F8"));
        CheckThat("Player loop advanced during test", Time.frameCount > report.firstFrame + 50,
            "frames=" + (Time.frameCount - report.firstFrame));
        CheckThat("No runtime errors during checks", report.errors.Count == 0, "error count=" + report.errors.Count);
        ScreenCapture.CaptureScreenshot(Path.Combine(Folder, "playmode-after-bot.png"));
        Finish();
    }

    private static IEnumerator Observe(float seconds, string screenshot)
    {
        motion = new Motion();
        float start = Time.realtimeSinceStartup;
        bool inAir = false, captured = false;
        while (Time.realtimeSinceStartup - start < seconds)
        {
            float height = cube.transform.localPosition.y - rest.y;
            bool moving = height > 0.00001f;
            if (moving && !inAir) motion.jumps++;
            if (!moving && inAir) motion.landingSeconds = Time.realtimeSinceStartup - start;
            inAir = moving;
            motion.peak = Mathf.Max(motion.peak, height);
            motion.samples++;
            if (!captured && screenshot != null && height > 0.64f)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(Folder, screenshot));
                captured = true;
            }
            yield return null;
        }
    }

    private static DeckCard Load(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<DeckCard>(path);
        if (asset == null) throw new InvalidOperationException("Missing fixture: " + path);
        return asset;
    }
    private static bool AtRest() => cube.transform.localPosition.Equals(rest);
    private static void SetP1Mana(int mana)
    {
        var bases = PlayerBaseController.current;
        bases.P1_Base_P1_View.GetComponent<Display_Figure>().FIGURE_LOAD = mana;
        bases.P1_Base_P2_View.GetComponent<Display_Figure>().FIGURE_LOAD = mana;
        bases.Update();
    }
    private static void CountAccepted(RectTransform hand, int index)
    {
        if (hand.name == "P1-Hand") report.acceptedP1++;
        if (hand.name == "P2-Hand") report.acceptedP2++;
    }
    private static void CaptureError(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            report.errors.Add(message + "\n" + stack);
    }
    private static void Require(bool condition, string message)
    {
        CheckThat(message, condition, "Required scene state");
        if (!condition) throw new InvalidOperationException(message);
    }
    private static void CheckThat(string name, bool passed, string evidence)
    {
        report.checks.Add(new Check { name = name, passed = passed, evidence = evidence });
        // Keep partial evidence even if Play Mode is stopped unexpectedly.
        File.WriteAllText(Path.Combine(Folder, "playmode-results.json"), Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
    }
    private static void Finish()
    {
        DeckCardDisplay.OnCardPlayedVisual -= CountAccepted;
        Application.logMessageReceived -= CaptureError;
        report.lastFrame = Time.frameCount;
        report.completed = true;
        report.passed = report.error == null && report.errors.Count == 0 && report.checks.All(c => c.passed);
        File.WriteAllText(Path.Combine(Folder, "playmode-results.json"), Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
        Debug.Log("TestJumpCube integration checks finished. Passed=" + report.passed);
    }
}
