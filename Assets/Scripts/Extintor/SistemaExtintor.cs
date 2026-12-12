using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controla el extintor equipado en primera persona, la descarga con clic izquierdo
/// (New Input System), el ParticleSystem del agente extintor y el Raycast ocluido por paredes.
/// </summary>
public class SistemaExtintor : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionDisparar;
    [SerializeField] GameObject modeloPrimeraPersona;
    [SerializeField] ParticleSystem particulasAgente;
    [SerializeField] SaludJugador saludJugador;

    [Header("Parametros del Extintor")]
    [SerializeField] float capacidadMaxima = 100f;
    [SerializeField] float consumoPorSegundo = 18f;
    [SerializeField] float potenciaExtincion = 45f;
    [SerializeField] float alcanceRaycast = 5.5f;
    [SerializeField] LayerMask capasParedes = ~0;

    bool tieneExtintor;
    float capacidadActual;
    bool descargando;
    float tiempoMensajeFuegoGrande;

    public bool TieneExtintor => tieneExtintor;
    public float CapacidadActual => capacidadActual;
    public float CapacidadMaxima => capacidadMaxima;
    public float PorcentajeCarga => capacidadMaxima > 0f ? Mathf.Clamp01(capacidadActual / capacidadMaxima) : 0f;
    public bool EstaDescargando => descargando;
    public bool MostrarAvisoFuegoGrande => tiempoMensajeFuegoGrande > 0f;

    void Reset()
    {
        int layerJugador = LayerMask.NameToLayer("Jugador");
        int mask = ~(1 << 2);
        if (layerJugador >= 0)
        {
            mask &= ~(1 << layerJugador);
        }
        capasParedes = mask;
    }

    void Awake()
    {
        ActualizarVisualEquipado();
        DetenerParticulas();
    }

    void OnEnable()
    {
        if (accionDisparar != null && accionDisparar.action != null)
        {
            accionDisparar.action.Enable();
        }
    }

    public void EquiparExtintor(float cargaInicial)
    {
        tieneExtintor = true;
        capacidadActual = Mathf.Clamp(cargaInicial, 0f, capacidadMaxima);
        ActualizarVisualEquipado();
    }

    void Update()
    {
        if (tiempoMensajeFuegoGrande > 0f)
        {
            tiempoMensajeFuegoGrande = Mathf.Max(0f, tiempoMensajeFuegoGrande - Time.deltaTime);
        }

        if (saludJugador != null && saludJugador.EstaDerrotado)
        {
            DetenerDescarga();
            return;
        }

        if (!tieneExtintor || capacidadActual <= 0f || !QuiereDisparar())
        {
            DetenerDescarga();
            return;
        }

        descargando = true;
        capacidadActual = Mathf.Max(0f, capacidadActual - consumoPorSegundo * Time.deltaTime);

        if (particulasAgente != null && !particulasAgente.isPlaying)
        {
            particulasAgente.Play();
        }

        AplicarAgenteAlFuego();

        if (capacidadActual <= 0f)
        {
            DetenerDescarga();
        }
    }

    bool QuiereDisparar()
    {
        if (accionDisparar != null && accionDisparar.action != null)
        {
            return accionDisparar.action.IsPressed();
        }

        return Mouse.current != null && Mouse.current.leftButton.isPressed;
    }

    void AplicarAgenteAlFuego()
    {
        if (camara == null)
        {
            return;
        }

        // 1. Medir oclusion fisica contra paredes/puertas para no apagar fuegos a traves de muros.
        float distanciaMaxima = alcanceRaycast;
        if (Physics.Raycast(camara.position, camara.forward, out RaycastHit impactoPared, alcanceRaycast, capasParedes, QueryTriggerInteraction.Ignore))
        {
            distanciaMaxima = impactoPared.distance;
        }

        // 2. Buscar el foco de fuego mas cercano dentro de la linea de vision libre.
        RaycastHit[] impactos = Physics.RaycastAll(camara.position, camara.forward, distanciaMaxima, ~0, QueryTriggerInteraction.Collide);
        Fuego objetivo = null;
        float menorDistancia = distanciaMaxima;

        for (int i = 0; i < impactos.Length; i++)
        {
            Fuego candidato = impactos[i].collider.GetComponentInParent<Fuego>();
            if (candidato != null && candidato.EstaActivo && impactos[i].distance <= menorDistancia)
            {
                menorDistancia = impactos[i].distance;
                objetivo = candidato;
            }
        }

        if (objetivo != null)
        {
            ResultadoExtintor resultado = objetivo.RecibirExtintor(potenciaExtincion, Time.deltaTime);
            if (resultado == ResultadoExtintor.FuegoDemasiadoGrande)
            {
                tiempoMensajeFuegoGrande = 1.25f;
            }
        }
    }

    void DetenerDescarga()
    {
        descargando = false;
        DetenerParticulas();
    }

    void DetenerParticulas()
    {
        if (particulasAgente != null && particulasAgente.isPlaying)
        {
            particulasAgente.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void ActualizarVisualEquipado()
    {
        if (modeloPrimeraPersona != null)
        {
            modeloPrimeraPersona.SetActive(tieneExtintor);
        }
    }
}
