using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum EstadoNPC
{
    ActividadNormal,
    Evacuando,
    Desorientado,
    SiguiendoJugador,
    Evacuado
}

/// <summary>
/// Controla el ciclo de vida completo de un NPC: patrulla normal, evacuacion autonoma,
/// espera desorientada o estado herido/atrapado rescatable, seguimiento escalonado sin
/// aglomeraciones y recalculo ante bloqueos dinamicos.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class PersonaEvacuando : MonoBehaviour, IInteractuable
{
    [Header("Navegacion y Destinos")]
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Vector3 destinoEnPatio;
    [SerializeField] bool usarDestinoEnPatio = true;
    [SerializeField] Transform[] puntosPatrulla;

    [Header("Comportamiento y Velocidades")]
    [SerializeField] EstadoNPC estadoActual = EstadoNPC.ActividadNormal;
    [SerializeField] bool desorientadoEnEmergencia;
    [SerializeField] bool esRescatable;
    [SerializeField] float velocidadNormal = 1.6f;
    [SerializeField] float velocidadEvacuacion = 3.8f;
    [SerializeField] float tiempoEsperaMin = 1.5f;
    [SerializeField] float tiempoEsperaMax = 4.5f;
    [SerializeField] float distanciaSeguimiento = 1.8f;
    [SerializeField] float incrementoDistanciaPorSeguidor = 1.15f;
    [SerializeField] float radioLlegadaPatio = 5.0f;
    [SerializeField] float intervaloActualizarSeguir = 0.25f;

    [Header("Interaccion")]
    [SerializeField] string textoInteraccionDesorientado = "[E] Guiar persona hacia el punto de encuentro";
    [SerializeField] string textoInteraccionRescatable = "[E] Rescatar y guiar persona al punto de encuentro";

    [Header("Animacion e Indicador")]
    [SerializeField] Transform cuerpo;
    [SerializeField] GameObject indicadorRescate;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    static readonly List<PersonaEvacuando> seguidoresActivos = new List<PersonaEvacuando>();

    NavMeshAgent agente;
    Vector3 posicionBaseCuerpo;
    Transform objetivoASeguir;

    float tiempoFinEspera;
    bool esperandoEnPunto;
    int indicePuntoActual = -1;
    float siguienteActualizacionSeguir;
    bool asentandoseEnSlotPatio;
    bool eventoEvacuadoEmitido;
    int indiceSeguimiento;

    public EstadoNPC EstadoActual => estadoActual;
    public bool EstaEvacuado => estadoActual == EstadoNPC.Evacuado;
    public bool EsDesorientadoEnEmergencia => desorientadoEnEmergencia;
    public bool EsRescatable => esRescatable;

    public static event Action<PersonaEvacuando> AlEvacuarPersona;
    public static event Action<PersonaEvacuando> AlRescatarPersona;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (cuerpo != null)
        {
            posicionBaseCuerpo = cuerpo.localPosition;
        }
    }

    void OnDisable()
    {
        seguidoresActivos.Remove(this);
    }

    void Start()
    {
        if (esRescatable)
        {
            estadoActual = EstadoNPC.Desorientado;
            if (agente != null && agente.isOnNavMesh)
            {
                agente.isStopped = true;
                agente.ResetPath();
            }
            if (indicadorRescate != null)
            {
                indicadorRescate.SetActive(true);
            }
            return;
        }

        if (estadoActual == EstadoNPC.ActividadNormal)
        {
            IniciarActividadNormal();
        }
    }

    void IniciarActividadNormal()
    {
        if (agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        agente.speed = velocidadNormal;
        agente.stoppingDistance = 0.55f;
        agente.isStopped = false;

        if (puntosPatrulla != null && puntosPatrulla.Length > 0)
        {
            indicePuntoActual = UnityEngine.Random.Range(0, puntosPatrulla.Length);
            MoverASiguientePuntoPatrulla();
        }
    }

    public void NotificarEmergencia()
    {
        if (estadoActual == EstadoNPC.Evacuado || estadoActual == EstadoNPC.SiguiendoJugador)
        {
            return;
        }

        if (esRescatable)
        {
            estadoActual = EstadoNPC.Desorientado;
            if (agente != null && agente.isOnNavMesh)
            {
                agente.isStopped = true;
                agente.ResetPath();
            }
            return;
        }

        esperandoEnPunto = false;

        if (desorientadoEnEmergencia)
        {
            estadoActual = EstadoNPC.Desorientado;
            if (agente != null && agente.isOnNavMesh)
            {
                agente.isStopped = true;
                agente.ResetPath();
            }
            return;
        }

        Evacuar();
    }

    public void Evacuar()
    {
        if (estadoActual == EstadoNPC.Evacuado)
        {
            return;
        }

        estadoActual = EstadoNPC.Evacuando;
        asentandoseEnSlotPatio = false;

        if (agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        agente.speed = velocidadEvacuacion;
        agente.stoppingDistance = 0.45f;
        agente.isStopped = false;

        agente.SetDestination(ObtenerDestinoPatio());
    }

    /// <summary>
    /// Permite que el jugador guie simultaneamente a varias personas con distancias escalonadas.
    /// </summary>
    public void ComenzarASeguir(Transform objetivo)
    {
        if (objetivo == null || estadoActual == EstadoNPC.Evacuado)
        {
            return;
        }

        objetivoASeguir = objetivo;
        estadoActual = EstadoNPC.SiguiendoJugador;
        esperandoEnPunto = false;
        asentandoseEnSlotPatio = false;
        siguienteActualizacionSeguir = 0f;

        if (!seguidoresActivos.Contains(this))
        {
            seguidoresActivos.Add(this);
        }
        indiceSeguimiento = seguidoresActivos.IndexOf(this);

        if (indicadorRescate != null)
        {
            indicadorRescate.SetActive(false);
        }

        if (agente != null && agente.isOnNavMesh)
        {
            agente.speed = velocidadEvacuacion;
            agente.stoppingDistance = distanciaSeguimiento + indiceSeguimiento * 0.45f;
            agente.isStopped = false;
            ActualizarDestinoSeguimiento();
        }
    }

    public void SolicitarRecalculoRuta()
    {
        if (agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        if (estadoActual == EstadoNPC.Evacuando)
        {
            agente.ResetPath();
            agente.SetDestination(ObtenerDestinoPatio());
        }
        else if (estadoActual == EstadoNPC.SiguiendoJugador && objetivoASeguir != null)
        {
            agente.ResetPath();
            ActualizarDestinoSeguimiento();
        }
        else if (estadoActual == EstadoNPC.Evacuado && asentandoseEnSlotPatio)
        {
            agente.SetDestination(ObtenerDestinoPatio());
        }
    }

    public bool PuedeInteractuar()
    {
        if (EstaEvacuado || estadoActual == EstadoNPC.SiguiendoJugador)
        {
            return false;
        }

        return estadoActual == EstadoNPC.Desorientado || esRescatable;
    }

    public string ObtenerTextoInteraccion()
    {
        if (!PuedeInteractuar())
        {
            return string.Empty;
        }

        return esRescatable ? textoInteraccionRescatable : textoInteraccionDesorientado;
    }

    public void Interactuar(GameObject interactor)
    {
        if (!PuedeInteractuar() || interactor == null)
        {
            return;
        }

        ComenzarASeguir(interactor.transform);
    }

    void Update()
    {
        switch (estadoActual)
        {
            case EstadoNPC.ActividadNormal:
                ActualizarActividadNormal();
                break;

            case EstadoNPC.Evacuando:
                ActualizarEvacuacion();
                break;

            case EstadoNPC.SiguiendoJugador:
                ActualizarSeguimientoJugador();
                break;

            case EstadoNPC.Evacuado:
                ActualizarAsentamientoPatio();
                break;
        }

        ActualizarAnimacionRebote();
        AnimarIndicadorRescate();
    }

    void ActualizarActividadNormal()
    {
        if (agente == null || !agente.isOnNavMesh || puntosPatrulla == null || puntosPatrulla.Length == 0)
        {
            return;
        }

        if (esperandoEnPunto)
        {
            if (Time.time >= tiempoFinEspera)
            {
                esperandoEnPunto = false;
                MoverASiguientePuntoPatrulla();
            }
            return;
        }

        if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.15f)
        {
            esperandoEnPunto = true;
            tiempoFinEspera = Time.time + UnityEngine.Random.Range(tiempoEsperaMin, tiempoEsperaMax);
        }
    }

    void MoverASiguientePuntoPatrulla()
    {
        if (puntosPatrulla == null || puntosPatrulla.Length == 0 || agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        int intentos = 0;
        int nuevoIndice = indicePuntoActual;
        while (puntosPatrulla.Length > 1 && nuevoIndice == indicePuntoActual && intentos < 4)
        {
            nuevoIndice = UnityEngine.Random.Range(0, puntosPatrulla.Length);
            intentos++;
        }

        indicePuntoActual = nuevoIndice;
        Transform objetivo = puntosPatrulla[indicePuntoActual];
        if (objetivo != null)
        {
            agente.isStopped = false;
            agente.SetDestination(objetivo.position);
        }
    }

    void ActualizarEvacuacion()
    {
        if (agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        if (!agente.pathPending && agente.hasPath && agente.remainingDistance <= agente.stoppingDistance + 0.25f)
        {
            MarcarComoEvacuado(moverASlotFinal: false);
        }
    }

    void ActualizarSeguimientoJugador()
    {
        if (puntoEncuentro != null && EstaDentroDeZonaEncuentro(transform.position))
        {
            MarcarComoEvacuado(moverASlotFinal: true);
            return;
        }

        if (objetivoASeguir == null || agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        if (Time.time >= siguienteActualizacionSeguir)
        {
            siguienteActualizacionSeguir = Time.time + intervaloActualizarSeguir;
            ActualizarDestinoSeguimiento();
        }
    }

    void ActualizarDestinoSeguimiento()
    {
        if (objetivoASeguir == null || agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        // Actualizar indice dinamicamente por si otro seguidor ya llego al patio
        int posLista = seguidoresActivos.IndexOf(this);
        if (posLista >= 0)
        {
            indiceSeguimiento = posLista;
        }

        float distanciaEscalona = distanciaSeguimiento + indiceSeguimiento * incrementoDistanciaPorSeguidor;
        float lateral = (indiceSeguimiento % 2 == 0 ? 0.55f : -0.55f) * (indiceSeguimiento > 0 ? 1f : 0f);
        Vector3 candidato = objetivoASeguir.position
            - objetivoASeguir.forward * Mathf.Min(distanciaEscalona * 0.55f, 1.8f)
            + objetivoASeguir.right * lateral;

        // Samplear en NavMesh cercano al jugador (misma altura/piso) para evitar destinos fuera de malla
        if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, 1.8f, NavMesh.AllAreas))
        {
            agente.SetDestination(hit.position);
        }
        else if (NavMesh.SamplePosition(objetivoASeguir.position, out NavMeshHit hitJugador, 2.5f, NavMesh.AllAreas))
        {
            agente.SetDestination(hitJugador.position);
        }
        else
        {
            agente.SetDestination(objetivoASeguir.position);
        }
    }

    void ActualizarAsentamientoPatio()
    {
        if (!asentandoseEnSlotPatio || agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.2f)
        {
            asentandoseEnSlotPatio = false;
            agente.isStopped = true;
        }
    }

    void MarcarComoEvacuado(bool moverASlotFinal)
    {
        estadoActual = EstadoNPC.Evacuado;
        objetivoASeguir = null;
        seguidoresActivos.Remove(this);

        if (indicadorRescate != null)
        {
            indicadorRescate.SetActive(false);
        }

        if (!eventoEvacuadoEmitido)
        {
            eventoEvacuadoEmitido = true;
            AlEvacuarPersona?.Invoke(this);
            if (esRescatable)
            {
                AlRescatarPersona?.Invoke(this);
            }
        }

        if (agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        if (moverASlotFinal && usarDestinoEnPatio)
        {
            asentandoseEnSlotPatio = true;
            agente.stoppingDistance = 0.35f;
            agente.isStopped = false;
            agente.SetDestination(ObtenerDestinoPatio());
        }
        else
        {
            asentandoseEnSlotPatio = false;
            agente.isStopped = true;
        }
    }

    bool EstaDentroDeZonaEncuentro(Vector3 posicion)
    {
        if (puntoEncuentro == null)
        {
            return false;
        }

        if (Mathf.Abs(posicion.y - puntoEncuentro.position.y) > 1.8f)
        {
            return false;
        }

        Vector2 deltaXZ = new Vector2(posicion.x - puntoEncuentro.position.x, posicion.z - puntoEncuentro.position.z);
        return deltaXZ.sqrMagnitude <= radioLlegadaPatio * radioLlegadaPatio;
    }

    Vector3 ObtenerDestinoPatio()
    {
        if (usarDestinoEnPatio)
        {
            return destinoEnPatio;
        }

        return puntoEncuentro != null ? puntoEncuentro.position : transform.position;
    }

    void ActualizarAnimacionRebote()
    {
        if (cuerpo == null || agente == null)
        {
            return;
        }

        float velMax = Mathf.Max(0.01f, agente.speed);
        float rapidez = agente.velocity.magnitude / velMax;
        if (rapidez < 0.05f)
        {
            cuerpo.localPosition = posicionBaseCuerpo;
            return;
        }

        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;
        cuerpo.localPosition = posicionBaseCuerpo + Vector3.up * rebote;
    }

    void AnimarIndicadorRescate()
    {
        if (indicadorRescate == null || !indicadorRescate.activeSelf)
        {
            return;
        }

        indicadorRescate.transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
    }
}
