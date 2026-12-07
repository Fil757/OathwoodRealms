using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TCG
{
    // Shared field-focused introduction and atmosphere. Owns only the state it changes.
    [DefaultExecutionOrder(100)]
    public sealed class FigureCinematicStage : MonoBehaviour
    {
        private FigureIntroSettings settings;
        private Display_Figure figure;
        private Transform frame;
        private Camera view;
        private FigureCinematicFrame overlay;
        private Light keyLight;
        private SoundProfileRunner voice;
        private static FigureCinematicStage cameraOwner;
        private Quaternion restRotation;
        private float restFov, restOrtho, size, duration, speed, pressure, impulse, visibility = 1;
        private float releaseFrom = 1;
        private double began, releasedAt = -1;
        private bool driven, restored;
        private Vector3 center, modelCenter;
        private Color accent;
        public float Elapsed => (float)(Time.unscaledTimeAsDouble-began)*speed;
        public bool Ready => restored || Elapsed >= settings.MoveStartTime(duration);
        public bool Complete => restored;

        internal static FigureCinematicStage Begin(SpecialMoveRunner runner, FigureIntroSettings settings, float speed)
        {
            var source = runner.ResolveSourceCaster();
            var figure = source ? source.GetComponent<Display_Figure>() : null;
            if (!figure || !figure.MeshAnchor || !figure.SpawnedModel) return null;
            var canvas = figure.GetComponentInParent<Canvas>();
            if (!canvas) return null;
            var stage = runner.gameObject.AddComponent<FigureCinematicStage>();
            try { stage.Initialize(runner, settings, figure, canvas.rootCanvas, speed); }
            catch { stage.Restore(); Destroy(stage); throw; }
            return stage;
        }

        private void Initialize(SpecialMoveRunner runner, FigureIntroSettings config, Display_Figure actor, Canvas canvas, float playbackSpeed)
        {
            settings = config;
            figure = actor;
            frame = canvas.transform;
            speed = Mathf.Clamp(playbackSpeed, 0.25f, 4);
            duration = Mathf.Max(0.05f, settings.introDuration);
            center = EssenceHeistMotion.Center(actor, frame, out size);
            modelCenter = actor.MeshAnchor.InverseTransformPoint(frame.TransformPoint(center));
            view = canvas.worldCamera ? canvas.worldCamera : Camera.main;
            var heist = runner.MoveToPlay.essenceHeist;
            accent = heist ? heist.energy : settings.theme ? settings.theme.primary : new Color(0.73f,0.64f,0.31f);
            overlay = FigureCinematicFrame.Create(runner.MoveToPlay.SPECIALMOVE_TITLE, settings.showMoveTitle);
            if (view && !cameraOwner && settings.cameraEffect != MoveCameraEffect.None)
            {
                cameraOwner = this;
                restFov = view.fieldOfView;
                restOrtho = view.orthographicSize;
                restRotation = view.transform.localRotation;
            }
            if (settings.focusLight > 0)
            {
                var lamp = new GameObject("Special — local key light");
                lamp.transform.SetParent(transform, false);
                keyLight = lamp.AddComponent<Light>();
                keyLight.type = LightType.Point;
                keyLight.shadows = LightShadows.None;
                keyLight.color = Color.Lerp(accent, new Color(1,0.88f,0.59f),0.65f);
                keyLight.range = size*frame.lossyScale.magnitude*1.6f;
                keyLight.intensity = 0;
                if(view) keyLight.cullingMask = view.cullingMask;
            }
            began = Time.unscaledTimeAsDouble;
            if(settings.FlyInProfile && SoundProfileController.current)
                voice = SoundProfileController.current.PlaySound(settings.FlyInProfile, transform, false);
        }

        // An individual move takes over the same envelope; no camera/overlay reset at the seam.
        internal void Drive(float tension, float kick, float fade)
        {
            driven = true;
            pressure = Mathf.Clamp01(tension);
            impulse = Mathf.Clamp01(kick);
            visibility = Mathf.Clamp01(fade);
        }

        public void Finish()
        {
            if(restored || releasedAt >= 0) return;
            if(driven && visibility < 0.005f) { Restore(); return; }
            releaseFrom = visibility;
            releasedAt = System.Math.Max(Time.unscaledTimeAsDouble, began+duration/speed);
        }

        private void LateUpdate()
        {
            if(restored) return;
            if(!figure || !figure.MeshAnchor) { Restore(); return; }
            float t = Elapsed;
            float entrance = Smooth(t / duration);
            float fade = visibility;
            if(releasedAt >= 0)
            {
                // DuringIntro keeps its full entrance even when a short rule sequence is already done.
                float after = Mathf.Max(0, (float)(Time.unscaledTimeAsDouble-releasedAt));
                fade = releaseFrom*(1-Smooth(after/Mathf.Max(0.05f,settings.outroDuration)));
                if(fade < 0.001f) { Restore(); return; }
            }
            Vector3 world = figure.MeshAnchor.TransformPoint(modelCenter);
            Vector3 viewport = view ? view.WorldToViewportPoint(world) : new Vector3(0.5f,0.5f,1);
            Vector2 focus = new Vector2(Mathf.Clamp(viewport.x,0.12f,0.88f),Mathf.Clamp(viewport.y,0.18f,0.82f));
            float strength = entrance*fade;
            if(overlay) overlay.Sample(t,focus,accent,strength,pressure,impulse,settings.edgeShade,settings.edgeColorStrength,duration);
            if(keyLight)
            {
                keyLight.transform.position = world + (view ? (view.transform.position-world).normalized : -frame.forward)*size*0.65f;
                keyLight.intensity = settings.focusLight*strength*(0.6f+pressure*0.4f+impulse*0.8f);
            }
            if(view && cameraOwner == this)
            {
                float push = settings.cameraPush*strength*(1+pressure*0.6f);
                view.fieldOfView = restFov*(1-push);
                view.orthographicSize = restOrtho*(1-push);
                float drift = Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/duration))*strength;
                float shake = impulse*Mathf.Sin(t*85)*0.22f;
                view.transform.localRotation = restRotation*Quaternion.Euler(
                    (0.5f-focus.y)*1.25f*strength+shake,
                    (focus.x-0.5f)*1.25f*strength+shake*0.3f,
                    (focus.x<0.5f?-0.6f:0.6f)*drift);
            }
        }

        private static float Smooth(float u) { u=Mathf.Clamp01(u); return u*u*u*(u*(u*6-15)+10); }
        public void Restore()
        {
            if(restored) return;
            restored = true;
            if(cameraOwner == this)
            {
                if(view) { view.fieldOfView=restFov;view.orthographicSize=restOrtho;view.transform.localRotation=restRotation; }
                cameraOwner = null;
            }
            if(overlay) { overlay.gameObject.SetActive(false);Destroy(overlay.gameObject); }
            if(keyLight) { keyLight.enabled=false;Destroy(keyLight.gameObject); }
            if(voice) voice.StopAndDestroy();
        }
        private void OnDisable() => Restore();
        private void OnDestroy() => Restore();
    }
}
