using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class HazardHumAudio : MonoBehaviour
{
    [Header("Pengaturan Audio Dengung (SFX_Hum)")]
    [Tooltip("Masukkan file audio SFX_Hum (loop) di sini")]
    [SerializeField] private AudioClip humClip;
    [Range(0f, 1f)]
    [SerializeField] private float maxVolume = 0.85f;

    [Header("Pengaturan Jarak Peluruhan Suara (Meter)")]
    [Tooltip("Jarak saat suara terdengar pada volume maksimal")]
    [SerializeField] private float minDistance = 1.0f;
    [Tooltip("Jarak batas saat suara mengecil hingga benar-benar hilang (volume = 0)")]
    [SerializeField] private float maxDistance = 7.0f;

    private AudioSource humAudio;

    private void Awake()
    {
        humAudio = GetComponent<AudioSource>();
        ConfigureAudioSource();
    }

    private void ConfigureAudioSource()
    {
        humAudio.clip = humClip;
        humAudio.loop = true;
        humAudio.playOnAwake = false;
        humAudio.volume = maxVolume;

        // Wajib 1.0 (Full 3D) agar volume dipengaruhi jarak dengan kamera/drone
        humAudio.spatialBlend = 1.0f;

        // Linear Rolloff memastikan volume turun mulus hingga tepat 0.0 di maxDistance
        // (Logarithmic bawaan Unity tidak pernah mencapai 0 secara murni)
        humAudio.rolloffMode = AudioRolloffMode.Linear;
        humAudio.minDistance = minDistance;
        humAudio.maxDistance = Mathf.Max(minDistance + 0.1f, maxDistance);

        // Efek doppler ringan agar realistis saat drone melesat cepat melewati rintangan
        humAudio.dopplerLevel = 0.25f;
    }

    private void OnEnable()
    {
        if (humAudio != null && humClip != null && !humAudio.isPlaying)
        {
            humAudio.Play();
        }
    }

    private void OnDisable()
    {
        if (humAudio != null && humAudio.isPlaying)
        {
            humAudio.Stop();
        }
    }

    private void Update()
    {
        if (humAudio == null || humClip == null) return;

        // Sinkronisasi pause & akhir sesi dengan GameManager (sama seperti DroneAudioController)
        bool shouldPause = Time.timeScale == 0f || (GameManager.Instance != null && !GameManager.Instance.IsGameActive);

        if (shouldPause)
        {
            if (humAudio.isPlaying) humAudio.Pause();
            return;
        }

        if (!humAudio.isPlaying)
        {
            humAudio.UnPause();
        }
    }

    private void OnValidate()
    {
        // Memperbarui nilai di Inspector secara langsung saat slider digeser
        if (minDistance < 0.1f) minDistance = 0.1f;
        if (maxDistance <= minDistance) maxDistance = minDistance + 0.5f;

        AudioSource src = GetComponent<AudioSource>();
        if (src != null)
        {
            src.volume = maxVolume;
            src.minDistance = minDistance;
            src.maxDistance = maxDistance;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.spatialBlend = 1.0f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Visualisasi radius volume penuh (biru terang) & batas suara hilang (biru redup)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, minDistance);

        Gizmos.color = new Color(0f, 0.75f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, maxDistance);
    }
}