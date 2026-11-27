using UnityEngine;
using UnityEngine.InputSystem;

public class DroneMLRSWeapon : MonoBehaviour
{
    [Header("Referensi Tembakan")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private LightweightRocketProjectile projectilePrefab;

    [Header("Parameter Peluncur")]
    [SerializeField] private float projectileSpeed = 45f;
    [SerializeField] private float fireCooldown = 0.4f;

    [Header("Audio Tembakan (Opsional)")]
    [SerializeField] private AudioSource launchAudioSource;
    [SerializeField] private AudioClip launchClip;

    private float nextFireTime = 0f;
    private Rigidbody droneRigidbody;

    private void Awake()
    {
        droneRigidbody = GetComponentInParent<Rigidbody>();
    }

    private void Update()
    {
        if (Mathf.Approximately(Time.timeScale, 0f)) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive) return;

        Gamepad pad = Gamepad.current;
        Keyboard kb = Keyboard.current;

        bool firePressed = (kb != null && kb.nKey.wasPressedThisFrame)
                        || (pad != null && pad.rightShoulder.wasPressedThisFrame);

        if (firePressed && Time.time >= nextFireTime)
        {
            FireProjectile();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    private void FireProjectile()
    {
        if (projectilePrefab == null) return;

        Transform spawnOrigin = firePoint != null ? firePoint : transform;
        LightweightRocketProjectile rocket = Instantiate(
            projectilePrefab,
            spawnOrigin.position,
            spawnOrigin.rotation
        );

        // Tambahkan kecepatan maju drone agar drone tidak menabrak roketnya sendiri saat melaju kencang
        float inheritedForwardSpeed = 0f;
        if (droneRigidbody != null)
        {
            inheritedForwardSpeed = Mathf.Max(0f, Vector3.Dot(droneRigidbody.linearVelocity, spawnOrigin.forward));
        }

        rocket.Initialize(transform.root, spawnOrigin.forward, projectileSpeed + inheritedForwardSpeed);

        if (launchAudioSource != null && launchClip != null)
        {
            launchAudioSource.PlayOneShot(launchClip);
        }
    }
}