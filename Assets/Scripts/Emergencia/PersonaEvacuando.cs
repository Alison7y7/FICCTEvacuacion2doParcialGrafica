// Es la maquina de estados de cada NPC y combina actividades, animacion y navegacion NavMesh.
// Antes de la alarma puede caminar, conversar, dar clases o trabajar sentado; despues evacua o espera ayuda.
// Los rescatados siguen simultaneamente al jugador, recalculan su ruta y suman puntos solo al llegar al patio.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

// - Total en escena: 27 NPCs (16 estudiantes que evacuan solos + 11 que requieren asistencia).
// - Los 11 asistidos son: 1 Decano (500 pts, Oficina P4), 4 Docentes (300 pts c/u, aulas P1-P4),
//   4 Auxiliares (200 pts c/u, labs/aula P2-P4) y 2 Estudiantes desorientados (100 pts c/u, P1 y P2).
// - Los 16 estudiantes autonomos tienen esRescatable=false y desorientadoEnEmergencia=false:
//   al sonar la alarma se levantan (si estaban sentados) y evacuan solos hacia el patio por NavMesh.
// - Aumentar 1 estudiante autonomo mas (de 16 a 17) ES POSIBLE sin romper misiones ni puntaje:
//   solo se agrega otro NPC con esRescatable=false, desorientadoEnEmergencia=false y TipoImportante=Ninguna.
public enum EstadoNPC
{
    ActividadNormal,
    Evacuando,
    Desorientado,
    SiguiendoJugador,
    Evacuado
}

public enum ActividadPreAlarma
{
    CaminarPatrulla,
    SentadoPupitre,
    SentadoComputadora,
    DocentePizarra,
    Conversando
}

public enum PoseHumanoide
{
    DePie,
    Caminar,
    Correr,
    SentadoPupitre,
    SentadoComputadora,
    Levantarse,
    DocentePizarra,
    Conversar,
    Desorientado,
    Herido
}

public enum TipoPersonaImportante
{
    Ninguna,
    Decano,
    Docente,
    Auxiliar
}

/// <summary>
/// Controla el ciclo de vida completo de un NPC: actividades universitarias previas a la alarma
/// (clases en pupitres, docentes frente a pizarras, uso de computadoras, conversacion y patrulla),
/// animaciones procedurales articuladas, evacuacion autonoma, espera desorientada o estado herido
/// rescatable, seguimiento escalonado sin aglomeraciones y recalculo ante bloqueos dinamicos.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class PersonaEvacuando : MonoBehaviour, IInteractuable
{
    [Header("Navegacion y Destinos")]
    // Variable visible en el Inspector que guarda punto encuentro para configurar el sistema.
    [SerializeField] Transform puntoEncuentro;
    // Variable visible en el Inspector que guarda destino en patio para configurar el sistema.
    [SerializeField] Vector3 destinoEnPatio;
    // Variable visible en el Inspector que guarda usar destino en patio para configurar el sistema.
    [SerializeField] bool usarDestinoEnPatio = true;
    // Variable visible en el Inspector que guarda puntos patrulla para configurar el sistema.
    [SerializeField] Transform[] puntosPatrulla;

    [Header("Actividad Universitaria Pre-Alarma")]
    // Variable visible en el Inspector que guarda actividad pre alarma para configurar el sistema.
    [SerializeField] ActividadPreAlarma actividadPreAlarma = ActividadPreAlarma.CaminarPatrulla;
    // Variable visible en el Inspector que guarda usar posicion actividad para configurar el sistema.
    [SerializeField] bool usarPosicionActividad;
    // Variable visible en el Inspector que guarda posicion actividad para configurar el sistema.
    [SerializeField] Vector3 posicionActividad;
    // Variable visible en el Inspector que guarda rotacion actividad y para configurar el sistema.
    [SerializeField] float rotacionActividadY;
    // Variable visible en el Inspector que guarda tiene punto salida sentado para configurar el sistema.
    [SerializeField] bool tienePuntoSalidaSentado;
    // Variable visible en el Inspector que guarda punto salida sentado para configurar el sistema.
    [SerializeField] Vector3 puntoSalidaSentado;
    // Variable visible en el Inspector que guarda objetivo mirada conversacion para configurar el sistema.
    [SerializeField] Transform objetivoMiradaConversacion;
    // Variable visible en el Inspector que guarda duracion levantarse para configurar el sistema.
    [SerializeField] float duracionLevantarse = 0.55f;

    [Header("Comportamiento y Velocidades")]
    // Variable visible en el Inspector que guarda estado actual para configurar el sistema.
    [SerializeField] EstadoNPC estadoActual = EstadoNPC.ActividadNormal;
    // Variable visible en el Inspector que guarda desorientado en emergencia para configurar el sistema.
    [SerializeField] bool desorientadoEnEmergencia;
    // Variable visible en el Inspector que guarda es rescatable para configurar el sistema.
    [SerializeField] bool esRescatable;
    // Variable visible en el Inspector que guarda tipo persona importante para configurar el sistema.
    [SerializeField] TipoPersonaImportante tipoPersonaImportante;
    // Variable visible en el Inspector que guarda velocidad normal para configurar el sistema.
    [SerializeField] float velocidadNormal = 1.6f;
    // Variable visible en el Inspector que guarda velocidad evacuacion para configurar el sistema.
    [SerializeField] float velocidadEvacuacion = 3.8f;
    // Variable visible en el Inspector que guarda tiempo espera min para configurar el sistema.
    [SerializeField] float tiempoEsperaMin = 1.5f;
    // Variable visible en el Inspector que guarda tiempo espera max para configurar el sistema.
    [SerializeField] float tiempoEsperaMax = 4.5f;
    // Variable visible en el Inspector que guarda distancia seguimiento para configurar el sistema.
    [SerializeField] float distanciaSeguimiento = 1.8f;
    // Variable visible en el Inspector que guarda incremento distancia por seguidor para configurar el sistema.
    [SerializeField] float incrementoDistanciaPorSeguidor = 1.15f;
    // Variable visible en el Inspector que guarda radio llegada patio para configurar el sistema.
    [SerializeField] float radioLlegadaPatio = 5.0f;
    // Variable visible en el Inspector que guarda intervalo actualizar seguir para configurar el sistema.
    [SerializeField] float intervaloActualizarSeguir = 0.25f;

    [Header("Interaccion")]
    // Variable visible en el Inspector que guarda texto interaccion desorientado para configurar el sistema.
    [SerializeField] string textoInteraccionDesorientado = "[E] Guiar persona hacia el punto de encuentro";
    // Variable visible en el Inspector que guarda texto interaccion rescatable para configurar el sistema.
    [SerializeField] string textoInteraccionRescatable = "[E] Rescatar y guiar persona al punto de encuentro";

    [Header("Animacion e Indicador")]
    // Variable visible en el Inspector que guarda cuerpo para configurar el sistema.
    [SerializeField] Transform cuerpo;
    // Variable visible en el Inspector que guarda indicador rescate para configurar el sistema.
    [SerializeField] GameObject indicadorRescate;
    // Variable visible en el Inspector que guarda altura rebote para configurar el sistema.
    [SerializeField] float alturaRebote = 0.10f;
    // Variable visible en el Inspector que guarda pasos por segundo para configurar el sistema.
    [SerializeField] float pasosPorSegundo = 2.8f;

    static readonly List<PersonaEvacuando> seguidoresActivos = new List<PersonaEvacuando>();

    NavMeshAgent agente;
    Vector3 posicionBaseCuerpo;
    Transform objetivoASeguir;

    // Etiqueta 3D que identifica a los personajes importantes sobre su cabeza.
    TextMeshPro etiquetaRol;
    Transform camaraPrincipal;

    // Pivotes articulados del esqueleto humanoide
    Transform torso;
    Transform cabeza;
    Transform piernaIzq;
    Transform piernaDer;
    Transform rodillaIzq;
    Transform rodillaDer;
    Transform brazoIzq;
    Transform brazoDer;
    Transform codoIzq;
    Transform codoDer;

    Quaternion rotBaseBrazoIzq = Quaternion.Euler(0f, 0f, 5f);
    Quaternion rotBaseBrazoDer = Quaternion.Euler(0f, 0f, -5f);

    float faseAleatoria;
    float faseLocomocion;
    float tiempoFinEspera;
    bool esperandoEnPunto;
    int indicePuntoActual = -1;
    float siguienteActualizacionSeguir;
    bool asentandoseEnSlotPatio;
    bool eventoEvacuadoEmitido;
    int indiceSeguimiento;

    // Transicion sentado -> de pie -> evacuar
    bool estaEnAsiento;
    bool levantandose;
    float inicioLevantarse;
    Vector3 posInicioLevantarse;
    Vector3 posDestinoLevantarse;
    bool evacuarAlTerminarLevantarse;
    bool patrullarAlTerminarLevantarse;
    PoseHumanoide poseActual = PoseHumanoide.DePie;

    public EstadoNPC EstadoActual => estadoActual;
    public ActividadPreAlarma ActividadInicial => actividadPreAlarma;
    public PoseHumanoide PoseActual => poseActual;
    public bool EstaSentado => estaEnAsiento;
    public bool EstaLevantandose => levantandose;
    public bool EstaEvacuado => estadoActual == EstadoNPC.Evacuado;
    public bool EsDesorientadoEnEmergencia => desorientadoEnEmergencia;
    public bool EsRescatable => esRescatable;
    public TipoPersonaImportante TipoImportante => tipoPersonaImportante;
    public int PuntajeRescate
    {
        get
        {
            // Selecciona una rama de comportamiento segun tipoPersonaImportante.
            switch (tipoPersonaImportante)
            {
                case TipoPersonaImportante.Decano: return 500;
                case TipoPersonaImportante.Docente: return 300;
                case TipoPersonaImportante.Auxiliar: return 200;
                default: return 0;
            }
        }
    }

    public static event Action<PersonaEvacuando> AlEvacuarPersona;
    public static event Action<PersonaEvacuando> AlRescatarPersona;

    public static void LimpiarEventosEstaticos()
    {
        AlEvacuarPersona = null;
        AlRescatarPersona = null;
        seguidoresActivos.Clear();
    }

    void Awake()
    {
        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
        agente = GetComponent<NavMeshAgent>();
        faseAleatoria = Mathf.Abs(GetInstanceID() % 97) * 0.13f;

        // Comprueba (cuerpo != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (cuerpo != null)
        {
            posicionBaseCuerpo = cuerpo.localPosition;
            torso = cuerpo.Find("Torso");
            cabeza = cuerpo.Find("Cabeza");

            piernaIzq = cuerpo.Find("Pierna_Izq");
            piernaDer = cuerpo.Find("Pierna_Der");
            // Comprueba (piernaIzq != null) rodillaIzq = piernaIzq.Find("Rodilla_Izq") para ejecutar el bloque solo cuando el estado sea valido.
            if (piernaIzq != null) rodillaIzq = piernaIzq.Find("Rodilla_Izq");
            // Comprueba (piernaDer != null) rodillaDer = piernaDer.Find("Rodilla_Der") para ejecutar el bloque solo cuando el estado sea valido.
            if (piernaDer != null) rodillaDer = piernaDer.Find("Rodilla_Der");

            brazoIzq = cuerpo.Find("Brazo_Izq");
            brazoDer = cuerpo.Find("Brazo_Der");
            // Comprueba (brazoIzq != null) para ejecutar el bloque solo cuando el estado sea valido.
            if (brazoIzq != null)
            {
                rotBaseBrazoIzq = brazoIzq.localRotation;
                codoIzq = brazoIzq.Find("Codo_Izq");
            }
            // Comprueba (brazoDer != null) para ejecutar el bloque solo cuando el estado sea valido.
            if (brazoDer != null)
            {
                rotBaseBrazoDer = brazoDer.localRotation;
                codoDer = brazoDer.Find("Codo_Der");
            }
        }
    }

    void OnDisable()
    {
        seguidoresActivos.Remove(this);
    }

    void Start()
    {
        CrearEtiquetaRol();

        // Comprueba (estadoActual == EstadoNPC.ActividadNormal) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoNPC.ActividadNormal)
        {
            IniciarActividadNormal();
        }
        // Comprueba (indicadorRescate != null) indicadorRescate.SetActive(false) para ejecutar el bloque solo cuando el estado sea valido.
        if (indicadorRescate != null) indicadorRescate.SetActive(false);
    }

    void IniciarActividadNormal()
    {
        if (actividadPreAlarma == ActividadPreAlarma.SentadoPupitre ||
            actividadPreAlarma == ActividadPreAlarma.SentadoComputadora)
        {
            estaEnAsiento = true;
            poseActual = actividadPreAlarma == ActividadPreAlarma.SentadoComputadora
                ? PoseHumanoide.SentadoComputadora
                : PoseHumanoide.SentadoPupitre;

            if (usarPosicionActividad)
            {
                transform.position = posicionActividad;
                transform.rotation = Quaternion.Euler(0f, rotacionActividadY, 0f);
            }

            if (agente != null)
            {
                agente.updatePosition = false;
                agente.updateRotation = false;
                if (agente.isOnNavMesh)
                {
                    agente.isStopped = true;
                    agente.ResetPath();
                }
            }
            return;
        }

        if (actividadPreAlarma == ActividadPreAlarma.DocentePizarra ||
            actividadPreAlarma == ActividadPreAlarma.Conversando)
        {
            poseActual = actividadPreAlarma == ActividadPreAlarma.DocentePizarra
                ? PoseHumanoide.DocentePizarra
                : PoseHumanoide.Conversar;

            if (usarPosicionActividad)
            {
                if (agente != null && agente.isOnNavMesh)
                {
                    agente.Warp(posicionActividad);
                    agente.isStopped = true;
                    agente.ResetPath();
                }
                // Ejecuta la alternativa cuando la condicion anterior no se cumplio.
                else
                {
                    transform.position = posicionActividad;
                }
                transform.rotation = Quaternion.Euler(0f, rotacionActividadY, 0f);
            }
            return;
        }

        // Actividad por defecto: caminar autonomamente por aulas y pasillos
        if (agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        agente.updatePosition = true;
        agente.updateRotation = true;
        agente.speed = velocidadNormal;
        agente.stoppingDistance = 0.55f;
        agente.isStopped = false;

        // Comprueba (puntosPatrulla != null && puntosPatrulla.Length > 0) para ejecutar el bloque solo cuando el estado sea valido.
        if (puntosPatrulla != null && puntosPatrulla.Length > 0)
        {
            indicePuntoActual = UnityEngine.Random.Range(0, puntosPatrulla.Length);
            MoverASiguientePuntoPatrulla();
        }
    }

    // Al iniciar la emergencia, GestorEmergencia llama a NotificarEmergencia() en los 27 NPCs.
    // Ramifica segun el rol:
    // 1) esRescatable (1 Decano, 4 Docentes, 4 Auxiliares): esperan en Desorientado con indicador activo para rescate [E].
    // 2) desorientadoEnEmergencia (2 Estudiantes): quedan confundidos esperando guia con [E].
    // 3) Resto (16 Estudiantes autonomos): llaman directo a Evacuar() y salen solos por NavMesh al patio.
    public void NotificarEmergencia()
    {
        // Comprueba (estadoActual == EstadoNPC.Evacuado || estadoActual == EstadoNPC.SiguiendoJugador) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoNPC.Evacuado || estadoActual == EstadoNPC.SiguiendoJugador)
        {
            return;
        }

        // Comprueba (esRescatable) para ejecutar el bloque solo cuando el estado sea valido.
        if (esRescatable)
        {
            estadoActual = EstadoNPC.Desorientado;
            if (estaEnAsiento)
            {
                IniciarTransicionLevantarse(evacuarDespues: false, patrullarDespues: false);
            }
            else
            {
                poseActual = PoseHumanoide.DePie;
                if (agente != null && agente.isOnNavMesh)
                {
                    agente.isStopped = true;
                    agente.ResetPath();
                }
            }
            // Comprueba (indicadorRescate != null) indicadorRescate.SetActive(true) para ejecutar el bloque solo cuando el estado sea valido.
            if (indicadorRescate != null) indicadorRescate.SetActive(true);
            return;
        }

        esperandoEnPunto = false;

        // Comprueba (desorientadoEnEmergencia) para ejecutar el bloque solo cuando el estado sea valido.
        if (desorientadoEnEmergencia)
        {
            estadoActual = EstadoNPC.Desorientado;
            poseActual = PoseHumanoide.Desorientado;
            if (estaEnAsiento)
            {
                IniciarTransicionLevantarse(evacuarDespues: false, patrullarDespues: false);
            }
            // Metodo if: realiza esta tarea usando los parametros (agente != null && agente.isOnNavMesh).
            else if (agente != null && agente.isOnNavMesh)
            {
                agente.isStopped = true;
                agente.ResetPath();
            }
            return;
        }

        Evacuar();
    }

    // Ejecuta la evacuacion autonoma por NavMesh hacia el slot asignado en el patio.
    // Si el NPC estaba sentado (pupitre o computadora como el Decano o auxiliares de lab),
    // primero hace la transicion suave Levantarse hacia un punto valido del NavMesh y luego corre al patio.
    public void Evacuar()
    {
        // Comprueba (estadoActual == EstadoNPC.Evacuado) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoNPC.Evacuado)
        {
            return;
        }

        estadoActual = EstadoNPC.Evacuando;
        asentandoseEnSlotPatio = false;
        esperandoEnPunto = false;

        // Comprueba (estaEnAsiento || levantandose) para ejecutar el bloque solo cuando el estado sea valido.
        if (estaEnAsiento || levantandose)
        {
            // Comprueba (!levantandose) para ejecutar el bloque solo cuando el estado sea valido.
            if (!levantandose)
            {
                IniciarTransicionLevantarse(evacuarDespues: true, patrullarDespues: false);
            }
            else
            {
                evacuarAlTerminarLevantarse = true;
            }
            return;
        }

        if (agente == null || !agente.isOnNavMesh)
        {
            return;
        }

        agente.updatePosition = true;
        agente.updateRotation = true;
        agente.speed = velocidadEvacuacion;
        agente.stoppingDistance = 0.45f;
        agente.isStopped = false;
        agente.SetDestination(ObtenerDestinoPatio());
    }

    void IniciarTransicionLevantarse(bool evacuarDespues, bool patrullarDespues)
    {
        estaEnAsiento = false;
        levantandose = true;
        inicioLevantarse = Time.time;
        posInicioLevantarse = transform.position;
        posDestinoLevantarse = DeterminarPosicionSalidaAsiento();
        evacuarAlTerminarLevantarse = evacuarDespues;
        patrullarAlTerminarLevantarse = patrullarDespues;
        poseActual = PoseHumanoide.Levantarse;
    }

    Vector3 DeterminarPosicionSalidaAsiento()
    {
        // Comprueba (tienePuntoSalidaSentado) para ejecutar el bloque solo cuando el estado sea valido.
        if (tienePuntoSalidaSentado)
        {
            // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
            if (NavMesh.SamplePosition(puntoSalidaSentado, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return puntoSalidaSentado;
        }

        Vector3 candidato = transform.position + transform.right * 0.58f;
        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
        if (NavMesh.SamplePosition(candidato, out NavMeshHit hitLateral, 1.5f, NavMesh.AllAreas))
        {
            return hitLateral.position;
        }

        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hitLocal, 2.0f, NavMesh.AllAreas))
        {
            return hitLocal.position;
        }

        return transform.position;
    }

    /// <summary>
    /// Permite que el jugador guie simultaneamente a varias personas con distancias escalonadas.
    /// DEFENSA: Se activa al presionar [E] (SistemaInteraccion -> Interactuar -> ComenzarASeguir).
    /// La lista estatica seguidoresActivos asigna un indice de fila a cada rescatado para que
    /// caminen detras del jugador en zigzag (ActualizarDestinoSeguimiento) sin bloquearse entre si.
    /// </summary>
    public void ComenzarASeguir(Transform objetivo)
    {
        // Comprueba (objetivo == null || estadoActual == EstadoNPC.Evacuado) para ejecutar el bloque solo cuando el estado sea valido.
        if (objetivo == null || estadoActual == EstadoNPC.Evacuado)
        {
            return;
        }

        objetivoASeguir = objetivo;
        estadoActual = EstadoNPC.SiguiendoJugador;
        esperandoEnPunto = false;
        asentandoseEnSlotPatio = false;
        siguienteActualizacionSeguir = 0f;

        // Comprueba (!seguidoresActivos.Contains(this)) para ejecutar el bloque solo cuando el estado sea valido.
        if (!seguidoresActivos.Contains(this))
        {
            seguidoresActivos.Add(this);
        }
        indiceSeguimiento = seguidoresActivos.IndexOf(this);

        if (indicadorRescate != null)
        {
            indicadorRescate.SetActive(false);
        }

        if (estaEnAsiento)
        {
            IniciarTransicionLevantarse(evacuarDespues: false, patrullarDespues: false);
            return;
        }

        // Comprueba (agente != null && agente.isOnNavMesh) para ejecutar el bloque solo cuando el estado sea valido.
        if (agente != null && agente.isOnNavMesh)
        {
            agente.updatePosition = true;
            agente.updateRotation = true;
            agente.speed = velocidadEvacuacion;
            agente.stoppingDistance = distanciaSeguimiento + indiceSeguimiento * 0.45f;
            agente.isStopped = false;
            ActualizarDestinoSeguimiento();
        }
    }

    public void SolicitarRecalculoRuta()
    {
        // Comprueba (agente == null || !agente.isOnNavMesh || estaEnAsiento || levantandose) para ejecutar el bloque solo cuando el estado sea valido.
        if (agente == null || !agente.isOnNavMesh || estaEnAsiento || levantandose)
        {
            return;
        }

        // Comprueba (estadoActual == EstadoNPC.Evacuando) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoNPC.Evacuando)
        {
            agente.ResetPath();
            agente.SetDestination(ObtenerDestinoPatio());
        }
        // Metodo if: realiza esta tarea usando los parametros (estadoActual == EstadoNPC.SiguiendoJugador && objetivoASeguir != null).
        else if (estadoActual == EstadoNPC.SiguiendoJugador && objetivoASeguir != null)
        {
            agente.ResetPath();
            ActualizarDestinoSeguimiento();
        }
        // Metodo if: realiza esta tarea usando los parametros (estadoActual == EstadoNPC.Evacuado && asentandoseEnSlotPatio).
        else if (estadoActual == EstadoNPC.Evacuado && asentandoseEnSlotPatio)
        {
            agente.SetDestination(ObtenerDestinoPatio());
        }
    }

    public bool PuedeInteractuar()
    {
        // Comprueba (EstaEvacuado || estadoActual == EstadoNPC.SiguiendoJugador) para ejecutar el bloque solo cuando el estado sea valido.
        if (EstaEvacuado || estadoActual == EstadoNPC.SiguiendoJugador)
        {
            return false;
        }

        return estadoActual == EstadoNPC.Desorientado || esRescatable;
    }

    public string ObtenerTextoInteraccion()
    {
        // Comprueba (!PuedeInteractuar()) para ejecutar el bloque solo cuando el estado sea valido.
        if (!PuedeInteractuar())
        {
            return string.Empty;
        }

        // Comprueba (!esRescatable) para ejecutar el bloque solo cuando el estado sea valido.
        if (!esRescatable)
        {
            return textoInteraccionDesorientado;
        }

        // Selecciona una rama de comportamiento segun tipoPersonaImportante.
        switch (tipoPersonaImportante)
        {
            case TipoPersonaImportante.Decano: return "[E] Rescatar y guiar al decano";
            case TipoPersonaImportante.Docente: return "[E] Rescatar y guiar al docente";
            case TipoPersonaImportante.Auxiliar: return "[E] Rescatar y guiar al auxiliar";
            default: return textoInteraccionRescatable;
        }
    }

    public void Interactuar(GameObject interactor)
    {
        // Comprueba (!PuedeInteractuar() || interactor == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (!PuedeInteractuar() || interactor == null)
        {
            return;
        }

        ComenzarASeguir(interactor.transform);
    }

    void Update()
    {
        OrientarEtiquetaHaciaCamara();

        if (levantandose)
        {
            ActualizarLevantarse();
            ActualizarAnimacionProcedural();
            AnimarIndicadorRescate();
            return;
        }

        // Selecciona una rama de comportamiento segun estadoActual.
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

        ActualizarAnimacionProcedural();
        AnimarIndicadorRescate();
    }

    /// <summary>
    /// Crea una etiqueta sencilla solamente para el decano, docentes y auxiliares.
    /// El texto se coloca como hijo del NPC para acompañarlo durante su movimiento.
    /// </summary>
    void CrearEtiquetaRol()
    {
        // Comprueba (tipoPersonaImportante == TipoPersonaImportante.Ninguna) para ejecutar el bloque solo cuando el estado sea valido.
        if (tipoPersonaImportante == TipoPersonaImportante.Ninguna)
        {
            return;
        }

        GameObject etiquetaGo = new GameObject("Etiqueta_Rol");
        etiquetaGo.transform.SetParent(transform, false);
        etiquetaGo.transform.localPosition = new Vector3(0f, 2.18f, 0f);
        etiquetaGo.transform.localScale = Vector3.one * 0.12f;

        // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
        etiquetaRol = etiquetaGo.AddComponent<TextMeshPro>();
        etiquetaRol.text = tipoPersonaImportante == TipoPersonaImportante.Decano
            ? "DECANO"
            : tipoPersonaImportante == TipoPersonaImportante.Docente ? "DOCENTE" : "AUXILIAR";
        etiquetaRol.alignment = TextAlignmentOptions.Center;
        etiquetaRol.fontSize = 3.2f;
        etiquetaRol.fontStyle = FontStyles.Bold;
        etiquetaRol.color = tipoPersonaImportante == TipoPersonaImportante.Decano
            ? new Color(1f, 0.82f, 0.20f)
            : tipoPersonaImportante == TipoPersonaImportante.Docente
                ? new Color(0.35f, 0.85f, 1f)
                : new Color(0.45f, 1f, 0.55f);
        etiquetaRol.enableWordWrapping = false;
        etiquetaRol.raycastTarget = false;

        // Obtiene o ajusta la camara usada por la vista del jugador.
        Camera camara = Camera.main;
        // Obtiene o ajusta la camara usada por la vista del jugador.
        if (camara != null) camaraPrincipal = camara.transform;
    }

    /// <summary>
    /// Hace que la etiqueta siempre mire al jugador para que el rol sea legible.
    /// </summary>
    void OrientarEtiquetaHaciaCamara()
    {
        // Comprueba (etiquetaRol == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (etiquetaRol == null)
        {
            return;
        }

        // Comprueba (camaraPrincipal == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (camaraPrincipal == null)
        {
            // Obtiene o ajusta la camara usada por la vista del jugador.
            Camera camara = Camera.main;
            // Obtiene o ajusta la camara usada por la vista del jugador.
            if (camara != null) camaraPrincipal = camara.transform;
        }

        // Comprueba (camaraPrincipal != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (camaraPrincipal != null)
        {
            Vector3 direccion = etiquetaRol.transform.position - camaraPrincipal.position;
            // Comprueba (direccion.sqrMagnitude > 0.001f) para ejecutar el bloque solo cuando el estado sea valido.
            if (direccion.sqrMagnitude > 0.001f)
            {
                etiquetaRol.transform.rotation = Quaternion.LookRotation(direccion.normalized, Vector3.up);
            }
        }
    }

    void ActualizarLevantarse()
    {
        float dur = Mathf.Max(0.15f, duracionLevantarse);
        float t = Mathf.Clamp01((Time.time - inicioLevantarse) / dur);
        float suave = t * t * (3f - 2f * t);

        transform.position = Vector3.Lerp(posInicioLevantarse, posDestinoLevantarse, suave);

        // Comprueba (t >= 1f) para ejecutar el bloque solo cuando el estado sea valido.
        if (t >= 1f)
        {
            levantandose = false;
            if (agente != null)
            {
                if (agente.isOnNavMesh)
                {
                    agente.Warp(posDestinoLevantarse);
                }
                agente.updatePosition = true;
                agente.updateRotation = true;
                agente.isStopped = false;
            }

            // Comprueba (estadoActual == EstadoNPC.SiguiendoJugador && objetivoASeguir != null) para ejecutar el bloque solo cuando el estado sea valido.
            if (estadoActual == EstadoNPC.SiguiendoJugador && objetivoASeguir != null)
            {
                if (agente != null && agente.isOnNavMesh)
                {
                    agente.speed = velocidadEvacuacion;
                    agente.stoppingDistance = distanciaSeguimiento + indiceSeguimiento * 0.45f;
                    ActualizarDestinoSeguimiento();
                }
            }
            // Metodo if: realiza esta tarea usando los parametros (evacuarAlTerminarLevantarse || estadoActual == EstadoNPC.Evacuando).
            else if (evacuarAlTerminarLevantarse || estadoActual == EstadoNPC.Evacuando)
            {
                evacuarAlTerminarLevantarse = false;
                if (agente != null && agente.isOnNavMesh)
                {
                    agente.speed = velocidadEvacuacion;
                    agente.stoppingDistance = 0.45f;
                    agente.SetDestination(ObtenerDestinoPatio());
                }
            }
            // Metodo if: realiza esta tarea usando los parametros (patrullarAlTerminarLevantarse).
            else if (patrullarAlTerminarLevantarse)
            {
                patrullarAlTerminarLevantarse = false;
                if (agente != null && agente.isOnNavMesh)
                {
                    agente.speed = velocidadNormal;
                    agente.stoppingDistance = 0.55f;
                    MoverASiguientePuntoPatrulla();
                }
            }
            else
            {
                poseActual = estadoActual == EstadoNPC.Desorientado && !esRescatable
                    ? PoseHumanoide.Desorientado
                    : PoseHumanoide.DePie;
                if (agente != null && agente.isOnNavMesh)
                {
                    agente.isStopped = true;
                    agente.ResetPath();
                }
            }
        }
    }

    void ActualizarActividadNormal()
    {
        if (estaEnAsiento)
        {
            return;
        }

        // Comprueba (actividadPreAlarma == ActividadPreAlarma.Conversando && objetivoMiradaConversacion != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (actividadPreAlarma == ActividadPreAlarma.Conversando && objetivoMiradaConversacion != null)
        {
            Vector3 dir = objetivoMiradaConversacion.position - transform.position;
            dir.y = 0f;
            // Comprueba (dir.sqrMagnitude > 0.01f) para ejecutar el bloque solo cuando el estado sea valido.
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion rotObj = Quaternion.LookRotation(dir.normalized, Vector3.up);
                // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObj, 5f * Time.deltaTime);
            }
            return;
        }

        // Comprueba (actividadPreAlarma == ActividadPreAlarma.DocentePizarra) para ejecutar el bloque solo cuando el estado sea valido.
        if (actividadPreAlarma == ActividadPreAlarma.DocentePizarra)
        {
            return;
        }

        // Comprueba (agente == null || !agente.isOnNavMesh || puntosPatrulla == null || puntosPatrulla.Length == 0) para ejecutar el bloque solo cuando el estado sea valido.
        if (agente == null || !agente.isOnNavMesh || puntosPatrulla == null || puntosPatrulla.Length == 0)
        {
            return;
        }

        // Comprueba (esperandoEnPunto) para ejecutar el bloque solo cuando el estado sea valido.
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

        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
        if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, 1.8f, NavMesh.AllAreas))
        {
            agente.SetDestination(hit.position);
        }
        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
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

    // DEFENSA: Solo cuando el NPC entra al radio de PuntoEncuentro en el patio se marca como Evacuado
    // y se disparan AlEvacuarPersona / AlRescatarPersona para que GestorMisiones sume el rescate y puntaje.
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

    void ActualizarAnimacionProcedural()
    {
        if (cuerpo == null)
        {
            return;
        }

        float velReal = (agente != null && agente.enabled && agente.updatePosition) ? agente.velocity.magnitude : 0f;
        float t = Time.time + faseAleatoria;

        // 1. Transicion levantandose desde asiento
        if (levantandose)
        {
            poseActual = PoseHumanoide.Levantarse;
            float dur = Mathf.Max(0.15f, duracionLevantarse);
            float p = Mathf.Clamp01((Time.time - inicioLevantarse) / dur);
            float factorSentado = 1f - (p * p * (3f - 2f * p));
            AplicarPoseSentada(factorSentado, usoPc: actividadPreAlarma == ActividadPreAlarma.SentadoComputadora, t: t);
            return;
        }

        // 2. Sentado en pupitre o computadora
        if (estaEnAsiento)
        {
            bool usoPc = actividadPreAlarma == ActividadPreAlarma.SentadoComputadora;
            poseActual = usoPc ? PoseHumanoide.SentadoComputadora : PoseHumanoide.SentadoPupitre;
            AplicarPoseSentada(1f, usoPc, t);
            return;
        }

        // 3. Locomocion sincronizada con velocidad real de NavMeshAgent
        if (velReal > 0.12f)
        {
            bool corriendo = velReal > 2.35f || estadoActual == EstadoNPC.Evacuando || estadoActual == EstadoNPC.SiguiendoJugador;
            poseActual = corriendo ? PoseHumanoide.Correr : PoseHumanoide.Caminar;

            // Frecuencia de paso estrictamente proporcional a la velocidad real (evita patinaje)
            float freqPaso = (velReal / 0.85f) * Mathf.PI;
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            faseLocomocion += freqPaso * Time.deltaTime;
            float s = Mathf.Sin(faseLocomocion);
            float c = Mathf.Cos(faseLocomocion);

            float intensidad = Mathf.Clamp(velReal / (corriendo ? 3.8f : 1.7f), 0.35f, 1.2f);
            float ampPierna = (corriendo ? 42f : 26f) * intensidad;
            float ampBrazo = (corriendo ? 44f : 22f) * intensidad;
            float rebote = Mathf.Abs(s) * (corriendo ? 0.055f : 0.028f) * intensidad;

            cuerpo.localPosition = posicionBaseCuerpo + Vector3.up * rebote;
            if (torso != null)
            {
                float inclina = corriendo ? 11f : 3f;
                torso.localRotation = Quaternion.Euler(inclina, s * (corriendo ? 6f : 3f), 0f);
            }
            if (cabeza != null)
            {
                cabeza.localRotation = Quaternion.Euler(corriendo ? -4f : 0f, -s * 3f, 0f);
            }

            if (piernaIzq != null) piernaIzq.localRotation = Quaternion.Euler(s * ampPierna, 0f, 0f);
            if (piernaDer != null) piernaDer.localRotation = Quaternion.Euler(-s * ampPierna, 0f, 0f);

            // Flexion natural de rodilla en fase de balanceo atras
            if (rodillaIzq != null) rodillaIzq.localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * (corriendo ? 46f : 26f), 0f, 0f);
            if (rodillaDer != null) rodillaDer.localRotation = Quaternion.Euler(Mathf.Max(0f, c) * (corriendo ? 46f : 26f), 0f, 0f);

            // Heridos rescatados caminan sosteniendose el brazo
            if (esRescatable)
            {
                if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(-15f + s * 14f, 0f, 0f);
                if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(-38f, -18f, 0f);
                if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(-28f, 0f, 0f);
                if (codoDer != null) codoDer.localRotation = Quaternion.Euler(-68f, 0f, 0f);
            }
            else
            {
                if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(-s * ampBrazo, 0f, 0f);
                if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(s * ampBrazo, 0f, 0f);
                float flexCodo = corriendo ? -56f : -16f;
                if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(flexCodo + Mathf.Max(0f, -s) * -14f, 0f, 0f);
                if (codoDer != null) codoDer.localRotation = Quaternion.Euler(flexCodo + Mathf.Max(0f, s) * -14f, 0f, 0f);
            }
            return;
        }

        // 4. Estados estacionarios (Herido / Desorientado / Docente / Conversando / De pie)
        if (esRescatable && estadoActual == EstadoNPC.Desorientado)
        {
            poseActual = PoseHumanoide.Herido;
            float resp = Mathf.Sin(t * 2.2f);
            cuerpo.localPosition = posicionBaseCuerpo + Vector3.up * (-0.06f + resp * 0.008f);
            if (torso != null) torso.localRotation = Quaternion.Euler(14f, resp * 4f, 3f);
            if (cabeza != null) cabeza.localRotation = Quaternion.Euler(16f, Mathf.Sin(t * 1.1f) * 18f, 0f);
            if (piernaIzq != null) piernaIzq.localRotation = Quaternion.Euler(-10f, 0f, -3f);
            if (piernaDer != null) piernaDer.localRotation = Quaternion.Euler(12f, 0f, 3f);
            if (rodillaIzq != null) rodillaIzq.localRotation = Quaternion.Euler(18f, 0f, 0f);
            if (rodillaDer != null) rodillaDer.localRotation = Quaternion.Euler(14f, 0f, 0f);
            if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(-16f, 0f, 0f);
            if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(-48f, -26f, 0f);
            if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            if (codoDer != null) codoDer.localRotation = Quaternion.Euler(-78f, 0f, 0f);
            return;
        }

        if (estadoActual == EstadoNPC.Desorientado)
        {
            poseActual = PoseHumanoide.Desorientado;
            float mirada = Mathf.Sin(t * 1.7f) * 34f;
            float duda = Mathf.Sin(t * 2.4f);
            cuerpo.localPosition = posicionBaseCuerpo;
            if (torso != null) torso.localRotation = Quaternion.Euler(3f, mirada * 0.25f, 0f);
            if (cabeza != null) cabeza.localRotation = Quaternion.Euler(-4f, mirada, 0f);
            ResetearPiernasNeutras();
            if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(-14f, 0f, 0f);
            if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(-58f + duda * 8f, -12f, 0f);
            if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            if (codoDer != null) codoDer.localRotation = Quaternion.Euler(-78f + duda * 10f, 0f, 0f);
            return;
        }

        if (estadoActual == EstadoNPC.ActividadNormal && actividadPreAlarma == ActividadPreAlarma.DocentePizarra)
        {
            poseActual = PoseHumanoide.DocentePizarra;
            float gesto = Mathf.Sin(t * 1.6f);
            float turnoCabeza = Mathf.Sin(t * 0.7f) * 24f;
            cuerpo.localPosition = posicionBaseCuerpo + Vector3.up * (Mathf.Sin(t * 1.8f) * 0.005f);
            if (torso != null) torso.localRotation = Quaternion.Euler(2f, turnoCabeza * 0.35f, 0f);
            if (cabeza != null) cabeza.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f) * 5f, turnoCabeza, 0f);
            ResetearPiernasNeutras();
            if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(-22f, 10f, 0f);
            if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(-48f - Mathf.Max(0f, gesto) * 28f, -12f, 0f);
            if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(-52f, 0f, 0f);
            if (codoDer != null) codoDer.localRotation = Quaternion.Euler(-42f - gesto * 16f, 0f, 0f);
            return;
        }

        if (estadoActual == EstadoNPC.ActividadNormal && actividadPreAlarma == ActividadPreAlarma.Conversando)
        {
            poseActual = PoseHumanoide.Conversar;
            float charla = Mathf.Sin(t * 2.6f);
            float asiente = Mathf.Sin(t * 3.1f) * 7f;
            cuerpo.localPosition = posicionBaseCuerpo + Vector3.up * (Mathf.Sin(t * 1.6f) * 0.005f);
            if (torso != null) torso.localRotation = Quaternion.Euler(2f, Mathf.Sin(t * 0.9f) * 6f, 0f);
            if (cabeza != null) cabeza.localRotation = Quaternion.Euler(asiente, Mathf.Sin(t * 1.1f) * 10f, 0f);
            ResetearPiernasNeutras();
            if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(-26f - Mathf.Max(0f, charla) * 16f, 12f, 0f);
            if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(-28f - Mathf.Max(0f, -charla) * 18f, -12f, 0f);
            if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(-52f - charla * 12f, 0f, 0f);
            if (codoDer != null) codoDer.localRotation = Quaternion.Euler(-52f + charla * 12f, 0f, 0f);
            return;
        }

        // Pose de pie neutra con respiracion sutil
        poseActual = PoseHumanoide.DePie;
        float aliento = Mathf.Sin(t * 1.9f);
        cuerpo.localPosition = posicionBaseCuerpo + Vector3.up * (aliento * 0.006f);
        if (torso != null) torso.localRotation = Quaternion.Euler(aliento * 1.2f, 0f, 0f);
        if (cabeza != null) cabeza.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.65f) * 8f, 0f);
        ResetearPiernasNeutras();
        if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(aliento * 2f, 0f, 0f);
        if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(-aliento * 2f, 0f, 0f);
        if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        if (codoDer != null) codoDer.localRotation = Quaternion.Euler(-8f, 0f, 0f);
    }

    void AplicarPoseSentada(float factorSentado, bool usoPc, float t)
    {
        // Baja la cadera exactamente sobre el asiento (~0.45m) sin flotar ni hundirse
        cuerpo.localPosition = posicionBaseCuerpo + Vector3.up * (-0.31f * factorSentado);
        if (torso != null) torso.localRotation = Quaternion.Euler(5f * factorSentado, 0f, 0f);
        if (cabeza != null)
        {
            float cabPitch = (usoPc ? 6f : 12f) + Mathf.Sin(t * 1.1f) * 3f;
            float cabYaw = Mathf.Sin(t * 0.75f) * 8f;
            cabeza.localRotation = Quaternion.Euler(cabPitch * factorSentado, cabYaw * factorSentado, 0f);
        }

        float angMuslo = -84f * factorSentado;
        float angRodilla = 84f * factorSentado;
        if (piernaIzq != null) piernaIzq.localRotation = Quaternion.Euler(angMuslo, 0f, -2f * factorSentado);
        if (piernaDer != null) piernaDer.localRotation = Quaternion.Euler(angMuslo, 0f, 2f * factorSentado);
        if (rodillaIzq != null) rodillaIzq.localRotation = Quaternion.Euler(angRodilla, 0f, 0f);
        if (rodillaDer != null) rodillaDer.localRotation = Quaternion.Euler(angRodilla, 0f, 0f);

        float tecleoIzq = usoPc ? Mathf.Sin(t * 7.5f) * 4f : Mathf.Sin(t * 1.4f) * 2f;
        float tecleoDer = usoPc ? Mathf.Cos(t * 8.2f) * 4f : Mathf.Sin(t * 4.5f) * 5f;
        if (brazoIzq != null) brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(-44f * factorSentado + tecleoIzq, 10f * factorSentado, 0f);
        if (brazoDer != null) brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(-46f * factorSentado + tecleoDer, -10f * factorSentado, 0f);
        if (codoIzq != null) codoIzq.localRotation = Quaternion.Euler(-38f * factorSentado + tecleoIzq, 0f, 0f);
        if (codoDer != null) codoDer.localRotation = Quaternion.Euler(-36f * factorSentado + tecleoDer, 0f, 0f);
    }

    void ResetearPiernasNeutras()
    {
        if (piernaIzq != null) piernaIzq.localRotation = Quaternion.identity;
        if (piernaDer != null) piernaDer.localRotation = Quaternion.identity;
        if (rodillaIzq != null) rodillaIzq.localRotation = Quaternion.identity;
        if (rodillaDer != null) rodillaDer.localRotation = Quaternion.identity;
    }

    void AnimarIndicadorRescate()
    {
        if (indicadorRescate == null || !indicadorRescate.activeSelf)
        {
            return;
        }

        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        indicadorRescate.transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
    }
}
