// DEFENSA: Alterna la iluminacion normal y la iluminacion roja de emergencia al sonar la alarma.
// Las listas de luces permiten cambiar todo el edificio desde un unico evento del GestorEmergencia.
using UnityEngine;

/// <summary>
/// Controla los dos grupos de iluminacion: apaga realmente las luces normales
/// al iniciar la emergencia y activa con parpadeo las luces de emergencia en los 4 pisos.
/// </summary>
public class LucesAlarma : MonoBehaviour
{
    [Header("Iluminacion de Emergencia")]
    // Variable visible en el Inspector que guarda luces para configurar el sistema.
    [SerializeField] Light[] luces;
    // Variable visible en el Inspector que guarda intensidad minima para configurar el sistema.
    [SerializeField] float intensidadMinima = 0.85f;
    // Variable visible en el Inspector que guarda intensidad maxima para configurar el sistema.
    [SerializeField] float intensidadMaxima = 3.2f;
    // Variable visible en el Inspector que guarda velocidad para configurar el sistema.
    [SerializeField] float velocidad = 2.2f;

    [Header("Iluminacion Normal (se apaga en emergencia)")]
    // Variable visible en el Inspector que guarda luces normales para configurar el sistema.
    [SerializeField] Light[] lucesNormales;

    [Header("Ambiente y Sol")]
    // Variable visible en el Inspector que guarda sol para configurar el sistema.
    [SerializeField] Light sol;
    // Variable visible en el Inspector que guarda intendidad sol emergencia para configurar el sistema.
    [SerializeField] float intendidadSolEmergencia = 0.4f;
    // Variable visible en el Inspector que guarda intensidad cielo emergencia para configurar el sistema.
    [SerializeField] float intensidadCieloEmergencia = 0.45f;

    bool activas;

    // Unity ejecuta Awake al crear el objeto; aqui se preparan referencias antes de iniciar.
    void Awake()
    {
        if (lucesNormales != null)
        {
            for (int i = 0; i < lucesNormales.Length; i++)
            {
                if (lucesNormales[i] != null)
                {
                    lucesNormales[i].enabled = true;
                }
            }
        }

        if (luces != null)
        {
            for (int i = 0; i < luces.Length; i++)
            {
                if (luces[i] != null)
                {
                    luces[i].enabled = false;
                }
            }
        }
    }

    // Metodo Activar: agrupa las instrucciones necesarias para esta tarea.
    public void Activar()
    {
        // Comprueba (activas) para ejecutar el bloque solo cuando el estado sea valido.
        if (activas)
        {
            return;
        }

        activas = true;

        // Comprueba (sol != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (sol != null)
        {
            sol.intensity = intendidadSolEmergencia;
        }

        RenderSettings.ambientIntensity = intensidadCieloEmergencia;
        DynamicGI.UpdateEnvironment();

        // Apagado real de todas las luces normales al comenzar la emergencia
        if (lucesNormales != null)
        {
            for (int i = 0; i < lucesNormales.Length; i++)
            {
                if (lucesNormales[i] != null)
                {
                    lucesNormales[i].enabled = false;
                }
            }
        }

        if (luces != null)
        {
            for (int i = 0; i < luces.Length; i++)
            {
                if (luces[i] != null)
                {
                    luces[i].enabled = true;
                }
            }
        }
    }

    // Unity ejecuta Update en cada frame para actualizar el comportamiento durante la partida.
    void Update()
    {
        // Comprueba (!activas || luces == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (!activas || luces == null)
        {
            return;
        }

        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        float latido = Mathf.PingPong(Time.time * velocidad, 1f);
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        float intensidad = Mathf.Lerp(intensidadMinima, intensidadMaxima, latido);
        // Repite el bloque controlando el indice (int i = 0; i < luces.Length; i++).
        for (int i = 0; i < luces.Length; i++)
        {
            // Comprueba (luces[i] != null) para ejecutar el bloque solo cuando el estado sea valido.
            if (luces[i] != null)
            {
                luces[i].intensity = intensidad;
            }
        }
    }
}
