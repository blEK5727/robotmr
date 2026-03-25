using UnityEngine;

public class PaintingPortal : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float triggerDistance = 1.5f;

    [Header("Player Head (drag Main Camera here)")]
    [SerializeField] private Transform playerHead;

    private bool isActive = true;
    private bool hasTriggered = false;

    void Start()
    {
        isActive = true;
    }

    public void Appear()
    {
        isActive = true;
    }

    void Update()
    {
        if (!isActive || hasTriggered || playerHead == null) return;

        float dist = Vector3.Distance(playerHead.position, transform.position);

        if (Time.frameCount % 60 == 0)
            Debug.Log($"[Portal] Dist: {dist:F2}m");

        if (dist < triggerDistance)
        {
            hasTriggered = true;
            Debug.Log("[Portal] TRIGGERED!");
            VRTransitionManager.Instance.TriggerTransition();
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}