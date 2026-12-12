using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Flechas para recorrer las capas del modelo (Capa 1 ... Capa 5, vista interna)
/// en el modo "Con botones".
///
/// En el modo "Puro comando de voz" no se muestran: allí las capas se cambian
/// con "siguiente capa" / "capa anterior".
///
/// Las flechas se colocan en los bordes laterales, a media altura, y se
/// dimensionan igual que los botones superiores para que la UI sea coherente.
/// Solo aparecen cuando ya se aprobó (fijó) el modelo en AR y ese modelo tiene
/// capas navegables (OjoExplodedView).
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("UI/Controles Capas")]
public class ControlesCapasUI : MonoBehaviour
{
    [Header("Botones")]
    [SerializeField] private Button botonAnterior;
    [SerializeField] private Button botonSiguiente;

    [Header("Posición")]
    [Tooltip("Margen desde el borde lateral, en píxeles a ancho de referencia.")]
    [SerializeField] private float margenLateral = 40f;

    [Tooltip("Altura de las flechas: 0 = abajo, 0.5 = centro, 1 = arriba.")]
    [Range(0f, 1f)]
    [SerializeField] private float alturaRelativa = 0.5f;

    [Tooltip("Ancho de pantalla para el que está pensado margenLateral. En pantallas más anchas el margen crece proporcionalmente.")]
    [SerializeField] private float anchoReferencia = 1080f;

    [Header("Aparición")]
    [SerializeField] private float duracionFade = 0.18f;

    [Header("Al interactuar con el modelo")]
    [Tooltip("Opacidad de las flechas mientras el usuario mueve, rota o hace zoom al modelo.")]
    [Range(0f, 1f)]
    [SerializeField] private float alphaAlInteractuar = 0.2f;

    [Tooltip("Duración de la transición al atenuar.")]
    [SerializeField] private float duracionAtenuar = 0.15f;

    [Tooltip("Segundos que tarda en volver a la opacidad normal después de soltar el modelo.")]
    [SerializeField] private float retardoRestaurar = 0.9f;

    private CanvasGroup grupo;
    private OjoExplodedView vista;

    private Vector2 ultimoTamanoPantalla = new Vector2(-1f, -1f);
    private float ultimaEscala = -1f;

    private bool visible;
    private bool atenuado;
    private bool interaccionActiva;
    private float tiempoRestaurar;

    private void Awake()
    {
        grupo = GetComponent<CanvasGroup>();
        if (grupo == null)
            grupo = gameObject.AddComponent<CanvasGroup>();

        if (botonAnterior != null)
            botonAnterior.onClick.AddListener(Anterior);

        if (botonSiguiente != null)
            botonSiguiente.onClick.AddListener(Siguiente);

        AplicarVisible(false, true);
    }

    private void Start()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.OnMainMenu += Ocultar;
            GameManager.instance.OnItemsMenu += Ocultar;
        }

        PosicionarBotones();
    }

    private void LateUpdate()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // Se usa el tamaño real del canvas (no Screen, que en el editor puede
        // reportar valores distintos al Game view).
        Vector2 pantalla = canvas.rootCanvas.pixelRect.size;
        float escala = canvas.rootCanvas.scaleFactor;

        if (pantalla == ultimoTamanoPantalla &&
            Mathf.Approximately(escala, ultimaEscala))
            return;

        PosicionarBotones();
    }

    private void Update()
    {
        if (!visible || !atenuado || interaccionActiva) return;

        if (Time.unscaledTime >= tiempoRestaurar)
            FadeA(1f, duracionFade, esAtenuando: false);
    }

    /// <summary>
    /// Baja la opacidad de las flechas mientras el usuario mueve o rota el modelo
    /// para que no estorben. Se restaura sola al soltar.
    /// </summary>
    public void Atenuar()
    {
        if (!visible) return;

        interaccionActiva = true;

        if (atenuado) return;
        FadeA(alphaAlInteractuar, duracionAtenuar, esAtenuando: true);
    }

    /// <summary>
    /// Marca el final de la interacción; la opacidad normal vuelve tras un
    /// pequeño retardo (así no parpadea al hacer toques seguidos).
    /// </summary>
    public void Restaurar()
    {
        if (!visible) return;

        interaccionActiva = false;
        tiempoRestaurar = Time.unscaledTime + retardoRestaurar;
    }

    private void FadeA(float destino, float duracion, bool esAtenuando)
    {
        atenuado = esAtenuando;

        if (grupo == null) return;

        grupo.DOKill();
        grupo.DOFade(destino, duracion).SetUpdate(true);
    }

    /// <summary>
    /// Muestra las flechas para el modelo indicado. Si el modelo no tiene capas
    /// navegables o el usuario está en modo voz, se ocultan.
    /// </summary>
    public void MostrarPara(GameObject modelo)
    {
        vista = modelo != null ? modelo.GetComponentInChildren<OjoExplodedView>(true) : null;

        if (vista == null || ModoInteraccionStore.EsModoVoz)
        {
            Ocultar();
            return;
        }

        PosicionarBotones();
        AplicarVisible(true, false);
    }

    /// <summary>Oculta las flechas (menú principal, lista de modelos, modelo eliminado...).</summary>
    public void Ocultar()
    {
        vista = null;
        AplicarVisible(false, false);
    }

    private void Anterior()
    {
        if (vista == null)
        {
            Ocultar();
            return;
        }

        vista.MostrarCapaAnterior();
    }

    private void Siguiente()
    {
        if (vista == null)
        {
            Ocultar();
            return;
        }

        vista.MostrarSiguienteCapa();
    }

    private void AplicarVisible(bool mostrar, bool instantaneo)
    {
        visible = mostrar;
        interaccionActiva = false;
        atenuado = false;

        if (grupo == null) return;

        grupo.blocksRaycasts = mostrar;
        grupo.interactable = mostrar;

        grupo.DOKill();
        if (instantaneo)
            grupo.alpha = mostrar ? 1f : 0f;
        else
            grupo.DOFade(mostrar ? 1f : 0f, duracionFade).SetUpdate(true);
    }

    /// <summary>
    /// Coloca cada flecha pegada a su borde, a la altura configurada.
    /// El margen se mide en píxeles reales para que en 720, 1080, 1440 y
    /// tablets se vea siempre a la misma distancia del borde.
    /// </summary>
    private void PosicionarBotones()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        float escala = canvas.rootCanvas.scaleFactor;
        if (escala <= 0f) return;

        // Tamaño real del canvas en píxeles (equivale a la pantalla en el build).
        Vector2 pantalla = canvas.rootCanvas.pixelRect.size;
        if (pantalla.x <= 0f || pantalla.y <= 0f) return;

        ultimoTamanoPantalla = pantalla;
        ultimaEscala = escala;

        float margen = margenLateral * (pantalla.x / Mathf.Max(1f, anchoReferencia)) / escala;

        Ubicar(botonAnterior, 0f, margen);
        Ubicar(botonSiguiente, 1f, margen);
    }

    private void Ubicar(Button boton, float lado, float margen)
    {
        if (boton == null) return;

        var rt = (RectTransform)boton.transform;
        var ancla = new Vector2(lado, alturaRelativa);

        rt.anchorMin = ancla;
        rt.anchorMax = ancla;

        // Pivote a la izquierda en las dos: la flecha derecha está espejada
        // (scale.x = -1), así que su rect se dibuja hacia la izquierda del
        // punto de anclaje en lugar de salirse de la pantalla.
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(lado <= 0f ? margen : -margen, 0f);
    }
}
