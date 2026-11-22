using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BGMPlayer : MonoBehaviour
{
    [Header("Konfigurasi Musik Latar")]
    [SerializeField] private AudioClip bgmClip;
    [Range(0f, 1f)]
    [SerializeField] private float targetVolume = 0.5f;

    [Header("Perilaku Pause")]
    [Tooltip("Centang pada scene Gameplay agar musik otomatis dijeda saat Time.timeScale == 0. Matikan pada MainMenu.")]
    [SerializeField] private bool pauseWhenTimeScaleZero = false;

    [Header("Transisi Awal (Opsional)")]
    [Tooltip("Durasi fade-in dalam detik saat scene dimuat. Isi 0 jika ingin langsung volume penuh.")]
    [Min(0f)]
    [SerializeField] private float fadeInDuration = 0.75f;

    private AudioSource audioSource;
    private bool isPausedByTimeScale = false;
    private float fadeTimer = 0f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.clip = bgmClip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // Wajib 2D agar volume tidak berubah mengikuti posisi kamera/drone
        audioSource.volume = fadeInDuration > 0f ? 0f : targetVolume;
    }

    private void Start()
    {
        if (bgmClip == null) return;

        bool isTimeStopped = pauseWhenTimeScaleZero && Mathf.Approximately(Time.timeScale, 0f);
        if (!isTimeStopped)
        {
            audioSource.Play();
        }
        else
        {
            isPausedByTimeScale = true;
        }
    }

    private void Update()
    {
        if (bgmClip == null) return;

        // 1. Sinkronisasi status Play/Pause dengan Time.timeScale
        if (pauseWhenTimeScaleZero)
        {
            bool shouldPause = Mathf.Approximately(Time.timeScale, 0f);

            if (shouldPause && !isPausedByTimeScale)
            {
                if (audioSource.isPlaying)
                {
                    audioSource.Pause();
                }
                isPausedByTimeScale = true;
            }
            else if (!shouldPause && isPausedByTimeScale)
            {
                if (audioSource.time > 0f)
                {
                    audioSource.UnPause();
                }
                else
                {
                    audioSource.Play();
                }
                isPausedByTimeScale = false;
            }
        }

        // 2. Proses Fade-In saat musik aktif berjalan
        if (!isPausedByTimeScale && fadeInDuration > 0f && audioSource.volume < targetVolume)
        {
            fadeTimer += Time.unscaledDeltaTime;
            audioSource.volume = Mathf.Lerp(0f, targetVolume, fadeTimer / fadeInDuration);
        }
    }
}