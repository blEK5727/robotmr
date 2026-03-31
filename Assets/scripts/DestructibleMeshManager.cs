using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Meta.XR.MRUtilityKit;

/// <summary>
/// Manages the Destructible Global Mesh with visible laser ray from gun.
/// After shooting enough segments, remaining walls auto-crumble one by one,
/// then Passthrough and gun disappear, leaving player in VR world.
/// The laser also damages DroneEnemy targets in the VR world phase.
/// Attach this to the DestructibleMesh GameObject.
/// </summary>
public class DestructibleMeshManager : MonoBehaviour
{
    [Header("=== References ===")]
    [Tooltip("The DestructibleGlobalMeshSpawner on this or another GameObject")]
    public DestructibleGlobalMeshSpawner meshSpawner;

    [Tooltip("The gun tip empty object at the barrel end")]
    public Transform gunTip;

    [Header("=== Objects to disable after transition ===")]
    [Tooltip("Gun model GameObject (hidden after crumble)")]
    public GameObject gunModel;

    [Tooltip("Passthrough Building Block GameObject")]
    public GameObject passthroughObject;

    [Tooltip("SceneManager GameObject (MRUK)")]
    public GameObject sceneManagerObject;

    [Tooltip("VR_World GameObject (activated after crumble)")]
    public GameObject vrWorld;

    [Tooltip("GunShooter component on the gun - enabled when VR phase starts so shooting continues")]
    public GunShooter gunShooter;

    [Header("=== Shooting Settings ===")]
    [Tooltip("Maximum ray distance for shooting")]
    public float rayDistance = 50f;

    [Tooltip("Cooldown between shots in seconds")]
    public float shotCooldown = 0.3f;

    [Header("=== Transition Settings ===")]
    [Tooltip("How many segments to destroy before auto-crumble starts")]
    public int shotsToTransition = 8;

    [Tooltip("Delay between each auto-crumble piece (seconds)")]
    public float crumbleDelay = 0.05f;

    [Header("=== Laser Settings ===")]
    [Tooltip("Laser color")]
    public Color laserColor = Color.cyan;

    [Tooltip("Laser width")]
    public float laserWidth = 0.01f;

    [Header("=== Audio (Optional) ===")]
    [Tooltip("Sound when a mesh segment is destroyed")]
    public AudioClip destroySound;

    [Tooltip("Sound when shooting")]
    public AudioClip shootSound;

    [Tooltip("Sound when auto-crumble starts")]
    public AudioClip crumbleStartSound;

    [Tooltip("Volume for all sounds (0 = mute, 1 = max)")]
    [Range(0f, 1f)]
    public float volume = 0.3f;

    // Internal state
    private DestructibleMeshComponent currentComponent;
    private List<GameObject> segments = new List<GameObject>();
    private AudioSource audioSource;
    private LineRenderer laserLine;
    private int shotCount = 0;
    private bool transitionTriggered = false;
    private float lastShotTime = 0f;
    private Transform trackingSpace;

    // After the walls crumble, we stay alive (gameObject is disabled at end of crumble)
    // but shooting continues via Update until then. The laser is kept active for
    // the VR phase because this component disables itself at crumble end.

    void Start()
    {
        // Setup audio
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        // Setup visible laser
        SetupLaser();

        // Cache tracking space
        var rig = FindAnyObjectByType<OVRCameraRig>();
        if (rig != null)
        {
            trackingSpace = rig.trackingSpace;
        }

        // Auto-find meshSpawner if not assigned
        if (meshSpawner == null)
        {
            meshSpawner = GetComponent<DestructibleGlobalMeshSpawner>();
        }

        if (meshSpawner == null)
        {
            Debug.LogError("[DestructibleMeshManager] MeshSpawner not found!");
            return;
        }

        // Listen for when the destructible mesh is created
        meshSpawner.OnDestructibleMeshCreated.AddListener(SetupDestructibleComponents);
        Debug.Log("[DestructibleMeshManager] Waiting for mesh to be created...");
    }

    private void SetupLaser()
    {
        GameObject laserObj = new GameObject("LaserBeam");
        laserObj.transform.SetParent(transform);
        laserLine = laserObj.AddComponent<LineRenderer>();

        laserLine.startWidth = laserWidth;
        laserLine.endWidth = laserWidth * 0.5f;
        laserLine.positionCount = 2;
        laserLine.enabled = false;

        Material laserMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        laserMat.color = laserColor;
        laserLine.material = laserMat;
        laserLine.startColor = laserColor;
        laserLine.endColor = laserColor;
    }

    public void SetupDestructibleComponents(DestructibleMeshComponent component)
    {
        currentComponent = component;
        segments = new List<GameObject>();

        component.GetDestructibleMeshSegments(segments);

        foreach (var segment in segments)
        {
            if (segment.GetComponent<MeshCollider>() == null)
            {
                segment.AddComponent<MeshCollider>();
            }
        }

        Debug.Log("[DestructibleMeshManager] Mesh created with " + segments.Count + " segments. Colliders added.");
    }

    void Update()
    {
        // NOTE: transitionTriggered only blocks wall-shooting logic, not drone shooting.
        // Once the crumble coroutine disables this GameObject, Update stops naturally.

        Vector3 origin;
        Vector3 direction;
        GetRayOriginAndDirection(out origin, out direction);

        if (OVRInput.Get(OVRInput.Button.SecondaryIndexTrigger))
        {
            ShowLaser(origin, direction);

            if (Time.time - lastShotTime >= shotCooldown)
            {
                lastShotTime = Time.time;
                TryShoot(origin, direction);
            }
        }
        else
        {
            laserLine.enabled = false;
        }
    }

    private void GetRayOriginAndDirection(out Vector3 origin, out Vector3 direction)
    {
        if (gunTip != null)
        {
            origin = gunTip.position;
            direction = gunTip.forward;
            return;
        }

        Vector3 localPos = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RTouch);
        Quaternion localRot = OVRInput.GetLocalControllerRotation(OVRInput.Controller.RTouch);

        if (trackingSpace != null)
        {
            origin = trackingSpace.TransformPoint(localPos);
            Quaternion worldRot = trackingSpace.rotation * localRot;
            direction = worldRot * Vector3.forward;
        }
        else
        {
            origin = localPos;
            direction = localRot * Vector3.forward;
        }
    }

    private void ShowLaser(Vector3 origin, Vector3 direction)
    {
        laserLine.enabled = true;
        laserLine.SetPosition(0, origin);

        if (Physics.Raycast(origin, direction, out RaycastHit hit, rayDistance))
        {
            laserLine.SetPosition(1, hit.point);
        }
        else
        {
            laserLine.SetPosition(1, origin + direction * rayDistance);
        }
    }

    private void TryShoot(Vector3 origin, Vector3 direction)
    {
        if (shootSound != null)
        {
            audioSource.PlayOneShot(shootSound, volume);
        }

        if (!Physics.Raycast(origin, direction, out RaycastHit hit, rayDistance)) return;

        // --- Priority 1: Did we hit a drone? ---
        DroneEnemy drone = hit.collider.GetComponent<DroneEnemy>();
        if (drone != null)
        {
            drone.TakeDamage();
            Debug.Log("[DestructibleMeshManager] Hit drone: " + drone.gameObject.name);
            return;
        }

        // --- Priority 2: Did we hit a wall segment (MR phase only)? ---
        if (!transitionTriggered)
        {
            DestroyMeshSegment(hit.collider.gameObject);
        }
    }

    public void DestroyMeshSegment(GameObject segment)
    {
        if (currentComponent == null) return;
        if (!segments.Contains(segment)) return;
        if (currentComponent.ReservedSegment == segment) return;

        currentComponent.DestroySegment(segment);
        shotCount++;

        if (destroySound != null)
        {
            audioSource.PlayOneShot(destroySound, volume);
        }

        Debug.Log("[DestructibleMeshManager] Segment destroyed! (" + shotCount + "/" + shotsToTransition + ")");

        // Check if we reached the threshold - start auto crumble!
        if (shotCount >= shotsToTransition && !transitionTriggered)
        {
            transitionTriggered = true;
            laserLine.enabled = false;
            Debug.Log("[DestructibleMeshManager] Auto-crumble starting!");
            StartCoroutine(AutoCrumbleAndTransition());
        }
    }

    /// <summary>
    /// Rapidly destroys all remaining segments one by one in random order,
    /// then disables MR objects, leaving player in VR world.
    /// </summary>
    private IEnumerator AutoCrumbleAndTransition()
    {
        // Play crumble start sound
        if (crumbleStartSound != null)
        {
            audioSource.PlayOneShot(crumbleStartSound, volume);
        }

        // Collect remaining active segments
        List<GameObject> remaining = new List<GameObject>();
        foreach (var seg in segments)
        {
            if (seg != null && seg.activeInHierarchy)
            {
                if (currentComponent.ReservedSegment != seg)
                {
                    remaining.Add(seg);
                }
            }
        }

        // Shuffle for random crumble effect
        for (int i = remaining.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            var temp = remaining[i];
            remaining[i] = remaining[j];
            remaining[j] = temp;
        }

        Debug.Log("[DestructibleMeshManager] Crumbling " + remaining.Count + " remaining segments...");

        // Destroy segments one by one with delay
        foreach (var seg in remaining)
        {
            if (seg != null && seg.activeInHierarchy)
            {
                currentComponent.DestroySegment(seg);
            }
            yield return new WaitForSeconds(crumbleDelay);
        }

        Debug.Log("[DestructibleMeshManager] All walls crumbled! Entering VR world.");

        // Wait a moment for dramatic effect
        yield return new WaitForSeconds(0.5f);

        // Activate VR_World - drones will start their delay timers NOW
        if (vrWorld != null)
        {
            vrWorld.SetActive(true);
            Debug.Log("[DestructibleMeshManager] VR_World activated! Drones starting...");
        }

        // Disable MR objects - player is now fully in VR
        // Gun stays visible so player can keep using it!
        if (passthroughObject != null) passthroughObject.SetActive(false);
        if (sceneManagerObject != null) sceneManagerObject.SetActive(false);

        // Clean up: destroy reserved segment (floor/ceiling mesh) to remove black fragments
        if (currentComponent != null && currentComponent.ReservedSegment != null)
        {
            currentComponent.ReservedSegment.SetActive(false);
        }

        // Hand off shooting to GunShooter BEFORE disabling this object,
        // so the player never loses the ability to fire.
        if (gunShooter != null)
        {
            gunShooter.EnableForVRPhase();
        }
        else
        {
            Debug.LogWarning("[DestructibleMeshManager] GunShooter not set — gun won't work in VR phase!");
        }

        // Disable this DestructibleMesh object - removes all remaining fragments.
        // Update() stops here; GunShooter takes over laser + shooting.
        gameObject.SetActive(false);

        Debug.Log("[DestructibleMeshManager] MR disabled. Player is now in VR world!");
    }
}