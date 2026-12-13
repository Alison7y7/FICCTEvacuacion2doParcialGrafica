// DEFENSA: Administra las zonas de humo que afectan al jugador durante la emergencia.
// Calcula exposicion acumulada y aplica menos dano cuando el jugador esta agachado.
// La coleccion de zonas activas evita perder el efecto cuando se superponen varios volumenes.
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gestiona el humo ambiental progresivo (niebla URP) y aplica dano continuo
/// diferenciado por postura mientras el jugador permanezca dentro de al menos
/// una zona de humo activa.
/// </summary>
public class HumoAmbiente : MonoBehaviour
{
    [Header("Niebla Ambiental")]
    // Variable visible en el Inspector que guarda color humo para configurar el sistema.
    [SerializeField] Color colorHumo = new Color(0.35f, 0.35f, 0.35f);
    // Variable visible en el Inspector que guarda densidad maxima para configurar el sistema.
    [SerializeField] float densidadMaxima = 0.06f;
    // Variable visible en el Inspector que guarda segundos hasta maximo para configurar el sistema.
    [SerializeField] float segundosHastaMaximo = 30f;

    [Header("Dano por Inhalacion")]
    // Variable visible en el Inspector que guarda controlador para configurar el sistema.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Variable visible en el Inspector que guarda salud jugador para configurar el sistema.
    [SerializeField] SaludJugador saludJugador;
    // Variable visible en el Inspector que guarda dano de pie por segundo para configurar el sistema.
    [SerializeField] float danoDePiePorSegundo = 8f;
    // Variable visible en el Inspector que guarda dano agachado por segundo para configurar el sistema.
    [SerializeField] float danoAgachadoPorSegundo = 3f;

    readonly HashSet<ZonaHumo> zonasConJugador = new HashSet<ZonaHumo>();
    bool activo;
    bool jugadorEnHumoActivo;

    public bool JugadorEnZonaHumo => jugadorEnHumoActivo;
    public float DanoDePiePorSegundo => danoDePiePorSegundo;
    public float DanoAgachadoPorSegundo => danoAgachadoPorSegundo;

    // Metodo Activar: agrupa las instrucciones necesarias para esta tarea.
    public void Activar()
    {
        activo = true;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = colorHumo;
        RenderSettings.fogDensity = 0f;
    }

    // Metodo RegistrarZonaJugador: realiza esta tarea usando los parametros (ZonaHumo zona, bool dentro).
    public void RegistrarZonaJugador(ZonaHumo zona, bool dentro)
    {
        // Comprueba (zona == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (zona == null)
        {
            return;
        }

        // Comprueba (dentro) para ejecutar el bloque solo cuando el estado sea valido.
        if (dentro)
        {
            zonasConJugador.Add(zona);
        }
        // Ejecuta la alternativa cuando la condicion anterior no se cumplio.
        else
        {
            zonasConJugador.Remove(zona);
        }
    }

    // Unity ejecuta Update en cada frame para actualizar el comportamiento durante la partida.
    void Update()
    {
        // Comprueba (activo) para ejecutar el bloque solo cuando el estado sea valido.
        if (activo)
        {
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            float paso = segundosHastaMaximo > 0f ? (densidadMaxima / segundosHastaMaximo) * Time.deltaTime : densidadMaxima;
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, densidadMaxima, paso);
        }

        jugadorEnHumoActivo = TieneZonaActivaConJugador();
        // Comprueba (!jugadorEnHumoActivo || saludJugador == null || saludJugador.EstaDerrotado) para ejecutar el bloque solo cuando el estado sea valido.
        if (!jugadorEnHumoActivo || saludJugador == null || saludJugador.EstaDerrotado)
        {
            return;
        }

        float danoPorSegundo = (controlador != null && controlador.EstaAgachado)
            ? danoAgachadoPorSegundo
            : danoDePiePorSegundo;

        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        saludJugador.AplicarDanoExterno(danoPorSegundo * Time.deltaTime);
    }

    // Metodo TieneZonaActivaConJugador: agrupa las instrucciones necesarias para esta tarea.
    bool TieneZonaActivaConJugador()
    {
        // Comprueba (zonasConJugador.Count == 0) para ejecutar el bloque solo cuando el estado sea valido.
        if (zonasConJugador.Count == 0)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return false;
        }

        // Recorre uno por uno los elementos de (ZonaHumo zona in zonasConJugador).
        foreach (ZonaHumo zona in zonasConJugador)
        {
            // Comprueba (zona != null && zona.EstaActivaParaDano) para ejecutar el bloque solo cuando el estado sea valido.
            if (zona != null && zona.EstaActivaParaDano)
            {
                // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
                return true;
            }
        }
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return false;
    }
}
