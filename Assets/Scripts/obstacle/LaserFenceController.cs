using UnityEngine;

[DisallowMultipleComponent]
public class LaserFenceController : MonoBehaviour
{
    [Header("Referensi Bilah Laser & Collider")]
    [Tooltip("Masukkan 4 objek Laser_Core dan 4 objek Laser_PlasmaShell ke sini")]
    [SerializeField] private Transform[] laserBeamVisuals;
    [Tooltip("Satu BoxCollider tunggal yang mencakup area laser (IsTrigger = true)")]
    [SerializeField] private Collider hazardTriggerCollider;

    [Header("Pengaturan Animasi Nyala/Mati")]
    [SerializeField] private bool startActive = true;
    [SerializeField] private float toggleSpeed = 14f;

    private bool isLaserActive;
    private float currentBeamScale = 1f;

    public bool IsLaserActive => isLaserActive;

    private void Awake()
    {
        isLaserActive = startActive;
        currentBeamScale = startActive ? 1f : 0f;
        ApplyScaleImmediate(currentBeamScale);
    }

    private void Update()
    {
        float target = isLaserActive ? 1f : 0f;
        if (Mathf.Approximately(currentBeamScale, target)) return;

        currentBeamScale = Mathf.MoveTowards(currentBeamScale, target, toggleSpeed * Time.deltaTime);
        ApplyScaleImmediate(currentBeamScale);
    }

    public void SetLaserActive(bool active)
    {
        isLaserActive = active;
        if (hazardTriggerCollider != null)
        {
            hazardTriggerCollider.enabled = active;
        }
    }

    private void ApplyScaleImmediate(float scaleYZ)
    {
        bool visible = scaleYZ > 0.001f;
        if (hazardTriggerCollider != null && hazardTriggerCollider.enabled != (isLaserActive && visible))
        {
            hazardTriggerCollider.enabled = isLaserActive && visible;
        }

        if (laserBeamVisuals == null) return;
        for (int i = 0; i < laserBeamVisuals.Length; i++)
        {
            Transform t = laserBeamVisuals[i];
            if (t == null) continue;

            if (t.gameObject.activeSelf != visible)
            {
                t.gameObject.SetActive(visible);
            }

            if (visible)
            {
                Vector3 s = t.localScale;
                t.localScale = new Vector3(s.x, scaleYZ, scaleYZ);
            }
        }
    }
}
