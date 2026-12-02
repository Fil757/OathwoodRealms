using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

public sealed class ModularMovePlayer : MonoBehaviour
{
    private SpecialMoveController owner;
    private PanelSettings settings;
    private UIDocument document;
    private ModularMoveView view;
    private ModularWorldPlayback world;
    private ModularPresentation config;
    private CameraShake shake;
    private readonly List<SoundProfileRunner> voices = new();
    private readonly List<SoundProfileRunner> oneShots = new();
    private float elapsed;
    private double lastUpdateTime;
    private MovePlayback playback;
    private bool introLayer;
    private SpecialMoveRunner introOwner;
    internal bool IsPlaying => view != null;

    internal static ModularMovePlayer Create(SpecialMoveController owner, bool introLayer)
    {
        var template = Resources.Load<PanelSettings>("ModularMovePanel");
        if (!template)
        {
            Debug.LogWarning("Missing ModularMovePanel. Skipping the special move presentation.", owner);
            return null;
        }
        var go = new GameObject(introLayer ? "Special Move Figure Intro" : "Modular Special Presentation");
        go.SetActive(false);
        go.transform.SetParent(owner.transform, false);
        var player = go.AddComponent<ModularMovePlayer>();
        player.owner = owner;
        player.introLayer = introLayer;
        player.settings = Instantiate(template);
        if (introLayer) player.settings.sortingOrder = template.sortingOrder + 1;
        player.settings.name = "Special Move Overlay";
        // This screen-space panel is strictly decorative, including its implicit panel root.
        player.settings.SetScreenToPanelSpaceFunction(_ => new Vector2(-100000, -100000));
        player.document = go.AddComponent<UIDocument>();
        player.document.panelSettings = player.settings;
        return player;
    }

    internal ModularMoveView Play(SpecialMove move, SpecialMoveRunner runner)
    {
        Clear();
        var board = ModularMoveBoard.Capture(runner);
        gameObject.SetActive(true);
        playback = owner.modularPlayback;
        view = new ModularMoveView(move, board, playback == MovePlayback.Reduced,
            introLayer ? ModularMoveView.Part.Intro : ModularMoveView.Part.Effects);
        var root = document.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;
        root.Add(view);
        root.StretchToParentSize();
        elapsed = 0;
        lastUpdateTime = Time.unscaledTimeAsDouble;
        if (introLayer)
        {
            introOwner = runner;
            PlaySound(move.IntroSettings.FlyInProfile);
        }
        else
        {
            config = move.presentation;
            shake = runner.cameraShake;
            if (runner.SequenceMember) runner.SequencePresentation = view;
            world = new ModularWorldPlayback(view.World, transform, false, PlaySound, Shake);
            PlaySound(config.activationSound);
            world.Advance(0);
        }
        return view;
    }

    private void Update()
    {
        if (view == null || (introLayer && !introOwner) || owner.modularPlayback == MovePlayback.Off ||
            (owner.modularPlayback == MovePlayback.Reduced && playback == MovePlayback.Full))
        {
            gameObject.SetActive(false);
            return;
        }
        double now = Time.unscaledTimeAsDouble;
        elapsed += (float)(now - lastUpdateTime) * Mathf.Clamp(owner.modularPlaybackSpeed, 0.25f, 4f);
        lastUpdateTime = now;
        world?.Advance(elapsed);
        view.Advance(elapsed, Contact);
        if (elapsed >= view.Duration)
        {
            // Ordinary one-shots may ring out. Looping or manually managed layers end with the cue sheet.
            foreach (var sound in oneShots)
            {
                if (!sound) continue;
                if (sound.transform.parent == transform) sound.transform.SetParent(owner.transform, true);
                voices.Remove(sound);
            }
            gameObject.SetActive(false);
        }
    }

    private void Contact(ModularMoveCue cue)
    {
        if (cue.playImpactSound) PlaySound(config.impactSound);
        Shake(0.16f, config.screenShake);
    }

    private void Shake(float duration, float strength)
    {
        if (playback == MovePlayback.Full && shake && strength > 0)
            shake.ShakePresentation(duration / Mathf.Clamp(owner.modularPlaybackSpeed, 0.25f, 4f), strength);
    }

    private void PlaySound(SoundProfile sound, Transform anchor = null)
    {
        if (!sound || !SoundProfileController.current) return;
        var voice = SoundProfileController.current.PlaySound(sound, anchor ? anchor : transform, false);
        if (!voice) return;
        voices.Add(voice);
        if (sound.autoCleanup && System.Array.Exists(sound.layers, x => x != null && x.clip) &&
            !System.Array.Exists(sound.layers, x => x != null && x.clip && x.loop))
            oneShots.Add(voice);
    }

    private void Clear()
    {
        world?.Dispose();
        world = null;
        if (view?.parent != null) view.RemoveFromHierarchy();
        view = null;
        introOwner = null;
        oneShots.Clear();
        if (shake) shake.StopPresentationShake();
        foreach (var voice in voices)
            if (voice) voice.StopAndDestroy();
        voices.Clear();
    }

    private void OnDisable() => Clear();

    private void OnDestroy()
    {
        if (settings) Destroy(settings);
    }
}
