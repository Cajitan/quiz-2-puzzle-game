using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 7f;
    public float turnSpeed = 14f;

    [Header("Character Visuals")]
    public Transform visualModel;
    public float hoverAmplitude = 0.06f;
    public float hoverFrequency = 3.5f;
    public float moveTiltAngle = 10f;

    private Rigidbody rb;
    private Vector3 movement;
    private Vector3 startPosition;
    private Vector3 visualBaseLocalPos;
    private bool movementEnabled = true;

    public Vector3 StartPosition => startPosition;
    public bool MovementEnabled => movementEnabled;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;

        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.FreezePositionY |
                         RigidbodyConstraints.FreezeRotation;

        if (visualModel == null && transform.childCount > 0)
        {
            visualModel = transform.GetChild(0);
        }

        if (visualModel != null)
        {
            visualBaseLocalPos = visualModel.localPosition;
        }
    }

    void Update()
    {
        if (!movementEnabled || !GameManager.IsGameplayActive)
        {
            movement = Vector3.zero;
            return;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            vertical += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            vertical -= 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            horizontal -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            horizontal += 1f;

        movement = new Vector3(horizontal, 0f, vertical);
        if (movement.sqrMagnitude > 1f)
        {
            movement.Normalize();
        }

        UpdateVisualAnimation();
    }

    void FixedUpdate()
    {
        if (!movementEnabled || !GameManager.IsGameplayActive)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        rb.linearVelocity = Vector3.zero;

        if (movement.sqrMagnitude > 0.0001f)
        {
            Vector3 newPosition = rb.position + movement * moveSpeed * Time.fixedDeltaTime;
            rb.MovePosition(newPosition);
        }
    }

    private void UpdateVisualAnimation()
    {
        if (visualModel == null)
            return;

        float bob = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
        visualModel.localPosition = visualBaseLocalPos + new Vector3(0f, bob, 0f);

        if (movement.sqrMagnitude > 0.01f)
        {
            Quaternion facing = Quaternion.LookRotation(movement, Vector3.up);
            Quaternion tilt = Quaternion.Euler(moveTiltAngle, 0f, 0f);
            Quaternion targetRot = facing * tilt;
            visualModel.localRotation = Quaternion.Slerp(
                visualModel.localRotation,
                targetRot,
                turnSpeed * Time.deltaTime
            );
        }
        else
        {
            Vector3 euler = visualModel.localRotation.eulerAngles;
            Quaternion upright = Quaternion.Euler(0f, euler.y, 0f);
            visualModel.localRotation = Quaternion.Slerp(
                visualModel.localRotation,
                upright,
                turnSpeed * Time.deltaTime
            );
        }
    }

    public void SetMovementEnabled(bool enabled)
    {
        movementEnabled = enabled;
        if (!enabled)
        {
            movement = Vector3.zero;
            if (rb != null)
                rb.linearVelocity = Vector3.zero;
        }
    }

    public void ResetToStart()
    {
        movement = Vector3.zero;
        movementEnabled = true;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.position = startPosition;
        }
        transform.position = startPosition;
    }
}
