using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GameResultAudio : MonoBehaviour
{
    [Header("Audio Clips State Menang & Kalah")]
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    [Header("Pengaturan Volume")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.85f;

    private AudioSource audioSource;
    private bool isSubscribed = false;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f; // Wajib 2D agar volume tidak mengecil karena posisi drone
        audioSource.ignoreListenerPause = true; // Tetap berbunyi meskipun AudioListener dijeda
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        if (isSubscribed && GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWonEvent -= HandleWinAudio;
            GameManager.Instance.OnGameLostEvent -= HandleLoseAudio;
            isSubscribed = false;
        }
    }

    private void TrySubscribe()
    {
        if (isSubscribed || GameManager.Instance == null) return;

        GameManager.Instance.OnGameWonEvent += HandleWinAudio;
        GameManager.Instance.OnGameLostEvent += HandleLoseAudio;
        isSubscribed = true;
    }

    private void HandleWinAudio()
    {
        if (winClip != null)
        {
            audioSource.PlayOneShot(winClip, volume);
        }
    }

    private void HandleLoseAudio()
    {
        if (loseClip != null)
        {
            audioSource.PlayOneShot(loseClip, volume);
        }
    }
}