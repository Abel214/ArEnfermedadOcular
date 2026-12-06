using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class BotonMicrofonoController : MonoBehaviour
{
    [Header("Referencias Visuales")]
    [SerializeField] private Image imagenIconoMicrofono; // El componente Image del hijo IconoMicrofono
    [SerializeField] private Sprite spriteMicOff;        // Icono apagado (tachado)
    [SerializeField] private Sprite spriteMicOn;         // Icono encendido (activo)
    [SerializeField] private TMP_Text textoGuia;         // El texto de indicaciones central

    [Header("Anillo de Resplandor")]
    [SerializeField] private GameObject anilloPulso;     // El halo circular exterior

    private bool estaEscuchando = false;
    private Tweener pulsoTween;

    void Start()
    {
        // En modo "Puro comando de voz" el estado encendido lo define el modo,
        // sin depender del orden de ejecución de Start() entre scripts.
        if (ModoInteraccionStore.EsModoVoz)
        {
            EstablecerEstado(true, controlarReconocimiento: false);
            return;
        }

        // Estado inicial obligatorio: Apagado, texto visible y sin escuchar
        if (imagenIconoMicrofono != null && spriteMicOff != null)
        {
            imagenIconoMicrofono.sprite = spriteMicOff;
            imagenIconoMicrofono.gameObject.SetActive(true);
        }
        if (anilloPulso != null)
        {
            anilloPulso.SetActive(false);
        }
        if (textoGuia != null)
        {
            textoGuia.gameObject.SetActive(true);
            textoGuia.alpha = 0.8f;
        }
    }

    public void AlternarEscucha()
    {
        EstablecerEstado(!estaEscuchando);
    }

    /// <summary>
    /// Fija el estado del micrófono y, opcionalmente, controla el reconocedor nativo.
    /// Se usa al entrar en modo "Puro comando de voz" para sincronizar el icono
    /// con la escucha automática sin disparar dos veces el reconocimiento.
    /// </summary>
    public void EstablecerEstado(bool escuchando, bool controlarReconocimiento = true)
    {
        estaEscuchando = escuchando;
        AplicarEstadoVisual(escuchando);

        if (!controlarReconocimiento)
            return;

        if (escuchando)
            AndroidVoiceRecognizer.Instance?.IniciarEscuchaManual();
        else
            AndroidVoiceRecognizer.Instance?.DetenerEscuchaManual();
    }

    private void AplicarEstadoVisual(bool escuchando)
    {
        if (escuchando)
        {
            // Cambiar a icono encendido
            if (imagenIconoMicrofono != null && spriteMicOn != null)
            {
                imagenIconoMicrofono.sprite = spriteMicOn;
                imagenIconoMicrofono.gameObject.SetActive(true);
            }

            // Activar halo de pulso
            if (anilloPulso != null)
                anilloPulso.SetActive(true);

            // Animación de pulso continuo con DOTween
            if (pulsoTween != null)
                pulsoTween.Kill();

            transform.localScale = Vector3.one;
            pulsoTween = transform.DOScale(1.12f, 0.5f).SetLoops(-1, LoopType.Yoyo);
        }
        else
        {
            // Cambiar a icono apagado
            if (imagenIconoMicrofono != null && spriteMicOff != null)
            {
                imagenIconoMicrofono.sprite = spriteMicOff;
                imagenIconoMicrofono.gameObject.SetActive(true);
            }

            // Mostrar nuevamente el texto guía
            if (textoGuia != null)
            {
                textoGuia.gameObject.SetActive(true);
                textoGuia.DOFade(0.8f, 0.3f);
            }

            // Desactivar halo
            if (anilloPulso != null)
                anilloPulso.SetActive(false);

            // Detener animación de pulso y regresar a escala normal
            if (pulsoTween != null)
            {
                pulsoTween.Kill();
                pulsoTween = null;
            }

            transform.localScale = Vector3.one;
        }
    }
}