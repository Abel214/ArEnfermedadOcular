using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Controla el video tutorial del menú principal.
///
/// El objeto con este script (VideoManager) debe estar SIEMPRE activo y fuera de
/// PanelTutorial: un VideoPlayer dentro de un objeto desactivado no reproduce.
/// </summary>
public class TutorialVideo : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("VideoPlayer que reproduce el tutorial.")]
    public VideoPlayer videoPlayer;

    [Tooltip("AudioSource donde se escucha el audio del video.")]
    public AudioSource audioSource;

    [Tooltip("Panel que muestra el video (empieza desactivado).")]
    public GameObject panelTutorial;

    [Tooltip("Opcional: Aspect Ratio Fitter del VideoDisplay. Se ajusta solo al tamaño real del video.")]
    public AspectRatioFitter ajusteAspecto;

    [Header("Video")]
    [Tooltip("Video importado de Assets/Videos. Si está asignado, se usa este y se ignora el archivo de StreamingAssets.")]
    public VideoClip videoClip;

    [Tooltip("Solo se usa si Video Clip está vacío: nombre del archivo dentro de StreamingAssets.")]
    public string nombreArchivo = "tutorial_720p.mp4";

    private Coroutine rutinaPreparacion;

    private void Awake()
    {
        if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        ConfigurarVideoPlayer();

        // El panel puede estar activo en la escena: se asegura que empiece oculto.
        if (panelTutorial != null)
            panelTutorial.SetActive(false);
    }

    private void ConfigurarVideoPlayer()
    {
        if (videoPlayer == null)
        {
            Debug.LogError("[TutorialVideo] Falta asignar el VideoPlayer.");
            return;
        }

        videoPlayer.playOnAwake = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.waitForFirstFrame = true;

        // Video de Assets/Videos (VideoClip) o, si no hay, archivo de StreamingAssets.
        if (videoClip != null)
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = videoClip;
        }
        else
        {
            videoPlayer.source = VideoSource.Url;
        }

        // Audio del video a través del AudioSource del VideoManager.
        if (audioSource != null)
        {
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.controlledAudioTrackCount = 1;
            videoPlayer.EnableAudioTrack(0, true);
            videoPlayer.SetTargetAudioSource(0, audioSource);
        }
        else
        {
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        }

        videoPlayer.errorReceived += (vp, mensaje) => Debug.LogError("[TutorialVideo] Error de video: " + mensaje);
        videoPlayer.prepareCompleted += vp =>
        {
            AjustarAspecto();
            vp.Play();
        };

        // Cierra solo al terminar. Borra esta línea si quieres que quede la última imagen.
        videoPlayer.loopPointReached += vp => CerrarTutorial();
    }

    /// <summary>Ajusta el VideoDisplay a la proporción real del video (vertical, horizontal, etc.).</summary>
    private void AjustarAspecto()
    {
        if (ajusteAspecto == null || videoPlayer == null) return;
        if (videoPlayer.height <= 0) return;

        ajusteAspecto.aspectRatio = (float)videoPlayer.width / videoPlayer.height;

        // En AutoSize/FitInParent el tamaño se recalcula al cambiar la proporción.
        ajusteAspecto.enabled = false;
        ajusteAspecto.enabled = true;
    }

    /// <summary>Redimensiona la RenderTexture destino para que tenga la misma proporción que el video.</summary>
    private void AjustarRenderTexture(int anchoVideo, int altoVideo)
    {
        var rt = videoPlayer != null ? videoPlayer.targetTexture : null;
        if (rt == null || anchoVideo <= 0 || altoVideo <= 0) return;

        float proporcionVideo = (float)anchoVideo / altoVideo;
        float proporcionRt = (float)rt.width / rt.height;

        if (Mathf.Abs(proporcionVideo - proporcionRt) < 0.01f) return;

        rt.Release();
        rt.height = 1080;
        rt.width = Mathf.RoundToInt(1080f * proporcionVideo);
        rt.Create();
    }

    /// <summary>Abre el panel y prepara el video (se llama desde BtnTutorial).</summary>
    public void AbrirTutorial()
    {
        if (videoPlayer == null) return;

        if (panelTutorial != null)
            panelTutorial.SetActive(true);

        if (rutinaPreparacion != null)
            StopCoroutine(rutinaPreparacion);

        rutinaPreparacion = StartCoroutine(PrepararVideo());
    }

    /// <summary>Detiene el video y oculta el panel (se llama desde BtnCerrar).</summary>
    public void CerrarTutorial()
    {
        if (rutinaPreparacion != null)
        {
            StopCoroutine(rutinaPreparacion);
            rutinaPreparacion = null;
        }

        if (videoPlayer != null)
            videoPlayer.Stop();

        if (panelTutorial != null)
            panelTutorial.SetActive(false);
    }

    private IEnumerator PrepararVideo()
    {
        // --- Camino principal: VideoClip importado de Assets/Videos ---
        if (videoClip != null)
        {
            // La RenderTexture se adapta a la proporción real del video (vertical u horizontal).
            AjustarRenderTexture((int)videoClip.width, (int)videoClip.height);

            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = videoClip;
            videoPlayer.Prepare();
            rutinaPreparacion = null;
            yield break;
        }

        // --- Alternativa: archivo dentro de StreamingAssets ---
        string ruta = Path.Combine(Application.streamingAssetsPath, nombreArchivo);

#if UNITY_ANDROID && !UNITY_EDITOR
        // En Android StreamingAssets vive dentro del APK y el VideoPlayer no puede
        // leer esa ruta: se copia una sola vez a la carpeta de datos de la app.
        string rutaLocal = Path.Combine(Application.persistentDataPath, nombreArchivo);

        if (!File.Exists(rutaLocal))
        {
            using (var peticion = UnityWebRequest.Get(ruta))
            {
                peticion.downloadHandler = new DownloadHandlerFile(rutaLocal);
                yield return peticion.SendWebRequest();

                if (peticion.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError("[TutorialVideo] No se pudo copiar el video: " + peticion.error);
                    rutinaPreparacion = null;
                    yield break;
                }
            }
        }

        ruta = rutaLocal;
#endif

        videoPlayer.source = VideoSource.Url;
        videoPlayer.url = ruta;
        videoPlayer.Prepare();
        rutinaPreparacion = null;

        // Mantiene el método como corrutina también en Editor/escritorio.
        yield break;
    }
}
