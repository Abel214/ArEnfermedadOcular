using UnityEngine;

/// <summary>
/// Ancla un elemento a una esquina del ÁREA SEGURA de la pantalla usando
/// márgenes en píxeles reales (escalados con el ancho de pantalla).
///
/// Sirve para que dos botones que viven en canvases distintos (con escalas y
/// resoluciones de referencia diferentes, como el canvas principal y el del
/// chat) queden siempre alineados y a la misma distancia del borde, tanto en
/// 720x1280, 1080x2400, 1440x3040 como en tablets 4:3.
///
/// Además respeta el notch / barra de estado: si el canvas del elemento no
/// está dentro de un SafeAreaFitter, este componente aplica el área segura
/// directamente sobre su posición.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
[AddComponentMenu("UI/Anclar Esquina Responsive")]
public class AnclarEsquinaResponsive : MonoBehaviour
{
    public enum Esquina
    {
        ArribaIzquierda = 0,
        ArribaDerecha = 1,
        AbajoIzquierda = 2,
        AbajoDerecha = 3
    }

    [Header("Posición")]
    [Tooltip("Esquina del área segura a la que se pega el elemento.")]
    public Esquina esquina = Esquina.ArribaDerecha;

    [Header("Márgenes en píxeles de referencia")]
    [Tooltip("Distancia horizontal al borde del área segura.")]
    public float margenHorizontal = 106f;

    [Tooltip("Distancia vertical al borde del área segura.")]
    public float margenVertical = 104f;

    [Tooltip("Ancho de pantalla para el que están pensados los márgenes. En pantallas más anchas los márgenes crecen proporcionalmente.")]
    public float anchoReferencia = 1080f;

    private RectTransform propio;
    private RectTransform padre;
    private Canvas canvas;

    private int ultimoAncho = -1;
    private int ultimoAlto = -1;
    private Rect ultimaAreaSegura;
    private Vector2 ultimoTamanoPadre;
    private float ultimaEscala = -1f;

    private void Awake()
    {
        Inicializar();
        Aplicar();
    }

    private void OnEnable()
    {
        Inicializar();
        Aplicar();
    }

    private void LateUpdate()
    {
        Inicializar();
        if (padre == null || canvas == null) return;

        if (Screen.width == ultimoAncho &&
            Screen.height == ultimoAlto &&
            Screen.safeArea == ultimaAreaSegura &&
            padre.rect.size == ultimoTamanoPadre &&
            Mathf.Approximately(canvas.rootCanvas.scaleFactor, ultimaEscala))
            return;

        Aplicar();
    }

    private void Inicializar()
    {
        if (propio == null) propio = (RectTransform)transform;
        if (padre == null) padre = propio.parent as RectTransform;
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
    }

    /// <summary>Recoloca el elemento en la esquina configurada. Se puede llamar manualmente.</summary>
    [ContextMenu("Aplicar anclaje")]
    public void Aplicar()
    {
        Inicializar();
        if (canvas == null || padre == null) return;

        var canvasRT = (RectTransform)canvas.rootCanvas.transform;
        float escala = canvas.rootCanvas.scaleFactor;
        if (escala <= 0f || Screen.width <= 0 || Screen.height <= 0) return;

        ultimoAncho = Screen.width;
        ultimoAlto = Screen.height;
        ultimaAreaSegura = Screen.safeArea;
        ultimoTamanoPadre = padre.rect.size;
        ultimaEscala = escala;

        // Márgenes en píxeles reales, proporcionales al ancho de pantalla.
        float factorMargen = Screen.width / Mathf.Max(1f, anchoReferencia);
        float margenX = margenHorizontal * factorMargen / escala;
        float margenY = margenVertical * factorMargen / escala;

        bool derecha = esquina == Esquina.ArribaDerecha || esquina == Esquina.AbajoDerecha;
        bool arriba = esquina == Esquina.ArribaIzquierda || esquina == Esquina.ArribaDerecha;

        // Esquina del área segura expresada en coordenadas del canvas.
        Rect area = Screen.safeArea;
        float x = canvasRT.rect.xMin + (derecha ? area.xMax : area.xMin) / escala + (derecha ? -margenX : margenX);
        float y = canvasRT.rect.yMin + (arriba ? area.yMax : area.yMin) / escala + (arriba ? -margenY : margenY);

        Vector2 ancla = new Vector2(derecha ? 1f : 0f, arriba ? 1f : 0f);
        propio.anchorMin = ancla;
        propio.anchorMax = ancla;
        propio.pivot = ancla;

        // Esquina del padre (donde cae el ancla) en coordenadas del canvas.
        Vector3 esquinaPadre = new Vector3(
            derecha ? padre.rect.xMax : padre.rect.xMin,
            arriba ? padre.rect.yMax : padre.rect.yMin,
            0f);
        Vector3 anclaEnCanvas = canvasRT.InverseTransformPoint(padre.TransformPoint(esquinaPadre));

        propio.anchoredPosition = new Vector2(x - anclaEnCanvas.x, y - anclaEnCanvas.y);
    }
}
