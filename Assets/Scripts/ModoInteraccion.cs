using UnityEngine;

/// <summary>
/// Modo de interacción elegido por el usuario antes de entrar a la experiencia AR.
/// </summary>
public enum ModoInteraccion
{
    Botones = 0,
    Voz = 1
}

/// <summary>
/// Almacén estático del modo de interacción. Se guarda en PlayerPrefs para
/// conservarlo entre escenas y entre sesiones.
///
/// Regla de compatibilidad: si se abre InterfazModelosOjosCompletos directamente
/// en el Editor (sin pasar por el modal de MenuPrincipal), se asume "Botones".
/// </summary>
public static class ModoInteraccionStore
{
    private const string PrefsKey = "ar_ocular_modo_interaccion";

    public static ModoInteraccion Modo { get; private set; } = ModoInteraccion.Botones;
    public static bool SeleccionadoEnEstaSesion { get; private set; }

    /// <summary>
    /// Modo que deben consumir las escenas. En el Editor exige que la selección
    /// se haya hecho en esta sesión; en build devuelve el valor persistido.
    /// </summary>
    public static ModoInteraccion ModoActual
    {
        get
        {
#if UNITY_EDITOR
            return SeleccionadoEnEstaSesion ? Modo : ModoInteraccion.Botones;
#else
            return Modo;
#endif
        }
    }

    public static bool EsModoVoz => ModoActual == ModoInteraccion.Voz;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Inicializar()
    {
        SeleccionadoEnEstaSesion = false;
        Modo = (ModoInteraccion)PlayerPrefs.GetInt(PrefsKey, (int)ModoInteraccion.Botones);
    }

    public static void Set(ModoInteraccion modo)
    {
        Modo = modo;
        SeleccionadoEnEstaSesion = true;
        PlayerPrefs.SetInt(PrefsKey, (int)modo);
        PlayerPrefs.Save();
    }

    public static void Restablecer()
    {
        Set(ModoInteraccion.Botones);
        SeleccionadoEnEstaSesion = false;
    }
}
