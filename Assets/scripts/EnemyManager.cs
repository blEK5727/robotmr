using UnityEngine;

/// <summary>
/// Manages all drone enemies. When all drones are destroyed (SetActive false),
/// automatically triggers the WhiteoutFade transition to MR_Ending.
/// Attach this to VR_World or any always-active GameObject.
/// </summary>
public class EnemyManager : MonoBehaviour
{
    [Header("=== Drag References Here ===")]
    [Tooltip("The WhiteoutFade script (on Camera Rig)")]
    public WhiteoutFade whiteoutFade;

    [Header("=== Auto-detected ===")]
    [Tooltip("All DroneEnemy scripts are found automatically. No need to drag.")]
    public DroneEnemy[] allDrones;

    // Internal state
    private bool allDefeated = false;
    private bool hasTriggeredTransition = false;

    void Start()
    {
        // Auto-find all drones in the scene
        allDrones = FindObjectsByType<DroneEnemy>(FindObjectsSortMode.None);
        Debug.Log("[EnemyManager] Found " + allDrones.Length + " drones.");
    }

    void Update()
    {
        if (hasTriggeredTransition) return;

        // Check if all drones are inactive (destroyed)
        allDefeated = true;
        foreach (DroneEnemy drone in allDrones)
        {
            if (drone != null && drone.gameObject.activeInHierarchy)
            {
                allDefeated = false;
                break;
            }
        }

        if (allDefeated && allDrones.Length > 0)
        {
            hasTriggeredTransition = true;
            Debug.Log("[EnemyManager] All drones destroyed! Triggering MR transition...");

            if (whiteoutFade != null)
            {
                whiteoutFade.StartTransition();
            }
            else
            {
                Debug.LogError("[EnemyManager] WhiteoutFade reference is missing!");
            }
        }
    }
}
