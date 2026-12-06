using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla el modal de MenuPrincipal que pregunta al usuario cómo desea
/// manejar la aplicación: "Con botones" o "Puro comando de voz".
///
/// El GameObject raíz puede guardarse activo o inactivo en la escena: Awake()
/// o Mostrar() cablean los listeners una sola vez y luego se oculta el modal.
/// </summary>
public class PanelSeleccionModo : MonoBehaviour
{
    [Header("Raíz del modal")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Botones")]
    [SerializeField] private Button btnConBotones;
    [SerializeField] private Button btnPuroVoz;
    [SerializeField] private Button btnCerrar; // opcional

    private Action<ModoInteraccion> alElegir;
    private bool cableado;

    private void Awake()
    {
        if (panelRoot == null)
            panelRoot = gameObject;

        Cablear();

        // Ocultar el modal al iniciar (después de cablear los listeners).
        panelRoot.SetActive(false);
    }

    private void Cablear()
    {
        if (cableado)
            return;

        cableado = true;

        if (btnConBotones != null)
            btnConBotones.onClick.AddListener(() => Elegir(ModoInteraccion.Botones));

        if (btnPuroVoz != null)
            btnPuroVoz.onClick.AddListener(() => Elegir(ModoInteraccion.Voz));

        if (btnCerrar != null)
            btnCerrar.onClick.AddListener(Cerrar);
    }

    /// <summary>
    /// Muestra el modal y ejecuta el callback con el modo elegido.
    /// </summary>
    public void Mostrar(Action<ModoInteraccion> callback)
    {
        if (panelRoot == null)
            panelRoot = gameObject;

        Cablear();

        alElegir = callback;
        panelRoot.SetActive(true);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
            canvasGroup.DOFade(1f, 0.2f).SetUpdate(true);
        }

        panelRoot.transform.localScale = Vector3.one * 0.9f;
        panelRoot.transform
            .DOScale(Vector3.one, 0.25f)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);
    }

    /// <summary>
    /// Cierra el modal sin elegir modo (no guarda nada ni cambia de escena).
    /// </summary>
    public void Cerrar()
    {
        alElegir = null;
        Ocultar(null);
    }

    private void Elegir(ModoInteraccion modo)
    {
        var callback = alElegir;
        alElegir = null;
        Ocultar(() => callback?.Invoke(modo));
    }

    private void Ocultar(Action onDone)
    {
        if (canvasGroup != null)
        {
            canvasGroup.DOFade(0f, 0.15f)
                .SetUpdate(true)
                .OnComplete(() => Finalizar(onDone));
        }
        else
        {
            Finalizar(onDone);
        }
    }

    private void Finalizar(Action onDone)
    {
        panelRoot.SetActive(false);
        onDone?.Invoke();
    }
}
