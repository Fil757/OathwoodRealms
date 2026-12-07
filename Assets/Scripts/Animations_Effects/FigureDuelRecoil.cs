using UnityEngine;

namespace TCG
{
    // Recoil is layered on the spawned mesh. The board slot, HUD and attack pivot stay independent.
    public sealed class FigureDuelRecoil : MonoBehaviour
    {
        private Vector3 direction, transverse, axis, originalPosition, writtenPosition;
        private Quaternion originalRotation, writtenRotation;
        private double started;
        private float angle, distance, strikeTime, recovery, shake, shakeTime, flashTime, flashGain;
        private Color flashColor;
        private bool hasPose, flashed;

        private FigureSurfaceTint surfaceTint;

        // Existing special-move caller keeps its 0.19-second rotational recoil.
        internal static void Play(Transform miniature, Vector3 worldAxis, float degrees)
        {
            Play(miniature, Vector3.zero, worldAxis, degrees, 1f, null);
        }

        internal static void Play(Transform miniature, Vector3 worldAttack, Vector3 worldAxis,
            float degrees, float gain, FigureDuelSettings.HitReaction reaction)
        {
            if (!miniature.TryGetComponent<FigureDuelRecoil>(out var recoil))
                recoil = miniature.gameObject.AddComponent<FigureDuelRecoil>();
            recoil.RemovePose();
            recoil.ResetFlash();
            Transform parent = miniature.parent;
            recoil.direction = parent.InverseTransformVector(worldAttack);
            recoil.transverse = parent.InverseTransformVector(worldAxis);
            recoil.axis = parent.InverseTransformDirection(worldAxis);
            recoil.angle = degrees * gain;
            recoil.distance = (reaction?.knockbackDistance ?? 0f) * gain;
            recoil.strikeTime = reaction?.knockbackDuration ?? 0.044f;
            recoil.recovery = reaction?.knockbackRecovery ?? 0.146f;
            recoil.shake = (reaction?.targetShakeIntensity ?? 0f) * gain;
            recoil.shakeTime = reaction?.targetShakeDuration ?? 0f;
            recoil.flashTime = reaction != null && reaction.enableFlash ? reaction.flashDuration : 0f;
            recoil.flashGain = Mathf.Clamp01((reaction?.flashIntensity ?? 0f) * gain);
            recoil.flashColor = reaction?.flashColor ?? Color.white;
            recoil.flashed = recoil.flashTime > 0f && recoil.flashGain > 0f;
            if (recoil.flashed) recoil.surfaceTint = FigureSurfaceTint.For(miniature);
            recoil.started = Time.unscaledTimeAsDouble;
            recoil.enabled = true;
            recoil.Apply(0f);
        }

        private void LateUpdate()
        {
            float age = (float)(Time.unscaledTimeAsDouble - started);
            if (age >= Mathf.Max(strikeTime + recovery, Mathf.Max(shakeTime, flashTime)))
            {
                enabled = false;
                return;
            }
            Apply(age);
        }

        private void Apply(float age)
        {
            RemovePose();
            float t = Mathf.Clamp01((age - strikeTime) / Mathf.Max(0.01f, recovery));
            float hit = Mathf.Clamp01(age / Mathf.Max(0.01f, strikeTime));
            float recoil = age < strikeTime ? 1f - (1f - hit) * (1f - hit) :
                Mathf.Cos(t * Mathf.PI * 1.35f) * (1f - t) * (1f - t);
            float fade = shakeTime > 0f ? 1f - Mathf.Clamp01(age / shakeTime) : 0f;
            float wave = shake * fade * fade;
            Vector3 offset = direction * (distance * recoil + Mathf.Cos(age * 126f) * wave * 0.28f)
                + transverse * (Mathf.Cos(age * 153f) * wave);
            originalPosition = transform.localPosition;
            originalRotation = transform.localRotation;
            writtenPosition = originalPosition + offset;
            writtenRotation = Quaternion.AngleAxis(angle * recoil, axis) * originalRotation;
            transform.SetLocalPositionAndRotation(writtenPosition, writtenRotation);
            hasPose = true;
            if (!flashed) return;
            if (age >= flashTime) { ResetFlash(); return; }
            float remaining = 1f - age / flashTime;
            if (surfaceTint) surfaceTint.SetImpact(flashColor, flashGain * remaining * remaining);
        }

        private void RemovePose()
        {
            if (!hasPose) return;
            if ((transform.localPosition - writtenPosition).sqrMagnitude < 0.00000001f)
                transform.localPosition = originalPosition;
            if (Quaternion.Dot(transform.localRotation, writtenRotation) > 0.9999999f)
                transform.localRotation = originalRotation;
            hasPose = false;
        }

        private void ResetFlash()
        {
            if (!flashed) return;
            if (surfaceTint) surfaceTint.SetImpact(flashColor, 0f);
            flashed = false;
        }

        private void OnDisable()
        {
            RemovePose();
            ResetFlash();
        }
    }
}
