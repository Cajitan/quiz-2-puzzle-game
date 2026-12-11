using UnityEngine;
using UnityEngine.SceneManagement;

public class EndObject : MonoBehaviour
{
    [Header("Goal Visual Animation")]
    public Transform beaconVisual;
    public float beaconRotateSpeed = 70f;
    public float beaconBobAmplitude = 0.15f;
    public float beaconBobSpeed = 2.5f;

    private Vector3 beaconBasePos;
    private bool triggered = false;

    void Start()
    {
        if (beaconVisual != null)
        {
            beaconBasePos = beaconVisual.localPosition;
        }
    }

    void Update()
    {
        if (beaconVisual != null && GameManager.IsGameplayActive)
        {
            beaconVisual.Rotate(Vector3.up * beaconRotateSpeed * Time.deltaTime, Space.World);
            float yOffset = Mathf.Sin(Time.time * beaconBobSpeed) * beaconBobAmplitude;
            beaconVisual.localPosition = beaconBasePos + new Vector3(0f, yOffset, 0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryComplete(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryComplete(collision.gameObject);
    }

    private void TryComplete(GameObject hitObject)
    {
        if (triggered || !GameManager.IsGameplayActive)
            return;

        bool isPlayer = hitObject.CompareTag("Player") ||
                        hitObject.GetComponentInParent<PlayerController>() != null;

        if (!isPlayer)
            return;

        triggered = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerLevelComplete();
            return;
        }

        int nextScene = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextScene < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextScene);
        }
        else
        {
            Debug.Log("Congratulations! All levels completed!");
        }
    }
}
