using System;
using UnityEngine;

namespace TCG
{
    // One timeline per accepted attack. Rules still run in AttackController's contact callback.
    public sealed class FigureDuelMotion : MonoBehaviour
    {
        internal enum Impact { Cut, Guard, GuardedCut, Finisher }

        private Transform space, body, targetBody;
        private AttackController controller;
        private FigureDuelStroke stroke;
        private Action onContact, onFinished;
        private SoundProfile guardSound;
        private Vector3 restPosition, bodyCenter, targetCenter, home, direction, across;
        private Vector3 drawn, control, arrival, contact, lastGoal, followThrough;
        private Quaternion restRotation, facing, drawnTilt, contactTilt;
        private VisualAnchor groundGroup, stats, healthLoad;
        private float windup, travel, hold, returnTime, wobbleTime, bow, hand, reach, enemyReach, front, markSize;
        private double started;
        private bool contacted, yielded;
        private Impact outcome;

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

        internal void Begin(Display_Figure attacker, Display_Figure defender, AttackController timing,
            SoundProfile blockSound, float swingSide, float size, Action hit, Action finish)
        {
            // An explicitly non-serialized second attack takes the pose, but both hits keep their clocks.
            foreach (var prior in GetComponents<FigureDuelMotion>())
                if (prior != this && prior.isActiveAndEnabled) prior.YieldPose();
            controller = timing;
            guardSound = blockSound;
            onContact = hit;
            onFinished = finish;
            windup = Mathf.Max(0.01f, timing.windupTime_p);
            travel = Mathf.Max(0.01f, timing.punchTime_p);
            hold = Mathf.Max(0f, timing.contactHold);
            returnTime = Mathf.Max(0.01f, timing.returnTime_p);
            wobbleTime = Mathf.Max(0f, timing.wobbleTotal_p);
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

            Bounds self = Silhouette(attacker);
            Bounds enemy = Silhouette(defender);
            home = self.center;
            lastGoal = enemy.center;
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
            bow = Mathf.Max(0f, timing.duelArcWidth);
            float pullback = Mathf.Max(0f, timing.windupDistance_p);
            drawn = home - direction * pullback + across * (hand * Mathf.Min(bow, pullback) * 0.38f)
                         + Vector3.forward * timing.windupUpLift_p;
            float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + timing.faceZ_OffsetDeg;
            facing = Quaternion.AngleAxis(heading, Vector3.forward);
            drawnTilt = facing * Quaternion.Euler(timing.tiltForwardX_p, timing.tiltForwardY_p, timing.tiltForwardZ_p);
            contactTilt = facing * Quaternion.Euler(timing.tiltNearZeroX_p, timing.tiltNearZeroY_p, timing.tiltNearZeroZ_p);
            TrackContact();
            if (markSize > 0f) stroke = FigureDuelStroke.Create(attacker);
            started = Time.unscaledTimeAsDouble;
            AudioManager.Instance?.PlaySFX2D("Attack_Windup");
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
            if (targetBody) lastGoal = space.InverseTransformPoint(targetBody.TransformPoint(targetCenter));
            contact = lastGoal - direction*enemyReach;
            Vector3 toEdge = contact - direction * reach - home;
            Vector3 flat = new Vector3(toEdge.x, toEdge.y, 0f);
            float edgeDistance = flat.magnitude;
            float punch = Mathf.Max(0f, controller.punchDistance_p);
            float fraction = edgeDistance > 0.001f ? Mathf.Clamp01(punch / edgeDistance) : (punch > 0f ? 1f : 0f);
            arrival = home + toEdge * fraction;
            followThrough = controller.duelStopAtTarget ? Vector3.zero :
                (edgeDistance > 0.001f ? flat / edgeDistance : direction) * Mathf.Max(0f, punch - edgeDistance);
            control = Vector3.Lerp(drawn,arrival,0.48f) + across*(hand*bow) + Vector3.back*(bow*0.72f);
        }

        private void Update()
        {
            float elapsed = (float)(Time.unscaledTimeAsDouble - started);
            if (elapsed < windup)
            {
                float u = Mathf.SmoothStep(0f,1f,elapsed/windup);
                Pose(Vector3.Lerp(home, drawn, u), Quaternion.Slerp(Quaternion.identity, drawnTilt, u));
                return;
            }

            if (!contacted)
            {
                TrackContact();
                float u = Mathf.Clamp01((elapsed-windup)/travel);
                float s = u*u*(1.65f-0.65f*u);
                Pose(Bezier(drawn, control, arrival, s), Quaternion.Slerp(drawnTilt, contactTilt, s));
                if (stroke)
                {
                    Vector3 tip = direction*reach + Vector3.back*front;
                    // With a short reach the brush tip bridges the final gap to the defender.
                    stroke.Trace(space.TransformPoint(drawn+tip), space.TransformPoint(control+tip),
                        space.TransformPoint(contact + Vector3.back*front), s);
                }
                if (u < 1f) return;
                contacted = true;
                onContact();
                if (stroke && !stroke.HasImpact) stroke.Discard();
                // Display at least one contact pose even when a frame spans the strike.
                return;
            }

            float afterHold = Mathf.Max(0f, elapsed - windup - travel - hold);
            float t = Mathf.Clamp01(afterHold / returnTime);
            bool guarded = outcome == Impact.Guard || outcome == Impact.GuardedCut;
            Vector3 turn = arrival;
            if (outcome != Impact.Guard && followThrough.sqrMagnitude > 0.0001f)
            {
                // Cross the defender on the damage beat, then spend the excess reach before returning.
                const float extensionPhase = 0.30f;
                float extension = Mathf.Clamp01(t / extensionPhase);
                turn += followThrough * (1f - (1f-extension)*(1f-extension));
                t = Mathf.Clamp01((t - extensionPhase) / (1f - extensionPhase));
            }
            float smooth = 1f - (1f-t)*(1f-t)*(1f-t);
            float rebound = Mathf.Sin(t*Mathf.PI)*(1f-t);
            Vector3 retreat = across*(hand*bow*(guarded ? -1.05f : 0.42f)) + Vector3.back*(bow*0.45f);
            Pose(Vector3.Lerp(turn, home, smooth) + retreat * rebound, ReturnTilt(afterHold, smooth, rebound));
            if (afterHold < Mathf.Max(returnTime, wobbleTime)) return;
            enabled = false; // restore before a queued attack records its starting pose
            onFinished();
        }

        private Quaternion ReturnTilt(float afterHold, float smooth, float rebound)
        {
            float t = wobbleTime > 0f ? Mathf.Clamp01(afterHold / wobbleTime) : 1f;
            float cycles = Mathf.Max(1, controller.wobbleCycles_p) * t;
            float wave = Mathf.Sin(cycles * Mathf.PI * 2f) * Mathf.Pow(Mathf.Clamp01(controller.wobbleDecay_p), cycles) * (1f-t);
            Vector3 overshoot = new Vector3(controller.overshootTiltX_p, controller.overshootTiltY_p, controller.overshootTiltZ_p);
            Vector3 wobble = new Vector3(controller.wobbleAmpX_p, 0f, controller.wobbleAmpZ_p);
            var swing = facing * Quaternion.Euler(overshoot * rebound + wobble * wave) * Quaternion.Inverse(facing);
            return swing * Quaternion.Slerp(contactTilt, Quaternion.identity, smooth);
        }

        private void Pose(Vector3 centre, Quaternion boardTilt)
        {
            if (yielded || !body) return;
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
        {
            outcome = ClassifyImpact(defending, damage, remainingHP);
            if (stroke && !yielded)
                stroke.Land(outcome, space.TransformPoint(contact+Vector3.back*front),
                    space.TransformVector(direction*markSize), space.TransformVector(across*(markSize*hand)));
            bool blocked = outcome == Impact.Guard;
            bool hasGuardSound = defending && guardSound && SoundProfileController.current;
            if (hasGuardSound) SoundProfileController.current.PlaySound(guardSound);
            if (!blocked || !hasGuardSound) AudioManager.Instance?.PlaySFX2D("Damage");
            if (!defending && remainingHP > 0) AudioManager.Instance?.PlaySFX2D("Damage_ground");
            if (remainingHP <= 0) return; // the kill sequence owns the final low hit and camera impulse
            if (defender.SpawnedModel)
                FigureDuelRecoil.Play(defender.SpawnedModel, space.TransformDirection(across), blocked ? 5f : defending ? 9f : 18f);
            if (controller.cameraShake)
                controller.cameraShake.ShakePresentation(blocked ? 0.11f : controller.cameraShake.impactDuration,
                    controller.cameraShake.impactMagnitude*(blocked ? 0.52f : 1f));
        }

        private void YieldPose()
        {
            if (!yielded)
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
            yielded = true;
            if (stroke && !stroke.HasImpact) stroke.Discard();
            stroke = null;
        }

        private void OnDisable()
        {
            YieldPose();
            Destroy(this);
        }
    }
}
