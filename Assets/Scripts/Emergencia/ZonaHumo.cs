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
    [SerializeField] HumoAmbiente humoAmbiente;
    [SerializeField] ParticleSystem sistemaParticulas;

    [Header("Parametros")]
    [SerializeField] float duracionDisipacion = 6f;
    [SerializeField] float umbralMinimoDano = 0.15f;
    [SerializeField] float emisionNormal = 10f;
    [SerializeField] float emisionGrande = 18f;

    float intensidadActual;
    float intensidadObjetivo;
    bool disipando;
    int collidersJugadorDentro;

    public bool EstaActivaParaDano => intensidadActual >= umbralMinimoDano;
    public float IntensidadActual => intensidadActual;

    void Awake()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        intensidadActual = 0f;
        intensidadObjetivo = 0f;
        if (sistemaParticulas != null)
        {
            sistemaParticulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void OnDisable()
    {
        collidersJugadorDentro = 0;
        if (humoAmbiente != null)
        {
            humoAmbiente.RegistrarZonaJugador(this, false);
        }
    }

    public void ActivarZona()
    {
        disipando = false;
        intensidadActual = 1f;
        intensidadObjetivo = 1f;
        AplicarEmision(emisionNormal);

        if (sistemaParticulas != null && !sistemaParticulas.isPlaying)
        {
            sistemaParticulas.Play();
        }
    }

    public void AumentarIntensidad()
    {
        if (intensidadActual <= 0f)
        {
            ActivarZona();
            return;
        }

        disipando = false;
        intensidadActual = 1f;
        intensidadObjetivo = 1f;
        AplicarEmision(emisionGrande);
    }

    public void IniciarReduccionProgresiva()
    {
        disipando = true;
        intensidadObjetivo = 0f;
    }

    void Update()
    {
        if (!disipando)
        {
            return;
        }

        float tasa = duracionDisipacion > 0f ? 1f / duracionDisipacion : 1f;
        intensidadActual = Mathf.MoveTowards(intensidadActual, intensidadObjetivo, tasa * Time.deltaTime);
        AplicarEmision(emisionNormal * intensidadActual);

        if (intensidadActual <= 0.001f)
        {
            intensidadActual = 0f;
            disipando = false;
            if (sistemaParticulas != null && sistemaParticulas.isPlaying)
            {
                sistemaParticulas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    void AplicarEmision(float rate)
    {
        if (sistemaParticulas == null)
        {
            return;
        }

        ParticleSystem.EmissionModule emision = sistemaParticulas.emission;
        emision.rateOverTime = rate;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (otro.GetComponentInParent<SaludJugador>() == null)
        {
            return;
        }

        collidersJugadorDentro++;
        if (collidersJugadorDentro == 1 && humoAmbiente != null)
        {
            humoAmbiente.RegistrarZonaJugador(this, true);
        }
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponentInParent<SaludJugador>() == null)
        {
            return;
        }

        collidersJugadorDentro = Mathf.Max(0, collidersJugadorDentro - 1);
        if (collidersJugadorDentro == 0 && humoAmbiente != null)
        {
            humoAmbiente.RegistrarZonaJugador(this, false);
        }
    }
}
