using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TCG
{
    // Lives on the newly placed figure. All animation is renderer-only.
    public sealed class FigureSummonRitual : MonoBehaviour
    {
        // The model turns solid on the same beat as the pulse in FigureSummonSeal.
        private const float Impact = 0.61f;
        private struct Surface
        {
            public Renderer renderer;
            public Material[] originals;
        }

        private readonly List<Surface> surfaces = new List<Surface>();
        private MeshFilter board;
        private Mesh geometry;
        private Material seal, effigy;
        private Transform model;
        private Matrix4x4 modelToSeal;
        private Vector3 localFoot;
        private float radius, height, duration, drawExtent;
        private float dustStart, dustEnd, impactStart, impactLength;
        private float shakeStart, shakeLength, shakeEnd;
        private FigureSummonProfile profile;
        private CameraShake shakeController;
        private double started;
        private bool audible, landed, shakePending;
        private RenderParams draw;

        internal void Begin(Display_Figure figure, MeshFilter surface, Mesh sharedGeometry,
            FigureSummonProfile profile, FigureSummonProfile.Family style, bool playSound)
        {
            board = surface;
            geometry = sharedGeometry;
            model = figure.SpawnedModel;
            this.profile = profile;
            duration = Mathf.Max(0.12f, profile.duration);
            audible = playSound;
            started = Time.unscaledTimeAsDouble;

            seal = MakeMaterial(profile.sealShader, style);
            seal.SetFloat("_Pattern", (int)style.pattern);
            seal.SetFloat("_Turn", style.rotationDegrees * Mathf.Deg2Rad);
            seal.SetFloat("_Impact", Impact);
            seal.SetTexture("_Emblem", style.emblem);
            seal.SetFloat("_HasEmblem", style.emblem ? 1f : 0f);
            draw = new RenderParams(seal)
            {
                layer = board.gameObject.layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off
            };

            var basis = BoardPose(model ? model.position : transform.position);
            var toSeal = basis.inverse;
            var bounds = MeasureModel(toSeal);
            // Project the centre of the miniature rather than a UI RectTransform pivot.
            localFoot = transform.InverseTransformPoint(basis.MultiplyPoint3x4(
                new Vector3(bounds.center.x, bounds.center.y, 0f)));
            float min = Mathf.Max(1f, profile.radiusLimits.x);
            radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.25f,
                min, Mathf.Max(min, profile.radiusLimits.y)) * Mathf.Clamp(style.sealSize, 0.6f, 1.4f);
            height = Mathf.Clamp(bounds.max.z, radius * 0.9f, radius * 4f);
            ConfigureEffects();
            if (model && surfaces.Count > 0) BeginMaterialization(profile.effigyShader, style, toSeal, bounds);
            if (audible) AudioManager.Instance?.PlaySFX2D("Cast_Figure");
        }

        private void ConfigureEffects()
        {
            float contact = duration * Impact;
            int count = Mathf.Clamp(profile.dustCount, 0, FigureSummonProfile.MaxDustParticles);
            float lifetime = Mathf.Clamp(profile.dustLifetime, 0.05f, 1f);
            float speed = Mathf.Clamp(profile.dustSpeed, 0f, 2f);
            float spread = Mathf.Clamp01(profile.dustSpread);
            float size = Mathf.Clamp(profile.dustSize, 0.01f, 0.2f);
            float opacity = Mathf.Clamp01(profile.dustOpacity);
            float emission = Mathf.Clamp(profile.dustEmissionDuration, 0f, 0.5f);
            drawExtent = 2f;
            if (profile.dustEnabled && count > 0 && opacity > 0f)
            {
                dustStart = contact + Mathf.Clamp(profile.dustDelay, 0f, 0.5f);
                dustEnd = dustStart + emission + lifetime;
                seal.SetVector("_DustTiming", new Vector4(emission, lifetime, count, radius / height));
                seal.SetVector("_DustMotion", new Vector4(size, speed, spread, opacity));
                drawExtent = Mathf.Max(drawExtent, 0.55f + spread + speed * lifetime + 2.5f * size);
            }
            impactStart = contact + Mathf.Clamp(profile.impactDelay, 0f, 0.5f);
            impactLength = profile.impactEnabled && profile.impactIntensity > 0f
                ? Mathf.Clamp(profile.impactDuration, 0f, 0.6f) : 0f;
            shakeStart = contact + Mathf.Clamp(profile.shakeDelay, 0f, 0.5f);
            shakeLength = Mathf.Clamp01(profile.shakeDuration);
            shakePending = profile.shakeEnabled && shakeLength > 0f && profile.impactShake > 0f;
        }

        private void BeginMaterialization(Shader shader, FigureSummonProfile.Family style, Matrix4x4 toSeal, Bounds bounds)
        {
            effigy = MakeMaterial(shader, style);
            modelToSeal = toSeal * model.localToWorldMatrix;
            effigy.SetVector("_HeightRange", new Vector4(bounds.min.z, 1f / Mathf.Max(1f, bounds.size.z), 0f, 0f));
            UpdateReveal(0f);
            foreach (var part in surfaces)
            {
                var slots = (Material[])part.originals.Clone();
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i]) slots[i] = effigy;
                part.renderer.sharedMaterials = slots;
            }
        }

        private static Material MakeMaterial(Shader shader, FigureSummonProfile.Family style)
        {
            var material = new Material(shader) { hideFlags = HideFlags.DontSave };
            material.SetColor("_Ink", style.ink);
            material.SetColor("_Metal", style.metal);
            material.SetFloat("_Gain", Mathf.Clamp(style.intensity, 0.25f, 2f));
            return material;
        }

        // Coordinates on the actual upper face of MainBoard. The local Y axis points
        // from the centre of the disc towards the miniature, also on the bot's side.
        private Matrix4x4 BoardPose(Vector3 at)
        {
            Transform plane = board.transform;
            Bounds mesh = board.sharedMesh.bounds;
            Vector3 top = plane.TransformPoint(new Vector3(mesh.center.x, mesh.center.y, mesh.max.z));
            Vector3 normal = plane.forward;
            Vector3 radial = Vector3.ProjectOnPlane(at - top, normal);
            Quaternion orientation = Quaternion.LookRotation(normal, radial.sqrMagnitude > 0.001f ? radial : plane.up);
            return Matrix4x4.TRS(top + radial + normal * 1.5f, orientation, Vector3.one);
        }

        private Bounds MeasureModel(Matrix4x4 toSeal)
        {
            Bounds bounds = default;
            if (!model) return bounds;
            foreach (var part in model.GetComponentsInChildren<Renderer>())
            {
                if (!part.enabled || (!(part is MeshRenderer) && !(part is SkinnedMeshRenderer))) continue;
                var originals = part.sharedMaterials;
                if (originals.Length == 0) continue;
                var local = part.localBounds;
                var pose = toSeal * part.localToWorldMatrix;
                if (surfaces.Count == 0) bounds = new Bounds(pose.MultiplyPoint3x4(local.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? local.min.x : local.max.x,
                        (i & 2) == 0 ? local.min.y : local.max.y, (i & 4) == 0 ? local.min.z : local.max.z);
                    bounds.Encapsulate(pose.MultiplyPoint3x4(corner));
                }
                surfaces.Add(new Surface { renderer = part, originals = originals });
            }
            return bounds;
        }

        private void LateUpdate()
        {
            if (!seal || !board || !board.sharedMesh || !geometry) { enabled = false; return; }
            float elapsed = (float)(Time.unscaledTimeAsDouble - started);
            float t = Mathf.Clamp01(elapsed / duration);
            if (!landed && t >= Impact)
            {
                landed = true;
                RestoreModel();
                if (audible) AudioManager.Instance?.PlaySFX2D("Cast_Figure_Punch");
            }
            if (shakePending && elapsed >= shakeStart)
            {
                shakePending = false;
                shakeController = CameraShake.current;
                if (shakeController)
                {
                    shakeController.ShakeSummon(this, shakeLength, Mathf.Clamp(profile.impactShake, 0f, 24f),
                        Mathf.Clamp(profile.shakeFrequency, 2f, 24f), profile.shakeFalloff);
                    // Keep the owner alive through the tail so LeaveField can still cancel it.
                    shakeEnd = elapsed + shakeLength + Time.unscaledDeltaTime;
                }
            }
            bool dustActive = elapsed >= dustStart && elapsed < dustEnd;
            bool impactActive = impactLength > 0f && elapsed >= impactStart && elapsed < impactStart + impactLength;
            if (t >= 1f && !dustActive && !impactActive)
            {
                if (elapsed >= dustEnd && (impactLength <= 0f || elapsed >= impactStart + impactLength) &&
                    !shakePending && elapsed >= shakeEnd)
                    enabled = false;
                return;
            }
            if (!landed && effigy && model) UpdateReveal(t);

            var pose = BoardPose(transform.TransformPoint(localFoot));
            var disk = board.sharedMesh.bounds;
            var normalizeDisk = Matrix4x4.Scale(new Vector3(1f / Mathf.Max(0.001f, disk.extents.x),
                1f / Mathf.Max(0.001f, disk.extents.y), 1f)) * Matrix4x4.Translate(-disk.center);
            seal.SetMatrix("_WorldToDisk", normalizeDisk * board.transform.worldToLocalMatrix);
            seal.SetFloat("_Phase", t);
            seal.SetFloat("_DustAge", dustActive ? elapsed - dustStart : -1f);
            float impactPhase = impactActive ? (elapsed - impactStart) / impactLength : 1f;
            seal.SetVector("_ExtraImpact", new Vector4(impactPhase,
                impactActive ? Mathf.Clamp01(profile.impactIntensity) : 0f, 0f, 0f));
            draw.worldBounds = new Bounds(pose.MultiplyPoint3x4(Vector3.forward * (height * 0.5f)),
                Vector3.one * (2f * drawExtent * radius + height));
            Graphics.RenderMesh(draw, geometry, 0, pose * Matrix4x4.Scale(new Vector3(radius, radius, height)));
        }

        private void UpdateReveal(float t)
        {
            effigy.SetFloat("_Reveal", Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, Impact, t)));
            effigy.SetMatrix("_WorldToSeal", modelToSeal * model.worldToLocalMatrix);
        }

        private void RestoreModel()
        {
            foreach (var part in surfaces)
            {
                if (!part.renderer || !effigy) continue;
                var slots = part.renderer.sharedMaterials;
                for (int i = 0; i < Mathf.Min(slots.Length, part.originals.Length); i++)
                    if (slots[i] == effigy) slots[i] = part.originals[i];
                part.renderer.sharedMaterials = slots;
            }
            surfaces.Clear();
        }

        private void OnDisable()
        {
            if (shakeController) shakeController.StopSummonShake(this);
            RestoreModel();
            if (effigy) Destroy(effigy);
            if (seal) Destroy(seal);
            Destroy(this);
        }

        // UV.z selects the board (0), sleeve (1), or a numbered dust quad (2+).
        internal static Mesh CreateGeometry()
        {
            const int segments = 48;
            var positions = new List<Vector3>();
            var uv = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var p in new[] { new Vector2(-1,-1), new Vector2(-1,1), new Vector2(1,1), new Vector2(1,-1) })
            {
                positions.Add(p * 1.8f);
                uv.Add(p * 1.8f);
            }
            triangles.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float a = u * Mathf.PI * 2f;
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                int v = positions.Count;
                positions.Add(radial);
                positions.Add(radial + Vector3.forward);
                uv.Add(new Vector3(u, 0f, 1f));
                uv.Add(new Vector3(u, 1f, 1f));
                if (i < segments) triangles.AddRange(new[] { v, v+1, v+2, v+2, v+1, v+3 });
            }
            for (int i = 0; i < FigureSummonProfile.MaxDustParticles; i++)
            {
                int v = positions.Count;
                positions.Add(new Vector3(-1f, -1f));
                positions.Add(new Vector3(-1f, 1f));
                positions.Add(new Vector3(1f, 1f));
                positions.Add(new Vector3(1f, -1f));
                for (int corner = 0; corner < 4; corner++)
                    uv.Add(positions[v + corner] + Vector3.forward * (i + 2f));
                triangles.AddRange(new[] { v, v+1, v+2, v, v+2, v+3 });
            }
            var mesh = new Mesh { name = "Summoning seal and lantern", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
