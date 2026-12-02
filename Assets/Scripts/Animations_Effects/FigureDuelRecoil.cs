using UnityEngine;

namespace TCG
{
    // Rotate the miniature at its own pivot. Attack movement uses its parent, while hit shakes use position.
    public sealed class FigureDuelRecoil : MonoBehaviour
    {
        private Quaternion rest, from, bent;
        private double started;

        internal static void Play(Transform miniature, Vector3 worldAxis, float degrees)
        {
            if (!miniature.TryGetComponent<FigureDuelRecoil>(out var recoil))
                recoil = miniature.gameObject.AddComponent<FigureDuelRecoil>();
            recoil.enabled = true;
            recoil.from = miniature.localRotation;
            Vector3 axis = miniature.parent.InverseTransformDirection(worldAxis);
            recoil.bent = Quaternion.AngleAxis(degrees,axis)*recoil.rest;
            recoil.started = Time.unscaledTimeAsDouble;
        }

        private void OnEnable() => rest = transform.localRotation;

        private void Update()
        {
            float t = Mathf.Clamp01((float)(Time.unscaledTimeAsDouble-started)/0.19f);
            if (t < 0.23f)
            {
                float hit = 1f - Mathf.Pow(1f-t/0.23f,2f);
                transform.localRotation = Quaternion.Slerp(from,bent,hit);
                return;
            }
            float back = (t-0.23f)/0.77f;
            float spring = Mathf.Cos(back*Mathf.PI*1.5f)*(1f-back)*(1f-back);
            transform.localRotation = Quaternion.SlerpUnclamped(rest,bent,spring);
            if (t >= 1f) enabled = false;
        }

        private void OnDisable() => transform.localRotation = rest;
    }
}
