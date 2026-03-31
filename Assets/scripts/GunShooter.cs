using UnityEngine;

/// <summary>
/// Standalone gun shooter for the VR phase (after walls crumble).
/// Handles laser rendering and drone shooting independently of DestructibleMeshManager.
/// 
/// HOW TO USE:
///   1. Attach this to your Gun GameObject (the one that stays visible in VR phase).
///   2. Assign gunTip (the barrel tip Transform).
///   3. This script is disabled by default. DestructibleMeshManager enables it
///      via EnableForVRPhase() just before disabling itself, so shooting is seamless.
///   4. Drones must have a Collider (e.g. CapsuleCollider or BoxCollider) attached.
/// </summary>
public class GunShooter : MonoBehaviour
{
    [Header("=== References ===")]
    [Tooltip("The gun tip empty object at the barrel end")]
    public Transform gunTip;

    [Header("=== Shooting Settings ===")]
    [Tooltip("Maximum ray distance")]
    public float rayDistance = 50f;

    [Tooltip("Cooldown between shots in seconds")]
    public float shotCooldown = 0.3f;

    [Header("=== Laser Settings ===")]
    [Tooltip("Laser color")]
    public Color laserColor = Color.cyan;

    [Tooltip("Laser width")]
    public float laserWidth = 0.01f;

    [Header("=== Audio (Optional) ===")]
    [Tooltip("Sound when shooting")]
    public AudioClip shootSound;

    [Range(0f, 1f)]
    public float volume = 0.3f;

    // Internal
    private LineRenderer laserLine;
    private AudioSource audioSource;
    private float lastShotTime = 0f;
    private Transform trackingSpace;

    void Awake()
    {
        // Start disabled - DestructibleMeshManager enables us at the right moment
        enabled = false;
    }

    void Start()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        SetupLaser();

        var rig = FindAnyObjectByType<OVRCameraRig>();
        if (rig != null) trackingSpace = rig.trackingSpace;
    }

    /// <summary>
    /// Called by DestructibleMeshManager when the VR phase begins.
    /// Enables this component so shooting resumes seamlessly.
    /// </summary>
    public void EnableForVRPhase()
    {
        enabled = true;
        Debug.Log("[GunShooter] Enabled for VR phase. Ready to shoot drones.");
    }

    private void SetupLaser()
    {
        GameObject laserObj = new GameObject("GunShooterLaser");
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

    void Update()
    {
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
            direction = (trackingSpace.rotation * localRot) * Vector3.forward;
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
            laserLine.SetPosition(1, hit.point);
        else
            laserLine.SetPosition(1, origin + direction * rayDistance);
    }

    private void TryShoot(Vector3 origin, Vector3 direction)
    {
        if (shootSound != null)
            audioSource.PlayOneShot(shootSound, volume);

        if (!Physics.Raycast(origin, direction, out RaycastHit hit, rayDistance)) return;

        DroneEnemy drone = hit.collider.GetComponent<DroneEnemy>();
        if (drone != null)
        {
            drone.TakeDamage();
            Debug.Log("[GunShooter] Hit drone: " + drone.gameObject.name);
        }
    }
}
