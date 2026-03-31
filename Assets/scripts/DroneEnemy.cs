using UnityEngine;

/// <summary>
/// Simple drone AI: flies toward the player and hovers when close enough.
/// Attach this to each drone GameObject under VR_World.
/// The drone will always face the player while moving.
/// </summary>
public class DroneEnemy : MonoBehaviour
{
    [Header("=== Settings ===")]
    [Tooltip("How many hits the drone can take before dying")]
    public int maxHealth = 3;

    [Tooltip("How fast the drone flies toward the player")]
    public float flySpeed = 3f;

    [Tooltip("Stop and hover at this distance from the player")]
    public float hoverDistance = 2f;

    [Tooltip("Seconds to wait before this drone starts moving (for wave spawning)")]
    public float startDelay = 0f;

    [Header("=== Audio (Optional - drag clips later) ===")]
    [Tooltip("Sound when drone starts flying (leave empty if none)")]
    public AudioClip activateSound;

    [Tooltip("Looping engine/hover sound while flying (leave empty if none)")]
    public AudioClip flyingLoopSound;

    [Tooltip("Sound when drone takes a hit (leave empty if none)")]
    public AudioClip hitSound;

    // Internal state
    private int currentHealth;
    private Transform player;
    private bool isActive = false;
    private float delayTimer = 0f;
    private AudioSource audioSource;

    void Start()
    {
        currentHealth = maxHealth;

        // Setup audio
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // 3D sound - you hear it from the drone's position

        // Find the CenterEyeAnchor (player's head position)
        GameObject centerEye = GameObject.Find("CenterEyeAnchor");
        if (centerEye != null)
        {
            player = centerEye.transform;
        }
        else
        {
            Debug.LogError("[DroneEnemy] CenterEyeAnchor not found! Make sure OVRCameraRig is in the scene.");
        }
    }

    void Update()
    {
        if (player == null) return;

        // Wait for the start delay (wave spawning)
        if (!isActive)
        {
            delayTimer += Time.deltaTime;
            if (delayTimer >= startDelay)
            {
                isActive = true;

                // Play activate sound
                if (activateSound != null)
                {
                    audioSource.PlayOneShot(activateSound);
                }

                // Start looping engine sound
                if (flyingLoopSound != null)
                {
                    audioSource.clip = flyingLoopSound;
                    audioSource.loop = true;
                    audioSource.Play();
                }

                Debug.Log("[DroneEnemy] " + gameObject.name + " activated!");
            }
            return;
        }

        // Always face the player
        FacePlayer();

        // Move toward player if not close enough
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > hoverDistance)
        {
            MoveTowardPlayer();
        }
    }

    private void FacePlayer()
    {
        // Look at the player but keep the drone level (no tilting up/down)
        Vector3 direction = player.position - transform.position;
        direction.y = 0f; // Keep drone level
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void MoveTowardPlayer()
    {
        Vector3 direction = (player.position - transform.position).normalized;
        transform.position += direction * flySpeed * Time.deltaTime;
    }

    /// <summary>
    /// Call this when the laser ray hits the drone.
    /// Reduces health by 1 and calls Die() when health reaches zero.
    /// </summary>
    public void TakeDamage(int damage = 1)
    {
        currentHealth -= damage;
        Debug.Log("[DroneEnemy] " + gameObject.name + " hit! Health: " + currentHealth + "/" + maxHealth);

        if (hitSound != null)
        {
            audioSource.PlayOneShot(hitSound);
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// Call this when the drone is killed by the player.
    /// Example: droneObject.GetComponent<DroneEnemy>().Die();
    /// </summary>
    public void Die()
    {
        // Stop all sounds
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        Debug.Log("[DroneEnemy] " + gameObject.name + " destroyed!");
        gameObject.SetActive(false);
    }
}