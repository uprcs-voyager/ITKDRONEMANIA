using UnityEngine;

public enum CollectibleId
{
    Scoopy,
    KipasAngin4Kepala,
    LanyardLenin
}

public class CollectibleItem : MonoBehaviour
{
    [Header("Identitas Collectible")]
    [SerializeField] private CollectibleId collectibleId;

    private bool isCollected = false;

    private void Awake()
    { 
        // Memastikan collider pada objek ini atau child-nya berstatus Is Trigger
        Collider col = GetComponentInChildren<Collider>();
        if (col == null)
        {
            Debug.LogWarning($"[CollectibleItem] Tidak ditemukan Collider pada '{gameObject.name}'.", this);
        }
        else if (!col.isTrigger)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected) return;

        // can be -> Deteksi komponen FPVRacingDrone pada parent collider
        // Aman meskipun drone memiliki beberapa child collider
        if (other.GetComponentInParent<FPVRacingDrone>() == null) return;

        if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.FreeRoam)
        {
            isCollected = true;
            GameManager.Instance.RegisterCollectibleFound(collectibleId);
            gameObject.SetActive(false);
        }
    }
}