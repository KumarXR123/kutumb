using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SimpleLipSync : MonoBehaviour
{
    [Header("Mesh / Blendshapes")]
    [Tooltip("SkinnedMeshRenderer that has the blendshapes")]
    public SkinnedMeshRenderer skinnedMesh;

    [Tooltip("Exactly 5 blendshape names (case sensitive). If a name isn't found it will be skipped).")]
    public string[] blendshapeNames = new string[5];

    [Header("Audio")]
    [Tooltip("AudioSource that plays the voice clip (will use component on same GameObject by default)")]
    public AudioSource audioSource;

    [Header("Behavior")]
    [Tooltip("How quickly amplitude smoothing reacts (higher = snappier)")]
    [Range(1f, 20f)] public float smoothing = 8f;

    [Tooltip("Multiplier applied to RMS amplitude before mapping to blendshape weight")]
    public float amplitudeMultiplier = 200f;

    [Tooltip("Amount of small oscillation added (0 = no jitter)")]
    [Range(0f, 1f)] public float jitterAmount = 0.12f;

    [Tooltip("Oscillation speed multiplier (controls how fast jitter moves)")]
    public float jitterSpeed = 8f;

    [Tooltip("If true the script will zero out blendshapes when audio stops")]
    public bool zeroWhenStopped = true;

    // internals
    int[] blendshapeIndices;
    float smoothedAmp = 0f;
    float[] sampleBuffer;
    float[] shapePhases;

    const int SAMPLE_SIZE = 1024;

    void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (skinnedMesh == null) Debug.LogWarning("SimpleLipSync: SkinnedMeshRenderer not assigned.");

        sampleBuffer = new float[SAMPLE_SIZE];

        // prepare blendshape indices
        blendshapeIndices = new int[blendshapeNames.Length];
        shapePhases = new float[blendshapeNames.Length];
        for (int i = 0; i < blendshapeNames.Length; i++)
        {
            string n = blendshapeNames[i];
            if (string.IsNullOrEmpty(n))
            {
                blendshapeIndices[i] = -1;
                continue;
            }

            int idx = -1;
            if (skinnedMesh != null && skinnedMesh.sharedMesh != null)
                idx = skinnedMesh.sharedMesh.GetBlendShapeIndex(n);

            if (idx < 0)
            {
                Debug.LogWarning($"SimpleLipSync: Blendshape '{n}' not found on mesh.");
                blendshapeIndices[i] = -1;
            }
            else
            {
                blendshapeIndices[i] = idx;
                // random small phase so different shapes don't move identically
                shapePhases[i] = Random.Range(0f, Mathf.PI * 2f);
            }
        }
    }

    void Update()
    {
        if (skinnedMesh == null || audioSource == null) return;

        // get audio RMS amplitude
        float rms = 0f;
        if (audioSource.isPlaying)
        {
            audioSource.GetOutputData(sampleBuffer, 0);
            float sum = 0f;
            for (int i = 0; i < SAMPLE_SIZE; i++)
            {
                float s = sampleBuffer[i];
                sum += s * s;
            }
            rms = Mathf.Sqrt(sum / SAMPLE_SIZE); // RMS
        }
        else
        {
            rms = 0f;
        }

        // smooth amplitude for natural movement
        float target = rms * amplitudeMultiplier;
        smoothedAmp = Mathf.Lerp(smoothedAmp, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

        // map amplitude to each blendshape with a bit of jitter and per-shape multiplier
        for (int i = 0; i < blendshapeIndices.Length; i++)
        {
            int idx = blendshapeIndices[i];
            if (idx < 0) continue;

            // optional per-shape multiplier (you can tweak here)
            float shapeBaseMul = 1f;

            // Give slightly different behaviour for different shapes:
            // e.g., more weight to first slot (mouth open), less to others
            if (i == 0) shapeBaseMul = 1.0f;   // main mouth open
            else if (i == 1) shapeBaseMul = 0.8f;
            else if (i == 2) shapeBaseMul = 0.65f;
            else if (i == 3) shapeBaseMul = 0.5f;
            else shapeBaseMul = 0.45f;

            // jitter using a sin wave + small random phase so it looks alive
            float jitter = Mathf.Sin(Time.time * jitterSpeed + shapePhases[i]) * jitterAmount * smoothedAmp;
            float weight = (smoothedAmp * shapeBaseMul + jitter);

            // clamp 0..100
            weight = Mathf.Clamp(weight, 0f, 100f);

            skinnedMesh.SetBlendShapeWeight(idx, weight);
        }

        // if audio stopped and user wants zero out, gradually zero
        if (!audioSource.isPlaying && zeroWhenStopped)
        {
            for (int i = 0; i < blendshapeIndices.Length; i++)
            {
                int idx = blendshapeIndices[i];
                if (idx < 0) continue;
                float current = skinnedMesh.GetBlendShapeWeight(idx);
                float newW = Mathf.Lerp(current, 0f, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
                skinnedMesh.SetBlendShapeWeight(idx, newW);
            }
        }
    }
}
