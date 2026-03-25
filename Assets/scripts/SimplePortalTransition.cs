// ============================================
// SimplePortalTransition.cs
// PUT THIS ON THE PAINTING OBJECT. THAT'S IT.
// Drag Main Camera and VR World Root in Inspector.
// Walk close = fade to black = show VR world = fade in.
// ONE script. No other scripts needed.
// ============================================
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SimplePortalTransition : MonoBehaviour
{
    [Header("Objects To Hide When Entering VR")]
[SerializeField] private GameObject[] objectsToHide;

    [Header("DRAG THESE IN (required)")]
    [SerializeField] private Transform playerHead;    // Drag: XR Rig > Camera Offset > Main Camera
    [SerializeField] private GameObject vrWorldRoot;   // Drag: your VR world root object

    [Header("Settings")]
    [SerializeField] private float triggerDistance = 1.5f;
    [SerializeField] private float fadeDuration = 2f;

    private bool hasTriggered = false;
    private Image fadeImage;

    void Start()
    {
        // Create fade screen
        GameObject canvasObj = new GameObject("FadeCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasObj.AddComponent<CanvasScaler>();

        GameObject imgObj = new GameObject("FadeImage");
        imgObj.transform.SetParent(canvasObj.transform);
        fadeImage = imgObj.AddComponent<Image>();
        fadeImage.color = new Color(0, 0, 0, 0);
        fadeImage.raycastTarget = false;

        RectTransform rect = fadeImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Hide VR world at start
        if (vrWorldRoot != null)
            vrWorldRoot.SetActive(false);

        Debug.Log("[Portal] Ready. Walk close to painting to enter VR.");
    }

    void Update()
    {
        if (hasTriggered) return;
        if (playerHead == null) return;

        float dist = Vector3.Distance(playerHead.position, transform.position);

        // Log distance every second
        if (Time.frameCount % 60 == 0)
            Debug.Log($"[Portal] Distance: {dist:F1}m (trigger at {triggerDistance}m)");

        if (dist < triggerDistance)
        {
            hasTriggered = true;
            Debug.Log("[Portal] TRIGGERED! Starting transition...");
            StartCoroutine(DoTransition());
        }
    }

    IEnumerator DoTransition()
    {
        // Fade to black
        float t = 0;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Clamp01(t / fadeDuration);
            fadeImage.color = new Color(0, 0, 0, alpha);
            yield return null;
        }
        fadeImage.color = new Color(0, 0, 0, 1);
        // Hide painting and MR objects
gameObject.SetActive(false);
foreach (GameObject obj in objectsToHide)
{
    if (obj != null) obj.SetActive(false);
}

        // Swap worlds
        if (vrWorldRoot != null)
            vrWorldRoot.SetActive(true);

        Camera cam = playerHead.GetComponent<Camera>();
        if (cam != null)
            cam.clearFlags = CameraClearFlags.Skybox;

        yield return new WaitForSeconds(0.5f);

        // Fade in VR
        t = 0;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01(t / fadeDuration);
            fadeImage.color = new Color(0, 0, 0, alpha);
            yield return null;
        }
        fadeImage.color = new Color(0, 0, 0, 0);

        Debug.Log("[Portal] Transition complete. Welcome to VR!");
    }
}
