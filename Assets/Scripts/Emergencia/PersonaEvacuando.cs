using System;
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
/// Controla el ciclo de vida completo de un NPC: patrulla normal antes de la alarma,
/// evacuacion hacia un slot distribuido del patio o espera desorientada hasta ser guiado
/// por el jugador mediante tecla E.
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
    [SerializeField] float velocidadNormal = 1.6f;
    [SerializeField] float velocidadEvacuacion = 3.8f;
    [SerializeField] float tiempoEsperaMin = 1.5f;
    [SerializeField] float tiempoEsperaMax = 4.5f;
    [SerializeField] float distanciaSeguimiento = 1.8f;
    [SerializeField] float radioLlegadaPatio = 5.0f;
    [SerializeField] float intervaloActualizarSeguir = 0.25f;

    [Header("Interaccion")]
    [SerializeField] string textoInteraccionDesorientado = "[E] Guiar persona hacia el punto de encuentro";

    [Header("Animacion")]
    [SerializeField] Transform cuerpo;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    NavMeshAgent agente;
    Vector3 posicionBaseCuerpo;
    Transform objetivoASeguir;

    float tiempoFinEspera;
    bool esperandoEnPunto;
    int indicePuntoActual = -1;
    float siguienteActualizacionSeguir;
    bool asentandoseEnSlotPatio;
    bool eventoEvacuadoEmitido;

    public EstadoNPC EstadoActual => estadoActual;
    public bool EstaEvacuado => estadoActual == EstadoNPC.Evacuado;
    public bool EsDesorientadoEnEmergencia => desorientadoEnEmergencia;

    public static event Action<PersonaEvacuando> AlEvacuarPersona;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (cuerpo != null)
        {
            posicionBaseCuerpo = cuerpo.localPosition;
        }
    }

    void Start()
    {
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

        Vector3 destino = ObtenerDestinoPatio();
        agente.SetDestination(destino);
    }

    /// <summary>
    /// Metodo publico reutilizable para que el NPC siga al jugador (desorientados o futuros rescatados).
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

        if (agente != null && agente.isOnNavMesh)
        {
            agente.speed = velocidadEvacuacion;
            agente.stoppingDistance = distanciaSeguimiento;
            agente.isStopped = false;
            agente.SetDestination(objetivoASeguir.position);
        }
    }

    public bool PuedeInteractuar()
    {
        return estadoActual == EstadoNPC.Desorientado;
    }

    public string ObtenerTextoInteraccion()
    {
        return PuedeInteractuar() ? textoInteraccionDesorientado : string.Empty;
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

        if (!eventoEvacuadoEmitido)
        {
            eventoEvacuadoEmitido = true;
            AlEvacuarPersona?.Invoke(this);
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
}
