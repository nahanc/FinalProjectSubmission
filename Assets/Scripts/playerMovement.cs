
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class playerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 15f;

    [Header("Mouse Aiming")]
    public Camera mainCamera;

    private Rigidbody rb;
    private Vector3 movement;
    private Vector3 mouseDirection;
    private Quaternion targetRotation;

    [Header("Dash")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 5f;

    private bool isDashing;
    private float nextDashTime;
    private Vector3 dashDirection;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;

        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ |
            RigidbodyConstraints.FreezePositionY;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (mainCamera == null)
            mainCamera = Camera.main;

        targetRotation = rb.rotation;
    }

    void Update()
    {
        // Get movement input
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        movement = new Vector3(
            horizontal,
            0f,
            vertical
        ).normalized;

        AimAtMouse();

        // Dash input
        if (Input.GetKeyDown(KeyCode.LeftShift) &&
            Time.time >= nextDashTime &&
            !isDashing)
        {
            StartCoroutine(Dash());
        }
    }

    void FixedUpdate()
    {
        // Rotate using physics
        rb.MoveRotation(
            Quaternion.Slerp(
                rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            )
        );

        // Dash movement
        if (isDashing)
        {
            rb.velocity = dashDirection * dashSpeed;
            return;
        }

        // Normal physics movement
        Vector3 velocity = movement * moveSpeed;

        rb.velocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );
    }

    void AimAtMouse()
    {
        if (mainCamera == null)
            return;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        Plane groundPlane = new Plane(
            Vector3.up,
            new Vector3(0f, transform.position.y, 0f)
        );

        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 target = ray.GetPoint(distance);

            mouseDirection = target - transform.position;
            mouseDirection.y = 0f;

            if (mouseDirection.sqrMagnitude > 0.01f)
            {
                targetRotation = Quaternion.LookRotation(mouseDirection);
            }
        }
    }

    IEnumerator Dash()
    {
        isDashing = true;

        nextDashTime = Time.time + dashCooldown;

        dashDirection = movement;

        // Dash forward if standing still
        if (dashDirection.sqrMagnitude < 0.01f)
        {
            dashDirection = transform.forward;
        }

        // Ignore enemy collisions during dash
        Physics.IgnoreLayerCollision(
            gameObject.layer,
            LayerMask.NameToLayer("EnemyProjectile"),
            true
        );

        Physics.IgnoreLayerCollision(
            gameObject.layer,
            LayerMask.NameToLayer("Enemy"),
            true
        );

        yield return new WaitForSeconds(dashDuration);

        // Restore enemy collisions
        Physics.IgnoreLayerCollision(
            gameObject.layer,
            LayerMask.NameToLayer("EnemyProjectile"),
            false
        );

        Physics.IgnoreLayerCollision(
            gameObject.layer,
            LayerMask.NameToLayer("Enemy"),
            false
        );

        isDashing = false;
    }
}
