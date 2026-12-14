// Es un volumen trigger que informa cuando el jugador entra o sale de una zona con humo.
// Delega el calculo de exposicion y dano a HumoAmbiente para mantener una sola fuente de control.
using UnityEngine;

/// <summary>
/// Zona de humo localizada vinculada a un foco de incendio.
/// Evita multiplicar dano cuando multiples colliders del jugador tocan la zona
/// y reduce progresivamente el humo cuando su foco asociado se extingue.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class ZonaHumo : MonoBehaviour
{
    [Header("Referencias")]
    // Variable editable en el Inspector que guarda humo ambiente para configurar este sistema.
    [SerializeField] HumoAmbiente humoAmbiente;
    // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
    [SerializeField] ParticleSystem sistemaParticulas;

    [Header("Parametros")]
    // Variable editable en el Inspector que guarda duracion propagacion para configurar el crecimiento gradual del humo.
    [SerializeField] float duracionPropagacion = 8f;
    // Variable editable en el Inspector que guarda duracion disipacion para configurar este sistema.
    [SerializeField] float duracionDisipacion = 6f;
    // Variable editable en el Inspector que guarda umbral minimo dano para configurar este sistema.
    [SerializeField] float umbralMinimoDano = 0.15f;
    // Variable editable en el Inspector que guarda emision normal para configurar este sistema.
    [SerializeField] float emisionNormal = 10f;
    // Variable editable en el Inspector que guarda emision grande para configurar este sistema.
    [SerializeField] float emisionGrande = 18f;

    float intensidadActual;
    float intensidadObjetivo;
    bool disipando;
    int collidersJugadorDentro;

    public bool EstaActivaParaDano => intensidadActual >= umbralMinimoDano;
    public float IntensidadActual => intensidadActual;

    // Unity llama Awake al crear el objeto; aqui se obtienen referencias necesarias antes de comenzar.
    void Awake()
    {
        // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
        BoxCollider col = GetComponent<BoxCollider>();
        // Comprueba la condicion (col != null) antes de ejecutar este bloque y evita estados no validos.
        if (col != null)
        {
            col.isTrigger = true;
        }

        intensidadActual = 0f;
        intensidadObjetivo = 0f;
        // Comprueba la condicion (sistemaParticulas != null) antes de ejecutar este bloque y evita estados no validos.
        if (sistemaParticulas != null)
        {
            sistemaParticulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // Unity llama OnDisable al desactivar el componente; aqui se desconectan eventos para evitar llamadas duplicadas.
    void OnDisable()
    {
        collidersJugadorDentro = 0;
        // Comprueba la condicion (humoAmbiente != null) antes de ejecutar este bloque y evita estados no validos.
        if (humoAmbiente != null)
        {
            humoAmbiente.RegistrarZonaJugador(this, false);
        }
    }

    // Metodo ActivarZona: agrupa las instrucciones necesarias para realizar esta tarea.
    public void ActivarZona()
    {
        disipando = false;
        // Inicia por encima del umbral minimo de dano y propaga la densidad gradualmente hasta el objetivo.
        intensidadActual = Mathf.Max(intensidadActual, umbralMinimoDano + 0.05f);
        intensidadObjetivo = 1f;
        AplicarEmision(emisionNormal * intensidadActual);

        // Comprueba la condicion (sistemaParticulas != null && !sistemaParticulas.isPlaying) antes de ejecutar este bloque y evita estados no validos.
        if (sistemaParticulas != null && !sistemaParticulas.isPlaying)
        {
            sistemaParticulas.Play();
        }
    }

    // Metodo AumentarIntensidad: agrupa las instrucciones necesarias para realizar esta tarea.
    public void AumentarIntensidad()
    {
        // Comprueba la condicion (intensidadActual <= 0f) antes de ejecutar este bloque y evita estados no validos.
        if (intensidadActual <= 0f)
        {
            ActivarZona();
        }

        disipando = false;
        // Establece como objetivo la proporcion de emision grande para escalar el humo progresivamente.
        intensidadObjetivo = emisionNormal > 0f ? Mathf.Max(1f, emisionGrande / emisionNormal) : 1.8f;
    }

    // Metodo IniciarReduccionProgresiva: agrupa las instrucciones necesarias para realizar esta tarea.
    public void IniciarReduccionProgresiva()
    {
        disipando = true;
        intensidadObjetivo = 0f;
    }

    // Unity llama Update en cada frame; aqui se actualiza el comportamiento que cambia durante la partida.
    void Update()
    {
        // Si no esta disipando ni creciendo hacia el objetivo, no requiere actualizar emision.
        if (!disipando && Mathf.Approximately(intensidadActual, intensidadObjetivo))
        {
            return;
        }

        float duracion = disipando ? duracionDisipacion : duracionPropagacion;
        float tasa = duracion > 0f ? 1f / duracion : 1f;
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        intensidadActual = Mathf.MoveTowards(intensidadActual, intensidadObjetivo, tasa * Time.deltaTime);
        AplicarEmision(emisionNormal * intensidadActual);

        // Comprueba la condicion (disipando && intensidadActual <= 0.001f) antes de ejecutar este bloque y evita estados no validos.
        if (disipando && intensidadActual <= 0.001f)
        {
            intensidadActual = 0f;
            disipando = false;
            // Comprueba la condicion (sistemaParticulas != null && sistemaParticulas.isPlaying) antes de ejecutar este bloque y evita estados no validos.
            if (sistemaParticulas != null && sistemaParticulas.isPlaying)
            {
                sistemaParticulas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    // Metodo AplicarEmision: ejecuta esta parte del sistema usando los parametros recibidos (float rate).
    void AplicarEmision(float rate)
    {
        // Comprueba la condicion (sistemaParticulas == null) antes de ejecutar este bloque y evita estados no validos.
        if (sistemaParticulas == null)
        {
            return;
        }

        // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
        ParticleSystem.EmissionModule emision = sistemaParticulas.emission;
        emision.rateOverTime = rate;
    }

    // Unity llama OnTriggerEnter cuando otro Collider entra en este volumen trigger.
    void OnTriggerEnter(Collider otro)
    {
        if (otro.GetComponentInParent<SaludJugador>() == null)
        {
            return;
        }

        collidersJugadorDentro++;
        // Comprueba la condicion (collidersJugadorDentro == 1 && humoAmbiente != null) antes de ejecutar este bloque y evita estados no validos.
        if (collidersJugadorDentro == 1 && humoAmbiente != null)
        {
            humoAmbiente.RegistrarZonaJugador(this, true);
        }
    }

    // Unity llama OnTriggerExit cuando otro Collider abandona este volumen trigger.
    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponentInParent<SaludJugador>() == null)
        {
            return;
        }

        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        collidersJugadorDentro = Mathf.Max(0, collidersJugadorDentro - 1);
        // Comprueba la condicion (collidersJugadorDentro == 0 && humoAmbiente != null) antes de ejecutar este bloque y evita estados no validos.
        if (collidersJugadorDentro == 0 && humoAmbiente != null)
        {
            humoAmbiente.RegistrarZonaJugador(this, false);
        }
    }
}
