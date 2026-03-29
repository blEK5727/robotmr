using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles the white screen fade transition between VR_World and MR_Ending.
/// Also fades in from white when the scene starts (for smooth scene-to-scene transition).
/// Attach this script to the OVRCameraRig (or any always-active GameObject).
/// </summary>
public class WhiteoutFade : MonoBehaviour
{
    [Header("=== Drag References Here ===")]
    [Tooltip("The white Image under CenterEyeAnchor > Canvas")]
    public Image fadeImage;

    [Tooltip("The VR_World parent GameObject")]
    public GameObject vrWorld;

    [Tooltip("The MR_Ending parent GameObject")]
    public GameObject mrEnding;

    [Header("=== Settings ===")]
    [Tooltip("Total fade duration in seconds (fade out + fade in)")]
    public float fadeDuration = 2f;

    [Tooltip("Fade in from white when scene starts")]
    public bool fadeInOnStart = true;

    [Header("=== Audio (Optional - drag clips later) ===")]
    [Tooltip("Sound when scene starts fading in (leave empty if none)")]
    public AudioClip sceneStartSound;

    [Tooltip("Sound when VR->MR transition begins (leave empty if none)")]
    public AudioClip transitionSound;

    // Auto-created AudioSource for playing sounds
    private AudioSource audioSource;

    // Internal state
    private bool isTransitioning = false;
    private float fadeTimer = 0f;

    // Phase 0 = idle, 1 = fading to white, 2 = fading from white
    private int phase = 0;

    void Start()
    {
        // Auto-create an AudioSource if we need one
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (fadeImage == null)
        {
            Debug.LogError("[WhiteoutFade] FadeImage is not assigned!");
            return;
        }

        if (fadeInOnStart)
        {
            // Start fully white, then fade in
            SetAlpha(1f);
            isTransitioning = true;
            fadeTimer = 0f;
            phase = 2; // Go directly to "fade from white" phase
            PlaySound(sceneStartSound);
            Debug.Log("[WhiteoutFade] Scene started. Fading in from white...");
        }
        else
        {
            SetAlpha(0f);
        }

        Debug.Log("[WhiteoutFade] Ready. Press A button (or Space in Editor) to test.");
    }

    void Update()
    {
        // === TEST TRIGGER: A button on right controller OR Space key in Editor ===
        if (!isTransitioning)
        {
            if (OVRInput.GetDown(OVRInput.Button.One) || Input.GetKeyDown(KeyCode.Space))
            {
                Debug.Log("[WhiteoutFade] Transition triggered!");
                StartTransition();
            }
        }

        // === Run the fade logic ===
        if (isTransitioning)
        {
            RunFade();
        }
    }

    /// <summary>
    /// Call this to start the whiteout transition.
    /// Can be called from other scripts: GetComponent<WhiteoutFade>().StartTransition();
    /// </summary>
    public void StartTransition()
    {
        if (isTransitioning) return; // Prevent double trigger

        isTransitioning = true;
        fadeTimer = 0f;
        phase = 1; // Start fading to white
        PlaySound(transitionSound);
        Debug.Log("[WhiteoutFade] Phase 1: Fading to white...");
    }

    private void RunFade()
    {
        float halfDuration = fadeDuration / 2f;
        fadeTimer += Time.deltaTime;

        if (phase == 1)
        {
            // Phase 1: Fade to white (alpha 0 -> 1)
            float alpha = Mathf.Clamp01(fadeTimer / halfDuration);
            SetAlpha(alpha);

            if (fadeTimer >= halfDuration)
            {
                // Screen is fully white now - do the swap!
                SetAlpha(1f);
                SwapWorlds();

                // Reset timer for phase 2
                fadeTimer = 0f;
                phase = 2;
                Debug.Log("[WhiteoutFade] Phase 2: Fading from white...");
            }
        }
        else if (phase == 2)
        {
            // Phase 2: Fade from white (alpha 1 -> 0)
            float alpha = 1f - Mathf.Clamp01(fadeTimer / halfDuration);
            SetAlpha(alpha);

            if (fadeTimer >= halfDuration)
            {
                // Fully transparent - transition complete
                SetAlpha(0f);
                isTransitioning = false;
                phase = 0;
                Debug.Log("[WhiteoutFade] Transition complete!");
            }
        }
    }

    private void SwapWorlds()
    {
        // Disable VR world, enable MR ending
        if (vrWorld != null)
        {
            vrWorld.SetActive(false);
            Debug.Log("[WhiteoutFade] VR_World disabled.");
        }

        if (mrEnding != null)
        {
            mrEnding.SetActive(true);
            Debug.Log("[WhiteoutFade] MR_Ending enabled.");
        }
    }

    private void SetAlpha(float alpha)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }

    private void PlaySound(AudioClip clip)
    {
        // Only play if a clip has been assigned
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}