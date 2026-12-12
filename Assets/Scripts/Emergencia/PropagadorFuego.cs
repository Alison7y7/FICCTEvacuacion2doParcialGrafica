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
    [SerializeField] GestorEmergencia gestorEmergencia;
    [SerializeField] SaludJugador saludJugador;
    [SerializeField] Fuego[] focosIniciales;
    [SerializeField] Fuego[] focosPotenciales;

    [Header("Temporizadores de Propagacion")]
    [SerializeField] float retrasoPrimeraPropagacion = 14f;
    [SerializeField] float intervaloActivacionFoco = 18f;
    [SerializeField] float intervaloIntensificarFoco = 24f;
    [SerializeField] int maximoFocosActivosSimultaneos = 7;
    [SerializeField] int maximoFuegosGrandesSimultaneos = 3;

    Coroutine rutinaActivacion;
    Coroutine rutinaIntensificacion;
    bool propagacionActiva;

    void OnEnable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia += IniciarPropagacion;
        }
    }

    void OnDisable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia -= IniciarPropagacion;
        }
        DetenerPropagacion();
    }

    public void IniciarPropagacion()
    {
        if (propagacionActiva)
        {
            return;
        }

        propagacionActiva = true;
        rutinaActivacion = StartCoroutine(CorrutinaActivarFocos());
        rutinaIntensificacion = StartCoroutine(CorrutinaIntensificarFocos());
    }

    public void DetenerPropagacion()
    {
        propagacionActiva = false;
        if (rutinaActivacion != null)
        {
            StopCoroutine(rutinaActivacion);
            rutinaActivacion = null;
        }
        if (rutinaIntensificacion != null)
        {
            StopCoroutine(rutinaIntensificacion);
            rutinaIntensificacion = null;
        }
    }

    IEnumerator CorrutinaActivarFocos()
    {
        yield return new WaitForSeconds(retrasoPrimeraPropagacion);

        int indice = 0;
        while (propagacionActiva && !PartidaTerminada())
        {
            if (focosPotenciales == null || indice >= focosPotenciales.Length)
            {
                break;
            }

            if (ContarFocosActivos() < maximoFocosActivosSimultaneos)
            {
                Fuego foco = focosPotenciales[indice];
                if (foco != null && foco.EstadoActual == EstadoFuego.Inactivo)
                {
                    foco.EncenderConTamano(EstadoFuego.Pequeno);
                }
                indice++;
            }

            yield return new WaitForSeconds(intervaloActivacionFoco);
        }

        rutinaActivacion = null;
    }

    IEnumerator CorrutinaIntensificarFocos()
    {
        yield return new WaitForSeconds(retrasoPrimeraPropagacion + intervaloIntensificarFoco);

        while (propagacionActiva && !PartidaTerminada())
        {
            if (ContarFuegosGrandes() < maximoFuegosGrandesSimultaneos)
            {
                Fuego candidato = BuscarSiguienteFuegoPequeno();
                if (candidato != null)
                {
                    candidato.CrecerAGrande();
                }
            }

            yield return new WaitForSeconds(intervaloIntensificarFoco);
        }

        rutinaIntensificacion = null;
    }

    bool PartidaTerminada()
    {
        return saludJugador != null && saludJugador.EstaDerrotado;
    }

    int ContarFocosActivos()
    {
        int total = 0;
        if (focosIniciales != null)
        {
            for (int i = 0; i < focosIniciales.Length; i++)
            {
                if (focosIniciales[i] != null && focosIniciales[i].EstaActivo) total++;
            }
        }
        if (focosPotenciales != null)
        {
            for (int i = 0; i < focosPotenciales.Length; i++)
            {
                if (focosPotenciales[i] != null && focosPotenciales[i].EstaActivo) total++;
            }
        }
        return total;
    }

    int ContarFuegosGrandes()
    {
        int total = 0;
        if (focosIniciales != null)
        {
            for (int i = 0; i < focosIniciales.Length; i++)
            {
                if (focosIniciales[i] != null && focosIniciales[i].EsGrande) total++;
            }
        }
        if (focosPotenciales != null)
        {
            for (int i = 0; i < focosPotenciales.Length; i++)
            {
                if (focosPotenciales[i] != null && focosPotenciales[i].EsGrande) total++;
            }
        }
        return total;
    }

    Fuego BuscarSiguienteFuegoPequeno()
    {
        if (focosIniciales != null)
        {
            for (int i = 0; i < focosIniciales.Length; i++)
            {
                if (focosIniciales[i] != null && focosIniciales[i].PuedeCrecer)
                    return focosIniciales[i];
            }
        }
        if (focosPotenciales != null)
        {
            for (int i = 0; i < focosPotenciales.Length; i++)
            {
                if (focosPotenciales[i] != null && focosPotenciales[i].PuedeCrecer)
                    return focosPotenciales[i];
            }
        }
        return null;
    }
}
