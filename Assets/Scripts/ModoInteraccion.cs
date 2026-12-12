using UnityEngine;

/// <summary>
/// Modo de interacción elegido por el usuario dentro de la sesión actual.
/// </summary>
public enum ModoInteraccion
{
    Botones = 0,
    Voz = 1
}

/// <summary>
/// Almacén estático del modo de interacción de la sesión actual.
///
/// IMPORTANTE: el modo NO se guarda en PlayerPrefs. Cada vez que se abre la app
/// se arranca en "Botones"; si el usuario quiere probar los comandos de voz, los
/// habilita desde Configuración y se mantienen mientras la app siga abierta
/// (al cerrarla y volver a entrar se restablecen los botones).
/// </summary>
public static class ModoInteraccionStore
{
    // Clave antigua de versiones anteriores. Solo se usa para borrarla.
    private const string PrefsKey = "ar_ocular_modo_interaccion";

    public static ModoInteraccion Modo { get; private set; } = ModoInteraccion.Botones;

    public static ModoInteraccion ModoActual => Modo;
    public static bool EsModoVoz => Modo == ModoInteraccion.Voz;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Inicializar()
    {
        // Cada inicio de la app/sesión vuelve a empezar en modo botones.
        Modo = ModoInteraccion.Botones;

        // Limpia la preferencia que guardaban las versiones anteriores.
        if (PlayerPrefs.HasKey(PrefsKey))
        {
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
        }
    }

    public static void Set(ModoInteraccion modo)
    {
        Modo = modo;
    }

    /// <summary>
    /// Activa o desactiva los comandos de voz. Lo usa Configuración.
    /// Solo afecta a la sesión actual.
    /// </summary>
    public static void HabilitarVoz(bool habilitar)
    {
        Modo = habilitar ? ModoInteraccion.Voz : ModoInteraccion.Botones;
    }

    public static void Restablecer()
    {
        Modo = ModoInteraccion.Botones;
    }
}
