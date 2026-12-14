// Representa un foco de fuego con intensidad, particulas, colision y posibilidad de extincion.
// RecibirExtincion reduce su intensidad; al llegar a cero desactiva el peligro y sus efectos visuales.
using UnityEngine;
using UnityEngine.AI;

public enum EstadoFuego
{
    Inactivo,
    Pequeno,
    Grande,
    Extinguido
}

public enum ResultadoExtintor
{
    SinEfecto,
    DanandoPequeno,
    Extinguido,
    FuegoDemasiadoGrande
}

// Foco de incendio compatible con estados Inactivo, Pequeno, Grande y Extinguido.
// Conserva sus referencias originales y se integra con extintor, propagacion y ZonaHumo.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    // Controla un ParticleSystem que representa visualmente fuego, humo o descarga del extintor.
    [SerializeField] ParticleSystem llamas;
    // Controla un ParticleSystem que representa visualmente fuego, humo o descarga del extintor.
    [SerializeField] ParticleSystem humo;
    // Variable visible en el Inspector que guarda luz para configurar el sistema.
    [SerializeField] Light luz;
    // Variable visible en el Inspector que guarda sonido para configurar el sistema.
    [SerializeField] AudioSource sonido;

    [Header("Luz")]
    // Variable visible en el Inspector que guarda intensidad luz para configurar el sistema.
    [SerializeField] float intensidadLuz = 3f;
    // Variable visible en el Inspector que guarda velocidad parpadeo para configurar el sistema.
    [SerializeField] float velocidadParpadeo = 8f;

    [Header("Estado y Extincion")]
    // Variable visible en el Inspector que guarda tamano al encender para configurar el sistema.
    [SerializeField] EstadoFuego tamanoAlEncender = EstadoFuego.Pequeno;
    // Variable visible en el Inspector que guarda resistencia maxima para configurar el sistema.
    [SerializeField] float resistenciaMaxima = 100f;
    // Variable visible en el Inspector que guarda escala pequeno para configurar el sistema.
    [SerializeField] float escalaPequeno = 0.78f;
    // Variable visible en el Inspector que guarda escala grande para configurar el sistema.
    [SerializeField] float escalaGrande = 1.65f;
    // Variable visible en el Inspector que guarda multiplicador luz grande para configurar el sistema.
    [SerializeField] float multiplicadorLuzGrande = 1.6f;

    [Header("Crecimiento en el Tiempo")]
    // Variable visible en el Inspector que guarda puede crecer agrande para configurar el sistema.
    [SerializeField] bool puedeCrecerAGrande = true;
    // Variable visible en el Inspector que guarda tiempo para crecer para configurar el sistema.
    [SerializeField] float tiempoParaCrecer = 35f;

    [Header("Humo Localizado")]
    // Variable visible en el Inspector que guarda zona humo asociada para configurar el sistema.
    [SerializeField] ZonaHumo zonaHumoAsociada;

    EstadoFuego estadoActual = EstadoFuego.Inactivo;
    float resistenciaActual;
    float tiempoActivoPequeno;
    SaludJugador jugadorDentro;
    // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
    NavMeshObstacle obstaculoNav;
    BoxCollider colTrigger;

    Vector3 escalaBaseLlamas = Vector3.one;
    Vector3 escalaBaseHumo = Vector3.one;
    Vector3 sizeBaseCollider = new Vector3(1.2f, 1.5f, 1.2f);
    Vector3 centerBaseCollider = new Vector3(0f, 0.75f, 0f);

    public EstadoFuego EstadoActual => estadoActual;
    public bool EstaActivo => estadoActual == EstadoFuego.Pequeno || estadoActual == EstadoFuego.Grande;
    public bool EsGrande => estadoActual == EstadoFuego.Grande;
    public bool PuedeCrecer => estadoActual == EstadoFuego.Pequeno && puedeCrecerAGrande;
    // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
    public float PorcentajeResistencia => resistenciaMaxima > 0f ? Mathf.Clamp01(resistenciaActual / resistenciaMaxima) : 0f;

    // Unity ejecuta Awake al crear el objeto; aqui se preparan referencias antes de iniciar.
    void Awake()
    {
        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
        obstaculoNav = GetComponent<NavMeshObstacle>();
        // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
        colTrigger = GetComponent<BoxCollider>();

        // Comprueba (llamas != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (llamas != null) escalaBaseLlamas = llamas.transform.localScale;
        // Comprueba (humo != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (humo != null) escalaBaseHumo = humo.transform.localScale;
        if (colTrigger != null)
        {
            sizeBaseCollider = colTrigger.size;
            centerBaseCollider = colTrigger.center;
        }

        ApagarVisualesYSistemas();
    }

    // Metodo ApagarVisualesYSistemas: agrupa las instrucciones necesarias para esta tarea.
    void ApagarVisualesYSistemas()
    {
        if (luz != null) luz.enabled = false;
        // Comprueba (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear) para ejecutar el bloque solo cuando el estado sea valido.
        if (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        // Comprueba (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear) para ejecutar el bloque solo cuando el estado sea valido.
        if (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (sonido != null) sonido.Stop();
        if (obstaculoNav != null) obstaculoNav.enabled = false;
    }

    // Mantiene compatibilidad directa con el UnityEvent de GestorEmergencia.
    public void Encender()
    {
        EstadoFuego estado = tamanoAlEncender == EstadoFuego.Grande ? EstadoFuego.Grande : EstadoFuego.Pequeno;
        EncenderConTamano(estado);
    }

    // Metodo EncenderConTamano: realiza esta tarea usando los parametros (EstadoFuego tamano).
    public void EncenderConTamano(EstadoFuego tamano)
    {
        // Comprueba (estadoActual == EstadoFuego.Extinguido || EstaActivo) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoFuego.Extinguido || EstaActivo)
        {
            return;
        }

        estadoActual = tamano == EstadoFuego.Grande ? EstadoFuego.Grande : EstadoFuego.Pequeno;
        resistenciaActual = resistenciaMaxima;
        tiempoActivoPequeno = 0f;

        // Comprueba (llamas != null) llamas.Play() para ejecutar el bloque solo cuando el estado sea valido.
        if (llamas != null) llamas.Play();
        // Comprueba (humo != null) humo.Play() para ejecutar el bloque solo cuando el estado sea valido.
        if (humo != null) humo.Play();
        // Comprueba (luz != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (luz != null) luz.enabled = true;
        // Comprueba (sonido != null && !sonido.isPlaying) sonido.Play() para ejecutar el bloque solo cuando el estado sea valido.
        if (sonido != null && !sonido.isPlaying) sonido.Play();
        // Comprueba (obstaculoNav != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (obstaculoNav != null) obstaculoNav.enabled = true;

        ActualizarEscalaVisual();

        if (zonaHumoAsociada != null)
        {
            // Comprueba (estadoActual == EstadoFuego.Grande) para ejecutar el bloque solo cuando el estado sea valido.
            if (estadoActual == EstadoFuego.Grande)
                zonaHumoAsociada.AumentarIntensidad();
            // Ejecuta la alternativa cuando la condicion anterior no se cumplio.
            else
                zonaHumoAsociada.ActivarZona();
        }
    }

    // Metodo CrecerAGrande: agrupa las instrucciones necesarias para esta tarea.
    public bool CrecerAGrande()
    {
        // Comprueba (estadoActual != EstadoFuego.Pequeno) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual != EstadoFuego.Pequeno)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return false;
        }

        estadoActual = EstadoFuego.Grande;
        ActualizarEscalaVisual();
        if (zonaHumoAsociada != null)
        {
            zonaHumoAsociada.AumentarIntensidad();
        }
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return true;
    }

    // Metodo RecibirExtintor: realiza esta tarea usando los parametros (float potenciaPorSegundo, float deltaTime).
    public ResultadoExtintor RecibirExtintor(float potenciaPorSegundo, float deltaTime)
    {
        if (!EstaActivo)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return ResultadoExtintor.SinEfecto;
        }

        if (estadoActual == EstadoFuego.Grande)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return ResultadoExtintor.FuegoDemasiadoGrande;
        }

        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        resistenciaActual = Mathf.Max(0f, resistenciaActual - potenciaPorSegundo * deltaTime);
        ActualizarEscalaVisual();

        // Comprueba (resistenciaActual <= 0f) para ejecutar el bloque solo cuando el estado sea valido.
        if (resistenciaActual <= 0f)
        {
            Extinguir();
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return ResultadoExtintor.Extinguido;
        }

        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return ResultadoExtintor.DanandoPequeno;
    }

    // Metodo Extinguir: agrupa las instrucciones necesarias para esta tarea.
    public void Extinguir()
    {
        // Comprueba (estadoActual == EstadoFuego.Extinguido || estadoActual == EstadoFuego.Inactivo) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoFuego.Extinguido || estadoActual == EstadoFuego.Inactivo)
        {
            return;
        }

        estadoActual = EstadoFuego.Extinguido;
        jugadorDentro = null;

        if (luz != null) luz.enabled = false;
        // Comprueba (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmitting) para ejecutar el bloque solo cuando el estado sea valido.
        if (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        // Comprueba (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmitting) para ejecutar el bloque solo cuando el estado sea valido.
        if (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (sonido != null) sonido.Stop();
        if (obstaculoNav != null) obstaculoNav.enabled = false;

        if (zonaHumoAsociada != null)
        {
            zonaHumoAsociada.IniciarReduccionProgresiva();
        }
    }

    // Metodo ActualizarEscalaVisual: agrupa las instrucciones necesarias para esta tarea.
    void ActualizarEscalaVisual()
    {
        float factorTamano;
        if (estadoActual == EstadoFuego.Grande)
        {
            factorTamano = escalaGrande;
        }
        // Ejecuta la alternativa cuando la condicion anterior no se cumplio.
        else
        {
            // Calcula el crecimiento progresivo del foco pequeno antes de convertirse en fuego grande.
            float progresoCrecimiento = (puedeCrecerAGrande && tiempoParaCrecer > 0f)
                ? Mathf.Clamp01(tiempoActivoPequeno / tiempoParaCrecer)
                : 0f;
            float escalaObjetivo = Mathf.Lerp(escalaPequeno, escalaGrande * 0.90f, progresoCrecimiento);
            float proporcionResistencia = 0.45f + 0.55f * PorcentajeResistencia;
            factorTamano = escalaObjetivo * proporcionResistencia;
        }

        // Comprueba (llamas != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (llamas != null)
        {
            llamas.transform.localScale = escalaBaseLlamas * factorTamano;
        }
        // Comprueba (humo != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (humo != null)
        {
            humo.transform.localScale = escalaBaseHumo * (estadoActual == EstadoFuego.Grande ? escalaGrande * 0.9f : escalaPequeno);
        }
        if (colTrigger != null)
        {
            float multCol = estadoActual == EstadoFuego.Grande ? 1.45f : 1.0f;
            colTrigger.size = new Vector3(sizeBaseCollider.x * multCol, sizeBaseCollider.y * (estadoActual == EstadoFuego.Grande ? 1.25f : 1.0f), sizeBaseCollider.z * multCol);
            colTrigger.center = centerBaseCollider;
        }
    }

    // Unity ejecuta Update en cada frame para actualizar el comportamiento durante la partida.
    void Update()
    {
        if (!EstaActivo)
        {
            return;
        }

        // Comprueba (estadoActual == EstadoFuego.Pequeno && puedeCrecerAGrande) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoFuego.Pequeno && puedeCrecerAGrande)
        {
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            tiempoActivoPequeno += Time.deltaTime;
            // Comprueba (tiempoActivoPequeno >= tiempoParaCrecer) para ejecutar el bloque solo cuando el estado sea valido.
            if (tiempoActivoPequeno >= tiempoParaCrecer)
            {
                CrecerAGrande();
            }
            else
            {
                // Refleja de manera continua el aumento progresivo de tamano mientras transcurre el tiempo.
                ActualizarEscalaVisual();
            }
        }

        // Comprueba (luz != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (luz != null)
        {
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
            float baseInt = estadoActual == EstadoFuego.Grande ? intensidadLuz * multiplicadorLuzGrande : intensidadLuz * (0.4f + 0.6f * PorcentajeResistencia);
            luz.intensity = baseInt * (0.6f + 0.4f * ruido);
        }

        // Comprueba (jugadorDentro != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }

    // Unity ejecuta OnTriggerEnter cuando un Collider entra en este volumen trigger.
    void OnTriggerEnter(Collider otro)
    {
        if (!EstaActivo)
        {
            return;
        }

        // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        // Comprueba (salud != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }

    // Unity ejecuta OnTriggerExit cuando un Collider sale de este volumen trigger.
    void OnTriggerExit(Collider otro)
    {
        // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
