using UnityEngine;
using UnityEngine.InputSystem;

public class DroneEquipmentController : MonoBehaviour
{
    [Header("Level 2: Senter Drone")]
    [SerializeField] private GameObject senterObject;
    [SerializeField] private Light senterSpotLight;
    [SerializeField] private bool startLightOn = true;

    [Header("Level 3: Modified Mini M270 MLRS")]
    [SerializeField] private GameObject mlrsObject;

    private bool hasSenterEquipped = false;
    private bool isLightOn = false;

    private void Start()
    {
        // 1. Cek status Senter (Level 2)
        hasSenterEquipped = ProgressionManager.IsSenterEquipped();
        if (senterObject != null)
        {
            senterObject.SetActive(hasSenterEquipped);
        }

        if (senterSpotLight == null && senterObject != null)
        {
            senterSpotLight = senterObject.GetComponentInChildren<Light>(true);
        }

        isLightOn = hasSenterEquipped && startLightOn;
        if (senterSpotLight != null)
        {
            senterSpotLight.enabled = isLightOn;
        }

        // 2. Cek status MLRS (Level 3)
        bool hasMLRSEquipped = ProgressionManager.IsMLRSEquipped();
        if (mlrsObject != null)
        {
            mlrsObject.SetActive(hasMLRSEquipped);
        }
    }

    private void Update()
    {
        if (!hasSenterEquipped) return;

        // Jangan proses input jika game sedang pause atau sudah selesai (menghindari bentrok tombol B di PauseMenu)
        if (Mathf.Approximately(Time.timeScale, 0f)) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive) return;

        Gamepad pad = Gamepad.current;
        Keyboard kb = Keyboard.current;

        bool togglePressed = (kb != null && kb.bKey.wasPressedThisFrame)
                          || (pad != null && pad.buttonEast.wasPressedThisFrame);

        if (togglePressed)
        {
            ToggleFlashlight();
        }
    }

    public void ToggleFlashlight()
    {
        isLightOn = !isLightOn;
        if (senterSpotLight != null)
        {
            senterSpotLight.enabled = isLightOn;
        }
    }
}