using System.Collections.Generic;
using UnityEngine;

namespace TCG
{
    // Owns presentation state only. The runner commits the unmodified rule payload at ImpactAt.
    public sealed class EssenceHeistMotion : MonoBehaviour
    {
        private EssenceHeistProfile profile;
        private Display_Figure caster;
        private Transform body, space;
        private Vector3 restPosition, restScale, home, forward, across;
        private Quaternion restRotation;
        private float size, hand;
        private double start;
        private EssenceHeistInk ink;
        private FigureCinematicStage cinematicStage;
        private Camera camera;
        private float fov, ortho;
        private Quaternion cameraRotation;
        private static EssenceHeistMotion cameraOwner;
        private readonly List<(Transform part, Vector3 position, Quaternion rotation)> accents = new();
        private bool restored, hitSound;
        private readonly List<(AudioSource source, float volume)> audio = new();
        private readonly List<SoundProfileRunner> sounds = new();
        public float Elapsed => (float)(Time.unscaledTimeAsDouble - start);
        public bool ReachedImpact => !profile || Elapsed >= profile.ImpactAt;
        public bool Complete => restored || !caster || !body || !profile || Elapsed >= profile.Duration;

        internal static EssenceHeistMotion Begin(SpecialMoveRunner runner, EssenceHeistProfile profile)
        {
            var source = runner.ResolveSourceCaster();
            var figure = source ? source.GetComponent<Display_Figure>() : null;
            if (!figure || !figure.MeshAnchor || !figure.SpawnedModel ||
                (!string.IsNullOrEmpty(profile.figureId) && figure.FIGURE_ID != profile.figureId)) return null;
            var canvas = figure.GetComponentInParent<Canvas>();
            if (!canvas) return null;
            var motion = runner.gameObject.AddComponent<EssenceHeistMotion>();
            try { motion.Initialize(figure, runner, canvas.rootCanvas, profile); }
            catch
            {
                motion.Restore();
                Destroy(motion);
                throw;
            }
            return motion;
        }

        private void Initialize(Display_Figure figure, SpecialMoveRunner runner, Canvas canvas, EssenceHeistProfile settings)
        {
            profile = settings;
            cinematicStage = runner.FieldIntroduction;
            caster = figure;
            body = figure.MeshAnchor;
            space = canvas.transform;
            restPosition = body.localPosition;
            restRotation = body.localRotation;
            restScale = body.localScale;
            home = Center(figure, space, out size);
            size = Mathf.Clamp(size, 15f, 300f);
            hand = runner.sourceOwner == SpecialMoveController.ActiveSide.P1 ? 1f : -1f;
            var board = ModularMoveBoard.Capture(runner);
            var ends = new List<Vector3>();
            foreach (var target in board.enemies)
            {
                var display = target.anchor.figure ? target.anchor.figure.GetComponent<Display_Figure>() : null;
                if (display && display.FIGURE_HEALTH > 0) ends.Add(Center(display, space, out _));
            }
            Vector3 goal = home + Vector3.up * hand * size * 3f;
            if (ends.Count > 0)
            {
                goal = Vector3.zero;
                foreach (var end in ends) goal += end;
                goal /= ends.Count;
            }
            forward = goal - home;
            forward.z = 0;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.up * hand;
            across = new Vector3(forward.y, -forward.x, 0);
            // Existing shield and ears provide secondary motion without changing artwork or rigging.
            foreach (var part in figure.SpawnedModel.GetComponentsInChildren<Transform>())
                if (part.name == "Shield_Front" || part.name == "Shield_Back" || part.name == "ClubSymbol")
                    accents.Add((part, part.localPosition, part.localRotation));
            ink = EssenceHeistInk.Create(canvas, settings, home, forward, size, ends.ToArray(), hand);
            camera = canvas.worldCamera ? canvas.worldCamera : Camera.main;
            if (!cinematicStage && camera && !cameraOwner && (settings.cameraPush > 0 || settings.cameraShake > 0))
            {
                cameraOwner = this;
                fov = camera.fieldOfView;
                ortho = camera.orthographicSize;
                cameraRotation = camera.transform.localRotation;
            }
            start = Time.unscaledTimeAsDouble;
            PlaySound(profile.gatherSound);
        }

        public static Vector3 Center(Display_Figure figure, Transform frame, out float diameter)
        {
            bool found = false;
            Bounds bounds = default;
            if (figure.SpawnedModel)
                foreach (var renderer in figure.SpawnedModel.GetComponentsInChildren<Renderer>())
                {
                    if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer) || !renderer.enabled) continue;
                    var b = renderer.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = frame.InverseTransformPoint(b.center + Vector3.Scale(b.extents,
                            new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                        if (!found) { bounds = new Bounds(p, Vector3.zero); found = true; }
                        else bounds.Encapsulate(p);
                    }
                }
            diameter = found ? Mathf.Max(bounds.size.x, bounds.size.y) : 80;
            return found ? bounds.center : frame.InverseTransformPoint(figure.MeshAnchor.position);
        }

        private void LateUpdate()
        {
            if (Complete) { if(cinematicStage) cinematicStage.Drive(0,0,0); Restore(); return; }
            float t = Elapsed;
            float pull, lift, lean, squeeze;
            if (t < profile.CastAt)
            {
                float u = Smooth(t / profile.CastAt);
                pull = -0.5f*u; lift = 0.03f*u; lean = -0.7f*u; squeeze = -u;
            }
            else if (t < profile.SiphonAt)
            {
                float u = Smooth((t-profile.CastAt)/(profile.SiphonAt-profile.CastAt));
                pull = Mathf.Lerp(-0.5f, 0.55f, u); lift = 0.03f + Mathf.Sin(u*Mathf.PI)*0.12f;
                lean = Mathf.Lerp(-0.7f, 0.95f, u); squeeze = Mathf.Lerp(-1, 0.6f, u);
            }
            else if (t < profile.WeaveAt)
            {
                float phase = (t-profile.SiphonAt)/(profile.WeaveAt-profile.SiphonAt);
                float u = Smooth(phase), tug = Mathf.Sin(phase*Mathf.PI*6)*Mathf.Sin(phase*Mathf.PI);
                pull = Mathf.Lerp(0.55f, -0.23f, u)-tug*0.25f; lift = Mathf.Sin(u*Mathf.PI)*0.08f;
                lean = Mathf.Lerp(0.95f, -0.35f, u)-tug*0.32f; squeeze = Mathf.Lerp(0.6f, -0.6f, u)+tug*0.3f;
            }
            else if (t < profile.CompressAt)
            {
                float u = (t-profile.WeaveAt)/(profile.CompressAt-profile.WeaveAt);
                float coil = Mathf.Sin(u*Mathf.PI);
                pull = -0.23f-coil*0.38f; lift = coil*0.15f;
                lean = -0.35f-coil*0.52f; squeeze = -0.6f-coil*0.25f;
            }
            else if (t < profile.ImpactAt)
            {
                float u = Smooth((t-profile.CompressAt)/(profile.ImpactAt-profile.CompressAt));
                pull = Mathf.Lerp(-0.23f, 0.78f, u); lift = 0.1f*u; lean = Mathf.Lerp(-0.35f, 1, u); squeeze = Mathf.Lerp(-0.6f, 1, u);
            }
            else
            {
                float u = Mathf.Clamp01((t-profile.ReleaseAt)/Mathf.Min(0.65f, profile.recovery));
                float spring = (1-Smooth(u))*Mathf.Cos(u*Mathf.PI*2.2f);
                pull = 0.78f*spring; lift = 0.1f*(1-Smooth(u)); lean = spring; squeeze = spring;
            }
            Vector3 offset = (forward*pull + across*Mathf.Sin(t/profile.Duration*Mathf.PI*2)*0.11f)*size*profile.motion;
            offset += Vector3.back*(lift*size);
            body.localPosition = restPosition + body.parent.InverseTransformVector(space.TransformVector(offset));
            Vector3 axis = body.parent.InverseTransformDirection(space.TransformDirection(across));
            body.localRotation = Quaternion.AngleAxis(lean*profile.lean, axis)*restRotation;
            body.localScale = Vector3.Scale(restScale, new Vector3(1-squeeze*profile.squash*0.4f,1+squeeze*profile.squash,1));
            foreach (var accent in accents)
                if (accent.part) accent.part.localRotation = accent.rotation*Quaternion.Euler(0, 0, -lean*7);
            if (ink) ink.Sample(t, home + offset);
            if(cinematicStage)
            {
                float drain = Mathf.Clamp01((t-profile.SiphonAt)/(profile.WeaveAt-profile.SiphonAt));
                float tug = t>=profile.SiphonAt && t<profile.WeaveAt ? Mathf.Pow(Mathf.Max(0,Mathf.Sin(drain*Mathf.PI*6)),4)*0.18f : 0;
                float age = t-profile.ImpactAt;
                float kick = age>=0 ? Mathf.Exp(-age*15) : tug;
                if(age>=0.25f) kick+=0.24f*Mathf.Exp(-(age-0.25f)*16);
                if(age>=0.49f) kick+=0.12f*Mathf.Exp(-(age-0.49f)*14);
                cinematicStage.Drive(Smooth(t/profile.ImpactAt),kick,1-Smooth((t-profile.ReleaseAt)/profile.recovery));
            }
            if (!hitSound && ReachedImpact) { hitSound = true; PlaySound(profile.impactSound); }
            float audioFade = 1-Smooth((t-(profile.Duration-0.18f))/0.18f);
            foreach (var layer in audio)
                if (layer.source) layer.source.volume = layer.volume*audioFade;
            if (camera && cameraOwner == this)
            {
                float push = t < profile.ImpactAt ? Smooth(t/profile.ImpactAt) : 1-Smooth((t-profile.ImpactAt)/(profile.Duration-profile.ImpactAt));
                camera.fieldOfView = fov*(1-profile.cameraPush*push);
                camera.orthographicSize = ortho*(1-profile.cameraPush*push);
                float age = t-profile.ImpactAt;
                float shake = age >= 0 ? Mathf.Exp(-age*18)*Mathf.Sin(age*90)*profile.cameraShake*100 : 0;
                camera.transform.localRotation = cameraRotation*Quaternion.Euler(shake, shake*0.36f, shake*0.24f);
            }
        }

        private static float Smooth(float u) { u = Mathf.Clamp01(u); return u*u*u*(u*(u*6-15)+10); }
        internal void ShowImpact(Display_Figure defender, bool defending, int damage, int remainingHP)
        {
            // Reuse the damage system's explicit presentation callback; rule resolution remains unchanged.
            if (defender && defender.SpawnedModel && remainingHP > 0)
                FigureDuelRecoil.Play(defender.SpawnedModel, space.TransformDirection(across), damage > 0 ? 13f : 4f);
        }
        private void PlaySound(SoundProfile sound)
        {
            if (!sound || !SoundProfileController.current) return;
            var runner = SoundProfileController.current.PlaySound(sound, transform, false);
            if (!runner) return;
            sounds.Add(runner);
            foreach (var source in runner.GetComponents<AudioSource>()) audio.Add((source, source.volume));
        }
        public void Restore()
        {
            if (restored) return;
            restored = true;
            if (body) { body.SetLocalPositionAndRotation(restPosition, restRotation); body.localScale = restScale; }
            foreach (var accent in accents)
                if (accent.part) { accent.part.localPosition = accent.position; accent.part.localRotation = accent.rotation; }
            if (cameraOwner == this)
            {
                if (camera) { camera.fieldOfView = fov; camera.orthographicSize = ortho; camera.transform.localRotation = cameraRotation; }
                cameraOwner = null;
            }
            if (ink) { ink.gameObject.SetActive(false); Destroy(ink.gameObject); }
            foreach (var sound in sounds) if (sound) sound.StopAndDestroy();
        }
        private void OnDisable() => Restore();
        private void OnDestroy() => Restore();
    }
}
