using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Pasang di objek kosong "GraphicsEnhancer" pada scene gameplay (Universal Render Pipeline).
// Hanya mengubah tampilan: tidak menyentuh logika permainan.
// Tekan tombol toggle (default F3) saat bermain untuk membandingkan sebelum/sesudah dan mengecek FPS.
//
// Yang dilakukan:
//  - Post-processing: Bloom (lampu neon menyala), Tonemapping, warna, vinyet.
//  - Efek lensa dan motion blur yang menguat saat drone melaju kencang (sesuai GDD 7.2.5).
//  - Anti-aliasing SMAA pada kamera dan aktifkan Post Processing pada kamera.
//  - Cahaya ambient 3 warna, kabut tipis untuk kedalaman, dan lampu sorot di depan drone (opsional).
[DefaultExecutionOrder(-50)]
public class GraphicsEnhancer : MonoBehaviour
{
    public enum Preset { Off, Balanced, Cinematic }

    [Header("Umum")]
    [SerializeField] private Preset preset = Preset.Balanced;
    [Tooltip("Tombol untuk menyalakan/mematikan semua peningkatan saat Play.")]
    [SerializeField] private bool allowRuntimeToggle = true;
    [SerializeField] private Key toggleKey = Key.F3;
    [Tooltip("Boleh kosong, dicari otomatis. Dipakai untuk efek berdasarkan kecepatan.")]
    [SerializeField] private FPVRacingDrone drone;
    [Tooltip("Boleh kosong, dicari otomatis (kamera di dalam drone, atau Main Camera).")]
    [SerializeField] private Camera targetCamera;

    [Header("Kamera")]
    [SerializeField] private bool enableAntiAliasing = true;

    [Header("Efek berdasarkan kecepatan")]
    [Tooltip("Kecepatan (km/jam) saat efek mencapai maksimum.")]
    [SerializeField] private float speedForMaxEffect = 70f;
    [Tooltip("Pengali kekuatan motion blur. 0 = matikan (aman untuk yang mudah pusing).")]
    [Range(0f, 1.5f)]
    [SerializeField] private float motionBlurScale = 1f;
    [Range(0f, 1.5f)]
    [SerializeField] private float chromaticScale = 1f;

    [Header("Cahaya dan suasana")]
    [SerializeField] private bool adjustAmbient = true;
    [SerializeField] private Color ambientSky = new Color(0.50f, 0.58f, 0.70f);
    [SerializeField] private Color ambientEquator = new Color(0.34f, 0.38f, 0.45f);
    [SerializeField] private Color ambientGround = new Color(0.18f, 0.19f, 0.22f);
    [SerializeField] private bool useFog = true;
    [SerializeField] private Color fogColor = new Color(0.55f, 0.65f, 0.78f);
    [SerializeField] private float fogDensity = 0.004f;

    [Header("Lampu sorot drone (opsional)")]
    [Tooltip("Lampu kecil di depan kamera supaya interior gelap tetap terlihat. Matikan jika sudah punya senter drone sendiri.")]
    [SerializeField] private bool addDroneHeadlight = true;
    [SerializeField] private float headlightRange = 14f;
    [SerializeField] private float headlightIntensity = 2.5f;

    // --- pengaturan tiap preset
    private struct Values
    {
        public float bloomIntensity, bloomThreshold, bloomScatter;
        public float contrast, saturation, exposure;
        public float vignette, vignetteGain;
        public float chromaticBase, chromaticMax;
        public float motionBlurMax;
    }

    private static Values Balanced => new Values
    {
        bloomIntensity = 0.45f, bloomThreshold = 1.0f, bloomScatter = 0.65f,
        contrast = 10f, saturation = 8f, exposure = 0.1f,
        vignette = 0.25f, vignetteGain = 0.10f,
        chromaticBase = 0.04f, chromaticMax = 0.30f,
        motionBlurMax = 0.25f
    };

    private static Values Cinematic => new Values
    {
        bloomIntensity = 0.80f, bloomThreshold = 0.9f, bloomScatter = 0.75f,
        contrast = 18f, saturation = 15f, exposure = 0.2f,
        vignette = 0.35f, vignetteGain = 0.15f,
        chromaticBase = 0.08f, chromaticMax = 0.45f,
        motionBlurMax = 0.40f
    };

    private Values current;
    private bool enhancementsOn;
    private float speedSmoothed;

    // komponen Volume
    private Volume volume;
    private Bloom bloom;
    private Tonemapping tonemapping;
    private ColorAdjustments colorAdjustments;
    private Vignette vignette;
    private ChromaticAberration chromatic;
    private MotionBlur motionBlur;

    // nilai asli untuk dikembalikan
    private UniversalAdditionalCameraData cameraData;
    private bool origPostProcessing;
    private AntialiasingMode origAntialiasing;
    private AntialiasingQuality origAntialiasingQuality;
    private AmbientMode origAmbientMode;
    private Color origAmbientSky, origAmbientEquator, origAmbientGround, origAmbientLight;
    private bool origFog;
    private FogMode origFogMode;
    private Color origFogColor;
    private float origFogDensity;

    private Light headlight;

    private void Awake()
    {
        if (drone == null) drone = FindFirstObjectByType<FPVRacingDrone>();

        if (targetCamera == null)
        {
            if (drone != null) targetCamera = drone.GetComponentInChildren<Camera>();
            if (targetCamera == null) targetCamera = Camera.main;
        }

        SaveOriginals();
        BuildVolume();
        BuildHeadlight();
        Apply(preset != Preset.Off);
    }

    private void OnDestroy()
    {
        // kembalikan pengaturan lingkungan supaya tidak "bocor" ke scene lain
        Restore();
    }

    private void Update()
    {
        if (allowRuntimeToggle && Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            if (preset == Preset.Off) preset = Preset.Balanced;
            Apply(!enhancementsOn);
        }

        if (!enhancementsOn) return;

        float speed01 = drone != null ? Mathf.Clamp01(drone.CurrentSpeedKmh / Mathf.Max(1f, speedForMaxEffect)) : 0f;
        speedSmoothed = Mathf.Lerp(speedSmoothed, speed01, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));

        motionBlur.intensity.value = Mathf.Clamp01(current.motionBlurMax * motionBlurScale * speedSmoothed);
        chromatic.intensity.value = Mathf.Clamp01(Mathf.Lerp(current.chromaticBase, current.chromaticMax, speedSmoothed) * chromaticScale);
        vignette.intensity.value = Mathf.Clamp01(current.vignette + current.vignetteGain * speedSmoothed);
    }

    // ------------------------------------------------------------------

    private void Apply(bool on)
    {
        enhancementsOn = on;
        current = preset == Preset.Cinematic ? Cinematic : Balanced;

        if (volume != null) volume.enabled = on;

        if (on)
        {
            ConfigureVolume();
            ApplyCamera();
            ApplyEnvironment();
        }
        else
        {
            Restore();
        }

        if (headlight != null) headlight.enabled = on && addDroneHeadlight;
    }

    private void BuildVolume()
    {
        GameObject go = new GameObject("GraphicsEnhancer_Volume");
        go.transform.SetParent(transform, false);

        volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 50f;      // lebih tinggi dari Global Volume bawaan, tapi hanya mengganti efek yang kita atur
        volume.weight = 1f;

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;

        bloom = profile.Add<Bloom>(true);
        tonemapping = profile.Add<Tonemapping>(true);
        colorAdjustments = profile.Add<ColorAdjustments>(true);
        vignette = profile.Add<Vignette>(true);
        chromatic = profile.Add<ChromaticAberration>(true);
        motionBlur = profile.Add<MotionBlur>(true);
    }

    private void ConfigureVolume()
    {
        bloom.threshold.Override(current.bloomThreshold);
        bloom.intensity.Override(current.bloomIntensity);
        bloom.scatter.Override(current.bloomScatter);

        tonemapping.mode.Override(TonemappingMode.ACES);

        colorAdjustments.postExposure.Override(current.exposure);
        colorAdjustments.contrast.Override(current.contrast);
        colorAdjustments.saturation.Override(current.saturation);

        vignette.intensity.Override(current.vignette);
        vignette.smoothness.Override(0.4f);

        chromatic.intensity.Override(current.chromaticBase);
        motionBlur.intensity.Override(0f);
    }

    private void ApplyCamera()
    {
        if (cameraData == null) return;

        cameraData.renderPostProcessing = true;   // tanpa ini efek Volume tidak muncul
        if (enableAntiAliasing)
        {
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
        }
    }

    private void ApplyEnvironment()
    {
        if (adjustAmbient)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
        }

        if (useFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }
    }

    private void BuildHeadlight()
    {
        if (!addDroneHeadlight || targetCamera == null) return;

        GameObject go = new GameObject("Drone_Headlight");
        go.transform.SetParent(targetCamera.transform, false);

        headlight = go.AddComponent<Light>();
        headlight.type = LightType.Spot;
        headlight.spotAngle = 90f;
        headlight.innerSpotAngle = 35f;
        headlight.range = headlightRange;
        headlight.intensity = headlightIntensity;
        headlight.color = new Color(1f, 0.97f, 0.90f);
        headlight.shadows = LightShadows.None;   // tanpa bayangan supaya ringan
    }

    // ------------------------------------------------------------------

    private void SaveOriginals()
    {
        if (targetCamera != null)
        {
            cameraData = targetCamera.GetUniversalAdditionalCameraData();
            origPostProcessing = cameraData.renderPostProcessing;
            origAntialiasing = cameraData.antialiasing;
            origAntialiasingQuality = cameraData.antialiasingQuality;
        }

        origAmbientMode = RenderSettings.ambientMode;
        origAmbientSky = RenderSettings.ambientSkyColor;
        origAmbientEquator = RenderSettings.ambientEquatorColor;
        origAmbientGround = RenderSettings.ambientGroundColor;
        origAmbientLight = RenderSettings.ambientLight;

        origFog = RenderSettings.fog;
        origFogMode = RenderSettings.fogMode;
        origFogColor = RenderSettings.fogColor;
        origFogDensity = RenderSettings.fogDensity;
    }

    private void Restore()
    {
        if (cameraData != null)
        {
            cameraData.renderPostProcessing = origPostProcessing;
            cameraData.antialiasing = origAntialiasing;
            cameraData.antialiasingQuality = origAntialiasingQuality;
        }

        RenderSettings.ambientMode = origAmbientMode;
        RenderSettings.ambientSkyColor = origAmbientSky;
        RenderSettings.ambientEquatorColor = origAmbientEquator;
        RenderSettings.ambientGroundColor = origAmbientGround;
        RenderSettings.ambientLight = origAmbientLight;

        RenderSettings.fog = origFog;
        RenderSettings.fogMode = origFogMode;
        RenderSettings.fogColor = origFogColor;
        RenderSettings.fogDensity = origFogDensity;
    }
}
