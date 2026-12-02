using UnityEngine;

/// <summary>
/// Hace que este RectTransform cubra TODA la pantalla aunque su padre esté
/// recortado al área segura (SafeAreaFitter).
///
/// Se usa para los fondos: el contenido interactivo debe respetar el notch y la
/// barra de estado, pero el fondo tiene que llegar hasta los bordes físicos de
/// la pantalla. Sin esto queda una franja sin cubrir arriba (o abajo) donde se
/// ve lo que hay detrás.
///
/// Al estar dentro del panel, se activa y desactiva junto con él.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
[AddComponentMenu("UI/Fondo Pantalla Completa")]
public class FondoPantallaCompleta : MonoBehaviour
{
    private RectTransform propio;
    private RectTransform padre;
    private Canvas canvas;

    private int ultimoAncho = -1;
    private int ultimoAlto = -1;
    private Vector2 ultimoTamanoPadre;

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
        if (padre == null) return;

        if (Screen.width == ultimoAncho &&
            Screen.height == ultimoAlto &&
            padre.rect.size == ultimoTamanoPadre)
            return;

        Aplicar();
    }

    private void Inicializar()
    {
        if (propio == null) propio = (RectTransform)transform;
        if (padre == null) padre = propio.parent as RectTransform;
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
    }

    /// <summary>Estira el fondo hasta cubrir el canvas completo. Se puede llamar manualmente.</summary>
    [ContextMenu("Cubrir toda la pantalla")]
    public void Aplicar()
    {
        Inicializar();
        if (canvas == null || padre == null) return;

        var canvasRT = (RectTransform)canvas.rootCanvas.transform;

        ultimoAncho = Screen.width;
        ultimoAlto = Screen.height;
        ultimoTamanoPadre = padre.rect.size;

        // Esquina del padre en coordenadas del canvas.
        Vector3 minPadre = canvasRT.InverseTransformPoint(
            padre.TransformPoint(new Vector3(padre.rect.xMin, padre.rect.yMin, 0f)));
        Vector3 maxPadre = canvasRT.InverseTransformPoint(
            padre.TransformPoint(new Vector3(padre.rect.xMax, padre.rect.yMax, 0f)));

        // Rect destino: el canvas completo (pantalla entera).
        Rect destino = canvasRT.rect;

        propio.anchorMin = Vector2.zero;
        propio.anchorMax = Vector2.one;
        propio.pivot = new Vector2(0.5f, 0.5f);
        propio.anchoredPosition = Vector2.zero;
        propio.offsetMin = new Vector2(destino.xMin - minPadre.x, destino.yMin - minPadre.y);
        propio.offsetMax = new Vector2(destino.xMax - maxPadre.x, destino.yMax - maxPadre.y);
    }
}
