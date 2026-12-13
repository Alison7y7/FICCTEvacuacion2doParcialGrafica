// DEFENSA: Activa nuevos focos de fuego de forma gradual durante la emergencia.
// La corrutina espera los intervalos configurados y limita la propagacion para conservar rendimiento.
using System.Collections;
using UnityEngine;

/// <summary>
/// Sistema centralizado de propagacion progresiva del fuego tras el inicio de emergencia.
/// Reutiliza focos potenciales pre-colocados (sin crear instancias ilimitadas),
/// mantiene el patio seguro, evita bloquear todas las rutas y se detiene al finalizar la partida.
/// </summary>
public class PropagadorFuego : MonoBehaviour
{
    [Header("Referencias")]
    // Variable visible en el Inspector que guarda gestor emergencia para configurar el sistema.
    [SerializeField] GestorEmergencia gestorEmergencia;
    // Variable visible en el Inspector que guarda salud jugador para configurar el sistema.
    [SerializeField] SaludJugador saludJugador;
    // Variable visible en el Inspector que guarda focos iniciales para configurar el sistema.
    [SerializeField] Fuego[] focosIniciales;
    // Variable visible en el Inspector que guarda focos potenciales para configurar el sistema.
    [SerializeField] Fuego[] focosPotenciales;

    [Header("Temporizadores de Propagacion")]
    // Variable visible en el Inspector que guarda retraso primera propagacion para configurar el sistema.
    [SerializeField] float retrasoPrimeraPropagacion = 14f;
    // Variable visible en el Inspector que guarda intervalo activacion foco para configurar el sistema.
    [SerializeField] float intervaloActivacionFoco = 18f;
    // Variable visible en el Inspector que guarda intervalo intensificar foco para configurar el sistema.
    [SerializeField] float intervaloIntensificarFoco = 24f;
    // Variable visible en el Inspector que guarda maximo focos activos simultaneos para configurar el sistema.
    [SerializeField] int maximoFocosActivosSimultaneos = 7;
    // Variable visible en el Inspector que guarda maximo fuegos grandes simultaneos para configurar el sistema.
    [SerializeField] int maximoFuegosGrandesSimultaneos = 3;

    Coroutine rutinaActivacion;
    Coroutine rutinaIntensificacion;
    bool propagacionActiva;

    // Unity ejecuta OnEnable al activar el componente; aqui se conectan los eventos.
    void OnEnable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia += IniciarPropagacion;
        }
    }

    // Unity ejecuta OnDisable al desactivar el componente; aqui se desconectan los eventos.
    void OnDisable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia -= IniciarPropagacion;
        }
        DetenerPropagacion();
    }

    // Metodo IniciarPropagacion: agrupa las instrucciones necesarias para esta tarea.
    public void IniciarPropagacion()
    {
        // Comprueba (propagacionActiva) para ejecutar el bloque solo cuando el estado sea valido.
        if (propagacionActiva)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return;
        }

        propagacionActiva = true;
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        rutinaActivacion = StartCoroutine(CorrutinaActivarFocos());
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        rutinaIntensificacion = StartCoroutine(CorrutinaIntensificarFocos());
    }

    // Metodo DetenerPropagacion: agrupa las instrucciones necesarias para esta tarea.
    public void DetenerPropagacion()
    {
        propagacionActiva = false;
        // Comprueba (rutinaActivacion != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (rutinaActivacion != null)
        {
            StopCoroutine(rutinaActivacion);
            rutinaActivacion = null;
        }
        // Comprueba (rutinaIntensificacion != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (rutinaIntensificacion != null)
        {
            StopCoroutine(rutinaIntensificacion);
            rutinaIntensificacion = null;
        }
    }

    // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
    IEnumerator CorrutinaActivarFocos()
    {
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        yield return new WaitForSeconds(retrasoPrimeraPropagacion);

        int indice = 0;
        while (propagacionActiva && !PartidaTerminada())
        {
            // Comprueba (focosPotenciales == null || indice >= focosPotenciales.Length) para ejecutar el bloque solo cuando el estado sea valido.
            if (focosPotenciales == null || indice >= focosPotenciales.Length)
            {
                break;
            }

            // Comprueba (ContarFocosActivos() < maximoFocosActivosSimultaneos) para ejecutar el bloque solo cuando el estado sea valido.
            if (ContarFocosActivos() < maximoFocosActivosSimultaneos)
            {
                Fuego foco = focosPotenciales[indice];
                // Comprueba (foco != null && foco.EstadoActual == EstadoFuego.Inactivo) para ejecutar el bloque solo cuando el estado sea valido.
                if (foco != null && foco.EstadoActual == EstadoFuego.Inactivo)
                {
                    foco.EncenderConTamano(EstadoFuego.Pequeno);
                }
                indice++;
            }

            // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
            yield return new WaitForSeconds(intervaloActivacionFoco);
        }

        rutinaActivacion = null;
    }

    // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
    IEnumerator CorrutinaIntensificarFocos()
    {
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        yield return new WaitForSeconds(retrasoPrimeraPropagacion + intervaloIntensificarFoco);

        while (propagacionActiva && !PartidaTerminada())
        {
            // Comprueba (ContarFuegosGrandes() < maximoFuegosGrandesSimultaneos) para ejecutar el bloque solo cuando el estado sea valido.
            if (ContarFuegosGrandes() < maximoFuegosGrandesSimultaneos)
            {
                Fuego candidato = BuscarSiguienteFuegoPequeno();
                // Comprueba (candidato != null) para ejecutar el bloque solo cuando el estado sea valido.
                if (candidato != null)
                {
                    candidato.CrecerAGrande();
                }
            }

            // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
            yield return new WaitForSeconds(intervaloIntensificarFoco);
        }

        rutinaIntensificacion = null;
    }

    // Metodo PartidaTerminada: agrupa las instrucciones necesarias para esta tarea.
    bool PartidaTerminada()
    {
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return saludJugador != null && saludJugador.EstaDerrotado;
    }

    // Metodo ContarFocosActivos: agrupa las instrucciones necesarias para esta tarea.
    int ContarFocosActivos()
    {
        int total = 0;
        if (focosIniciales != null)
        {
            for (int i = 0; i < focosIniciales.Length; i++)
            {
                // Comprueba (focosIniciales[i] != null && focosIniciales[i].EstaActivo) para ejecutar el bloque solo cuando el estado sea valido.
                if (focosIniciales[i] != null && focosIniciales[i].EstaActivo) total++;
            }
        }
        if (focosPotenciales != null)
        {
            for (int i = 0; i < focosPotenciales.Length; i++)
            {
                // Comprueba (focosPotenciales[i] != null && focosPotenciales[i].EstaActivo) para ejecutar el bloque solo cuando el estado sea valido.
                if (focosPotenciales[i] != null && focosPotenciales[i].EstaActivo) total++;
            }
        }
        return total;
    }

    // Metodo ContarFuegosGrandes: agrupa las instrucciones necesarias para esta tarea.
    int ContarFuegosGrandes()
    {
        int total = 0;
        if (focosIniciales != null)
        {
            for (int i = 0; i < focosIniciales.Length; i++)
            {
                // Comprueba (focosIniciales[i] != null && focosIniciales[i].EsGrande) para ejecutar el bloque solo cuando el estado sea valido.
                if (focosIniciales[i] != null && focosIniciales[i].EsGrande) total++;
            }
        }
        if (focosPotenciales != null)
        {
            for (int i = 0; i < focosPotenciales.Length; i++)
            {
                // Comprueba (focosPotenciales[i] != null && focosPotenciales[i].EsGrande) para ejecutar el bloque solo cuando el estado sea valido.
                if (focosPotenciales[i] != null && focosPotenciales[i].EsGrande) total++;
            }
        }
        return total;
    }

    // Metodo BuscarSiguienteFuegoPequeno: agrupa las instrucciones necesarias para esta tarea.
    Fuego BuscarSiguienteFuegoPequeno()
    {
        if (focosIniciales != null)
        {
            for (int i = 0; i < focosIniciales.Length; i++)
            {
                // Comprueba (focosIniciales[i] != null && focosIniciales[i].PuedeCrecer) para ejecutar el bloque solo cuando el estado sea valido.
                if (focosIniciales[i] != null && focosIniciales[i].PuedeCrecer)
                    // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
                    return focosIniciales[i];
            }
        }
        if (focosPotenciales != null)
        {
            for (int i = 0; i < focosPotenciales.Length; i++)
            {
                // Comprueba (focosPotenciales[i] != null && focosPotenciales[i].PuedeCrecer) para ejecutar el bloque solo cuando el estado sea valido.
                if (focosPotenciales[i] != null && focosPotenciales[i].PuedeCrecer)
                    // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
                    return focosPotenciales[i];
            }
        }
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return null;
    }
}
