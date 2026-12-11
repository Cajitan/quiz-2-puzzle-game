using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class DisappearingWall : MonoBehaviour
{
    [Header("Wall Renderers")]
    public Renderer[] wallRenderers = new Renderer[3];

    [Header("Wall Colliders")]
    public Collider[] wallColliders = new Collider[3];

    [Header("Visibility Timing")]
    public float minVisibleTime = 1.5f;
    public float maxVisibleTime = 2.5f;
    public float minInvisibleTime = 1.5f;
    public float maxInvisibleTime = 2.5f;
    public bool useFixedTiming = false;
    public float startDelay = 0f;

    private bool isVisible = true;

    public bool IsBarrierActive => isVisible;

    void Start()
    {
        SetVisibility(true);
        StartCoroutine(VisibilityCycle());
    }

    IEnumerator VisibilityCycle()
    {
        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        while (true)
        {
            SetVisibility(true);

            float visibleDuration = useFixedTiming
                ? minVisibleTime
                : Random.Range(minVisibleTime, maxVisibleTime);
            yield return new WaitForSeconds(visibleDuration);

            SetVisibility(false);

            float invisibleDuration = useFixedTiming
                ? minInvisibleTime
                : Random.Range(minInvisibleTime, maxInvisibleTime);
            yield return new WaitForSeconds(invisibleDuration);
        }
    }

    void SetVisibility(bool visible)
    {
        isVisible = visible;

        if (wallRenderers != null)
        {
            foreach (Renderer wall in wallRenderers)
            {
                if (wall != null)
                    wall.enabled = visible;
            }
        }

        if (wallColliders != null)
        {
            foreach (Collider wall in wallColliders)
            {
                if (wall != null)
                    wall.enabled = visible;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleHit(other.gameObject);
    }

    private void OnTriggerStay(Collider other)
    {
        HandleHit(other.gameObject);
    }

    private void HandleHit(GameObject hitObject)
    {
        if (!isVisible || !GameManager.IsGameplayActive)
            return;

        bool isPlayer = hitObject.CompareTag("Player") ||
                        hitObject.GetComponentInParent<PlayerController>() != null;

        if (!isPlayer)
            return;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver("Touched a Neon Light Barrier!");
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
