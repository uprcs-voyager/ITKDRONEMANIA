using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class UIAudioFeedback : MonoBehaviour
{
    [Header("Audio Clips (SFX_UI_Interact)")]
    [Tooltip("Suara saat berpindah / menyorot tombol (D-Pad, Left Stick, Keyboard, atau Mouse Hover).")]
    [SerializeField] private AudioClip navigateClip;

    [Tooltip("Opsional: Suara saat tombol ditekan / dikonfirmasi (Tombol A / Enter / Klik).")]
    [SerializeField] private AudioClip submitClip;

    [Header("Pengaturan Audio & Fokus")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.8f;

    [Tooltip("Sinkronkan fokus EventSystem saat kursor mouse menyentuh tombol agar transisi ke Xbox Controller mulus.")]
    [SerializeField] private bool syncSelectionOnHover = true;

    private AudioSource audioSource;
    private float sceneStartTime;
    private float lastNavigateSoundTime = -1f;
    private float lastSubmitSoundTime = -1f;

    // Jeda minimal (detik) untuk mencegah suara terputar ganda pada frame yang sama
    private const float SoundDebounceInterval = 0.04f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f; // Wajib 2D agar volume tidak mengecil karena jarak kamera
        audioSource.ignoreListenerPause = true; // Tetap berbunyi saat game di-pause (Time.timeScale = 0)

        sceneStartTime = Time.unscaledTime;
        RegisterAllSelectables();
    }

    /// <summary>
    /// Memindai semua Button, Toggle, dan Slider di dalam Canvas (termasuk panel yang nonaktif)
    /// dan memasang hook audio secara otomatis.
    /// </summary>
    public void RegisterAllSelectables()
    {
        Selectable[] selectables = GetComponentsInChildren<Selectable>(true);
        foreach (Selectable item in selectables)
        {
            if (item.GetComponent<UISelectableAudioHook>() == null)
            {
                UISelectableAudioHook hook = item.gameObject.AddComponent<UISelectableAudioHook>();
                hook.Initialize(this, item);
            }
        }
    }

    public void PlayNavigateSound()
    {
        if (navigateClip == null) return;

        // Cegah suara berbunyi sendiri pada 0.1 detik pertama saat scene baru terbuka (inisialisasi fokus awal)
        if (Time.unscaledTime - sceneStartTime < 0.1f) return;

        // Debounce agar hover mouse + perpindahan EventSystem tidak memutar audio dua kali
        if (Time.unscaledTime - lastNavigateSoundTime < SoundDebounceInterval) return;

        lastNavigateSoundTime = Time.unscaledTime;
        audioSource.PlayOneShot(navigateClip, volume);
    }

    public void PlaySubmitSound()
    {
        if (submitClip == null) return;
        if (Time.unscaledTime - lastSubmitSoundTime < SoundDebounceInterval) return;

        lastSubmitSoundTime = Time.unscaledTime;
        audioSource.PlayOneShot(submitClip, volume);
    }

    public bool ShouldSyncSelectionOnHover => syncSelectionOnHover;
}

/// <summary>
/// Komponen ringan yang ditempelkan otomatis ke setiap Selectable (Button/Toggle/Slider).
/// </summary>
[DisallowMultipleComponent]
public class UISelectableAudioHook : MonoBehaviour, ISelectHandler, IPointerEnterHandler, ISubmitHandler, IPointerClickHandler
{
    private UIAudioFeedback manager;
    private Selectable targetSelectable;

    public void Initialize(UIAudioFeedback audioManager, Selectable selectable)
    {
        manager = audioManager;
        targetSelectable = selectable;
    }

    // Dipicu saat navigasi Xbox Controller (D-Pad / Left Stick) atau tombol panah Keyboard berpindah ke elemen ini
    public void OnSelect(BaseEventData eventData)
    {
        if (manager == null || targetSelectable == null || !targetSelectable.IsInteractable()) return;
        manager.PlayNavigateSound();
    }

    // Dipicu saat kursor mouse masuk ke area tombol
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (manager == null || targetSelectable == null || !targetSelectable.IsInteractable()) return;

        if (manager.ShouldSyncSelectionOnHover && EventSystem.current != null)
        {
            if (EventSystem.current.currentSelectedGameObject != gameObject)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }

        manager.PlayNavigateSound();
    }

    // Dipicu saat tombol dikonfirmasi lewat Controller (tombol A) atau Keyboard (Enter/Space)
    public void OnSubmit(BaseEventData eventData)
    {
        if (manager == null || targetSelectable == null || !targetSelectable.IsInteractable()) return;
        manager.PlaySubmitSound();
    }

    // Dipicu saat tombol diklik dengan mouse
    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager == null || targetSelectable == null || !targetSelectable.IsInteractable()) return;
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            manager.PlaySubmitSound();
        }
    }
}