using UnityEngine;

public class LightweightRocketProjectile : MonoBehaviour
{
    [Header("Parameter Proyektil")]
    [SerializeField] private float maxLifetime = 3f;
    [SerializeField] private float hitRadius = 0.12f;

    [Header("Efek Ledakan (Isi dengan RocketExplosionPrefab)")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float explosionLifetime = 1.3f;

    private Transform ownerRoot;
    private Vector3 moveDirection;
    private float speed;
    private float spawnTime;
    private bool hasExploded = false;

    public void Initialize(Transform owner, Vector3 direction, float launchSpeed)
    {
        ownerRoot = owner;
        moveDirection = direction.normalized;
        speed = launchSpeed;
        spawnTime = Time.time;

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection);
        }
    }

    private void Update()
    {
        if (hasExploded) return;

        if (Time.time - spawnTime >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        float stepDistance = speed * Time.deltaTime;

        if (Physics.SphereCast(transform.position, hitRadius, moveDirection, out RaycastHit hit, stepDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (ownerRoot == null || !hit.transform.IsChildOf(ownerRoot))
            {
                Explode(hit.point, hit.normal);
                return;
            }
        }

        transform.position += moveDirection * stepDistance;
    }

    private void Explode(Vector3 hitPoint, Vector3 hitNormal)
    {
        hasExploded = true;

        if (explosionPrefab != null)
        {
            Vector3 spawnPos = hitPoint + hitNormal * 0.12f;
            Quaternion spawnRot = hitNormal.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(hitNormal)
                : Quaternion.identity;

            GameObject fx = Instantiate(explosionPrefab, spawnPos, spawnRot);
            Destroy(fx, explosionLifetime);
        }

        Destroy(gameObject);
    }
}