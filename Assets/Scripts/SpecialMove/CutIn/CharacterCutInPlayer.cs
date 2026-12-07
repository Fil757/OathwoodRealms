using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TCG
{
    // A ticket survives disabling/destroying the presenter. A skipped presentation always releases the runner.
    public sealed class CutInTicket
    {
        public bool Ready { get; internal set; }
        public bool Complete { get; internal set; }
    }

    [DefaultExecutionOrder(-500)]
    public sealed class CharacterCutInPlayer : MonoBehaviour
    {
        public CutInDefaults defaults;
        [Tooltip("Assign GUI-Canvas-P1/SpecialMoveArtwork. The same Image serves both players.")]
        public Image artwork;
        public bool overridePlayback;
        public CutInPlayback playback = CutInPlayback.Normal;
        [Tooltip("Optional explicit music source. Otherwise uses AudioManager.musicSource.")]
        public AudioSource music;
        public bool allowSkip = true;
        public CutInPhase Phase { get; private set; } = CutInPhase.Complete;
        public bool IsPlaying => ticket != null && !ticket.Complete;
        public static bool BlocksInput => active && active.IsPlaying || Time.frameCount == releasedFrame;
        private static CharacterCutInPlayer active;
        private static int releasedFrame = -1;

        private readonly System.Random random = new System.Random();
        private readonly Dictionary<CharacterCutIn, int> tauntIndices = new Dictionary<CharacterCutIn, int>();
        private readonly Dictionary<ParticleSystem, ParticleSystem> particles = new Dictionary<ParticleSystem, ParticleSystem>();
        private readonly Vector3[] corners = new Vector3[4];
        private GameObject overlay;
        private RectTransform root, textRoot;
        private Canvas canvas;
        private CutInAtmosphere atmosphere;
        private CanvasGroup textGroup;
        private TextMeshProUGUI quote, characterName;
        private Image container, rule;
        private AudioSource sound, voice;
        private EventSystem events;
        private bool navigation;
        private CutInTicket ticket;
        private CharacterCutIn profile;
        private CutInTiming timing;
        private CutInMotion motion;
        private CutInTypography typography;
        private CutInEffects effects;
        private CutInAudio audioSettings;
        private RectState saved;
        private Vector2 position, size, entrance, exit;
        private Vector3 restScale;
        private float clock, hold, speed, voicePitch, musicVolume, delay, enterDuration, exitDuration;
        private bool voiceStarted, exitStarted, hasSnapshot, hasMusic, manual;
        private CutInTaunt taunt;
        private Camera previewCamera;
        private Vector2 previewResolution;
        private Material quoteMaterial, nameMaterial;
        private TMP_FontAsset materialFont;
        private RawImage blur;
        private RenderTexture blurTexture;
        private Material blurMaterial;
        private bool capturing;

        private struct RectState
        {
            public Transform parent;
            public int sibling;
            public Vector2 min, max, pivot, size;
            public Vector3 anchored, scale;
            public Quaternion rotation;
            public Sprite sprite, overrideSprite;
            public Color color;
            public bool aspect, raycast, maskable;
            public Image.Type type;
        }

        private void Awake()
        {
            // Scene setup serializes the Image disabled, avoiding a first-frame flash.
            if (artwork) artwork.enabled = false;
        }

        public CutInTicket Play(CharacterCutIn data, string fallbackName = null, int tauntIndex = -1)
        {
            if (!isActiveAndEnabled || !defaults || !artwork || !data || !data.enabled ||
                (!data.illustration && (data.alternatives == null || Array.Find(data.alternatives, s => s) == null)) ||
                IsPlaying || (active && active != this && active.IsPlaying)) return null;
            var mode = overridePlayback ? playback : defaults.playback;
            if (mode == CutInPlayback.Disabled) return null;
            ticket = new CutInTicket();
            try
            {
                profile = data;
                timing = data.overrideTiming ? data.timing : defaults.timing;
                motion = data.overrideMotion ? data.motion : defaults.motion;
                typography = data.overrideText ? data.text : defaults.text;
                effects = data.overrideEffects ? data.effects : defaults.effects;
                audioSettings = data.overrideAudio ? data.audio : defaults.audio;
                EnsureView();
                CaptureArtwork();
                active = this;
                clock = 0; voiceStarted = exitStarted = false;
                speed = Mathf.Clamp(timing.speed, 0.1f, 4);
                delay = Mathf.Max(0, timing.initialDelay);
                enterDuration = Mathf.Max(0.01f, timing.entrance);
                exitDuration = Mathf.Max(0.01f, timing.exit);
                taunt = ChooseTaunt(data, tauntIndex);
                voicePitch = 1; // Speech remains at natural pitch; global speed changes the animation only.
                float readingTime = typography.typewriter && taunt != null ? (taunt.text ?? "").Length / Mathf.Max(1,typography.charactersPerSecond) : 0;
                float desired = Mathf.Max(timing.presentation,readingTime);
                if (timing.matchVoiceLength && taunt != null && taunt.voice)
                    desired = Mathf.Max(desired, (taunt.voice.length / voicePitch + timing.voiceTail) * speed);
                hold = Mathf.Clamp(desired,Mathf.Max(0,timing.minimumPresentation),Mathf.Max(timing.minimumPresentation,timing.maximumPresentation));
                if (mode == CutInPlayback.Shortened) hold = Mathf.Min(hold,Mathf.Max(0,timing.shortenedPresentation));
                artwork.sprite = ChooseSprite(data);
                artwork.overrideSprite = null;
                artwork.type = Image.Type.Simple;
                artwork.preserveAspect = true;
                artwork.raycastTarget = false;
                artwork.maskable = false;
                artwork.enabled = true;
                ConfigureText(string.IsNullOrEmpty(data.displayName) ? fallbackName : data.displayName);
                if (!manual)
                {
                    events = EventSystem.current;
                    if (events) { navigation = events.sendNavigationEvents; events.sendNavigationEvents = false; }
                    if (!music && AudioManager.Instance) music = AudioManager.Instance.musicSource;
                    hasMusic = music && audioSettings.duckMusic;
                    if (hasMusic) musicVolume = music.volume;
                }
                overlay.SetActive(true);
                Phase = CutInPhase.Delay;
                Sample();
                if (!manual && effects.backgroundBlur && isActiveAndEnabled) StartCoroutine(CaptureBackground(ticket));
                return ticket;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception,this);
                Restore(); // Presentation failure must not swallow a paid move.
                return ticket;
            }
        }

        private CutInTaunt ChooseTaunt(CharacterCutIn data, int requested)
        {
            if (data.taunts == null || data.taunts.Length == 0) return null;
            int index;
            if (requested >= 0) index = requested % data.taunts.Length;
            else if (data.sequentialTaunts)
            {
                tauntIndices.TryGetValue(data,out index);
                tauntIndices[data] = (index+1)%data.taunts.Length;
            }
            else index = random.Next(data.taunts.Length);
            return data.taunts[index];
        }

        private Sprite ChooseSprite(CharacterCutIn data)
        {
            int count = data.alternatives == null ? 0 : data.alternatives.Length;
            if (count == 0) return data.illustration;
            int index = random.Next(count+1);
            return index < count && data.alternatives[index] ? data.alternatives[index] :
                data.illustration ? data.illustration : Array.Find(data.alternatives,s=>s);
        }

        private void CaptureArtwork()
        {
            var rt = artwork.rectTransform;
            saved = new RectState { parent=rt.parent, sibling=rt.GetSiblingIndex(), min=rt.anchorMin,max=rt.anchorMax,
                pivot=rt.pivot,size=rt.sizeDelta,anchored=rt.anchoredPosition3D,scale=rt.localScale,rotation=rt.localRotation,
                sprite=artwork.sprite,overrideSprite=artwork.overrideSprite,color=artwork.color,aspect=artwork.preserveAspect,
                raycast=artwork.raycastTarget,maskable=artwork.maskable,type=artwork.type };
            hasSnapshot = true;
            Canvas.ForceUpdateCanvases();
            rt.GetWorldCorners(corners);
            var sourceCanvas = artwork.canvas;
            Camera camera = sourceCanvas && sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sourceCanvas.worldCamera : null;
            if (!camera && sourceCanvas && sourceCanvas.renderMode == RenderMode.WorldSpace) camera = Camera.main;
            Vector2 bottom = RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
            Vector2 top = RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
            Vector2 resolution = manual ? previewResolution : new Vector2(Screen.width,Screen.height);
            Vector2 reference = defaults.referenceResolution;
            float factor = Mathf.Min(resolution.x/Mathf.Max(1,reference.x),resolution.y/Mathf.Max(1,reference.y));
            size = new Vector2(Mathf.Abs(top.x-bottom.x),Mathf.Abs(top.y-bottom.y))/Mathf.Max(0.001f,factor);
            if(profile.overrideSize) size=new Vector2(Mathf.Max(1,profile.size.x),Mathf.Max(1,profile.size.y));
            Vector2 center = (top+bottom)*0.5f;
            position = (center-resolution*0.5f)/Mathf.Max(0.001f,factor);
            rt.SetParent(root,false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f,0.5f);
            rt.pivot = profile.overridePivot ? profile.pivot : saved.pivot;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.identity;
            restScale = new Vector3((profile.mirror ? -1 : 1)*Mathf.Max(0.01f,profile.scale),Mathf.Max(0.01f,profile.scale),1);
            if (profile.overrideAnchors) position = Vector2.Scale(profile.anchor-new Vector2(0.5f,0.5f),root.rect.size);
            position += profile.offset;
            // Keep the original rectangle center when changing its pivot.
            position += Vector2.Scale(rt.pivot-new Vector2(0.5f,0.5f),Vector2.Scale(size,new Vector2(restScale.x,restScale.y)));
            entrance = motion.explicitPositions ? position+motion.entranceOffset : Offscreen(motion.entranceDirection);
            exit = motion.explicitPositions ? position+motion.exitOffset : Offscreen(motion.exitDirection);
            textRoot.SetAsLastSibling();
        }

        private Vector2 Offscreen(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.001f) direction=Vector2.right;
            direction.Normalize();
            Vector2 half = root.rect.size*0.5f;
            float extent = size.magnitude*Mathf.Max(Mathf.Abs(restScale.x),Mathf.Abs(restScale.y))*Mathf.Max(motion.initialScale,motion.presentationScale,motion.finalScale);
            float x = Mathf.Abs(direction.x)>0.001f ? (half.x+extent-Mathf.Sign(direction.x)*position.x)/Mathf.Abs(direction.x) : float.PositiveInfinity;
            float y = Mathf.Abs(direction.y)>0.001f ? (half.y+extent-Mathf.Sign(direction.y)*position.y)/Mathf.Abs(direction.y) : float.PositiveInfinity;
            return position+direction*(Mathf.Min(x,y)+20);
        }

        private void EnsureView()
        {
            if (!overlay)
            {
                overlay = new GameObject("Character Cut-in Presentation",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                if (manual) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay,gameObject.scene);
                overlay.hideFlags = manual ? HideFlags.HideAndDontSave : HideFlags.DontSave;
                root = (RectTransform)overlay.transform;
                canvas = overlay.GetComponent<Canvas>();
                var scaler = overlay.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                blur=Child("Optional battlefield blur",root).gameObject.AddComponent<RawImage>();
                Stretch(blur.rectTransform);blur.raycastTarget=false;blur.enabled=false;
                var background = Child("Atmosphere",root);
                Stretch(background);
                atmosphere = background.gameObject.AddComponent<CutInAtmosphere>();
                atmosphere.raycastTarget = true;
                textRoot = Child("Taunt",root);
                textRoot.pivot = Vector2.zero;
                textGroup = textRoot.gameObject.AddComponent<CanvasGroup>();
                textGroup.blocksRaycasts = false;
                container = Child("Ink wash",textRoot).gameObject.AddComponent<Image>();
                Stretch(container.rectTransform); container.raycastTarget=false;
                rule = Child("Gold rule",textRoot).gameObject.AddComponent<Image>();
                rule.raycastTarget=false;
                characterName = Child("Character name",textRoot).gameObject.AddComponent<TextMeshProUGUI>();
                quote = Child("Taunt text",textRoot).gameObject.AddComponent<TextMeshProUGUI>();
                quote.raycastTarget=characterName.raycastTarget=false;
                quote.richText=characterName.richText=false;
                var shadow=quote.gameObject.AddComponent<Shadow>(); shadow.effectDistance=new Vector2(1,-2);
                sound=overlay.AddComponent<AudioSource>();voice=overlay.AddComponent<AudioSource>();
                sound.playOnAwake=voice.playOnAwake=false;
                sound.spatialBlend=voice.spatialBlend=0;
                overlay.SetActive(false);
            }
            canvas.renderMode = manual ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = previewCamera;
            canvas.planeDistance=1;
            canvas.sortingOrder=defaults.sortingOrder;
            overlay.GetComponent<CanvasScaler>().referenceResolution=defaults.referenceResolution;
            // Canvas layout needs an active root before converting the original artwork's screen bounds.
            overlay.SetActive(true);
            Canvas.ForceUpdateCanvases();
        }

        private static RectTransform Child(string name,Transform parent)
        {
            var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rt.SetParent(parent,false);return rt;
        }
        private static void Stretch(RectTransform rt)
        { rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero; }

        private void ConfigureText(string name)
        {
            textRoot.anchorMin=textRoot.anchorMax=typography.anchor;
            textRoot.sizeDelta=typography.size;
            textRoot.anchoredPosition=typography.offset;
            container.enabled=typography.showContainer;
            container.sprite=typography.containerSprite;
            container.type=typography.containerSprite ? Image.Type.Sliced : Image.Type.Simple;
            container.color=typography.containerColor;
            rule.color=profile.primary;
            rule.rectTransform.anchorMin=rule.rectTransform.anchorMax=new Vector2(0,1);
            rule.rectTransform.pivot=new Vector2(0,1);
            rule.rectTransform.anchoredPosition=new Vector2(24,-19);
            rule.rectTransform.sizeDelta=new Vector2(50,2);
            characterName.text=typography.showName ? name ?? "" : "";
            quote.text=taunt?.text ?? "";
            quote.maxVisibleCharacters=int.MaxValue;
            foreach (var label in new[]{characterName,quote})
            {
                label.font=typography.font ? typography.font : TMP_Settings.defaultFontAsset;
                label.color=typography.color;
                label.alignment=typography.alignment;
                label.enableAutoSizing=true;
                label.fontSizeMin=12;
                Stretch(label.rectTransform);
            }
            characterName.fontSize=characterName.fontSizeMax=typography.nameSize;
            characterName.color=profile.primary;
            characterName.rectTransform.offsetMin=new Vector2(90,typography.size.y-44);
            characterName.rectTransform.offsetMax=new Vector2(-24,-12);
            quote.fontSize=quote.fontSizeMax=typography.fontSize;
            quote.rectTransform.offsetMin=new Vector2(24,16);
            quote.rectTransform.offsetMax=new Vector2(-24,typography.showName ? -54 : -35);
            // Own one material per font; avoid TMP outline setters creating a second private material.
            if (materialFont!=quote.font || !quoteMaterial)
            {
                ReleaseMaterial(ref quoteMaterial); ReleaseMaterial(ref nameMaterial);
                materialFont=quote.font;
                if (quote.font) quoteMaterial=new Material(quote.font.material);
                if (characterName.font) nameMaterial=new Material(characterName.font.material);
            }
            if(quoteMaterial)
            {
                if(quoteMaterial.HasProperty(ShaderUtilities.ID_OutlineColor)) quoteMaterial.SetColor(ShaderUtilities.ID_OutlineColor,typography.outlineColor);
                if(quoteMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth)) quoteMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth,typography.outlineThickness);
                quote.fontSharedMaterial=quoteMaterial;quote.UpdateMeshPadding();
            }
            if(nameMaterial) characterName.fontSharedMaterial=nameMaterial;
            quote.GetComponent<Shadow>().effectColor=new Color(0,0,0,typography.shadowIntensity);
            quote.ForceMeshUpdate();
        }

        private void Update()
        {
            if (manual || !IsPlaying || capturing) return;
            if (!artwork || !overlay || !artwork.gameObject.activeInHierarchy) { Restore();return; }
            if (allowSkip && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))) { Skip();return; }
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlaying) return;
            try { clock+=Mathf.Max(0,deltaTime)*speed;Sample(); }
            catch (Exception exception) { Debug.LogException(exception,this);Restore(); }
        }

        private void Sample()
        {
            float t=clock-delay;
            float exitAt=enterDuration+hold;
            float end=exitAt+exitDuration;
            float recover=Mathf.Max(effects.dimFadeOut,audioSettings.recovery)*speed;
            float readyAt=end-Mathf.Clamp(timing.exitOverlap,0,exitDuration)+Mathf.Max(0,timing.beforeMove);
            ticket.Ready=t>=readyAt;
            if(t>=Mathf.Max(end+recover,readyAt)) { Restore();return; }
            Phase=t<0 ? CutInPhase.Delay : t<enterDuration ? CutInPhase.Entrance : t<exitAt ? CutInPhase.Presentation : t<end ? CutInPhase.Exit : CutInPhase.Recovery;
            float u=Mathf.Clamp01(t/enterDuration), v=Mathf.Clamp01((t-exitAt)/exitDuration);
            float entry=motion.entranceCurve != null ? motion.entranceCurve.Evaluate(u) : u;
            entry+=Mathf.Sin(u*Mathf.PI)*motion.overshoot;
            float leave=motion.exitCurve != null ? motion.exitCurve.Evaluate(v) : v;
            Vector2 p=Vector2.LerpUnclamped(entrance,position,entry);
            float local=Mathf.Max(0,t-enterDuration);
            float idle=Mathf.Sin(local*Mathf.PI*2*motion.idleFrequency);
            if(t>=enterDuration) p=position+new Vector2(motion.idleAmplitude.x*Mathf.Sin(local*1.1f), (motion.idleAmplitude.y+motion.floating)*idle);
            if(t>=0 && t<enterDuration+0.25f) p+=Vector2.one*(Mathf.Sin(t*70)*motion.impactShake*Mathf.Exp(-Mathf.Abs(t-enterDuration)*20));
            if(!manual && t>=enterDuration && t<exitAt)
                p+=new Vector2(Input.mousePosition.x/Mathf.Max(1,Screen.width)-0.5f,Input.mousePosition.y/Mathf.Max(1,Screen.height)-0.5f)*motion.parallax;
            if(t>=exitAt) p=Vector2.LerpUnclamped(position,exit,leave);
            float scale=Mathf.LerpUnclamped(motion.initialScale,motion.presentationScale,entry);
            if(t>=enterDuration) scale=motion.presentationScale*(1+motion.breathing*idle);
            if(t>=exitAt) scale=Mathf.LerpUnclamped(motion.presentationScale,motion.finalScale,leave);
            artwork.rectTransform.anchoredPosition=p;
            artwork.rectTransform.localScale=restScale*scale;
            float alpha=t<0 || t>=end ? 0 : t<enterDuration ? Mathf.Lerp(motion.initialOpacity,motion.presentationOpacity,u) : Mathf.Lerp(motion.presentationOpacity,motion.finalOpacity,v);
            artwork.color=new Color(saved.color.r,saved.color.g,saved.color.b,alpha);
            float fade=Mathf.Max(0.001f,typography.fadeDuration);
            float textIn=Mathf.SmoothStep(0,1,local/fade),textOut=Mathf.SmoothStep(0,1,(t-exitAt)/fade);
            textGroup.alpha=textIn*(1-textOut);
            textRoot.anchoredPosition=typography.offset+typography.entranceOffset*(1-textIn)+typography.exitOffset*textOut;
            quote.maxVisibleCharacters=typography.typewriter ? Mathf.FloorToInt(local*typography.charactersPerSecond) : int.MaxValue;
            float visibility=Mathf.SmoothStep(0,1,t/Mathf.Max(0.001f,effects.dimFadeIn*speed));
            float recovery=Mathf.Clamp01((t-end)/Mathf.Max(0.001f,recover));
            visibility*=1-Mathf.SmoothStep(0,1,recovery);
            atmosphere.Sample(effects,profile.primary,profile.secondary,t,visibility,visibility,(1-u)+v,Mathf.Exp(-Mathf.Abs(t-enterDuration)*25));
            if(blur && blur.enabled) blur.color=new Color(1,1,1,visibility*(1-v));
            if(hasMusic && music) music.volume=musicVolume*(1-audioSettings.ducking*visibility);
            if(t>=0 && !voiceStarted)
            {
                voiceStarted=true;
                PlaySound(audioSettings.entranceSound,audioSettings.entranceVolume);
                PlayParticle(effects.entranceEffect);
                PlayParticle(effects.particlePrefab);
            }
            if(t>=enterDuration && taunt!=null && taunt.voice && !voice.clip)
            { voice.clip=taunt.voice;voice.volume=audioSettings.voiceVolume;voice.pitch=voicePitch;voice.Play(); }
            if(voice.clip) voice.volume=audioSettings.voiceVolume*(1-v);
            if(t>=exitAt && !exitStarted)
            {
                exitStarted=true;
                PlaySound(audioSettings.exitSound,audioSettings.exitVolume);
                PlayParticle(effects.exitEffect);
            }
        }

        private void PlaySound(AudioClip clip,float volume)
        {
            if(!clip) return;
            sound.pitch=1+(float)(random.NextDouble()*2-1)*audioSettings.pitchVariation;
            sound.PlayOneShot(clip,volume);
        }

        private void PlayParticle(ParticleSystem prefab)
        {
            if(!prefab || effects.particles<=0 || manual) return;
            if(!particles.TryGetValue(prefab,out var instance) || !instance)
            {
                instance=Instantiate(prefab,transform);
                particles[prefab]=instance;
                instance.useAutoRandomSeed=false;
                instance.randomSeed=(uint)random.Next(1,int.MaxValue);
                var main=instance.main;main.useUnscaledTime=true;
            }
            // Reapply from the prefab, so a pooled effect inherits the next character's intensity.
            var emission=instance.emission;
            emission.rateOverTime=prefab.emission.rateOverTime;
            emission.rateOverTimeMultiplier*=effects.particles;
            emission.rateOverDistance=prefab.emission.rateOverDistance;
            emission.rateOverDistanceMultiplier*=effects.particles;
            var camera=Camera.main;
            if(camera) instance.transform.position=camera.ViewportToWorldPoint(new Vector3(0.8f,0.3f,Mathf.Max(camera.nearClipPlane+1,5)));
            instance.transform.localScale=Vector3.one*effects.particleScale;
            instance.gameObject.SetActive(true);instance.Play(true);
        }

        public void Skip() => Restore();
        public void Cancel(CutInTicket ownedTicket) { if(ownedTicket!=null && ownedTicket==ticket) Restore(); }

        private void Restore()
        {
            if(ticket!=null) { ticket.Ready=true;ticket.Complete=true; }
            Phase=CutInPhase.Complete;
            capturing=false;
            if(active==this) { active=null;releasedFrame=Time.frameCount; }
            if(hasSnapshot && artwork)
            {
                var rt=artwork.rectTransform;
                rt.SetParent(saved.parent,false);rt.SetSiblingIndex(saved.sibling);
                rt.anchorMin=saved.min;rt.anchorMax=saved.max;rt.pivot=saved.pivot;rt.sizeDelta=saved.size;
                rt.anchoredPosition3D=saved.anchored;rt.localScale=saved.scale;rt.localRotation=saved.rotation;
                artwork.sprite=saved.sprite;artwork.overrideSprite=saved.overrideSprite;artwork.color=saved.color;
                artwork.preserveAspect=saved.aspect;artwork.raycastTarget=saved.raycast;artwork.maskable=saved.maskable;artwork.type=saved.type;
                artwork.enabled=false; // Idle is intentionally hidden, even if the prototype was visible in edit mode.
            }
            hasSnapshot=false;
            if(events) events.sendNavigationEvents=navigation;
            events=null;
            if(hasMusic && music) music.volume=musicVolume;
            hasMusic=false;
            if(voice) { voice.Stop();voice.clip=null; }
            if(sound) sound.Stop();
            foreach(var pair in particles) if(pair.Value) { pair.Value.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);pair.Value.gameObject.SetActive(false); }
            if(overlay) overlay.SetActive(false);
            if(blur) blur.enabled=false;
        }

        private IEnumerator CaptureBackground(CutInTicket owned)
        {
            var shader=Shader.Find("UI/CharacterCutInBlur");
            if(!shader) yield break;
            capturing=true;
            overlay.SetActive(false);
            yield return new WaitForEndOfFrame();
            if(!this || owned!=ticket || owned.Complete) yield break;
            try
            {
                if(!blurTexture || blurTexture.width!=Screen.width || blurTexture.height!=Screen.height)
                {
                    if(blurTexture) { blurTexture.Release();Destroy(blurTexture); }
                    blurTexture=new RenderTexture(Mathf.Max(1,Screen.width),Mathf.Max(1,Screen.height),0) { name="Cut-in battlefield snapshot" };
                    blurTexture.Create();
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(blurTexture);
                if(!blurMaterial) blurMaterial=new Material(shader);
                blurMaterial.SetFloat("_Radius",effects.blurIntensity);
                blur.texture=blurTexture;blur.material=blurMaterial;blur.enabled=true;
                // Screenshot render textures use the graphics API's native vertical origin.
                blur.uvRect=SystemInfo.graphicsUVStartsAtTop ? new Rect(0,1,1,-1) : new Rect(0,0,1,1);
            }
            catch(Exception exception) { Debug.LogWarning("Cut-in blur unavailable: "+exception.Message,this); }
            finally { capturing=false;if(overlay && !owned.Complete) overlay.SetActive(true); }
        }

        public void ConfigurePreview(Camera camera,Vector2 resolution)
        { manual=true;previewCamera=camera;previewResolution=resolution; }
        public void SeekPreview(CutInPhase phase)
        {
            if(!manual || !IsPlaying) return;
            clock=delay+(phase==CutInPhase.Entrance ? enterDuration*0.5f : phase==CutInPhase.Presentation ? enterDuration+hold*0.5f : phase==CutInPhase.Exit ? enterDuration+hold+exitDuration*0.5f : 0);
            Sample();
        }
        private void OnDisable() => Restore();
        private void OnDestroy()
        {
            Restore();
            foreach(var pair in particles)
                if(pair.Value) { if(Application.isPlaying) Destroy(pair.Value.gameObject);else DestroyImmediate(pair.Value.gameObject); }
            particles.Clear();
            ReleaseMaterial(ref quoteMaterial);ReleaseMaterial(ref nameMaterial);
            ReleaseMaterial(ref blurMaterial);
            if(blurTexture) { blurTexture.Release();if(Application.isPlaying) Destroy(blurTexture);else DestroyImmediate(blurTexture); }
            if(overlay) { if(Application.isPlaying) Destroy(overlay);else DestroyImmediate(overlay); }
        }
        private static void ReleaseMaterial(ref Material value)
        { if(value) { if(Application.isPlaying) Destroy(value);else DestroyImmediate(value); } value=null; }
    }
}
