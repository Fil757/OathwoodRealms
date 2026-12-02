using UnityEngine;

public class FloatAndRotate : MonoBehaviour
{
    [Header("Float")]
    public bool enableFloat = true;
    public float floatAmplitude = 0.2f;
    public float floatSpeed = 1f;
    public Vector3 floatAxis = Vector3.up; // z.B. (1,0,0) für X, (0,1,0) für Y, (0,0,1) für Z

    [Header("Rotation")]
    public bool enableRotation = true;
    public Vector3 rotationAxis = Vector3.up; // Achse der Rotation
    public float rotationSpeed = 45f;

    [Tooltip("Anteil einer zweiten Schwingung für schwebende Kristalle.")]
    [Range(0f, 0.3f)] public float secondaryMotion = 0.16f;

    private Vector3 startPos;
    private float phase;

    void Start()
    {
        startPos = transform.localPosition;
        // Spread neighbouring instance IDs around the cycle without consuming match RNG.
        phase = Mathf.Repeat((GetInstanceID() & 1023) * 2.399963f, 2f * Mathf.PI);
    }

    void Update()
    {
        if (enableFloat)
        {
            float t = Time.time * floatSpeed + phase;
            float wave = Mathf.Lerp(Mathf.Sin(t), Mathf.Sin(1.83f * t + phase), secondaryMotion);
            float offset = wave * floatAmplitude;
            transform.localPosition = startPos + floatAxis.normalized * offset;
        }

        if (enableRotation)
        {
            transform.Rotate(rotationAxis.normalized, rotationSpeed * Time.deltaTime, Space.Self);
        }
    }
}
