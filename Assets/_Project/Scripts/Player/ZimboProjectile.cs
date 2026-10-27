
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class ZimboProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    public float speed = 16f;
    public float lifetime = 3f;
    public float damage = 10f;

    private Rigidbody rb;
    private Vector3 direction;
    private Transform owner;
    private bool initialized;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.isKinematic = true;
        rb.useGravity = false;

        GetComponent<Collider>().isTrigger = true;
    }

    public void Initialize(
        Vector3 shootDirection,
        Transform shooter
    )
    {
        direction = shootDirection;
        direction.y = 0f;
        direction.Normalize();

        owner = shooter;
        initialized = true;

        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        if (!initialized)
            return;

        rb.MovePosition(
            rb.position +
            direction * speed * Time.fixedDeltaTime
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        if (owner &&
            other.transform.root == owner.root)
            return;

        if (other.isTrigger)
            return;

        Destroy(gameObject);
    }
}
