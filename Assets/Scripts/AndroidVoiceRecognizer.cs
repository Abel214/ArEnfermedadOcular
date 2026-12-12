using UnityEngine;
using UnityEngine.Android;

public class AndroidVoiceRecognizer : MonoBehaviour
{
    public static AndroidVoiceRecognizer Instance;
    public System.Action<string> OnCommandRecognized;

    private AndroidJavaObject speechRecognizer;
    private bool isListening = false;
    private bool sesionActiva = false; // Controla si el usuario activó la escucha manualmente
    private bool avisoEditorMostrado = false;

    void Awake()
    {
        Instance = this;
        // El permiso del micrófono NO se pide al entrar a la escena: se pide al
        // habilitar los comandos de voz desde Configuración (SettingsManager) o,
        // como respaldo, al iniciar la escucha automática en modo voz.
    }

    void Start()
    {
        // El micrófono arranca apagado por defecto, esperando la interacción del usuario.
        Debug.Log("=== AndroidVoiceRecognizer en espera de interacción del usuario ===");
    }

    public void IniciarEscuchaManual()
    {
        sesionActiva = true;
        StartListening();
    }

    public void DetenerEscuchaManual()
    {
        sesionActiva = false;
        StopListeningNative();
    }

    public bool SesionActiva => sesionActiva;
    public bool EstaEscuchando => isListening;

    /// <summary>
    /// Arranca la escucha sin intervención del usuario (modo "Puro comando de voz").
    /// Espera a que el permiso de micrófono esté concedido antes de iniciar.
    /// </summary>
    public void IniciarEscuchaAuto()
    {
        StartCoroutine(IniciarEscuchaAutoRutina());
    }

    private System.Collections.IEnumerator IniciarEscuchaAutoRutina()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // Respaldo: si el usuario habilitó la voz pero aún no dio el permiso,
        // se solicita aquí (solo en modo voz, que es cuando se llega a este punto).
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            Permission.RequestUserPermission(Permission.Microphone);

        float t = 0f;
        while (!Permission.HasUserAuthorizedPermission(Permission.Microphone) && t < 5f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (Permission.HasUserAuthorizedPermission(Permission.Microphone))
            IniciarEscuchaManual();
#else
        yield break;
#endif
    }

    private void StopListeningNative()
    {
        // Las llamadas al SpeechRecognizer nativo pueden fallar si el objeto ya
        // fue destruido (por ejemplo, al tocar "volver" mientras escucha).
        try
        {
            speechRecognizer?.Call("stopListening");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Error al detener el reconocimiento: " + e.Message);
        }

        try
        {
            speechRecognizer?.Call("destroy");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Error al destruir el reconocedor: " + e.Message);
        }

        speechRecognizer = null;
        isListening = false;
    }

    public void StartListening()
    {
        if (!sesionActiva || isListening) return;

#if !UNITY_ANDROID || UNITY_EDITOR
        // El SpeechRecognizer nativo solo existe en el dispositivo Android.
        // En el Editor (o en escritorio) no hay currentActivity y AndroidJNI
        // lanza "Field currentActivity ... not found".
        if (!avisoEditorMostrado)
        {
            Debug.Log("[AndroidVoiceRecognizer] Reconocimiento nativo omitido: solo funciona en Android.");
            avisoEditorMostrado = true;
        }
        return;
#endif

        isListening = true;
        Debug.Log("=== INICIANDO ESCUCHA MANUAL ===");

        AndroidJavaClass unityPlayer =
            new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        AndroidJavaObject activity =
            unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

        activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            try
            {
                speechRecognizer?.Call("destroy");
                speechRecognizer = null;

                AndroidJavaClass srClass =
                    new AndroidJavaClass("android.speech.SpeechRecognizer");
                speechRecognizer = srClass.CallStatic<AndroidJavaObject>(
                    "createSpeechRecognizer", activity);

                speechRecognizer.Call("setRecognitionListener",
                    new SpeechListener(this));

                AndroidJavaObject intent = new AndroidJavaObject(
                    "android.content.Intent",
                    "android.speech.action.RECOGNIZE_SPEECH");
                intent.Call<AndroidJavaObject>("putExtra",
                    "android.speech.extra.LANGUAGE_MODEL", "free_form");
                intent.Call<AndroidJavaObject>("putExtra",
                    "android.speech.extra.LANGUAGE", "es");
                intent.Call<AndroidJavaObject>("putExtra",
                    "android.speech.extra.MAX_RESULTS", 3);
                intent.Call<AndroidJavaObject>("putExtra",
                    "android.speech.extra.SPEECH_INPUT_COMPLETE_SILENCE_LENGTH_MILLIS", 1500);
                intent.Call<AndroidJavaObject>("putExtra",
                    "android.speech.extra.SPEECH_INPUT_POSSIBLY_COMPLETE_SILENCE_LENGTH_MILLIS", 1500);

                speechRecognizer.Call("startListening", intent);
                Debug.Log("Escuchando activamente...");
            }
            catch (System.Exception e)
            {
                Debug.LogError("Error: " + e.Message);
                isListening = false;
                if (sesionActiva)
                    UnityMainThreadDispatcher.Instance()
                        .Enqueue(() => Invoke("StartListening", 1f));
            }
        }));
    }

    public void OnResultReceived(string text)
    {
        isListening = false;
        Debug.Log("✅ Comando reconocido: " + text);
        OnCommandRecognized?.Invoke(text.ToLower().Trim());

        // Si la sesión sigue activa por el usuario, vuelve a escuchar para el siguiente comando
        if (sesionActiva)
            UnityMainThreadDispatcher.Instance()
                .Enqueue(() => Invoke("StartListening", 0.5f));
    }

    public void OnErrorReceived(int errorCode)
    {
        isListening = false;
        Debug.LogWarning("Error de reconocimiento: " + errorCode);

        // Error 9 = ERROR_INSUFFICIENT_PERMISSIONS: pedir permiso y reintentar.
        if (errorCode == 9)
        {
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
                Permission.RequestUserPermission(Permission.Microphone);

            if (sesionActiva)
                UnityMainThreadDispatcher.Instance()
                    .Enqueue(() => Invoke("StartListening", 2f));
            return;
        }

        // Reintentar si el usuario mantiene la sesión activa.
        if (sesionActiva)
            UnityMainThreadDispatcher.Instance()
                .Enqueue(() => Invoke("StartListening", 1f));
    }

    void OnDestroy()
    {
        sesionActiva = false;
        StopListeningNative();
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            StopListeningNative();
        }
        else if (sesionActiva)
        {
            // Al volver del segundo plano, reanudar la escucha si seguía activa.
            StartListening();
        }
    }
}

// ==========================================
// CLASE AUXILIAR PARA ESCUCHAR EVENTOS NATIVOS
// ==========================================
public class SpeechListener : AndroidJavaProxy
{
    private AndroidVoiceRecognizer recognizer;

    public SpeechListener(AndroidVoiceRecognizer r)
        : base("android.speech.RecognitionListener") => recognizer = r;

    public void onResults(AndroidJavaObject bundle)
    {
        try
        {
            AndroidJavaObject results = bundle.Call<AndroidJavaObject>(
                "getStringArrayList", "results_recognition");
            string text = results.Call<string>("get", 0);
            UnityMainThreadDispatcher.Instance()
                .Enqueue(() => recognizer.OnResultReceived(text));
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error: " + e.Message);
        }
    }

    public void onError(int error)
    {
        UnityMainThreadDispatcher.Instance()
            .Enqueue(() => recognizer.OnErrorReceived(error));
    }

    public void onReadyForSpeech(AndroidJavaObject p) { Debug.Log("Listo para escuchar"); }
    public void onBeginningOfSpeech() { }
    public void onRmsChanged(float r) { }
    public void onBufferReceived(AndroidJavaObject b) { }
    public void onEndOfSpeech() { }
    public void onPartialResults(AndroidJavaObject b) { }
    public void onEvent(int t, AndroidJavaObject b) { }
}