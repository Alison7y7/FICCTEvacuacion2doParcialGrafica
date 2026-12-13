// DEFENSA: Coordina el inicio unico de la emergencia y notifica a todos los sistemas suscritos.
// Sus eventos activan NPC, fuego, humo, luces, senales y misiones sin acoplar directamente los scripts.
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
    // Variable visible en el Inspector que guarda segundos antes de empezar para configurar el sistema.
    [SerializeField] float segundosAntesDeEmpezar = 20f;
    // Variable visible en el Inspector que guarda activacion automatica para configurar el sistema.
    [SerializeField] bool activacionAutomatica = true;
    // Variable visible en el Inspector que guarda al iniciar emergencia para configurar el sistema.
    [SerializeField] UnityEvent alIniciarEmergencia;

    [Header("Alarma Sonora")]
    // Variable visible en el Inspector que guarda fuente alarma para configurar el sistema.
    [SerializeField] AudioSource fuenteAlarma;
    // Variable visible en el Inspector que guarda clip alarma para configurar el sistema.
    [SerializeField] AudioClip clipAlarma;
    // Metodo Range: realiza esta tarea usando los parametros (0f, 1f).
    [SerializeField, Range(0f, 1f)] float volumenAlarma = 0.65f;
    // Variable visible en el Inspector que guarda repetir alarma en bucle para configurar el sistema.
    [SerializeField] bool repetirAlarmaEnBucle = true;

    [Header("NPCs")]
    // Variable visible en el Inspector que guarda personas evacuacion para configurar el sistema.
    [SerializeField] PersonaEvacuando[] personasEvacuacion;

    bool emergenciaIniciada;
    bool activadaManualmentePorJugador;

    public bool EmergenciaIniciada => emergenciaIniciada;
    public bool ActivadaManualmentePorJugador => activadaManualmentePorJugador;

    public event Action AlIniciarEmergencia;
    public event Action AlActivarPulsadorManual;

    // Unity ejecuta Start una sola vez antes del primer frame para fijar el estado inicial.
    void Start()
    {
        // Comprueba (activacionAutomatica && !emergenciaIniciada) para ejecutar el bloque solo cuando el estado sea valido.
        if (activacionAutomatica && !emergenciaIniciada)
        {
            // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
            Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
        }
    }

    // Metodo ActivarManualmentePorJugador: agrupa las instrucciones necesarias para esta tarea.
    public void ActivarManualmentePorJugador()
    {
        // Comprueba (!activadaManualmentePorJugador) para ejecutar el bloque solo cuando el estado sea valido.
        if (!activadaManualmentePorJugador)
        {
            activadaManualmentePorJugador = true;
            Debug.Log("[Emergencia] Pulsador de alarma activado manualmente por el jugador.");
            // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
            AlActivarPulsadorManual?.Invoke();
        }

        // Si la emergencia ya inicio automaticamente, no reinicia ni duplica eventos.
        if (!emergenciaIniciada)
        {
            IniciarEmergencia();
        }
    }

    // Metodo IniciarEmergencia: agrupa las instrucciones necesarias para esta tarea.
    public void IniciarEmergencia()
    {
        // Comprueba (emergenciaIniciada) para ejecutar el bloque solo cuando el estado sea valido.
        if (emergenciaIniciada)
        {
            return;
        }

        emergenciaIniciada = true;
        CancelInvoke(nameof(IniciarEmergencia));

        Debug.Log("!Empezo la emergencia!");
        ReproducirAlarma();

        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        alIniciarEmergencia?.Invoke();
        NotificarPersonas();
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        AlIniciarEmergencia?.Invoke();
    }

    // Metodo ReproducirAlarma: agrupa las instrucciones necesarias para esta tarea.
    void ReproducirAlarma()
    {
        // Comprueba (fuenteAlarma == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (fuenteAlarma == null)
        {
            // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
            fuenteAlarma = GetComponent<AudioSource>();
        }

        // Comprueba (fuenteAlarma == null || clipAlarma == null) para ejecutar el bloque solo cuando el estado sea valido.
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

    // Metodo NotificarPersonas: agrupa las instrucciones necesarias para esta tarea.
    void NotificarPersonas()
    {
        // Comprueba (personasEvacuacion != null && personasEvacuacion.Length > 0) para ejecutar el bloque solo cuando el estado sea valido.
        if (personasEvacuacion != null && personasEvacuacion.Length > 0)
        {
            // Repite el bloque controlando el indice (int i = 0; i < personasEvacuacion.Length; i++).
            for (int i = 0; i < personasEvacuacion.Length; i++)
            {
                // Comprueba (personasEvacuacion[i] != null) para ejecutar el bloque solo cuando el estado sea valido.
                if (personasEvacuacion[i] != null)
                {
                    personasEvacuacion[i].NotificarEmergencia();
                }
            }
            return;
        }

        PersonaEvacuando[] encontradas = FindObjectsByType<PersonaEvacuando>();
        // Repite el bloque controlando el indice (int i = 0; i < encontradas.Length; i++).
        for (int i = 0; i < encontradas.Length; i++)
        {
            encontradas[i].NotificarEmergencia();
        }
    }
}
