using UnityEngine;
using UnityEngine.SceneManagement;

public class MovingSpikes : MonoBehaviour
{
    [Header("Movement")]
    public float moveDistance = 2f;
    public float moveSpeed = 2f;
    public float phaseOffset = 0f;

    [Header("Direction")]
    public bool startMovingUp = true;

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
        float direction = startMovingUp ? 1f : -1f;
        float movement = Mathf.PingPong(elapsedTime * moveSpeed, moveDistance) * direction;
        transform.position = startPosition + Vector3.up * movement;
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
            GameManager.Instance.TriggerGameOver("Hit a Yellow Obstacle!");
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
