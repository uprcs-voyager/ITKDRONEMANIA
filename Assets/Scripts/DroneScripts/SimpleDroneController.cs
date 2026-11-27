using UnityEngine;
using UnityEngine.InputSystem;

// Kontrol "simple" ala game FPS: stik kiri = bergerak, stik kanan = menengok.
// Dipasang di PlayerDrone (objek yang sama dengan FPVRacingDrone).
// Kontrol default (Acro/PID) tetap ada. Tekan tombol toggle untuk berpindah saat bermain.
//
// Gamepad : stik kiri = maju/mundur/kiri/kanan
//           stik kanan kiri-kanan = putar arah hadap, atas-bawah = menengok atas/bawah
//           R2 = naik, L2 = turun, R1 = boost, tekan stik kanan (R3) = pandangan kembali lurus
//           View/Select = ganti jenis kontrol
// Keyboard: WASD = bergerak, panah = menengok, Space = naik, Ctrl kiri = turun,
//           Shift kiri = boost, C = pandangan lurus, F2 = ganti jenis kontrol
[DefaultExecutionOrder(200)] // dijalankan setelah FPVCameraRig supaya rotasi kamera tidak ditimpa
[RequireComponent(typeof(Rigidbody))]
public class SimpleDroneController : MonoBehaviour
{
    [Header("Mode Kontrol")]
    [Tooltip("Centang untuk memulai game dengan kontrol simple.")]
    [SerializeField] private bool useSimpleControls = false;
    [SerializeField] private Key toggleKey = Key.F2;
    [Tooltip("Tombol View/Select pada gamepad juga bisa dipakai untuk berganti kontrol.")]
    [SerializeField] private bool toggleWithGamepadSelect = true;
    [SerializeField] private bool showModeHint = true;

    [Header("Referensi (boleh kosong, dicari otomatis)")]
    [SerializeField] private FPVRacingDrone defaultController;
    [SerializeField] private Transform cameraTransform;

    [Header("Gerak")]
    [Tooltip("Kecepatan maksimum (m/s). 14 m/s kira-kira 50 km/jam.")]
    [SerializeField] private float maxSpeed = 14f;
    [SerializeField] private float boostMultiplier = 1.8f;
    [Tooltip("Kecepatan naik/turun (m/s).")]
    [SerializeField] private float verticalSpeed = 6f;
    [Tooltip("Seberapa cepat drone mencapai kecepatan target (m/s kuadrat).")]
    [SerializeField] private float acceleration = 18f;
    [Tooltip("Seberapa cepat drone berhenti saat stik dilepas (m/s kuadrat).")]
    [SerializeField] private float braking = 24f;
    [Tooltip("Aktif: maju mengikuti arah pandangan (menengok ke atas lalu maju = naik). Nonaktif: maju selalu mendatar.")]
    [SerializeField] private bool flyAlongLookDirection = false;

    [Header("Kemiringan Bodi (hanya tampilan)")]
    [SerializeField] private float maxTilt = 18f;
    [SerializeField] private float tiltSmoothing = 8f;

    [Header("Pandangan (stik kanan)")]
    [Tooltip("Kecepatan memutar arah hadap (derajat/detik) saat stik penuh.")]
    [SerializeField] private float turnSpeed = 140f;
    [Tooltip("Kecepatan menengok atas/bawah (derajat/detik) saat stik penuh.")]
    [SerializeField] private float lookPitchSpeed = 90f;
    [SerializeField] private float maxLookUp = 60f;
    [SerializeField] private float maxLookDown = 70f;
    [Tooltip("1 = linear. Makin besar, gerakan kecil di stik makin halus dan ujung stik makin cepat.")]
    [Range(1f, 3f)]
    [SerializeField] private float lookCurve = 1.8f;
    [Tooltip("Keyboard bersifat digital, jadi kecepatan menengok dikalikan nilai ini.")]
    [Range(0.2f, 1f)]
    [SerializeField] private float keyboardLookScale = 0.6f;

    [Header("Input")]
    [Range(0f, 0.4f)]
    [SerializeField] private float stickDeadband = 0.12f;
    [Tooltip("Tukar fungsi stik: kiri = menengok, kanan = bergerak (berguna kalau salah satu stik bermasalah).")]
    [SerializeField] private bool swapSticks = false;

    private Rigidbody rb;

    private Vector2 moveInput;
    private Vector2 lookInput;
    private float climbInput;
    private bool boostInput;

    private float yaw;
    private float lookPitch;
    private float tiltPitch;
    private float tiltRoll;

    private float telemetryThrottle;
    private float hintTimer;
    private GUIStyle hintStyle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (defaultController == null) defaultController = GetComponent<FPVRacingDrone>();

        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }
    }

    private void Start()
    {
        ApplyMode(useSimpleControls, true);
    }

    private void OnDisable()
    {
        // Kembalikan semuanya ke kontrol default kalau script ini dimatikan
        if (defaultController != null) defaultController.ExternalControl = false;
        if (cameraTransform != null)
        {
            FPVCameraRig rig = cameraTransform.GetComponentInParent<FPVCameraRig>();
            if (rig != null) rig.enabled = true;
        }
        if (rb != null) rb.useGravity = true;
    }

    private void Update()
    {
        HandleToggle();

        if (hintTimer > 0f) hintTimer -= Time.unscaledDeltaTime;

        if (!useSimpleControls) return;

        ReadInput();
        UpdateLook();
        FeedTelemetry();
    }

    private void FixedUpdate()
    {
        if (!useSimpleControls || rb.isKinematic) return;

        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);

        Vector3 forward = flyAlongLookDirection
            ? Quaternion.Euler(lookPitch, yaw, 0f) * Vector3.forward
            : heading * Vector3.forward;
        Vector3 right = heading * Vector3.right;

        float speed = maxSpeed * (boostInput ? boostMultiplier : 1f);
        Vector3 desiredVelocity = (forward * moveInput.y + right * moveInput.x) * speed
                                  + Vector3.up * (climbInput * verticalSpeed);

        bool hasInput = moveInput.sqrMagnitude > 0.0025f || Mathf.Abs(climbInput) > 0.05f;
        float rate = hasInput ? acceleration : braking;
        rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, desiredVelocity, rate * Time.fixedDeltaTime);

        // Bodi miring mengikuti arah gerak (hanya untuk tampilan)
        Vector3 localVelocity = Quaternion.Inverse(heading) * rb.linearVelocity;
        float targetPitch = Mathf.Clamp(localVelocity.z / maxSpeed, -1f, 1f) * maxTilt;   // maju = hidung menunduk
        float targetRoll = -Mathf.Clamp(localVelocity.x / maxSpeed, -1f, 1f) * maxTilt;   // kanan = miring ke kanan

        float k = 1f - Mathf.Exp(-tiltSmoothing * Time.fixedDeltaTime);
        tiltPitch = Mathf.Lerp(tiltPitch, targetPitch, k);
        tiltRoll = Mathf.Lerp(tiltRoll, targetRoll, k);

        rb.angularVelocity = Vector3.zero;
        rb.MoveRotation(Quaternion.Euler(tiltPitch, yaw, tiltRoll));
    }

    private void LateUpdate()
    {
        if (!useSimpleControls || cameraTransform == null) return;

        // Kamera selalu tegak (horizon rata) dan hanya mengikuti arah hadap + menengok atas/bawah
        cameraTransform.rotation = Quaternion.Euler(lookPitch, transform.eulerAngles.y, 0f);
    }

    // ------------------------------------------------------------------
    // Pergantian mode
    // ------------------------------------------------------------------

    private void HandleToggle()
    {
        bool pressed = false;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb[toggleKey].wasPressedThisFrame) pressed = true;

        Gamepad pad = Gamepad.current;
        if (toggleWithGamepadSelect && pad != null && pad.selectButton.wasPressedThisFrame) pressed = true;

        if (pressed) ApplyMode(!useSimpleControls, false);
    }

    private void ApplyMode(bool simple, bool initial)
    {
        useSimpleControls = simple;

        if (defaultController != null) defaultController.ExternalControl = simple;

        if (simple)
        {
            rb.useGravity = false;
            yaw = transform.eulerAngles.y;
            lookPitch = 0f;
            tiltPitch = 0f;
            tiltRoll = 0f;
            if (!rb.isKinematic) rb.angularVelocity = Vector3.zero;
        }
        else
        {
            rb.useGravity = true;
            if (!rb.isKinematic) rb.angularVelocity = Vector3.zero;
        }

        if (!initial) hintTimer = 2.5f;
    }

    // ------------------------------------------------------------------
    // Input
    // ------------------------------------------------------------------

    private void ReadInput()
    {
        Vector2 kbMove = Vector2.zero;
        Vector2 kbLook = Vector2.zero;
        float kbClimb = 0f;
        bool kbBoost = false;
        bool kbRecenter = false;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            kbMove = new Vector2(Axis(kb.dKey.isPressed, kb.aKey.isPressed), Axis(kb.wKey.isPressed, kb.sKey.isPressed));
            kbLook = new Vector2(Axis(kb.rightArrowKey.isPressed, kb.leftArrowKey.isPressed),
                                 Axis(kb.upArrowKey.isPressed, kb.downArrowKey.isPressed)) * keyboardLookScale;
            kbClimb = Axis(kb.spaceKey.isPressed, kb.leftCtrlKey.isPressed);
            kbBoost = kb.leftShiftKey.isPressed;
            kbRecenter = kb.cKey.wasPressedThisFrame;
        }

        Vector2 padMove = Vector2.zero;
        Vector2 padLook = Vector2.zero;
        float padClimb = 0f;
        bool padBoost = false;
        bool padRecenter = false;

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 left = pad.leftStick.ReadValue();
            Vector2 right = pad.rightStick.ReadValue();

            Vector2 moveStick = swapSticks ? right : left;
            Vector2 lookStick = swapSticks ? left : right;

            padMove = new Vector2(Deadband(moveStick.x), Deadband(moveStick.y));
            padLook = new Vector2(Deadband(lookStick.x), Deadband(lookStick.y));
            padClimb = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            padBoost = pad.rightShoulder.isPressed;
            padRecenter = pad.rightStickButton.wasPressedThisFrame;
        }

        // Keyboard diutamakan kalau ada tombol yang sedang ditekan, selain itu pakai gamepad
        moveInput = Vector2.ClampMagnitude(kbMove.sqrMagnitude > 0f ? kbMove : padMove, 1f);
        lookInput = kbLook.sqrMagnitude > 0f ? kbLook : padLook;
        climbInput = Mathf.Abs(kbClimb) > 0f ? kbClimb : padClimb;
        boostInput = kbBoost || padBoost;

        if (kbRecenter || padRecenter) lookPitch = 0f;
    }

    private void UpdateLook()
    {
        float yawInput = Curve(lookInput.x);
        float pitchInput = Curve(lookInput.y);

        yaw += yawInput * turnSpeed * Time.deltaTime;

        // Stik ke atas = menengok ke atas. Di Unity, rotasi X negatif = menengok ke atas.
        lookPitch = Mathf.Clamp(lookPitch - pitchInput * lookPitchSpeed * Time.deltaTime, -maxLookUp, maxLookDown);
    }

    // Beri tahu FPVRacingDrone nilai "throttle" supaya OSD, suara motor, dan baling-baling tetap hidup
    private void FeedTelemetry()
    {
        if (defaultController == null) return;

        float speed01 = Mathf.Clamp01(rb.linearVelocity.magnitude / (maxSpeed * boostMultiplier));
        float target = Mathf.Clamp01(0.12f + speed01 * 0.65f + Mathf.Abs(climbInput) * 0.15f);

        telemetryThrottle = Mathf.Lerp(telemetryThrottle, target, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        defaultController.SetExternalThrottle(telemetryThrottle);
    }

    private float Deadband(float value)
    {
        float abs = Mathf.Abs(value);
        if (abs <= stickDeadband) return 0f;
        return Mathf.Sign(value) * Mathf.Min((abs - stickDeadband) / (1f - stickDeadband), 1f);
    }

    private float Curve(float value)
    {
        return Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), lookCurve);
    }

    private static float Axis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }

    // ------------------------------------------------------------------
    // Petunjuk di layar
    // ------------------------------------------------------------------

    private void OnGUI()
    {
        if (!showModeHint) return;
        if (Event.current.type != EventType.Repaint) return;

        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
        }

        string modeName = useSimpleControls ? "SIMPLE" : "DEFAULT (ACRO)";
        string text = "KONTROL: " + modeName + "   [" + toggleKey + " / VIEW = GANTI]";

        GUI.color = hintTimer > 0f ? new Color(1f, 0.9f, 0.2f, 1f) : new Color(1f, 1f, 1f, 0.55f);
        hintStyle.fontSize = hintTimer > 0f ? 20 : 14;
        GUI.Label(new Rect(30, 18, 700, 30), text, hintStyle);
        GUI.color = Color.white;
    }
}
