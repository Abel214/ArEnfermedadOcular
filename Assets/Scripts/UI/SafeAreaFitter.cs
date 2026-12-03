using UnityEngine;

/// <summary>
/// Ajusta un RectTransform de pantalla completa al área segura del dispositivo
/// (notch, cámara perforada, barra de gestos, esquinas redondeadas).
///
/// Se debe colocar en un contenedor que cubra toda la pantalla y que a su vez
/// contenga la UI que no debe quedar tapada por el notch.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
[AddComponentMenu("UI/Safe Area Fitter")]
public class SafeAreaFitter : MonoBehaviour
{
    [Tooltip("Aplicar el ajuste al activarse el objeto.")]
    public bool applyOnStart = true;

    private RectTransform rectTransform;
    private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
    private int lastWidth = -1;
    private int lastHeight = -1;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (applyOnStart) Apply();
    }

    private void OnEnable()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (applyOnStart) Apply();
    }

    private void Update()
    {
        if (Screen.safeArea == lastSafeArea &&
            Screen.width == lastWidth &&
            Screen.height == lastHeight)
            return;

        Apply();
    }

    /// <summary>
    /// Ajusta las anclas del RectTransform al área segura (en coordenadas 0..1).
    /// </summary>
    [ContextMenu("Aplicar área segura")]
    public void Apply()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (rectTransform == null || Screen.width <= 0 || Screen.height <= 0) return;

        Rect safe = Screen.safeArea;

        lastSafeArea = safe;
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        Vector2 min = safe.position;
        Vector2 max = safe.position + safe.size;
        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;

        rectTransform.anchorMin = min;
        rectTransform.anchorMax = max;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
