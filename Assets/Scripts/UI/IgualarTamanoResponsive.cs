using UnityEngine;

/// <summary>
/// Mantiene el tamaño EN PANTALLA de este RectTransform igual al de un
/// RectTransform de referencia.
///
/// Sirve cuando los dos objetos viven en canvases distintos con
/// CanvasScaler/ResponsiveCanvasScaler diferentes: aunque cada canvas tenga una
/// escala distinta, los dos botones se ven del mismo tamaño en cualquier
/// resolución o relación de aspecto (teléfonos 16:9, 19.5:9, 20:9, tablets 4:3...).
/// </summary>
[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
[AddComponentMenu("UI/Igualar Tamaño Responsive")]
public class IgualarTamanoResponsive : MonoBehaviour
{
    [Tooltip("RectTransform cuyo tamaño en pantalla se copia (por ejemplo el botón del chat).")]
    public RectTransform referencia;

    private RectTransform propio;
    private Canvas canvasPropio;
    private Canvas canvasReferencia;
    private Vector2 ultimoAplicado = new Vector2(-1f, -1f);

    private void Awake()
    {
        propio = (RectTransform)transform;
        canvasPropio = GetComponentInParent<Canvas>();
        if (referencia != null) canvasReferencia = referencia.GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        // Fuerza el recálculo al mostrarse.
        ultimoAplicado = new Vector2(-1f, -1f);
        Aplicar();
    }

    private void LateUpdate()
    {
        Aplicar();
    }

    /// <summary>Copia el tamaño de pantalla de la referencia a este RectTransform.</summary>
    public void Aplicar()
    {
        if (referencia == null) return;

        if (propio == null) propio = (RectTransform)transform;
        if (canvasPropio == null) canvasPropio = GetComponentInParent<Canvas>();
        if (canvasReferencia == null) canvasReferencia = referencia.GetComponentInParent<Canvas>();
        if (canvasPropio == null || canvasReferencia == null) return;

        float escalaPropia = canvasPropio.rootCanvas.scaleFactor;
        float escalaReferencia = canvasReferencia.rootCanvas.scaleFactor;
        if (escalaPropia <= 0f) return;

        // Mismo tamaño en píxeles: sizeDelta * escalaPropia = sizeReferencia * escalaReferencia.
        Vector2 destino = referencia.rect.size * (escalaReferencia / escalaPropia);

        if ((destino - ultimoAplicado).sqrMagnitude < 0.01f) return;
        ultimoAplicado = destino;
        propio.sizeDelta = destino;
    }
}
