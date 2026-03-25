// ============================================
// VRTransitionManager.cs
// Location: Assets/Scripts/Core/
// Flow: Dialogue progresses → after N dialogues →
//       painting appears → player walks in →
//       fade to black → swap to VR → fade in
//
// Teammate calls: VRTransitionManager.Instance.OnDialogueComplete()
// after each dialogue exchange. After the set number,
// painting automatically appears.
// ============================================
using UnityEngine;
using System.Collections;

public class VRTransitionManager : MonoBehaviour
{
    public static VRTransitionManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private ScreenFader screenFader;
    [SerializeField] private GameObject vrWorldRoot;
    [SerializeField] private PaintingPortal paintingPortal;

    [Header("Dialogue Trigger")]
    [SerializeField] private int dialoguesBeforePainting = 3;
    private int dialogueCount = 0;

    [Header("Transition Timing")]
    [SerializeField] private float fadeToBlackDuration = 2f;
    [SerializeField] private float blackPauseDuration = 0.5f;
    [SerializeField] private float fadeToClearDuration = 2f;

    [Header("MR Objects To Hide")]
    [Tooltip("Drag MR-only objects here. They get hidden when entering VR.")]
    [SerializeField] private GameObject[] mrObjectsToHide;

    [Header("Audio (optional)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip transitionSound;

    [Header("Debug")]
    [SerializeField] private bool autoTest = false;
    [SerializeField] private float autoTestDelay = 5f;

    private bool hasTransitioned = false;
    private bool paintingShown = false;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (vrWorldRoot != null)
            vrWorldRoot.SetActive(false);

        if (screenFader == null)
            screenFader = FindAnyObjectByType<ScreenFader>();

        if (paintingPortal == null)
            paintingPortal = FindAnyObjectByType<PaintingPortal>();

        if (autoTest)
            StartCoroutine(AutoTestCoroutine());

        Debug.Log($"[VRTransition] Ready. Painting appears after {dialoguesBeforePainting} dialogues.");
    }

    IEnumerator AutoTestCoroutine()
    {
        // Simulate 3 dialogues for testing
        for (int i = 0; i < dialoguesBeforePainting; i++)
        {
            yield return new WaitForSeconds(autoTestDelay / dialoguesBeforePainting);
            OnDialogueComplete();
        }
    }

    /// <summary>
    /// TEAMMATE CALLS THIS after each dialogue exchange.
    /// After the set number of dialogues, painting appears.
    /// </summary>
    public void OnDialogueComplete()
    {
        if (paintingShown) return;

        dialogueCount++;
        Debug.Log($"[VRTransition] Dialogue {dialogueCount}/{dialoguesBeforePainting} complete");

        if (dialogueCount >= dialoguesBeforePainting)
        {
            paintingShown = true;
            ShowPainting();
        }
    }

    void ShowPainting()
    {
        Debug.Log("[VRTransition] Showing painting portal!");
        if (paintingPortal != null)
            paintingPortal.Appear();
    }

    /// <summary>
    /// Called by PaintingPortal when player walks into it.
    /// Can also be called directly to skip painting.
    /// </summary>
    public void TriggerTransition()
    {
        if (hasTransitioned) return;
        hasTransitioned = true;
        Debug.Log("[VRTransition] Starting MR to VR transition");
        StartCoroutine(TransitionSequence());
    }

    IEnumerator TransitionSequence()
    {
        // Play sound
        if (sfxSource != null && transitionSound != null)
            sfxSource.PlayOneShot(transitionSound);

        // Hide painting
        if (paintingPortal != null)
            paintingPortal.Hide();

        // Step 1: Fade to black
        Debug.Log("[VRTransition] Fading to black...");
        bool fadeDone = false;
        screenFader.FadeToBlack(fadeToBlackDuration, () => fadeDone = true);
        while (!fadeDone) yield return null;

        // Step 2: Swap worlds while screen is black
        foreach (GameObject obj in mrObjectsToHide)
        {
            if (obj != null) obj.SetActive(false);
        }

        if (vrWorldRoot != null)
            vrWorldRoot.SetActive(true);

        // Switch camera to skybox mode
        Camera mainCam = Camera.main;
        if (mainCam != null)
            mainCam.clearFlags = CameraClearFlags.Skybox;

        yield return new WaitForSeconds(blackPauseDuration);

        // Step 3: Fade in VR world
        Debug.Log("[VRTransition] Fading into VR world...");
        fadeDone = false;
        screenFader.FadeToClear(fadeToClearDuration, () => fadeDone = true);
        while (!fadeDone) yield return null;

        Debug.Log("[VRTransition] Complete - now in VR world");
    }
}
