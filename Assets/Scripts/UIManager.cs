using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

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

    void Start()
    {
        // Estado inicial limpio al entrar a la escena
        ActivarPresentacionEstatica();

        // Nos suscribimos a los eventos del GameManager
        GameManager.instance.OnMainMenu += ActivarPresentacionEstatica;
        GameManager.instance.OnItemsMenu += ActivarMenuDeItems;
        GameManager.instance.OnArPosition += ActivarArPosition;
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