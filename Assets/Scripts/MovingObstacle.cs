using UnityEngine;
using UnityEngine.SceneManagement;

public class MovingObstacle : MonoBehaviour
{
    public enum MovementDirection
    {
        LeftRight,
        FrontBack
    }

    [Header("Movement")]
    public MovementDirection movementDirection = MovementDirection.LeftRight;
    public float moveDistance = 3f;
    public float moveSpeed = 2f;
    public float phaseOffset = 0f;

    [Header("Rotation")]
    public float rotationSpeed = 180f;

    [Header("Debug Ray")]
    public float rayLength = 2f;
    public float rayThickness = 0.08f;
    public Color rayColor = Color.red;

    private Vector3 startPosition;
    private float elapsedTime = 0f;

    void Start()
    {
        startPosition = transform.position;
        elapsedTime = phaseOffset;
    }

    void Update()
    {
        if (!GameManager.IsGameplayActive)
            return;

        elapsedTime += Time.deltaTime;

        if (moveDistance > 0.001f && moveSpeed > 0.001f)
        {
            float phase = elapsedTime * moveSpeed;
            float movement = Mathf.PingPong(phase, moveDistance * 2f) - moveDistance;
            transform.position = startPosition + GetMovementAxis() * movement;
        }

        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime);
    }

    Vector3 GetMovementAxis()
    {
        return movementDirection == MovementDirection.LeftRight
            ? Vector3.right
            : Vector3.forward;
    }

    void OnDrawGizmos()
    {
        float phase = Application.isPlaying ? elapsedTime * moveSpeed : phaseOffset * moveSpeed;
        Vector3 axis = GetMovementAxis();
        Vector3 direction = Mathf.Cos(phase) >= 0f ? axis : -axis;
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        Vector3 endpoint = origin + direction * rayLength;

        Gizmos.color = rayColor;
        Gizmos.DrawLine(origin, endpoint);
        Gizmos.DrawSphere(endpoint, rayThickness);
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleHit(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.gameObject);
    }

    private void HandleHit(GameObject hitObject)
    {
        if (!GameManager.IsGameplayActive)
            return;

        bool isPlayer = hitObject.CompareTag("Player") ||
                        hitObject.GetComponentInParent<PlayerController>() != null;

        if (!isPlayer)
            return;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver("Hit a Red Obstacle!");
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
