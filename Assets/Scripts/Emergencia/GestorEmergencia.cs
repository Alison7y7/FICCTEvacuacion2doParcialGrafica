using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Controla el inicio de la emergencia (activacion manual mediante pulsador o respaldo automatico),
/// el sonido de alarma y la notificacion a los sistemas de fuego, humo, luces y NPCs.
/// Permite completar la mision del pulsador incluso si la emergencia inicio automaticamente.
/// </summary>
public class GestorEmergencia : MonoBehaviour
{
    [Header("Activacion")]
    [SerializeField] float segundosAntesDeEmpezar = 20f;
    [SerializeField] bool activacionAutomatica = true;
    [SerializeField] UnityEvent alIniciarEmergencia;

    [Header("Alarma Sonora")]
    [SerializeField] AudioSource fuenteAlarma;
    [SerializeField] AudioClip clipAlarma;
    [SerializeField, Range(0f, 1f)] float volumenAlarma = 0.65f;
    [SerializeField] bool repetirAlarmaEnBucle = true;

    [Header("NPCs")]
    [SerializeField] PersonaEvacuando[] personasEvacuacion;

    bool emergenciaIniciada;
    bool activadaManualmentePorJugador;

    public bool EmergenciaIniciada => emergenciaIniciada;
    public bool ActivadaManualmentePorJugador => activadaManualmentePorJugador;

    public event Action AlIniciarEmergencia;
    public event Action AlActivarPulsadorManual;

    void Start()
    {
        if (activacionAutomatica && !emergenciaIniciada)
        {
            Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
        }
    }

    public void ActivarManualmentePorJugador()
    {
        if (!activadaManualmentePorJugador)
        {
            activadaManualmentePorJugador = true;
            Debug.Log("[Emergencia] Pulsador de alarma activado manualmente por el jugador.");
            AlActivarPulsadorManual?.Invoke();
        }

        // Si la emergencia ya inicio automaticamente, no reinicia ni duplica eventos.
        if (!emergenciaIniciada)
        {
            IniciarEmergencia();
        }
    }

    public void IniciarEmergencia()
    {
        if (emergenciaIniciada)
        {
            return;
        }

        emergenciaIniciada = true;
        CancelInvoke(nameof(IniciarEmergencia));

        Debug.Log("!Empezo la emergencia!");
        ReproducirAlarma();

        alIniciarEmergencia?.Invoke();
        NotificarPersonas();
        AlIniciarEmergencia?.Invoke();
    }

    void ReproducirAlarma()
    {
        if (fuenteAlarma == null)
        {
            fuenteAlarma = GetComponent<AudioSource>();
        }

        if (fuenteAlarma == null || clipAlarma == null)
        {
            return;
        }

        fuenteAlarma.clip = clipAlarma;
        fuenteAlarma.volume = volumenAlarma;
        fuenteAlarma.loop = repetirAlarmaEnBucle;
        fuenteAlarma.spatialBlend = 0f; // Audible en todo el edificio de 4 pisos
        fuenteAlarma.Play();
    }

    void NotificarPersonas()
    {
        if (personasEvacuacion != null && personasEvacuacion.Length > 0)
        {
            for (int i = 0; i < personasEvacuacion.Length; i++)
            {
                if (personasEvacuacion[i] != null)
                {
                    personasEvacuacion[i].NotificarEmergencia();
                }
            }
            return;
        }

        PersonaEvacuando[] encontradas = FindObjectsByType<PersonaEvacuando>();
        for (int i = 0; i < encontradas.Length; i++)
        {
            encontradas[i].NotificarEmergencia();
        }
    }
}
