using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class UIManager : MonoBehaviour
{
    [Header("Paneles de Interfaz")]
    [SerializeField] private GameObject panelPresentacionEstatica; // El fondo oscuro con las instrucciones iniciales
    [SerializeField] private GameObject itemsMenuCanvas;           // El scrollbar con los modelos de ojos
    [SerializeField] private GameObject arPositionCanvas;          // Botones de confirmar/eliminar en AR
    [SerializeField] private GameObject aiCanvas;

    [Header("Menú de modelos")]
    [Tooltip("Flecha superior que cierra el menú de modelos. Se ve solo mientras el menú está abierto.")]
    [SerializeField] private GameObject botonCerrarMenu;

    [Header("Componentes de Realidad Aumentada")]
    [SerializeField] private GameObject arSessionObj;              // El objeto AR Session
    [SerializeField] private GameObject xrOriginObj;               // El objeto XR Origin (Mobile AR)

    [Header("Modo de interacción")]
    [Tooltip("Botón de volver con flecha (arriba a la izquierda). Se oculta en modo voz.")]
    [SerializeField] private GameObject botonVolverInicio;
    [Tooltip("Botón del ojo / mostrar modelos (abajo a la izquierda). Se oculta en modo voz.")]
    [SerializeField] private GameObject botonMostrarModelos;
    [Tooltip("Controlador visual del micrófono para sincronizar su estado con la escucha automática.")]
    [SerializeField] private BotonMicrofonoController botonMicrofono;
    [Tooltip("Texto guía de la vista inicial (Txt_instrucciones).")]
    [SerializeField] private TMP_Text textoGuia;
    [SerializeField, TextArea(2, 4)] private string guiaModoBotones =
        "Toque el ícono del ojo para ver los modelos disponibles";
    [SerializeField, TextArea(2, 4)] private string guiaModoVoz =
        "Escuchando… diga: «Mostrar modelos», «Catarata» o «Girar izquierda». Para volver, use la flecha superior.";
    [SerializeField] private bool iniciarEscuchaAutomaticaEnModoVoz = true;

    void Start()
    {
        // Estado inicial limpio al entrar a la escena
        ActivarPresentacionEstatica();

        // Nos suscribimos a los eventos del GameManager
        GameManager.instance.OnMainMenu += ActivarPresentacionEstatica;
        GameManager.instance.OnItemsMenu += ActivarMenuDeItems;
        GameManager.instance.OnArPosition += ActivarArPosition;

        // Aplicar el modo elegido en MenuPrincipal y reaplicarlo cada vez que
        // se vuelve a la vista inicial (por ejemplo, tras un comando "volver").
        AplicarModoInteraccion();
        GameManager.instance.OnMainMenu += AplicarModoInteraccion;
    }

    private void AplicarModoInteraccion()
    {
        bool voz = ModoInteraccionStore.EsModoVoz;

        // La flecha de volver se mantiene visible en los dos modos: es la salida
        // para regresar a Configuración y desactivar los comandos de voz.
        if (botonVolverInicio != null)
            botonVolverInicio.SetActive(true);

        if (botonMostrarModelos != null)
            botonMostrarModelos.SetActive(!voz);

        // El micrófono solo se muestra en modo voz. En modo botones queda oculto
        // y apagado: no se pide permiso ni se inicia la escucha.
        if (botonMicrofono != null)
        {
            botonMicrofono.gameObject.SetActive(voz);

            if (!voz)
                botonMicrofono.EstablecerEstado(false, controlarReconocimiento: false);
        }

        if (textoGuia != null)
        {
            // Al volver a la vista inicial el texto pudo quedar con alpha 0
            // (tras colocar un modelo o tocar el micrófono). Se restaura siempre.
            textoGuia.DOKill();
            textoGuia.gameObject.SetActive(true);
            textoGuia.alpha = 0.8f;
            textoGuia.text = voz ? guiaModoVoz : guiaModoBotones;
        }

        var hud = FindAnyObjectByType<ARHUDManager>();
        if (hud != null)
            hud.AplicarModo(voz);

        if (!voz)
        {
            // Seguridad: si quedó una sesión de escucha abierta, se cierra.
            if (AndroidVoiceRecognizer.Instance != null)
                AndroidVoiceRecognizer.Instance.DetenerEscuchaManual();

            return;
        }

        // Icono del micrófono en estado "encendido" sin disparar dos veces el reconocimiento.
        if (botonMicrofono != null)
            botonMicrofono.EstablecerEstado(true, controlarReconocimiento: false);

        if (iniciarEscuchaAutomaticaEnModoVoz && AndroidVoiceRecognizer.Instance != null)
            AndroidVoiceRecognizer.Instance.IniciarEscuchaAuto();

        // Permite colocar modelos por voz sin haber abierto antes el menú de modelos.
        var data = FindAnyObjectByType<DataManager>();
        if (data != null)
            data.EnsureButtonsCreated();
    }

    // Fallback de seguridad: en modo voz el botón de volver está oculto,
    // así que el botón físico "Atrás" de Android vuelve al menú principal.
    void Update()
    {
        if (!ModoInteraccionStore.EsModoVoz)
            return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            var volver = FindAnyObjectByType<BotonVolverInicio>(FindObjectsInactive.Include);
            if (volver != null)
                volver.VolverAlInicio();
        }
    }

    private void ActivarPresentacionEstatica()
    {
        // Mostrar panel estático y apagar el AR al volver al inicio
        if (panelPresentacionEstatica != null)
            panelPresentacionEstatica.SetActive(true);

        if (arSessionObj != null) arSessionObj.SetActive(false);
        if (xrOriginObj != null) xrOriginObj.SetActive(false);

        // Ocultar menús de ítems y AR
        if (itemsMenuCanvas != null)
        {
            itemsMenuCanvas.transform.GetChild(0).transform.DOScale(Vector3.zero, 0.3f);
            itemsMenuCanvas.transform.GetChild(1).transform.DOScale(Vector3.zero, 0.3f);
        }

        if (botonCerrarMenu != null)
            botonCerrarMenu.SetActive(false);

        if (arPositionCanvas != null)
        {
            arPositionCanvas.transform.GetChild(0).transform.DOScale(Vector3.zero, 0.3f);
            arPositionCanvas.transform.GetChild(1).transform.DOScale(Vector3.zero, 0.3f);
        }

        if (aiCanvas != null)
            aiCanvas.SetActive(false);
    }

    private void ActivarMenuDeItems()
    {
        // 1. Ocultar la presentación estática de bienvenida
        if (panelPresentacionEstatica != null)
            panelPresentacionEstatica.SetActive(false);

        // 2. ¡ENCENDER EL ENTORNO DE AR! (Cámara y sesión listas)
        if (arSessionObj != null) arSessionObj.SetActive(true);
        if (xrOriginObj != null) xrOriginObj.SetActive(true);

        // 3. Mostrar el scrollbar con los modelos de ojos de forma fluida
        if (itemsMenuCanvas != null)
        {
            itemsMenuCanvas.transform.GetChild(0).transform.DOScale(Vector3.one, 0.5f);
            itemsMenuCanvas.transform.GetChild(1).transform.DOScale(Vector3.one, 0.3f);
            itemsMenuCanvas.transform.GetChild(1).transform.DOMoveY(300, 0.3f);
        }

        // La flecha de regreso del menú de modelos acompaña al panel: solo se ve con el menú abierto.
        if (botonCerrarMenu != null)
            botonCerrarMenu.SetActive(true);
    }

    private void ActivarArPosition()
    {
        // Ocultar menú de ítems cuando ya se seleccionó y colocó el modelo en AR
        if (itemsMenuCanvas != null)
        {
            itemsMenuCanvas.transform.GetChild(0).transform.DOScale(Vector3.zero, 0.5f);
            itemsMenuCanvas.transform.GetChild(1).transform.DOScale(Vector3.zero, 0.3f);
        }

        if (botonCerrarMenu != null)
            botonCerrarMenu.SetActive(false);

        // Mostrar controles de posición en AR
        if (arPositionCanvas != null)
        {
            // Reactivar el canvas y sus botones (Delete/Aprove): el flujo de
            // aprobado los oculta con SetActive(false) y, si no se reactivan
            // aquí, al colocar el siguiente modelo ya no reaparecen.
            arPositionCanvas.SetActive(true);
            arPositionCanvas.transform.GetChild(0).gameObject.SetActive(true);
            arPositionCanvas.transform.GetChild(1).gameObject.SetActive(true);
            arPositionCanvas.transform.GetChild(0).transform.DOScale(Vector3.one, 0.3f);
            arPositionCanvas.transform.GetChild(1).transform.DOScale(Vector3.one, 0.3f);
        }
    }
}