using UnityEngine;

public class SimpleLipSync : MonoBehaviour
{
    [Header("Bağlantılar")]
    public AudioSource audioSource;                  // AI cevabını çalan ses
    public SkinnedMeshRenderer headRenderer;         // Wolf3D_Head
    public string mouthOpenBlendshapeName = "mouthOpen";
    public string mouthSmileBlendshapeName = "mouthSmile";

    [Header("Ayarlar")]
    [Range(0, 500f)] public float sensitivity = 70f;
    [Range(0f, 1f)] public float smooth = 0.07f;
    [Range(0f, 100f)] public float maxMouthOpen = 8f;   // Maksimum ağız açılma %
    [Range(0f, 100f)] public float maxMouthSmile = 0f;  // Maksimum gülümseme %

    private int mouthOpenIndex = -1;
    private int mouthSmileIndex = -1;
    private float[] samples = new float[1024];
    private float currentWeight = 0f;

    void Start()
    {
        if (headRenderer != null)
        {
            mouthOpenIndex = headRenderer.sharedMesh.GetBlendShapeIndex(mouthOpenBlendshapeName);
            mouthSmileIndex = headRenderer.sharedMesh.GetBlendShapeIndex(mouthSmileBlendshapeName);
        }
    }

    void Update()
    {
        if (audioSource != null && audioSource.isPlaying && mouthOpenIndex >= 0)
        {
            audioSource.GetOutputData(samples, 0);

            float sum = 0f;
            foreach (float sample in samples)
                sum += sample * sample;

            float rms = Mathf.Sqrt(sum / samples.Length);
            // --- Threshold kontrolü ---
            float threshold = 0.02f; // çok küçük sesleri yok say
            float target = rms * sensitivity;
            if (target < threshold)
            target = 0f;
            target = Mathf.Clamp01(target);

            // --- Açılma/Kapanma farkı ---
if (target > currentWeight)
{
    // açılma daha yavaş olsun
    currentWeight = Mathf.Lerp(currentWeight, target, Time.deltaTime / smooth);
}
else
{
    // kapanma daha hızlı olsun
    currentWeight = Mathf.Lerp(currentWeight, target, Time.deltaTime * 10f);
}
            // ağız açma
float mouthOpenWeight = Mathf.Clamp01(currentWeight) * maxMouthOpen;
mouthOpenWeight = Mathf.Clamp(mouthOpenWeight, 0f, 2f);   // 🔒 asla %15 üstüne çıkma
headRenderer.SetBlendShapeWeight(mouthOpenIndex, mouthOpenWeight);

// hafif gülümseme
if (mouthSmileIndex >= 0)
{
    float mouthSmileWeight = Mathf.Clamp01(currentWeight) * maxMouthSmile;
    mouthSmileWeight = Mathf.Clamp(mouthSmileWeight, 0f, 1f);
    headRenderer.SetBlendShapeWeight(mouthSmileIndex, mouthSmileWeight);
}


        }
        else
        {
            // ses yokken kapalı tut
            if (mouthOpenIndex >= 0) headRenderer.SetBlendShapeWeight(mouthOpenIndex, 0f);
            if (mouthSmileIndex >= 0) headRenderer.SetBlendShapeWeight(mouthSmileIndex, 0f);
        }
    }
}

 