using System;
using UnityEngine;

namespace TCG
{
    // One visual timeline per accepted attack. The controller still owns the rules callback.
    public sealed class FigureDuelMotion : MonoBehaviour
    {
        internal enum Impact { Cut, Guard, GuardedCut, Finisher }

        private Transform space, body, targetBody;
        private Display_Figure source, target;
        private AttackController controller;
        private FigureDuelSettings settings;
        private FigureDuelStroke stroke;
        private SoundProfile guardSound;
        private Action onContact;
        private Action<bool> onFinished;
        private Vector3 restPosition, bodyCenter, targetCenter, home, direction, across;
        private Vector3 drawn, control, arrival, contact, followThrough;
        private Quaternion restRotation, facing, drawnTilt, contactTilt;
        private VisualAnchor groundGroup, stats, healthLoad;
        private float windup, travel, hold, reboundTime, returnTime, hand, reach, enemyReach, front, markSize;
        private double started, contactedAt;
        private bool contacted, ownsPose, finished, running;
        private Impact outcome;
        private float impactGain;

        internal bool Running => running;
        internal Display_Figure Source => source;

        // Absolute offsets in the field slot's frame also work for a HUD nested inside the moving Model.
        private readonly struct VisualAnchor
        {
            private readonly Transform part;
            private readonly Vector3 localRest, slotRest;

            public VisualAnchor(Transform part, Transform slot)
            {
                this.part = part;
                localRest = part ? part.localPosition : Vector3.zero;
                slotRest = part ? slot.InverseTransformPoint(part.position) : Vector3.zero;
            }

            public void Move(Transform slot, Vector3 offset)
            {
                if (part) part.position = slot.TransformPoint(slotRest + offset);
            }

            public void Restore()
            {
                if (part) part.localPosition = localRest;
            }
        }

        internal void Begin(Display_Figure attacker, Display_Figure defender, AttackController owner,
            FigureDuelSettings profile, SoundProfile blockSound, float swingSide, float size,
            Action hit, Action<bool> finish)
        {
            // If overlap is enabled, the most recent attack takes the pose. Accepted hits keep their clocks.
            foreach (var prior in GetComponents<FigureDuelMotion>())
                if (prior != this && prior.running) prior.ReleasePose();

            controller = owner;
            settings = profile;
            source = attacker;
            target = defender;
            guardSound = blockSound;
            onContact = hit;
            var movement = settings.movement;
            float speed = Mathf.Clamp(movement.durationMultiplier, 0.5f, 2f);
            windup = Mathf.Max(0.02f, movement.anticipationDuration) * speed;
            travel = Mathf.Max(0.04f, movement.attackDuration) * Mathf.Clamp(settings.timing.impactTiming, 0.5f, 1f) * speed;
            hold = (settings.hitReaction.enableHitStop ? Mathf.Clamp(settings.hitReaction.hitStopDuration, 0f, 0.09f) : 0f)
                + Mathf.Clamp(settings.timing.recoveryDelay, 0f, 0.1f);
            reboundTime = Mathf.Max(0.01f, movement.reboundDuration) * speed;
            returnTime = Mathf.Max(0.02f, movement.returnDuration) * speed;
            space = attacker.transform;
            body = attacker.MeshAnchor;
            targetBody = defender.MeshAnchor;
            restPosition = body.localPosition;
            restRotation = body.localRotation;
            var layout = attacker.GetComponent<StatDisplayHandler>();
            var statObject = layout ? layout.stats?.target : null;
            var healthObject = layout ? layout.healthLoad?.target : null;
            groundGroup = new VisualAnchor(space.Find("Model"), space);
            stats = new VisualAnchor(statObject ? statObject.transform : space.Find("Stats"), space);
            healthLoad = new VisualAnchor(healthObject ? healthObject.transform : space.Find("Model/Health_Load"), space);
            hand = swingSide;
            markSize = Mathf.Max(0f, size) * 0.45f;
            impactGain = Mathf.Clamp(settings.timing.impactMultiplier, 0.5f, 1.5f);

            Bounds self = Silhouette(attacker);
            Bounds enemy = Silhouette(defender);
            home = self.center;
            bodyCenter = body.InverseTransformPoint(space.TransformPoint(home));
            targetCenter = targetBody.InverseTransformPoint(space.TransformPoint(enemy.center));
            Vector3 gap = enemy.center - home;
            gap.z = 0f;
            float distance = gap.magnitude;
            direction = distance > 0.01f ? gap / distance : Vector3.up;
            across = new Vector3(direction.y, -direction.x, 0f);
            reach = SilhouetteReach(self, distance);
            enemyReach = SilhouetteReach(enemy, distance);
            front = Mathf.Clamp(Mathf.Max(self.extents.z, enemy.extents.z), 10f, 90f) + 4f;

            float pullback = Mathf.Min(Mathf.Max(0f, movement.anticipationDistance), distance * 0.6f);
            drawn = home - direction * pullback + across * (hand * movement.lateralSwing * 0.50f)
                + Vector3.back * (movement.arcHeight * 0.30f);
            float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + owner.faceZ_OffsetDeg;
            facing = Quaternion.AngleAxis(heading, Vector3.forward);
            drawnTilt = MakeTilt(movement.anticipationTilt);
            contactTilt = MakeTilt(movement.contactTilt);
            TrackContact();
            stroke = markSize > 0f ? owner.AcquireDuelStroke(attacker) : null;

            outcome = Impact.Cut;
            ownsPose = running = true;
            contacted = finished = false;
            onFinished = finish;
            started = Time.unscaledTimeAsDouble;
            enabled = true;
            PlayCue(false, false);
        }

        private Quaternion MakeTilt(Vector3 tilt)
        {
            Quaternion turn = facing * Quaternion.Euler(0f, tilt.y * hand, tilt.z * hand) * Quaternion.Inverse(facing);
            return turn * facing * Quaternion.Euler(tilt.x, 0f, 0f);
        }

        // Bounds in board-aligned coordinates. The art can have an offset pivot, several meshes or a rig.
        private Bounds Silhouette(Display_Figure figure)
        {
            Bounds result = default;
            bool found = false;
            foreach (var part in figure.SpawnedModel.GetComponentsInChildren<Renderer>())
            {
                if (!part.enabled || (!(part is MeshRenderer) && !(part is SkinnedMeshRenderer))) continue;
                Matrix4x4 m = space.worldToLocalMatrix * part.localToWorldMatrix;
                var b = part.localBounds;
                Vector3 e = Abs(m.MultiplyVector(Vector3.right*b.extents.x))
                          + Abs(m.MultiplyVector(Vector3.up*b.extents.y))
                          + Abs(m.MultiplyVector(Vector3.forward*b.extents.z));
                var bounds = new Bounds(m.MultiplyPoint3x4(b.center), e*2f);
                if (found) result.Encapsulate(bounds);
                else { result = bounds; found = true; }
            }
            return found ? result : new Bounds(space.InverseTransformPoint(figure.MeshAnchor.position), Vector3.one*30f);
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private float SilhouetteReach(Bounds b, float distance) =>
            Mathf.Min(Vector3.Dot(Abs(direction), b.extents)*0.82f, distance*0.32f);

        private void TrackContact()
        {
            Vector3 goal = space.InverseTransformPoint(targetBody.TransformPoint(targetCenter));
            contact = goal - direction * enemyReach;
            Vector3 toEdge = contact - direction * reach - home;
            float distance = new Vector2(toEdge.x, toEdge.y).magnitude;
            float reachFraction = distance > 0.001f ? Mathf.Clamp01(settings.movement.attackDistance / distance) : 1f;
            arrival = home + toEdge * reachFraction;
            followThrough = !controller.duelStopAtTarget && distance > 0.001f
                ? direction * Mathf.Max(0f, settings.movement.attackDistance - distance) : Vector3.zero;
            control = Vector3.Lerp(drawn, arrival, 0.52f)
                + across * (hand * settings.movement.lateralSwing) + Vector3.back * settings.movement.arcHeight;
        }

        private void Update()
        {
            if (!running) return;
            if (!body || !body.gameObject.activeInHierarchy)
            {
                enabled = false;
                return;
            }

            double now = Time.unscaledTimeAsDouble;
            float elapsed = (float)(now - started);
            if (!contacted && (!target || !target.isActiveAndEnabled || target.FIGURE_HEALTH <= 0))
            {
                Finish();
                return;
            }

            if (elapsed < windup)
            {
                float u = Mathf.Clamp01(elapsed / windup);
                float eased = 1f - (1f - u) * (1f - u);
                Pose(Vector3.Lerp(home, drawn, eased), Quaternion.Slerp(Quaternion.identity, drawnTilt, eased));
                return;
            }

            if (!contacted)
            {
                if (targetBody) TrackContact();
                float u = Mathf.Clamp01((elapsed - windup) / travel);
                float s = Evaluate(settings.movement.attackEase, u);
                Pose(Bezier(drawn, control, arrival, s), Quaternion.Slerp(drawnTilt, contactTilt, s));
                if (stroke)
                {
                    Vector3 tip = direction * reach + Vector3.back * front;
                    stroke.Trace(space.TransformPoint(drawn + tip), space.TransformPoint(control + tip),
                        space.TransformPoint(contact + Vector3.back * front), s);
                }
                if (u < 1f) return;
                contacted = true;
                contactedAt = now;
                onContact();
                if (stroke) { stroke.Discard(); stroke = null; }
                return;
            }

            float sinceImpact = (float)(now - contactedAt);
            if (sinceImpact < hold) return;
            float recovery = sinceImpact - hold;
            if (recovery >= reboundTime + returnTime)
            {
                Finish();
                return;
            }

            bool guarded = outcome == Impact.Guard || outcome == Impact.GuardedCut;
            float retreat = Mathf.Min(settings.movement.reboundDistance * (guarded ? 1.2f : 1f),
                Vector3.Distance(arrival, home) * 0.5f);
            Vector3 rebound = arrival - direction * retreat - across * (hand * retreat * 0.38f)
                + Vector3.back * (retreat * 0.26f);
            Quaternion reboundTilt = Quaternion.AngleAxis(hand * (guarded ? 15f : 9f), Vector3.forward) *
                Quaternion.Slerp(contactTilt, Quaternion.identity, 0.30f);
            if (recovery < reboundTime)
            {
                float r = recovery / reboundTime;
                r = 1f - (1f - r) * (1f - r);
                Vector3 overshoot = outcome == Impact.Guard ? Vector3.zero
                    : followThrough * (Mathf.Sin(r * Mathf.PI) * 0.55f);
                Pose(Vector3.Lerp(arrival, rebound, r) + overshoot, Quaternion.Slerp(contactTilt, reboundTilt, r));
                return;
            }
            float t = Evaluate(settings.movement.returnEase, (recovery - reboundTime) / returnTime);
            float returnSwing = Mathf.Min(Mathf.Max(0f, controller.duelArcWidth), retreat * 0.75f);
            Vector3 returnBend = Vector3.Lerp(rebound, home, 0.45f) - across * (hand * returnSwing);
            Pose(Bezier(rebound, returnBend, home, t), Quaternion.Slerp(reboundTilt, Quaternion.identity, t));
        }

        private static float Evaluate(AnimationCurve curve, float time)
        {
            float t = Mathf.Clamp01(time);
            return curve == null || t == 0f || t == 1f ? t : Mathf.Clamp01(curve.Evaluate(t));
        }

        private void Pose(Vector3 centre, Quaternion boardTilt)
        {
            if (!ownsPose || !body) return;
            Vector3 offset = centre - home;
            groundGroup.Move(space, new Vector3(offset.x, offset.y, 0f));
            stats.Move(space, offset);
            healthLoad.Move(space, offset);
            body.rotation = space.rotation * boardTilt * Quaternion.Inverse(space.rotation) * body.parent.rotation * restRotation;
            // Rotating around a mesh pivot can move its silhouette. Put the measured centre on the curve.
            body.position += space.TransformPoint(centre) - body.TransformPoint(bodyCenter);
        }

        internal static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) =>
            Vector3.Lerp(Vector3.Lerp(a,b,t),Vector3.Lerp(b,c,t),t);

        private static Impact ClassifyImpact(bool defending, int damage, int remainingHP)
        {
            if (remainingHP <= 0) return Impact.Finisher;
            if (!defending) return Impact.Cut;
            return damage == 0 ? Impact.Guard : Impact.GuardedCut;
        }

        internal void ShowImpact(Display_Figure defender, bool defending, int damage, int remainingHP)
            => ShowImpact(defender, defending, damage, remainingHP, false);

        internal void ShowGuardTokenImpact(Display_Figure defender)
            => ShowImpact(defender, true, 0, defender.FIGURE_HEALTH, true);

        private void ShowImpact(Display_Figure defender, bool defending, int damage, int remainingHP, bool intercepted)
        {
            outcome = ClassifyImpact(defending, damage, remainingHP);
            bool blocked = outcome == Impact.Guard;
            float gain = impactGain * (blocked ? 0.60f : defending ? 0.82f : 1f);
            Vector3 point = space.TransformPoint(contact);
            Vector3 attackVector = space.TransformVector(direction);
            Vector3 sideVector = space.TransformVector(across);
            if (stroke)
            {
                stroke.Land(outcome, space.TransformPoint(contact + Vector3.back * front),
                    attackVector * markSize, sideVector * (hand < 0f ? -markSize : markSize),
                    settings.visualEffects, gain, settings.timing.vfxDelay);
                stroke = null; // the canvas pool owns the landed effect
            }
            if (settings.visualEffects.enabled && settings.visualEffects.particlePrefab)
                controller.PlayDuelParticles(point, attackVector, settings.visualEffects, gain, settings.timing.vfxDelay);
            if (!intercepted && remainingHP > 0 && defender.SpawnedModel)
                FigureDuelRecoil.Play(defender.SpawnedModel, attackVector, sideVector,
                    blocked ? 6f : defending ? 12f : 19f, gain, settings.hitReaction);
            if (settings.cameraShake.enabled && controller.cameraShake)
            {
                CameraShake cameraShake = controller.cameraShake;
                var canvas = defender.GetComponentInParent<Canvas>();
                Camera camera = canvas && canvas.rootCanvas.worldCamera ? canvas.rootCanvas.worldCamera : Camera.main;
                var impulse = settings.cameraShake;
                controller.RunDuelCue(settings.timing.cameraShakeDelay, () =>
                {
                    if (cameraShake) cameraShake.ShakeDuel(camera, point, attackVector, impulse, gain);
                });
            }
            PlayCue(true, defending);
        }

        internal void ShowDamagePopup(int damage, GameObject defender)
        {
            var popup = PopUp.current;
            if (popup) controller.RunDuelCue(settings.timing.damagePopupDelay, popup.CaptureDuelDamage(damage, defender));
        }

        private void PlayCue(bool impact, bool defending)
        {
            var audio = settings.audio;
            if (!audio.enabled || audio.volume <= 0f) return;
            AudioClip clip = impact ? audio.impactSound : audio.attackSound;
            float pitch = Mathf.Clamp(audio.pitch + (FigureDuelSettings.Random01() * 2f - 1f) * audio.randomPitch, 0.5f, 2f);
            float volume = audio.volume;
            SoundProfile guard = defending ? guardSound : null;
            var attacker = source;
            controller.RunDuelCue(audio.delay, () =>
            {
                if (!impact && (!attacker || !attacker.isActiveAndEnabled)) return;
                var manager = AudioManager.Instance;
                if (!manager) return;
                if (!clip && guard && guard.layers != null && guard.layers.Length > 0)
                {
                    foreach (var layer in guard.layers)
                    {
                        if (layer == null || !layer.clip) continue;
                        var guardLayer = layer;
                        controller.RunDuelCue(guardLayer.startTime, () =>
                        {
                            if (manager) manager.PlayDuelSFX(null, guardLayer.clip,
                                volume * guard.masterVolume * guardLayer.volume, pitch * guardLayer.pitch,
                                guardLayer.mixerGroupOverride);
                        });
                    }
                    return;
                }
                manager.PlayDuelSFX(impact ? "Damage" : "Attack_Windup", clip, volume, pitch);
                if (impact && !clip) manager.PlayDuelSFX("Damage_ground", null, volume * 0.53f, pitch * 0.94f);
            });
        }

        private void ReleasePose()
        {
            if (ownsPose)
            {
                groundGroup.Restore();
                stats.Restore();
                healthLoad.Restore();
                if (body)
                {
                    body.localPosition = restPosition;
                    body.localRotation = restRotation;
                }
            }
            ownsPose = false;
            if (stroke) { stroke.Discard(); stroke = null; }
        }

        private void Finish()
        {
            finished = true;
            enabled = false;
        }

        private void OnDisable()
        {
            ReleasePose();
            if (!running) return;
            running = false;
            var callback = onFinished;
            onFinished = null;
            onContact = null;
            callback?.Invoke(finished);
        }
    }
}
