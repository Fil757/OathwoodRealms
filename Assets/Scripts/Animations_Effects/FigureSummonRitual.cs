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
        private float radius, height, duration, shake;
        private double started;
        private bool audible, landed;
        private RenderParams draw;

        internal void Begin(Display_Figure figure, MeshFilter surface, Mesh sharedGeometry,
            FigureSummonProfile profile, FigureSummonProfile.Family style, bool playSound)
        {
            board = surface;
            geometry = sharedGeometry;
            model = figure.SpawnedModel;
            duration = Mathf.Max(0.12f, profile.duration);
            shake = profile.impactShake;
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
            if (model && surfaces.Count > 0) BeginMaterialization(profile.effigyShader, style, toSeal, bounds);
            if (audible) AudioManager.Instance?.PlaySFX2D("Cast_Figure");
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
            float t = Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - started) / duration));
            if (!landed && t >= Impact)
            {
                landed = true;
                RestoreModel();
                if (audible) AudioManager.Instance?.PlaySFX2D("Cast_Figure_Punch");
                CameraShake.current?.ShakePresentation(0.17f, shake);
            }
            if (t >= 1f) { enabled = false; return; }
            if (!landed && effigy && model) UpdateReveal(t);

            var pose = BoardPose(transform.TransformPoint(localFoot));
            var disk = board.sharedMesh.bounds;
            var normalizeDisk = Matrix4x4.Scale(new Vector3(1f / Mathf.Max(0.001f, disk.extents.x),
                1f / Mathf.Max(0.001f, disk.extents.y), 1f)) * Matrix4x4.Translate(-disk.center);
            seal.SetMatrix("_WorldToDisk", normalizeDisk * board.transform.worldToLocalMatrix);
            seal.SetFloat("_Phase", t);
            draw.worldBounds = new Bounds(pose.MultiplyPoint3x4(Vector3.forward * (height * 0.5f)),
                Vector3.one * (4f * radius + height));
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
            RestoreModel();
            if (effigy) Destroy(effigy);
            if (seal) Destroy(seal);
            Destroy(this);
        }

        // One board quad and an open upright sleeve. UV.z selects the surface in the shader.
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
            var mesh = new Mesh { name = "Summoning seal and lantern", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
