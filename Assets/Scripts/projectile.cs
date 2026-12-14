
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class projectile : MonoBehaviour
{
    public float speed = 30f;
    public float damage = 1f;
    public float lifetime = 8f;

    private Rigidbody rb;
    private Transform shooter;

    private bool reflected;
    private bool isPlayerProjectile;
    private bool hasHit;

    [Header("Projectile Colors")]
    public Color normalColor = Color.red;
    public Color parriedColor = Color.cyan;

    private Renderer projectileRenderer;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;
        rb.isKinematic = false;

        rb.constraints =
            RigidbodyConstraints.FreezePositionY;

        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        GetComponent<SphereCollider>().isTrigger = false;

        projectileRenderer =
            GetComponentInChildren<Renderer>();

        if (projectileRenderer != null)
            projectileRenderer.material.color = normalColor;
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    public void Launch(Vector3 direction, Transform owner)
    {
        shooter = owner;

        // Determine who fired the projectile
        isPlayerProjectile =
            owner != null &&
            owner.GetComponentInParent<enemyAttack>() == null;

        direction.y = 0f;
        direction.Normalize();

        rb.velocity = direction * speed;

        Debug.Log(
            isPlayerProjectile ?
            "PLAYER PROJECTILE LAUNCHED" :
            "ENEMY PROJECTILE LAUNCHED"
        );
    }

    // Physical collisions
    void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.collider);
    }

    // Also support trigger-based hitboxes, such as parry hitboxes
    void OnTriggerEnter(Collider other)
    {
        HandleHit(other);
    }

    void HandleHit(Collider other)
    {
        if (hasHit || other == null)
            return;

        // Ignore original shooter
        if (shooter != null &&
            other.transform.root == shooter.root)
        {
            return;
        }

        // Player parry
        playerParry parry =
            other.GetComponentInParent<playerParry>();

        if (parry != null && !isPlayerProjectile && !reflected)
        {
            if (parry.TryParry())
            {
                Reflect();
                return;
            }

            hasHit = true;

            Debug.Log("PLAYER HIT BY PROJECTILE!");

            Destroy(gameObject);
            return;
        }

        // Enemy damage
        enemyHealth enemy =
            other.GetComponentInParent<enemyHealth>();

        if (enemy != null && (isPlayerProjectile || reflected))
        {
            hasHit = true;

            enemy.TakeDamage(damage);

            Debug.Log("ENEMY HIT BY PROJECTILE!");

            Destroy(gameObject);
            return;
        }

        // Wall collision
        if (other.gameObject.layer ==
            LayerMask.NameToLayer("Wall"))
        {
            hasHit = true;

            Debug.Log("PROJECTILE HIT WALL!");

            Destroy(gameObject);
            return;
        }

        // Destroy on other solid impacts too
        if (!other.isTrigger)
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }

    void Reflect()
    {
        reflected = true;
        isPlayerProjectile = true;

        if (projectileRenderer != null)
            projectileRenderer.material.color = parriedColor;

        if (shooter == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 direction =
            shooter.position - transform.position;

        direction.y = 0f;
        direction.Normalize();

        rb.velocity = direction * speed * 1.5f;

        enemyAttack enemy =
            shooter.GetComponentInParent<enemyAttack>();

        if (enemy != null)
            enemy.NotifyParried();

        shooter = null;

        Debug.Log("PROJECTILE REFLECTED!");
    }
}
