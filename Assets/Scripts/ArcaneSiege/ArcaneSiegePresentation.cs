using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reusable cinematic overlay. Presentation never applies damage or spends mana.</summary>
[DefaultExecutionOrder(10000)]
public sealed class ArcaneSiegePresentation : MonoBehaviour
{
    ArcaneSiegeController owner;
    PlayerBaseController bases;
    ArcaneSiegeConfig cfg;
    RectTransform rect;
    ArcaneSiegeGraphic mesh;
    Image blocker;
    TextMeshProUGUI banner, caption;
    TMP_Text templateText;
    YourTurnTextAnimator template;
    readonly AudioSource[] channels = new AudioSource[6];
    readonly bool[] hovered = new bool[2];
    readonly RectTransform[] stations = new RectTransform[4];
    readonly Vector3[] restPositions = new Vector3[4];
    readonly Quaternion[] restRotations = new Quaternion[4];
    readonly ArcaneSiegeScreenShake screenShake = new ArcaneSiegeScreenShake();
    Canvas overlayCanvas;
    Color textColor;
    float bannerAge = -1, pop, hold, dip, fly, startScale, fullScale, dipDistance, templateUnit = 1;
    Vector2 bannerStart, flight;
    int bannerSide;
    bool active, finalePlayed, templateTime;
    ArcaneSiegeShot shot;
    public bool CanAnnounce => bannerAge < 0 && !active &&
        (!YourTurnTextAnimator.current_yt || !YourTurnTextAnimator.current_yt.targetObject ||
         !YourTurnTextAnimator.current_yt.targetObject.activeInHierarchy);

    public static ArcaneSiegePresentation Create(ArcaneSiegeController owner, PlayerBaseController bases)
    {
        var root = new GameObject("Arcane Siege • Presentation", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ArcaneSiegePresentation));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        var view = root.GetComponent<ArcaneSiegePresentation>();
        view.owner = owner; view.bases = bases; view.cfg = owner.config;
        view.overlayCanvas = canvas;
        view.rect = (RectTransform)root.transform;
        view.blocker = view.Child<Image>("Sequence input shield", true);
        view.blocker.color = Color.clear;
        view.blocker.gameObject.SetActive(false);
        view.mesh = view.Child<ArcaneSiegeGraphic>("Plasma, runes and shockwaves", true);
        view.mesh.raycastTarget = false;
        view.mesh.maskable = false;
        view.mesh.Config = owner.config;
        view.mesh.material = owner.config.plasmaMaterial ? owner.config.plasmaMaterial : Resources.Load<Material>("ArcaneSiegePlasma");
        view.template = YourTurnTextAnimator.current_yt;
        view.templateText = view.template && view.template.targetObject ? view.template.targetObject.GetComponentInChildren<TMP_Text>(true) : null;
        if (view.templateText is TextMeshProUGUI original && owner.config.useYourTurnTemplate)
        {
            view.banner = Instantiate(original, root.transform, false);
            view.banner.name = "Ready announcement • YOUR TURN template";
            view.banner.rectTransform.anchorMin = view.banner.rectTransform.anchorMax = new Vector2(.5f, .5f);
            view.banner.rectTransform.pivot = new Vector2(.5f, .5f);
        }
        else view.banner = view.MakeText("Ready announcement", new Vector2(1800, 300), owner.config.bannerFontSize);
        view.textColor = view.templateText ? view.templateText.color : new Color(1, .83f, .46f);
        view.banner.raycastTarget = false;
        view.banner.enableAutoSizing = false;
        // The source has a large negative right margin for its short left-aligned text.
        // Its visible center is projected below; carrying that margin over would shift the new centered text twice.
        view.banner.margin = Vector4.zero;
        view.banner.alignment = TextAlignmentOptions.Center;
        view.banner.overflowMode = TextOverflowModes.Overflow;
        view.banner.textWrappingMode = TextWrappingModes.NoWrap;
        view.caption = view.MakeText("Impact damage", new Vector2(1000, 220), owner.config.damageFontSize);
        view.caption.outlineColor = owner.config.damageOutlineColor;
        view.caption.outlineWidth = owner.config.damageOutlineWidth;
        view.banner.gameObject.SetActive(false);
        view.caption.gameObject.SetActive(false);
        for (int i = 0; i < view.channels.Length; i++)
        {
            view.channels[i] = root.AddComponent<AudioSource>();
            view.channels[i].playOnAwake = false;
            view.channels[i].spatialBlend = 0;
        }
        view.CacheStation(0, bases.P1_Base_P1_View);
        view.CacheStation(1, bases.P2_Base_P1_View);
        view.CacheStation(2, bases.P1_Base_P2_View);
        view.CacheStation(3, bases.P2_Base_P2_View);
        return view;
    }

    void CacheStation(int i, GameObject root)
    {
        if (!root) return;
        var frame = root.GetComponentInChildren<BaseStationFrame>(true);
        stations[i] = frame ? frame.rectTransform : root.transform as RectTransform;
    }
    T Child<T>(string title, bool stretch) where T : Component
    {
        var go = new GameObject(title, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(transform, false);
        var r = (RectTransform)go.transform;
        if (stretch) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        return go.AddComponent<T>();
    }
    TextMeshProUGUI MakeText(string title, Vector2 size, float fontSize)
    {
        var text = Child<TextMeshProUGUI>(title, false);
        if (templateText) { text.font = templateText.font; text.fontSharedMaterial = templateText.fontSharedMaterial; text.fontStyle = templateText.fontStyle; }
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = fontSize;
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = size;
        return text;
    }
    static Camera CanvasCamera(Canvas canvas) => canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
    Vector2 Project(Vector3 world, Camera camera)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, RectTransformUtility.WorldToScreenPoint(camera, world), null, out var point);
        return point;
    }
    void ReadTemplate()
    {
        pop = cfg.bannerPop; hold = cfg.bannerHold; dip = cfg.bannerDip; fly = cfg.bannerFly;
        startScale = .05f; fullScale = 1; dipDistance = cfg.bannerDipDistance;
        flight = cfg.bannerFlight; bannerStart = cfg.bannerOffset; templateUnit = 1; templateTime = false;
        banner.fontSize = cfg.bannerFontSize;
        if (cfg.useYourTurnTemplate && template && templateText)
        {
            pop = template.popInDuration; hold = template.holdDuration; dip = template.dipDuration; fly = template.flyUpDuration;
            startScale = template.startScale; fullScale = template.fullScale;
            dipDistance = template.dipDownDistance;
            flight = new Vector2(template.flySideDistance, template.flyUpDistance);
            templateTime = template.useUnscaledTime;
            banner.fontSize = templateText.fontSize;
            var target = template.targetRect ? template.targetRect : template.targetObject.transform as RectTransform;
            if (target && target.parent)
            {
                var camera = CanvasCamera(templateText.canvas);
                var parent = target.parent;
                templateUnit = Vector2.Distance(Project(parent.TransformPoint(Vector3.zero), camera), Project(parent.TransformPoint(Vector3.up), camera));
                templateText.ForceMeshUpdate(true, true);
                Vector3 center = target.InverseTransformPoint(templateText.transform.TransformPoint(templateText.textBounds.center));
                bannerStart = Project(parent.TransformPoint(template.startLocalPos + center * fullScale), camera);
            }
        }
        pop = Mathf.Max(.01f, pop * cfg.templateTimingMultiplier);
        hold = Mathf.Max(0, hold * cfg.templateTimingMultiplier + cfg.templateExtraHold);
        dip = Mathf.Max(.01f, dip * cfg.templateTimingMultiplier); fly = Mathf.Max(.01f, fly * cfg.templateTimingMultiplier);
        templateUnit *= cfg.templateSizeMultiplier;
        bannerStart += cfg.templatePositionOffset;
        banner.text = cfg.readyText;
        if (banner.GetPreferredValues(banner.text).x * templateUnit * fullScale > rect.rect.width * .92f)
            banner.text = cfg.readyText.Replace(" READY", "\nREADY");
        banner.rectTransform.sizeDelta = new Vector2(1800, 320);
    }
    public void Announce(int side)
    {
        ReadTemplate(); bannerSide = side; bannerAge = 0;
        banner.gameObject.SetActive(true);
        Play(2, cfg.readyClip ? cfg.readyClip : template ? template.playSfx : null, cfg.readyVolume, cfg.readyPitch, false);
    }
    public void SetHover(int side, bool value) => hovered[side] = value;
    public void Begin(ArcaneSiegeShot accepted)
    {
        shot = accepted; active = true; finalePlayed = false;
        screenShake.Capture(overlayCanvas);
        for (int i = 0; i < stations.Length; i++) if (stations[i]) { restPositions[i] = stations[i].localPosition; restRotations[i] = stations[i].localRotation; }
        bannerAge = -1; banner.gameObject.SetActive(false);
        blocker.gameObject.SetActive(true);
        mesh.Active = true; mesh.Side = shot.player; mesh.Intensity = cfg.Intensity(shot.mana); mesh.Elapsed = 0;
        mesh.BannerAlpha = 0; caption.gameObject.SetActive(false);
        Play(0, cfg.chargeClip, cfg.chargeVolume, cfg.chargePitch.x, true);
    }
    public void SetTime(float time)
    {
        mesh.Elapsed = time;
        if (active && !finalePlayed && time >= cfg.ExplosionTime)
        {
            finalePlayed = true;
            Play(5, cfg.finaleClip, cfg.finaleVolume, cfg.finalePitch, false);
        }
    }
    public void Discharge()
    {
        channels[0].Stop();
        Play(3, cfg.dischargeClip, cfg.dischargeVolume, cfg.dischargePitch, false);
        Play(1, cfg.beamClip, cfg.beamVolume, cfg.beamPitch, true);
    }
    public void Impact()
    {
        Play(4, cfg.impactClip, cfg.impactVolume, cfg.impactPitch, false);
        caption.text = $"−{shot.damage}"; caption.gameObject.SetActive(true);
    }
    public void End()
    {
        screenShake.Restore(); RestorePoses(); active = false; mesh.Active = false;
        blocker.gameObject.SetActive(false); caption.gameObject.SetActive(false);
        StopAudio();
    }
    float Volume(float channelVolume) => cfg.volume * channelVolume * Mathf.Lerp(Mathf.Clamp01(cfg.audioIntensity.x), Mathf.Clamp01(cfg.audioIntensity.y), Mathf.Clamp01(mesh.Intensity));
    void Play(int channel, AudioClip clip, float volume, float pitch, bool loop)
    {
        if (!clip) return;
        var source = channels[channel]; source.Stop(); source.clip = clip;
        source.volume = Volume(volume); source.pitch = pitch; source.loop = loop; source.Play();
    }
    void StopAudio() { foreach (var source in channels) if (source) source.Stop(); }
    Vector2 Anchor(int side)
    {
        var anchor = side == 0 ? bases.p1EffectAnchor : bases.p2EffectAnchor;
        var projection = anchor ? anchor.GetComponent<BasePortraitAnchor>() : null;
        if (!projection) return Vector2.zero;
        bool reverse = projection.reverseCamera && projection.reverseCamera.isActiveAndEnabled;
        var portrait = reverse ? projection.reversePortrait : projection.primaryPortrait;
        return portrait ? Project(portrait.position, reverse ? projection.reverseCamera : null) : Vector2.zero;
    }
    void RestorePoses()
    {
        if (!active) return;
        for (int i = 0; i < stations.Length; i++) if (stations[i]) { stations[i].localPosition = restPositions[i]; stations[i].localRotation = restRotations[i]; }
    }
    void AnimateBases()
    {
        if (!active) return;
        float t = mesh.Elapsed, power = mesh.Intensity, firing = t - cfg.FireTime, hit = t - cfg.ImpactTime;
        float tail = Mathf.Clamp01((cfg.TotalTime - t) / Mathf.Max(.01f, cfg.aftermath));
        for (int i = 0; i < stations.Length; i++)
        {
            var station = stations[i]; if (!station) continue;
            bool source = i % 2 == shot.player;
            float charge = Mathf.Clamp01(t / cfg.FireTime);
            Vector2 offset = Vector2.zero; float tilt = 0;
            if (source && firing < 0)
                offset = new Vector2(Mathf.Sin(t * 131), Mathf.Sin(t * 117)) * cfg.chargeVibration * charge * charge * power;
            else if (source && firing >= 0)
            {
                float attack = Mathf.Min(Mathf.Max(.001f, cfg.recoilAttack), Mathf.Max(.01f, cfg.recoilDuration) * .5f);
                float u = Mathf.Clamp01((firing - attack) / Mathf.Max(.01f, cfg.recoilDuration - attack));
                float kick = firing < attack ? 1 - Mathf.Pow(1 - firing / attack, 3) :
                    (1 - u) * (1 - u) * Mathf.Cos(u * Mathf.PI * 2 * cfg.recoilOscillations);
                var enemy = stations[i ^ 1];
                var projectionCamera = CanvasCamera(station.GetComponentInParent<Canvas>());
                Vector2 direction = enemy ? (RectTransformUtility.WorldToScreenPoint(projectionCamera, station.position) -
                    RectTransformUtility.WorldToScreenPoint(projectionCamera, enemy.position)).normalized : Vector2.down;
                offset = direction * (cfg.recoilDistance * kick * power);
                tilt = cfg.recoilAngle * kick * power * (direction.x < 0 ? 1 : -1);
            }
            if (!source && hit >= 0)
            {
                float strength = t < cfg.ExplosionTime ? .45f + .55f * Mathf.Exp(-hit * 9) : Mathf.Exp(-(t - cfg.ExplosionTime) * 3);
                offset = new Vector2(Mathf.Sin(t * 113), Mathf.Cos(t * 97)) * cfg.targetShake * strength * tail * power;
                tilt = Mathf.Sin(t * 83) * cfg.targetTilt * strength * tail * power;
            }
            var parent = station.parent as RectTransform;
            if (parent)
            {
                var camera = CanvasCamera(station.GetComponentInParent<Canvas>());
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, station.position);
                float pixels = rect.GetComponent<Canvas>().scaleFactor;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, camera, out var from);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen + offset * pixels, camera, out var to);
                station.localPosition = restPositions[i] + (Vector3)(to - from);
            }
            station.localRotation = restRotations[i] * Quaternion.Euler(0, 0, tilt);
        }
    }
    // Remove only our previous frame offsets before layouts/anchors are sampled again.
    void Update() => screenShake.Restore();
    void LateUpdate()
    {
        if (!owner || !cfg) return;
        RestorePoses();
        if (active) screenShake.Apply(cfg, mesh.Elapsed, mesh.Intensity, overlayCanvas.scaleFactor);
        AnimateBases();
        mesh.Clock = Time.time; mesh.P1 = Anchor(0); mesh.P2 = Anchor(1);
        float speed = Time.deltaTime / Mathf.Max(.01f, cfg.readyFadeDuration);
        mesh.ReadyP1 = Mathf.MoveTowards(mesh.ReadyP1, !active && owner.P1State == ArcaneSiegeState.SiegeReady ? 1 : 0, speed);
        mesh.ReadyP2 = Mathf.MoveTowards(mesh.ReadyP2, !active && owner.P2State == ArcaneSiegeState.SiegeReady ? 1 : 0, speed);
        mesh.HoverP1 = Mathf.Lerp(mesh.HoverP1, hovered[0] ? cfg.hoverIntensity : 1, 10 * Time.deltaTime);
        mesh.HoverP2 = Mathf.Lerp(mesh.HoverP2, hovered[1] ? cfg.hoverIntensity : 1, 10 * Time.deltaTime);
        UpdateBanner();
        if (active)
        {
            UpdateAudio();
            float after = mesh.Elapsed - cfg.ImpactTime;
            if (after >= 0)
            {
                caption.fontSize = cfg.damageFontSize;
                caption.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.zero, shot.player == 0 ? mesh.P2 : mesh.P1, cfg.damagePositionAlongTarget) + cfg.damageOffset + Vector2.up * cfg.damageRise * Mathf.Clamp01(after / cfg.impact);
                float s = cfg.damageScale == null ? 1 : cfg.damageScale.Evaluate(Mathf.Clamp01(after / Mathf.Max(.01f, cfg.damagePopDuration)));
                float final = mesh.Elapsed - cfg.ExplosionTime;
                if (final >= 0) s *= 1 + cfg.damageFinalPop * Mathf.Exp(-final * 8);
                caption.rectTransform.localScale = Vector3.one * Mathf.Max(.01f, s);
                caption.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(after * 35) * cfg.damageTilt * Mathf.Exp(-after * 6));
                float alpha = Mathf.Clamp01((cfg.TotalTime - mesh.Elapsed) / Mathf.Max(.01f, cfg.aftermath));
                caption.color = new Color(cfg.coreColor.r, cfg.coreColor.g, cfg.coreColor.b, alpha);
            }
        }
        else
        {
            int side = owner.P1State == ArcaneSiegeState.SiegeReady ? 0 : owner.P2State == ArcaneSiegeState.SiegeReady ? 1 : -1;
            bool show = side >= 0 && hovered[side]; caption.gameObject.SetActive(show);
            if (show)
            {
                caption.fontSize = 28; caption.color = textColor; caption.rectTransform.localScale = Vector3.one; caption.rectTransform.localRotation = Quaternion.identity;
                int damage = (int)System.Math.Min(int.MaxValue, System.Math.Floor(owner.Mana(side) * (double)cfg.damageMultiplier + .5));
                caption.text = $"{damage} DAMAGE  ·  CLICK YOUR BASE";
                caption.rectTransform.anchoredPosition = new Vector2(0, -rect.rect.height * .35f);
            }
        }
        mesh.SetVerticesDirty();
    }
    void UpdateAudio()
    {
        float t = mesh.Elapsed;
        float tail = Mathf.Clamp01((cfg.TotalTime - t) / Mathf.Max(.01f, cfg.aftermath));
        if (channels[0].isPlaying)
        {
            channels[0].pitch = Mathf.Lerp(cfg.chargePitch.x, cfg.chargePitch.y, Mathf.Clamp01(t / cfg.FireTime));
            channels[0].volume = Volume(cfg.chargeVolume) * Mathf.Lerp(.25f, 1, Mathf.Clamp01(t / cfg.convergence)) * (t > cfg.convergence ? .55f : 1);
        }
        channels[1].volume = Volume(cfg.beamVolume) * Mathf.Clamp01((cfg.ExplosionTime + cfg.finalExplosionDuration - t) / Mathf.Max(.01f, cfg.finalExplosionDuration));
        channels[3].volume = Volume(cfg.dischargeVolume) * tail;
        channels[4].volume = Volume(cfg.impactVolume) * tail;
        channels[5].volume = Volume(cfg.finaleVolume) * tail;
    }
    void UpdateBanner()
    {
        if (bannerAge < 0) return;
        if (owner.State(bannerSide) != ArcaneSiegeState.SiegeReady)
        { bannerAge = -1; banner.gameObject.SetActive(false); mesh.BannerAlpha = 0; return; }
        bannerAge += templateTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float holdEnd = pop + hold, dipEnd = holdEnd + dip, end = dipEnd + fly;
        float u = Mathf.Clamp01(bannerAge / pop), k = u - 1;
        float ease = 1 + 2.70158f * k * k * k + 1.70158f * k * k;
        float scale = bannerAge < pop ? Mathf.LerpUnclamped(startScale, fullScale, ease) : fullScale;
        if (!cfg.useYourTurnTemplate && bannerAge < pop && cfg.bannerPopCurve != null) scale = cfg.bannerPopCurve.Evaluate(u);
        Vector2 position = bannerStart; float alpha = 1;
        if (bannerAge > holdEnd && bannerAge <= dipEnd) position.y -= dipDistance * templateUnit * Mathf.Pow((bannerAge - holdEnd) / dip, 2);
        else if (bannerAge > dipEnd)
        {
            u = Mathf.Clamp01((bannerAge - dipEnd) / fly);
            position += Vector2.Lerp(Vector2.down * dipDistance, flight, 1 - Mathf.Pow(1 - u, 3)) * templateUnit;
            alpha = 1 - u; scale *= 1 - .03f * u;
        }
        banner.rectTransform.anchoredPosition = position;
        banner.rectTransform.localScale = Vector3.one * Mathf.Max(.01f, scale * templateUnit);
        banner.rectTransform.localRotation = Quaternion.Euler(0, 0, cfg.bannerTilt * Mathf.Sin(bannerAge * 14) * Mathf.Exp(-bannerAge * 5));
        banner.color = new Color(textColor.r, textColor.g, textColor.b, alpha);
        mesh.BannerCenter = position; mesh.BannerAlpha = alpha; mesh.BannerProgress = Mathf.Clamp01(bannerAge / end); mesh.BannerSide = bannerSide;
        if (bannerAge >= end) { bannerAge = -1; banner.gameObject.SetActive(false); mesh.BannerAlpha = 0; }
    }
    void OnDisable()
    {
        screenShake.Restore(); RestorePoses(); StopAudio();
    }
}
