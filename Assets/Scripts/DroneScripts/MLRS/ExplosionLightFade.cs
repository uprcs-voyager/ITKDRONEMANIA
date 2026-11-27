using UnityEngine;

[RequireComponent(typeof(Light))]
public class ExplosionLightFade : MonoBehaviour
{
    [SerializeField] private float fadeDuration = 0.25f;

    private Light pointLight;
    private float initialIntensity;
    private float elapsed;

    private void Awake()
    {
        pointLight = GetComponent<Light>();
        initialIntensity = pointLight.intensity;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / fadeDuration);
        // Kurva kuadratik agar kilatan awal tajam lalu meredup lembut
        pointLight.intensity = Mathf.Lerp(initialIntensity, 0f, t * t);
    }
}