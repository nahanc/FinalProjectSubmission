
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class enemyAttack : MonoBehaviour
{
    public enum EnemyState
    {
        Approach,
        Telegraph,
        Attack,
        Retreat
    }

    [Header("References")]
    public Transform player;
    public GameObject projectilePrefab;
    public Renderer enemyRenderer;
    public Camera mainCamera;

    [Header("Movement")]
    public float moveSpeed = 2.5f;
    public float stoppingDistance = 10f;
    public float retreatSpeed = 4f;
    public float retreatDistance = 3f;
    public float rotationSpeed = 8f;

    [Header("Wall Detection")]
    public LayerMask wallLayer;
    public float lineOfSightHeight = 1f;

    [Header("Attack")]
    public float attackInterval = 2f;
    public float warningTime = 0.7f;

    [Header("Projectile")]
    public float projectileSpeed = 8f;
    public float spawnDistance = 0.8f;
    public float damage = 1f;

    [Header("Colors")]
    public Color normalColor = Color.red;
    public Color warningColor = Color.yellow;
    public Color retreatColor = Color.magenta;

    private Rigidbody rb;

    private EnemyState currentState = EnemyState.Approach;

    private float nextAttackTime;
    private float retreatTimer;
    private float retreatDuration = 0.8f;

    private Quaternion targetRotation;

    private bool IsOnScreen()
    {
        if (mainCamera == null)
            return false;

        Plane[] planes =
            GeometryUtility.CalculateFrustumPlanes(mainCamera);

        Collider enemyCollider = GetComponent<Collider>();

        if (enemyCollider == null)
            return false;

        return GeometryUtility.TestPlanesAABB(
            planes,
            enemyCollider.bounds
        );
    }

    // Check whether a wall blocks the enemy's view
    private bool HasLineOfSight()
    {
        if (player == null)
            return false;

        Vector3 origin =
            transform.position +
            Vector3.up * lineOfSightHeight;

        Vector3 target =
            player.position +
            Vector3.up * lineOfSightHeight;

        Vector3 direction = target - origin;

        float distance = direction.magnitude;

        if (distance <= 0.01f)
            return true;

        direction.Normalize();

        bool wallDetected = Physics.Raycast(
            origin,
            direction,
            distance,
            wallLayer,
            QueryTriggerInteraction.Ignore
        );

        return !wallDetected;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;

        rb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode =
            CollisionDetectionMode.Continuous;

        if (enemyRenderer == null)
            enemyRenderer = GetComponentInChildren<Renderer>();

        nextAttackTime = Time.time + attackInterval;

        targetRotation = rb.rotation;

        SetState(EnemyState.Approach);

        Debug.Log("ENEMY AI READY!");
    }

    void Update()
    {
        if (player == null)
            return;

        FacePlayer();

        switch (currentState)
        {
            case EnemyState.Approach:

                if (IsOnScreen() &&
                    Time.time >= nextAttackTime &&
                    HasLineOfSight())
                {
                    SetState(EnemyState.Telegraph);
                }

                break;

            case EnemyState.Telegraph:
                break;

            case EnemyState.Attack:
                break;

            case EnemyState.Retreat:

                if (Time.time >= retreatTimer)
                {
                    nextAttackTime =
                        Time.time + attackInterval;

                    SetState(EnemyState.Approach);
                }

                break;
        }
    }

    void FixedUpdate()
    {
        if (player == null)
            return;

        // Physics-based rotation
        rb.MoveRotation(
            Quaternion.Slerp(
                rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            )
        );

        switch (currentState)
        {
            case EnemyState.Approach:
                ApproachPlayer();
                break;

            case EnemyState.Telegraph:
            case EnemyState.Attack:
                rb.velocity = Vector3.zero;
                break;

            case EnemyState.Retreat:
                RetreatFromPlayer();
                break;
        }
    }

    void FacePlayer()
    {
        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        targetRotation = Quaternion.LookRotation(direction);
    }

    void ApproachPlayer()
    {
        Vector3 direction =
            player.position - rb.position;

        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance > stoppingDistance)
        {
            rb.velocity =
                direction.normalized * moveSpeed;
        }
        else
        {
            rb.velocity = Vector3.zero;
        }
    }

    void RetreatFromPlayer()
    {
        Vector3 direction =
            rb.position - player.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            rb.velocity =
                direction.normalized * retreatSpeed;
        }
        else
        {
            rb.velocity = Vector3.zero;
        }
    }

    void SetState(EnemyState newState)
    {
        currentState = newState;

        if (enemyRenderer != null)
        {
            switch (newState)
            {
                case EnemyState.Approach:
                    enemyRenderer.material.color =
                        normalColor;
                    break;

                case EnemyState.Telegraph:
                    enemyRenderer.material.color =
                        warningColor;
                    break;

                case EnemyState.Attack:
                    enemyRenderer.material.color =
                        Color.white;
                    break;

                case EnemyState.Retreat:
                    enemyRenderer.material.color =
                        retreatColor;
                    break;
            }
        }

        Debug.Log("ENEMY STATE: " + newState);

        if (newState == EnemyState.Telegraph)
        {
            StartCoroutine(AttackSequence());
        }
    }

    IEnumerator AttackSequence()
    {
        yield return new WaitForSeconds(warningTime);

        if (currentState != EnemyState.Telegraph)
            yield break;

        // Check again in case a wall blocks the shot
        if (!HasLineOfSight())
        {
            nextAttackTime = Time.time + attackInterval;

            SetState(EnemyState.Approach);
            yield break;
        }

        SetState(EnemyState.Attack);

        ShootProjectile();

        yield return new WaitForSeconds(0.4f);

        if (currentState == EnemyState.Attack)
        {
            nextAttackTime =
                Time.time + attackInterval;

            SetState(EnemyState.Approach);
        }
    }

    void ShootProjectile()
    {
        if (player == null || projectilePrefab == null)
            return;

        // Final safety check
        if (!HasLineOfSight())
            return;

        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;
        direction.Normalize();

        Vector3 spawnPosition =
            transform.position +
            direction * spawnDistance;

        spawnPosition.y = player.position.y;

        GameObject projectileObject = Instantiate(
            projectilePrefab,
            spawnPosition,
            Quaternion.identity
        );

        projectile projectileScript =
            projectileObject.GetComponent<projectile>();

        if (projectileScript != null)
        {
            projectileScript.speed = projectileSpeed;
            projectileScript.damage = damage;

            projectileScript.Launch(
                direction,
                transform
            );
        }

        Debug.Log("ENEMY FIRED PROJECTILE!");
    }

    public void NotifyParried()
    {
        if (currentState == EnemyState.Retreat)
            return;

        Debug.Log("ENEMY PROJECTILE PARRIED!");

        StopAllCoroutines();

        retreatTimer = Time.time + retreatDuration;

        SetState(EnemyState.Retreat);
    }
}
