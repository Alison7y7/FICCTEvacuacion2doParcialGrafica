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
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;

    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;

    [Header("Estado y Extincion")]
    [SerializeField] EstadoFuego tamanoAlEncender = EstadoFuego.Pequeno;
    [SerializeField] float resistenciaMaxima = 100f;
    [SerializeField] float escalaPequeno = 0.78f;
    [SerializeField] float escalaGrande = 1.65f;
    [SerializeField] float multiplicadorLuzGrande = 1.6f;

    [Header("Crecimiento en el Tiempo")]
    [SerializeField] bool puedeCrecerAGrande = true;
    [SerializeField] float tiempoParaCrecer = 35f;

    [Header("Humo Localizado")]
    [SerializeField] ZonaHumo zonaHumoAsociada;

    EstadoFuego estadoActual = EstadoFuego.Inactivo;
    float resistenciaActual;
    float tiempoActivoPequeno;
    SaludJugador jugadorDentro;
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
    public float PorcentajeResistencia => resistenciaMaxima > 0f ? Mathf.Clamp01(resistenciaActual / resistenciaMaxima) : 0f;

    void Awake()
    {
        obstaculoNav = GetComponent<NavMeshObstacle>();
        colTrigger = GetComponent<BoxCollider>();

        if (llamas != null) escalaBaseLlamas = llamas.transform.localScale;
        if (humo != null) escalaBaseHumo = humo.transform.localScale;
        if (colTrigger != null)
        {
            sizeBaseCollider = colTrigger.size;
            centerBaseCollider = colTrigger.center;
        }

        ApagarVisualesYSistemas();
    }

    void ApagarVisualesYSistemas()
    {
        if (luz != null) luz.enabled = false;
        if (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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

    public void EncenderConTamano(EstadoFuego tamano)
    {
        if (estadoActual == EstadoFuego.Extinguido || EstaActivo)
        {
            return;
        }

        estadoActual = tamano == EstadoFuego.Grande ? EstadoFuego.Grande : EstadoFuego.Pequeno;
        resistenciaActual = resistenciaMaxima;
        tiempoActivoPequeno = 0f;

        if (llamas != null) llamas.Play();
        if (humo != null) humo.Play();
        if (luz != null) luz.enabled = true;
        if (sonido != null && !sonido.isPlaying) sonido.Play();
        if (obstaculoNav != null) obstaculoNav.enabled = true;

        ActualizarEscalaVisual();

        if (zonaHumoAsociada != null)
        {
            if (estadoActual == EstadoFuego.Grande)
                zonaHumoAsociada.AumentarIntensidad();
            else
                zonaHumoAsociada.ActivarZona();
        }
    }

    public bool CrecerAGrande()
    {
        if (estadoActual != EstadoFuego.Pequeno)
        {
            return false;
        }

        estadoActual = EstadoFuego.Grande;
        ActualizarEscalaVisual();
        if (zonaHumoAsociada != null)
        {
            zonaHumoAsociada.AumentarIntensidad();
        }
        return true;
    }

    public ResultadoExtintor RecibirExtintor(float potenciaPorSegundo, float deltaTime)
    {
        if (!EstaActivo)
        {
            return ResultadoExtintor.SinEfecto;
        }

        if (estadoActual == EstadoFuego.Grande)
        {
            return ResultadoExtintor.FuegoDemasiadoGrande;
        }

        resistenciaActual = Mathf.Max(0f, resistenciaActual - potenciaPorSegundo * deltaTime);
        ActualizarEscalaVisual();

        if (resistenciaActual <= 0f)
        {
            Extinguir();
            return ResultadoExtintor.Extinguido;
        }

        return ResultadoExtintor.DanandoPequeno;
    }

    public void Extinguir()
    {
        if (estadoActual == EstadoFuego.Extinguido || estadoActual == EstadoFuego.Inactivo)
        {
            return;
        }

        estadoActual = EstadoFuego.Extinguido;
        jugadorDentro = null;

        if (luz != null) luz.enabled = false;
        if (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (sonido != null) sonido.Stop();
        if (obstaculoNav != null) obstaculoNav.enabled = false;

        if (zonaHumoAsociada != null)
        {
            zonaHumoAsociada.IniciarReduccionProgresiva();
        }
    }

    void ActualizarEscalaVisual()
    {
        float factorTamano;
        if (estadoActual == EstadoFuego.Grande)
        {
            factorTamano = escalaGrande;
        }
        else
        {
            float proporcionResistencia = 0.45f + 0.55f * PorcentajeResistencia;
            factorTamano = escalaPequeno * proporcionResistencia;
        }

        if (llamas != null)
        {
            llamas.transform.localScale = escalaBaseLlamas * factorTamano;
        }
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

    void Update()
    {
        if (!EstaActivo)
        {
            return;
        }

        if (estadoActual == EstadoFuego.Pequeno && puedeCrecerAGrande)
        {
            tiempoActivoPequeno += Time.deltaTime;
            if (tiempoActivoPequeno >= tiempoParaCrecer)
            {
                CrecerAGrande();
            }
        }

        if (luz != null)
        {
            float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
            float baseInt = estadoActual == EstadoFuego.Grande ? intensidadLuz * multiplicadorLuzGrande : intensidadLuz * (0.4f + 0.6f * PorcentajeResistencia);
            luz.intensity = baseInt * (0.6f + 0.4f * ruido);
        }

        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }

    void OnTriggerEnter(Collider otro)
    {
        if (!EstaActivo)
        {
            return;
        }

        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
