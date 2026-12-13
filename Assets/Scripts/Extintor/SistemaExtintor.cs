// DEFENSA: Gestiona el extintor equipado, su carga y el disparo mediante Raycast.
// El Raycast sale desde la camara, detecta un fuego dentro del alcance y aplica extincion al mantener el clic.
// La carga disminuye con el uso y sus propiedades permiten que el HUD muestre el porcentaje restante.
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controla el extintor equipado en primera y tercera persona, la descarga con clic izquierdo
/// (New Input System), el ParticleSystem del agente extintor y el Raycast ocluido por paredes.
/// </summary>
public class SistemaExtintor : MonoBehaviour
{
    [Header("Referencias")]
    // Variable visible en el Inspector que guarda camara para configurar el sistema.
    [SerializeField] Transform camara;
    // Variable visible en el Inspector que guarda controlador para configurar el sistema.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Variable visible en el Inspector que guarda accion disparar para configurar el sistema.
    [SerializeField] InputActionReference accionDisparar;
    // Variable visible en el Inspector que guarda modelo primera persona para configurar el sistema.
    [SerializeField] GameObject modeloPrimeraPersona;
    // Controla un ParticleSystem que representa visualmente fuego, humo o descarga del extintor.
    [SerializeField] ParticleSystem particulasAgente;
    // Variable visible en el Inspector que guarda modelo tercera persona para configurar el sistema.
    [SerializeField] GameObject modeloTerceraPersona;
    // Controla un ParticleSystem que representa visualmente fuego, humo o descarga del extintor.
    [SerializeField] ParticleSystem particulasAgenteTerceraPersona;
    // Variable visible en el Inspector que guarda salud jugador para configurar el sistema.
    [SerializeField] SaludJugador saludJugador;

    [Header("Parametros del Extintor")]
    // Variable visible en el Inspector que guarda capacidad maxima para configurar el sistema.
    [SerializeField] float capacidadMaxima = 100f;
    // Variable visible en el Inspector que guarda consumo por segundo para configurar el sistema.
    [SerializeField] float consumoPorSegundo = 18f;
    // Variable visible en el Inspector que guarda potencia extincion para configurar el sistema.
    [SerializeField] float potenciaExtincion = 45f;
    // Variable visible en el Inspector que guarda alcance raycast para configurar el sistema.
    [SerializeField] float alcanceRaycast = 5.5f;
    // Variable visible en el Inspector que guarda capas paredes para configurar el sistema.
    [SerializeField] LayerMask capasParedes = ~0;

    bool tieneExtintor;
    float capacidadActual;
    bool descargando;
    float tiempoMensajeFuegoGrande;

    public bool TieneExtintor => tieneExtintor;
    public float CapacidadActual => capacidadActual;
    public float CapacidadMaxima => capacidadMaxima;
    // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
    public float PorcentajeCarga => capacidadMaxima > 0f ? Mathf.Clamp01(capacidadActual / capacidadMaxima) : 0f;
    public bool EstaDescargando => descargando;
    public bool MostrarAvisoFuegoGrande => tiempoMensajeFuegoGrande > 0f;

    // Metodo Reset: agrupa las instrucciones necesarias para esta tarea.
    void Reset()
    {
        int layerJugador = LayerMask.NameToLayer("Jugador");
        int mask = ~(1 << 2);
        // Comprueba (layerJugador >= 0) para ejecutar el bloque solo cuando el estado sea valido.
        if (layerJugador >= 0)
        {
            mask &= ~(1 << layerJugador);
        }
        capasParedes = mask;
    }

    // Unity ejecuta Awake al crear el objeto; aqui se preparan referencias antes de iniciar.
    void Awake()
    {
        // Comprueba (controlador == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (controlador == null)
        {
            // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
            controlador = GetComponent<ControladorPrimeraPersona>();
        }
        ActualizarVisualEquipado();
        DetenerParticulas();
    }

    // Unity ejecuta OnEnable al activar el componente; aqui se conectan los eventos.
    void OnEnable()
    {
        if (accionDisparar != null && accionDisparar.action != null)
        {
            accionDisparar.action.Enable();
        }
    }

    // Metodo EquiparExtintor: realiza esta tarea usando los parametros (float cargaInicial).
    public void EquiparExtintor(float cargaInicial)
    {
        tieneExtintor = true;
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        capacidadActual = Mathf.Clamp(cargaInicial, 0f, capacidadMaxima);
        ActualizarVisualEquipado();
    }

    // Unity ejecuta Update en cada frame para actualizar el comportamiento durante la partida.
    void Update()
    {
        // Comprueba (tiempoMensajeFuegoGrande > 0f) para ejecutar el bloque solo cuando el estado sea valido.
        if (tiempoMensajeFuegoGrande > 0f)
        {
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            tiempoMensajeFuegoGrande = Mathf.Max(0f, tiempoMensajeFuegoGrande - Time.deltaTime);
        }

        ActualizarVisualEquipado();

        // Comprueba (saludJugador != null && saludJugador.EstaDerrotado) para ejecutar el bloque solo cuando el estado sea valido.
        if (saludJugador != null && saludJugador.EstaDerrotado)
        {
            DetenerDescarga();
            return;
        }

        // Comprueba (!tieneExtintor || capacidadActual <= 0f || !QuiereDisparar()) para ejecutar el bloque solo cuando el estado sea valido.
        if (!tieneExtintor || capacidadActual <= 0f || !QuiereDisparar())
        {
            DetenerDescarga();
            return;
        }

        descargando = true;
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        capacidadActual = Mathf.Max(0f, capacidadActual - consumoPorSegundo * Time.deltaTime);

        ActualizarParticulasActivas(emitir: true);
        AplicarAgenteAlFuego();

        // Comprueba (capacidadActual <= 0f) para ejecutar el bloque solo cuando el estado sea valido.
        if (capacidadActual <= 0f)
        {
            DetenerDescarga();
        }
    }

    // Metodo QuiereDisparar: agrupa las instrucciones necesarias para esta tarea.
    bool QuiereDisparar()
    {
        if (accionDisparar != null && accionDisparar.action != null)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return accionDisparar.action.IsPressed();
        }

        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
    }

    // Metodo AplicarAgenteAlFuego: agrupa las instrucciones necesarias para esta tarea.
    void AplicarAgenteAlFuego()
    {
        // Obtiene o ajusta la camara usada por la vista del jugador.
        if (camara == null && controlador == null)
        {
            return;
        }

        // Lanza un Raycast y comprueba si encuentra un objeto valido dentro de la distancia permitida.
        Ray ray = controlador != null
            ? controlador.ObtenerRayoApuntado(alcanceRaycast)
            // Lanza un Raycast y comprueba si encuentra un objeto valido dentro de la distancia permitida.
            : new Ray(camara.position, camara.forward);

        // 1. Medir oclusion fisica contra paredes/puertas para no apagar fuegos a traves de muros.
        float distanciaMaxima = alcanceRaycast;
        // Lanza un Raycast y comprueba si encuentra un objeto valido dentro de la distancia permitida.
        if (Physics.Raycast(ray, out RaycastHit impactoPared, alcanceRaycast, capasParedes, QueryTriggerInteraction.Ignore))
        {
            distanciaMaxima = impactoPared.distance;
        }

        // 2. Buscar el foco de fuego mas cercano dentro de la linea de vision libre.
        RaycastHit[] impactos = Physics.RaycastAll(ray, distanciaMaxima, ~0, QueryTriggerInteraction.Collide);
        Fuego objetivo = null;
        float menorDistancia = distanciaMaxima;

        // Repite el bloque controlando el indice (int i = 0; i < impactos.Length; i++).
        for (int i = 0; i < impactos.Length; i++)
        {
            Fuego candidato = impactos[i].collider.GetComponentInParent<Fuego>();
            // Comprueba (candidato != null && candidato.EstaActivo && impactos[i].distance <= menorDistancia) para ejecutar el bloque solo cuando el estado sea valido.
            if (candidato != null && candidato.EstaActivo && impactos[i].distance <= menorDistancia)
            {
                menorDistancia = impactos[i].distance;
                objetivo = candidato;
            }
        }

        // Comprueba (objetivo != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (objetivo != null)
        {
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            ResultadoExtintor resultado = objetivo.RecibirExtintor(potenciaExtincion, Time.deltaTime);
            // Comprueba (resultado == ResultadoExtintor.FuegoDemasiadoGrande) para ejecutar el bloque solo cuando el estado sea valido.
            if (resultado == ResultadoExtintor.FuegoDemasiadoGrande)
            {
                tiempoMensajeFuegoGrande = 1.25f;
            }
        }
    }

    // Metodo DetenerDescarga: agrupa las instrucciones necesarias para esta tarea.
    void DetenerDescarga()
    {
        descargando = false;
        DetenerParticulas();
    }

    // Metodo ActualizarParticulasActivas: realiza esta tarea usando los parametros (bool emitir).
    void ActualizarParticulasActivas(bool emitir)
    {
        bool esTercera = controlador != null && controlador.EnTerceraPersona;

        // Comprueba (particulasAgente != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (particulasAgente != null)
        {
            bool debeSonarFP = emitir && !esTercera;
            // Comprueba (debeSonarFP && !particulasAgente.isPlaying) para ejecutar el bloque solo cuando el estado sea valido.
            if (debeSonarFP && !particulasAgente.isPlaying)
                particulasAgente.Play();
            // Metodo if: realiza esta tarea usando los parametros (!debeSonarFP && particulasAgente.isPlaying).
            else if (!debeSonarFP && particulasAgente.isPlaying)
                particulasAgente.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // Comprueba (particulasAgenteTerceraPersona != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (particulasAgenteTerceraPersona != null)
        {
            bool debeSonarTP = emitir && esTercera;
            // Comprueba (debeSonarTP && !particulasAgenteTerceraPersona.isPlaying) para ejecutar el bloque solo cuando el estado sea valido.
            if (debeSonarTP && !particulasAgenteTerceraPersona.isPlaying)
                particulasAgenteTerceraPersona.Play();
            // Metodo if: realiza esta tarea usando los parametros (!debeSonarTP && particulasAgenteTerceraPersona.isPlaying).
            else if (!debeSonarTP && particulasAgenteTerceraPersona.isPlaying)
                particulasAgenteTerceraPersona.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    // Metodo DetenerParticulas: agrupa las instrucciones necesarias para esta tarea.
    void DetenerParticulas()
    {
        ActualizarParticulasActivas(emitir: false);
    }

    // Metodo ActualizarVisualEquipado: agrupa las instrucciones necesarias para esta tarea.
    void ActualizarVisualEquipado()
    {
        bool esTercera = controlador != null && controlador.EnTerceraPersona;

        // Comprueba (modeloPrimeraPersona != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (modeloPrimeraPersona != null)
        {
            bool activoFP = tieneExtintor && !esTercera;
            // Comprueba (modeloPrimeraPersona.activeSelf != activoFP) para ejecutar el bloque solo cuando el estado sea valido.
            if (modeloPrimeraPersona.activeSelf != activoFP)
            {
                modeloPrimeraPersona.SetActive(activoFP);
            }
        }

        // Comprueba (modeloTerceraPersona != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (modeloTerceraPersona != null)
        {
            bool activoTP = tieneExtintor && esTercera;
            // Comprueba (modeloTerceraPersona.activeSelf != activoTP) para ejecutar el bloque solo cuando el estado sea valido.
            if (modeloTerceraPersona.activeSelf != activoTP)
            {
                modeloTerceraPersona.SetActive(activoTP);
            }
        }
    }
}
