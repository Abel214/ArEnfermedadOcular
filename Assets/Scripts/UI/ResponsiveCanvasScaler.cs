using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sustituye el modo "Constant Pixel Size" por "Scale With Screen Size"
/// eligiendo automáticamente el factor de ajuste (ancho/alto) según la
/// relación de aspecto real del dispositivo.
///
/// - Teléfonos (16:9, 19.5:9, 20:9...): el ajuste se acerca al ancho para
///   que la interfaz nunca se recorte en horizontal.
/// - Pantallas anchas / tablets (4:3, 3:2...): el ajuste se acerca al alto
///   para que la interfaz nunca se recorte en vertical.
///
/// De esta forma una sola escena diseñada en 1600x2560 se ve bien en
/// 720x1280, 1080x2400, 1440x3040, tablets 4:3, etc.
/// </summary>
[RequireComponent(typeof(CanvasScaler))]
[DisallowMultipleComponent]
[AddComponentMenu("UI/Responsive Canvas Scaler")]
public class ResponsiveCanvasScaler : MonoBehaviour
{
    [Header("Resolución de referencia del diseño")]
    [Tooltip("Resolución en la que fue diseñada la UI. Sirve de base para escalar el resto.")]
    public Vector2 referenceResolution = new Vector2(1600f, 2560f);

    [Header("Ajuste (0 = ancho, 1 = alto)")]
    [Tooltip("Valor de match para teléfonos. 0.5 reparte el escalado entre ancho y alto.")]
    [Range(0f, 1f)] public float phoneMatch = 0.5f;

    [Tooltip("Valor de match para tablets / pantallas anchas. 1 = ajustar al alto (no se recorta verticalmente).")]
    [Range(0f, 1f)] public float tabletMatch = 1f;

    [Header("Relación de aspecto de corte (ancho / alto)")]
    [Tooltip("Por debajo de este valor (más vertical, ej. 9:16 = 0.5625) se usa phoneMatch.")]
    public float phoneAspect = 0.5625f;

    [Tooltip("Por encima de este valor (más ancha, ej. 3:4 = 0.75) se usa tabletMatch.")]
    public float tabletAspect = 0.75f;

    private CanvasScaler scaler;
    private int lastWidth = -1;
    private int lastHeight = -1;

    private void Awake()
    {
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        if (Screen.width == lastWidth && Screen.height == lastHeight) return;
        Apply();
    }

    /// <summary>
    /// Configura el CanvasScaler según el tamaño actual de pantalla.
    /// Se puede llamar manualmente (menú contextual) para previsualizar.
    /// </summary>
    [ContextMenu("Aplicar ajuste responsive")]
    public void Apply()
    {
        if (scaler == null) scaler = GetComponent<CanvasScaler>();
        if (scaler == null) return;
        if (Screen.width <= 0 || Screen.height <= 0) return;

        lastWidth = Screen.width;
        lastHeight = Screen.height;

        float aspect = (float)Screen.width / Screen.height;

        // 0 = teléfono, 1 = tablet; interpolación suave entre ambos extremos.
        float t = Mathf.InverseLerp(phoneAspect, tabletAspect, aspect);
        float match = Mathf.Lerp(phoneMatch, tabletMatch, t);

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = match;
    }
}
