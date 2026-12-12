using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sistema centralizado de misiones y progreso de evacuacion.
/// Registra de forma separada los rescates y los NPCs que evacuan por su cuenta,
/// y expone propiedades para HUD y futura pantalla de resultados.
/// </summary>
public class GestorMisiones : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] GestorEmergencia gestorEmergencia;
    [SerializeField] Transform jugador;
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] BloqueoRuta bloqueoRutaPrincipal;

    [Header("Configuracion de Misiones")]
    [SerializeField] int totalPersonasARescatar = 3;
    [SerializeField] float radioPuntoEncuentro = 5.5f;

    readonly HashSet<PersonaEvacuando> rescatadosRegistrados = new HashSet<PersonaEvacuando>();
    readonly HashSet<PersonaEvacuando> evacuadosPropiosRegistrados = new HashSet<PersonaEvacuando>();

    bool misionAlarmaCompletada;
    bool misionRescateCompletada;
    bool jugadorEnPuntoEncuentro;
    float siguienteChequeoPatio;

    public int PersonasRescatadas => rescatadosRegistrados.Count;
    public int TotalPersonasARescatar => totalPersonasARescatar;
    public int NpcsEvacuadosPorSuCuenta => evacuadosPropiosRegistrados.Count;
    public bool MisionRescateCompletada => misionRescateCompletada;
    public bool MisionAlarmaCompletada => misionAlarmaCompletada;
    public int TotalMisiones => 2;
    public int MisionesCompletadas => (misionRescateCompletada ? 1 : 0) + (misionAlarmaCompletada ? 1 : 0);
    public bool TodasMisionesCompletadas => MisionesCompletadas == TotalMisiones;
    public bool JugadorEnPuntoEncuentro => jugadorEnPuntoEncuentro;
    public bool RutaPrincipalBloqueada => bloqueoRutaPrincipal != null && bloqueoRutaPrincipal.RutaBloqueada;

    public event Action AlCambiarProgreso;
    public event Action<string> AlCompletarMision;

    void OnEnable()
    {
        PersonaEvacuando.AlRescatarPersona += RegistrarPersonaRescatada;
        PersonaEvacuando.AlEvacuarPersona += RegistrarNpcEvacuado;

        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlActivarPulsadorManual += RegistrarAlarmaManual;
            if (gestorEmergencia.ActivadaManualmentePorJugador)
            {
                misionAlarmaCompletada = true;
            }
        }

        if (bloqueoRutaPrincipal != null)
        {
            bloqueoRutaPrincipal.AlBloquearRuta += OnRutaBloqueada;
        }
    }

    void OnDisable()
    {
        PersonaEvacuando.AlRescatarPersona -= RegistrarPersonaRescatada;
        PersonaEvacuando.AlEvacuarPersona -= RegistrarNpcEvacuado;

        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlActivarPulsadorManual -= RegistrarAlarmaManual;
        }

        if (bloqueoRutaPrincipal != null)
        {
            bloqueoRutaPrincipal.AlBloquearRuta -= OnRutaBloqueada;
        }
    }

    void Update()
    {
        if (Time.time < siguienteChequeoPatio)
        {
            return;
        }
        siguienteChequeoPatio = Time.time + 0.25f;

        if (jugador == null || puntoEncuentro == null)
        {
            return;
        }

        bool dentroAhora = EstaEnZonaPatio(jugador.position);
        if (dentroAhora != jugadorEnPuntoEncuentro)
        {
            jugadorEnPuntoEncuentro = dentroAhora;
            AlCambiarProgreso?.Invoke();
        }
    }

    bool EstaEnZonaPatio(Vector3 pos)
    {
        if (Mathf.Abs(pos.y - puntoEncuentro.position.y) > 2.0f)
        {
            return false;
        }

        Vector2 delta = new Vector2(pos.x - puntoEncuentro.position.x, pos.z - puntoEncuentro.position.z);
        return delta.sqrMagnitude <= radioPuntoEncuentro * radioPuntoEncuentro;
    }

    void RegistrarAlarmaManual()
    {
        if (misionAlarmaCompletada)
        {
            return;
        }

        misionAlarmaCompletada = true;
        AlCompletarMision?.Invoke("Mision completada: Pulsador de alarma activado");
        AlCambiarProgreso?.Invoke();
    }

    void RegistrarPersonaRescatada(PersonaEvacuando persona)
    {
        if (persona == null || !persona.EsRescatable)
        {
            return;
        }

        if (!rescatadosRegistrados.Add(persona))
        {
            return;
        }

        if (!misionRescateCompletada && rescatadosRegistrados.Count >= totalPersonasARescatar)
        {
            misionRescateCompletada = true;
            AlCompletarMision?.Invoke($"Mision completada: {totalPersonasARescatar}/{totalPersonasARescatar} personas rescatadas");
        }
        else
        {
            AlCompletarMision?.Invoke($"Persona rescatada ({rescatadosRegistrados.Count}/{totalPersonasARescatar})");
        }

        AlCambiarProgreso?.Invoke();
    }

    void RegistrarNpcEvacuado(PersonaEvacuando persona)
    {
        if (persona == null || persona.EsRescatable)
        {
            return;
        }

        if (evacuadosPropiosRegistrados.Add(persona))
        {
            AlCambiarProgreso?.Invoke();
        }
    }

    void OnRutaBloqueada(BloqueoRuta bloqueo)
    {
        AlCambiarProgreso?.Invoke();
    }
}
