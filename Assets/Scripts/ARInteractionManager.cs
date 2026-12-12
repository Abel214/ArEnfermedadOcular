using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class ARInteractionManager : MonoBehaviour
{
    [SerializeField] private Camera aRCamera;

    [Header("Configuración de Movimiento")]
    [SerializeField] private float verticalSensitivity = 0.002f; // Sensibilidad de movimiento vertical

    [Header("Configuración de Escala (Zoom)")]
    [SerializeField] private float minScale = 0.1f; // Escala mínima
    [SerializeField] private float maxScale = 5f; // Escala máxima

    [Header("Configuración de Rotación")]
    [SerializeField] private float rotationSensitivity = 1f; // Sensibilidad de rotación
    [SerializeField] private float vozRotacionGrados = 30f;   // Grados que gira el modelo por cada comando de voz

    [Header("Configuración de Colocación")]
    [SerializeField] private float alturaSobrePlano = 0.15f;   // flota sobre el plano
    [SerializeField] private float distanciaSinPlano = 0.8f;   // si no hay plano, a 80 cm de la cámara
    [SerializeField] private float offsetFrenteY = 0f;         // ajusta 0, 90, 180 o 270 según el frente de tu modelo

    private ARRaycastManager aRRaycastManager;
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private GameObject item3Dmodel;
    private bool isPlacingMode;
    private bool isDragging;
    private bool isOverUi;

    // Flechas de capas: se atenúan mientras el usuario mueve/rota el modelo.
    private ControlesCapasUI controlesCapas;
    private bool interaccionModeloActiva;

    // Variables para gestos con dos dedos
    private float initialPinchDistance; // Para zoom
    private Vector3 initialScale; // Escala inicial
    private Vector2 initialTouchVector; // Para rotación

    private Vector2 lastTouchPosition; // Para movimiento vertical

    public GameObject Item3DModel
    {
        set
        {
            item3Dmodel = value;
            isPlacingMode = true;
            FindAnyObjectByType<ModeloHelpText>()?.MostrarTexto();
        }
    }

    /// <summary>
    /// Modelo médico activo (vista externa o anatomía) y evento de cambio.
    /// Lo usa el chat para contextualizar sus respuestas.
    /// </summary>
    public Item ActiveItem { get; private set; }
    public event Action<Item> ActiveItemChanged;

    public void SetActiveItem(Item item, GameObject instance)
    {
        ActiveItem = item;
        ActiveItemChanged?.Invoke(item);
    }

    public void ClearActiveItem()
    {
        ActiveItem = null;
        ActiveItemChanged?.Invoke(null);
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    void Start()
    {
        aRRaycastManager = FindAnyObjectByType<ARRaycastManager>();
        controlesCapas = FindAnyObjectByType<ControlesCapasUI>();
    }

    void Update()
    {
        // Al levantar todos los dedos, las flechas de capas vuelven a su opacidad normal.
        if (interaccionModeloActiva && Touch.activeFingers.Count == 0)
        {
            interaccionModeloActiva = false;
            controlesCapas?.Restaurar();
        }

        // ═══════════════════════════════════════════════════════
        // MODO COLOCACIÓN INICIAL
        // ═══════════════════════════════════════════════════════
        if (isPlacingMode && item3Dmodel != null)
        {
            Vector2 middlePointScreen = new Vector2(Screen.width / 2, Screen.height / 2);
            Transform cam = aRCamera != null ? aRCamera.transform : Camera.main.transform;

            Vector3 pos;
            if (aRRaycastManager != null && aRRaycastManager.Raycast(middlePointScreen, hits, TrackableType.Planes))
                pos = hits[0].pose.position + Vector3.up * alturaSobrePlano;
            else
                pos = cam.position + cam.forward * distanciaSinPlano; // fallback delante de la cámara

            item3Dmodel.transform.position = pos;

            // Orientar el frente del modelo hacia la cámara (solo eje Y)
            Vector3 dir = cam.position - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                item3Dmodel.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, offsetFrenteY, 0f);

            if (Touch.activeFingers.Count > 0)
            {
                Touch touch = Touch.activeFingers[0].currentTouch;
                if (touch.phase == TouchPhase.Began && !IsTapOverUI(touch.screenPosition))
                {
                    isPlacingMode = false;
                    Debug.Log("Objeto colocado temporalmente en el plano.");
                }
            }
            return;
        }

        // ═══════════════════════════════════════════════════════
        // INTERACCIÓN CON OBJETOS
        // ═══════════════════════════════════════════════════════
        if (Touch.activeFingers.Count > 0)
        {
            Touch touch = Touch.activeFingers[0].currentTouch;

            // ─────────────────────────────────────────
            // DETECTAR INICIO DEL TOQUE
            // ─────────────────────────────────────────
            if (touch.phase == TouchPhase.Began)
            {
                Vector2 touchPosition = touch.screenPosition;
                isOverUi = IsTapOverUI(touchPosition);

                if (!isOverUi && IsTapOver3DModel(touchPosition))
                {
                    item3Dmodel = itemSelect;
                    itemSelect = null;
                    isDragging = true;
                    lastTouchPosition = touchPosition;
                    MarcarInteraccionModelo();
                    if (GameManager.instance != null)
                        GameManager.instance.ArPosition();
                    Debug.Log("Objeto seleccionado: " + item3Dmodel.name);
                }
            }

            // ─────────────────────────────────────────
            // ZOOM + ROTACIÓN CON 2 DEDOS
            // ─────────────────────────────────────────
            if (Touch.activeFingers.Count == 2 && item3Dmodel != null)
            {
                Touch touchTwo = Touch.activeFingers[1].currentTouch;

                // Inicializar valores al comenzar el gesto
                if (touch.phase == TouchPhase.Began || touchTwo.phase == TouchPhase.Began)
                {
                    MarcarInteraccionModelo();

                    // Para ZOOM
                    initialPinchDistance = Vector2.Distance(touch.screenPosition, touchTwo.screenPosition);
                    initialScale = item3Dmodel.transform.localScale;

                    // Para ROTACIÓN
                    initialTouchVector = touchTwo.screenPosition - touch.screenPosition;
                }

                // Aplicar ZOOM y ROTACIÓN simultáneamente
                if (touch.phase == TouchPhase.Moved || touchTwo.phase == TouchPhase.Moved)
                {
                    // ═══ ZOOM (PINCH) ═══
                    float currentPinchDistance = Vector2.Distance(touch.screenPosition, touchTwo.screenPosition);
                    float scaleFactor = currentPinchDistance / initialPinchDistance;

                    Vector3 newScale = initialScale * scaleFactor;

                    // Limitar la escala
                    newScale.x = Mathf.Clamp(newScale.x, minScale, maxScale);
                    newScale.y = Mathf.Clamp(newScale.y, minScale, maxScale);
                    newScale.z = Mathf.Clamp(newScale.z, minScale, maxScale);

                    item3Dmodel.transform.localScale = newScale;

                    // ═══ ROTACIÓN (TWIST) ═══
                    Vector2 currentTouchVector = touchTwo.screenPosition - touch.screenPosition;
                    float angle = Vector2.SignedAngle(initialTouchVector, currentTouchVector);

                    // Rotar el objeto sobre su eje Y
                    item3Dmodel.transform.Rotate(0, -angle * rotationSensitivity, 0, Space.World);

                    // Actualizar el vector para la siguiente iteración
                    initialTouchVector = currentTouchVector;
                }
            }
            // ─────────────────────────────────────────
            // MOVER OBJETO CON 1 DEDO (XZ + altura Y)
            // ─────────────────────────────────────────
            else if (touch.phase == TouchPhase.Moved && !isOverUi && isDragging && item3Dmodel != null && Touch.activeFingers.Count == 1)
            {
                Vector2 touchPosition = touch.screenPosition;

                // Calcular delta vertical (arriba/abajo)
                float deltaY = (touchPosition.y - lastTouchPosition.y) * verticalSensitivity;

                // Mover en el plano XZ usando raycast
                if (aRRaycastManager != null && aRRaycastManager.Raycast(touchPosition, hits, TrackableType.Planes))
                {
                    Vector3 newPosition = hits[0].pose.position;

                    // Mantener la altura actual y ajustarla con el delta
                    newPosition.y = item3Dmodel.transform.position.y + deltaY;

                    item3Dmodel.transform.position = newPosition;
                }
                else
                {
                    // Si no hay plano, solo mover verticalmente
                    item3Dmodel.transform.position += new Vector3(0, deltaY, 0);
                }

                lastTouchPosition = touchPosition;
            }

            // ─────────────────────────────────────────
            // AL SOLTAR EL DEDO
            // ─────────────────────────────────────────
            if (touch.phase == TouchPhase.Ended)
            {
                isDragging = false;
            }
        }
    }

    private GameObject itemSelect;

    /// <summary>
    /// Marca que el usuario está moviendo/rotando/haciendo zoom al modelo, para
    /// que las flechas de capas bajen su opacidad y no estorben.
    /// </summary>
    private void MarcarInteraccionModelo()
    {
        interaccionModeloActiva = true;

        if (controlesCapas == null)
            controlesCapas = FindAnyObjectByType<ControlesCapasUI>();

        controlesCapas?.Atenuar();
    }

    public bool IsTapOverUI(Vector2 touchPosition)
    {
        if (EventSystem.current == null) return false;
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = touchPosition;
        List<RaycastResult> result = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, result);
        return result.Count > 0;
    }

    private bool IsTapOver3DModel(Vector2 touchPosition)
    {
        if (aRCamera == null) return false;
        Ray ray = aRCamera.ScreenPointToRay(touchPosition);
        if (Physics.Raycast(ray, out RaycastHit hit3DModel))
        {
            // Subir hasta la raíz del modelo (el padre más alto con tag "Item")
            Transform t = hit3DModel.transform;
            Transform raiz = null;
            while (t != null)
            {
                if (t.CompareTag("Item")) raiz = t;
                t = t.parent;
            }

            if (raiz != null)
            {
                itemSelect = raiz.gameObject;
                return true;
            }
        }
        return false;
    }

    public void SetItemPosition()
    {
        if (item3Dmodel != null)
        {
            isDragging = false;
            isPlacingMode = false;

            GameObject arPositionCanvasObj = GameObject.Find("ARPositionCanvas");
            if (arPositionCanvasObj != null)
            {
                // Ocultar solo los botones de confirmar/rechazar (hijos 0 y 1),
                // sin desactivar el canvas completo: si se desactiva el canvas,
                // al colocar el siguiente modelo los botones ya no reaparecen
                // (GameObject.Find no encuentra objetos inactivos).
                arPositionCanvasObj.transform.GetChild(0).gameObject.SetActive(false);
                arPositionCanvasObj.transform.GetChild(1).gameObject.SetActive(false);
            }

            // Avisar al HUD que el modelo ya quedó fijado: habilita los botones
            // de eliminar/captura y el toque en pantalla para volver a mostrarlos.
            FindAnyObjectByType<ARHUDManager>()?.OnModeloColocado();

            // Mostrar las flechas para recorrer las capas del modelo (modo botones).
            FindAnyObjectByType<ControlesCapasUI>()?.MostrarPara(item3Dmodel);

            Debug.Log("Posición del modelo aprobada y fijada correctamente en el entorno AR.");
        }
    }

    public void DeleteItem()
    {
        if (item3Dmodel != null)
        {
            // Asegurar que se destruye la raíz completa
            Transform raiz = item3Dmodel.transform;
            while (raiz.parent != null && raiz.parent.CompareTag("Item"))
                raiz = raiz.parent;

            Destroy(raiz.gameObject);
            item3Dmodel = null;
        }

        itemSelect = null;
        isDragging = false;
        isPlacingMode = false;
        interaccionModeloActiva = false;
        ClearActiveItem();

        // Resetear el HUD: al eliminarse el modelo, los botones de
        // eliminar/captura se ocultan y el toque no debe volver a mostrarlos
        // hasta que se coloque y apruebe otro modelo.
        FindAnyObjectByType<ARHUDManager>()?.OnModeloEliminado();

        // Sin modelo activo no hay capas que recorrer.
        FindAnyObjectByType<ControlesCapasUI>()?.Ocultar();

        if (GameManager.instance != null)
            GameManager.instance.ItemsMenu();
    }

    // NUEVA FUNCIONALIDAD: Rotar el modelo mediante comandos de voz (Izquierda / Derecha)
    public void RotarModeloPorVoz(float direccion)
    {
        if (item3Dmodel != null)
        {
            item3Dmodel.transform.Rotate(0, direccion * vozRotacionGrados, 0, Space.World);
            Debug.Log("Rotando modelo fijado por voz: " + (direccion > 0 ? "Derecha" : "Izquierda"));
        }
        else
        {
            Debug.LogWarning("No hay ningún modelo activo para rotar por voz.");
        }
    }

    public void ColocarPorNombre(string nombre)
    {
        ItemButtonManager[] botones = FindObjectsByType<ItemButtonManager>(FindObjectsSortMode.None);
        foreach (var boton in botones)
        {
            if (boton.GetItemName().ToLower().Contains(nombre.ToLower()))
            {
                boton.Create3DModel();
                if (GameManager.instance != null)
                    GameManager.instance.ArPosition();
                return;
            }
        }
        Debug.LogWarning("No se encontró modelo: " + nombre);
    }

    public void EliminarModelo()
    {
        DeleteItem();
    }
}