using UnityEngine;

public class HazardObstacle : MonoBehaviour
{
    public enum HazardType
    {
        RedObstacle,
        YellowObstacle,
        NeonBarrier,
        NeonBoundary
    }

    [Header("Hazard Settings")]
    public HazardType hazardType = HazardType.RedObstacle;
    public string customGameOverMessage = "";

    [Header("Optional Idle Animation")]
    public bool enablePulseScale = false;
    public float pulseSpeed = 3f;
    public float pulseAmount = 0.04f;

    private Vector3 baseScale;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (!enablePulseScale || !GameManager.IsGameplayActive)
            return;

        float factor = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        transform.localScale = baseScale * factor;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryTriggerHazard(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryTriggerHazard(collision.gameObject);
    }

    private void TryTriggerHazard(GameObject hitObject)
    {
        if (!GameManager.IsGameplayActive)
            return;

        bool isPlayer = hitObject.CompareTag("Player") ||
                        hitObject.GetComponentInParent<PlayerController>() != null;

        if (!isPlayer)
            return;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver(GetGameOverMessage());
        }
    }

    public string GetGameOverMessage()
    {
        if (!string.IsNullOrEmpty(customGameOverMessage))
            return customGameOverMessage;

        switch (hazardType)
        {
            case HazardType.RedObstacle:
                return "Hit a Red Obstacle!";
            case HazardType.YellowObstacle:
                return "Hit a Yellow Obstacle!";
            case HazardType.NeonBarrier:
                return "Touched a Neon Light Barrier!";
            case HazardType.NeonBoundary:
                return "Touched a Neon Boundary Line!";
            default:
                return "You hit a dangerous obstacle!";
        }
    }
}

