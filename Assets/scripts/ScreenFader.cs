// ============================================
// ScreenFader.cs
// Location: Assets/Scripts/Core/
// Full screen fade using UI Canvas overlay.
// Works with XRI, OVR, or any XR setup.
// No dependency on OVRPassthroughLayer.
// ============================================
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;

public class ScreenFader : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float defaultFadeDuration = 2f;
    [SerializeField] private Color fadeColor = Color.black;

    private Canvas fadeCanvas;
    private Image fadeImage;
    private float currentAlpha = 0f;

    void Awake()
    {
        CreateFadeCanvas();
    }

    void CreateFadeCanvas()
    {
        // Create a canvas that covers the entire screen
        GameObject canvasObj = new GameObject("FadeCanvas");
        canvasObj.transform.SetParent(transform);

        fadeCanvas = canvasObj.AddComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 999; // Always on top

        canvasObj.AddComponent<CanvasScaler>();

        // Create full screen image
        GameObject imageObj = new GameObject("FadeImage");
        imageObj.transform.SetParent(canvasObj.transform);

        fadeImage = imageObj.AddComponent<Image>();
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        fadeImage.raycastTarget = false;

        // Fill entire screen
        RectTransform rect = fadeImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Fade screen to black (alpha 0 → 1)
    /// </summary>
    public void FadeToBlack(float duration = -1f, Action onComplete = null)
    {
        if (duration < 0) duration = defaultFadeDuration;
        StopAllCoroutines();
        StartCoroutine(FadeCoroutine(1f, duration, onComplete));
    }

    /// <summary>
    /// Fade screen from black to clear (alpha 1 → 0)
    /// </summary>
    public void FadeToClear(float duration = -1f, Action onComplete = null)
    {
        if (duration < 0) duration = defaultFadeDuration;
        StopAllCoroutines();
        StartCoroutine(FadeCoroutine(0f, duration, onComplete));
    }

    /// <summary>
    /// Set fade instantly
    /// </summary>
    public void SetBlack()
    {
        currentAlpha = 1f;
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 1f);
    }

    public void SetClear()
    {
        currentAlpha = 0f;
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
    }

    IEnumerator FadeCoroutine(float targetAlpha, float duration, Action onComplete)
    {
        float startAlpha = currentAlpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, smooth);
            fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, currentAlpha);
            yield return null;
        }

        currentAlpha = targetAlpha;
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, targetAlpha);
        onComplete?.Invoke();
    }
}
