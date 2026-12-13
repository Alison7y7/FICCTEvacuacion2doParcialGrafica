// Registra las cinco misiones, once personas ayudadas y puntuacion maxima de 2700.
// Los HashSet impiden contar dos veces al mismo NPC; los eventos avisan al HUD cuando cambia el progreso.
// Los puntos se agregan solo al llegar: decano 500, docente 300, auxiliar 200 y desorientado 100.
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
    // Variable visible en el Inspector que guarda gestor emergencia para configurar el sistema.
    [SerializeField] GestorEmergencia gestorEmergencia;
    // Variable visible en el Inspector que guarda jugador para configurar el sistema.
    [SerializeField] Transform jugador;
    // Variable visible en el Inspector que guarda punto encuentro para configurar el sistema.
    [SerializeField] Transform puntoEncuentro;
    // Variable visible en el Inspector que guarda bloqueo ruta principal para configurar el sistema.
    [SerializeField] BloqueoRuta bloqueoRutaPrincipal;

    [Header("Configuracion de Misiones")]
    // Variable visible en el Inspector que guarda total personas arescatar para configurar el sistema.
    [SerializeField] int totalPersonasARescatar = 11;
    // Variable visible en el Inspector que guarda radio punto encuentro para configurar el sistema.
    [SerializeField] float radioPuntoEncuentro = 5.5f;

    // DEFENSA: Los HashSet separan estrictamente los 3 grupos y evitan duplicados:
    // 1) rescatadosRegistrados -> 9 personas rescatables (1 Decano=500, 4 Docentes=300 c/u, 4 Auxiliares=200 c/u).
    // 2) desorientadosEvacuadosRegistrados -> 2 estudiantes desorientados (100 c/u). Juntos suman las 11 ayudas / 2700 pts.
    // 3) evacuadosPropiosRegistrados -> 16 estudiantes que evacuan solos (informativo, no altera misiones ni puntaje).
    // Por eso, agregar +1 estudiante autonomo (17 en vez de 16) no rompe el 11/11 ni los 2700 puntos.
    readonly HashSet<PersonaEvacuando> rescatadosRegistrados = new HashSet<PersonaEvacuando>();
    readonly HashSet<PersonaEvacuando> evacuadosPropiosRegistrados = new HashSet<PersonaEvacuando>();
    readonly HashSet<PersonaEvacuando> desorientadosEvacuadosRegistrados = new HashSet<PersonaEvacuando>();

    bool misionAlarmaCompletada;
    bool misionRescateCompletada;
    bool jugadorEnPuntoEncuentro;
    float siguienteChequeoPatio;

    public int PersonasRescatadas => rescatadosRegistrados.Count;
    public int PuntajeTotalRescates
    {
        get
        {
            int total = 0;
            // Recorre uno por uno los elementos de (PersonaEvacuando persona in rescatadosRegistrados).
            foreach (PersonaEvacuando persona in rescatadosRegistrados)
            {
                // Comprueba (persona != null) para ejecutar el bloque solo cuando el estado sea valido.
                if (persona != null) total += persona.PuntajeRescate;
            }
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return total;
        }
    }
    public int DesorientadosEvacuados => desorientadosEvacuadosRegistrados.Count;
    public int PuntajeDesorientados => DesorientadosEvacuados * 100;
    public int PuntajeTotalObtenido => PuntajeTotalRescates + PuntajeDesorientados;
    public int TotalPersonasARescatar => totalPersonasARescatar;
    public int DecanosRescatados => ContarRescatados(TipoPersonaImportante.Decano);
    public int DocentesRescatados => ContarRescatados(TipoPersonaImportante.Docente);
    public int AuxiliaresRescatados => ContarRescatados(TipoPersonaImportante.Auxiliar);
    public int PersonasAyudadas => PersonasRescatadas + DesorientadosEvacuados;
    public int NpcsEvacuadosPorSuCuenta => evacuadosPropiosRegistrados.Count;
    public bool MisionRescateCompletada => misionRescateCompletada;
    public bool MisionAlarmaCompletada => misionAlarmaCompletada;
    public bool MisionDecanoCompletada => DecanosRescatados >= 1;
    public bool MisionDocentesCompletada => DocentesRescatados >= 4;
    public bool MisionAuxiliaresCompletada => AuxiliaresRescatados >= 4;
    public bool MisionDesorientadosCompletada => DesorientadosEvacuados >= 2;
    public int TotalMisiones => 5;
    public int MisionesCompletadas =>
        (misionAlarmaCompletada ? 1 : 0) +
        (MisionDecanoCompletada ? 1 : 0) +
        (MisionDocentesCompletada ? 1 : 0) +
        (MisionAuxiliaresCompletada ? 1 : 0) +
        (MisionDesorientadosCompletada ? 1 : 0);
    public bool TodasMisionesCompletadas => MisionesCompletadas == TotalMisiones;
    public bool JugadorEnPuntoEncuentro => jugadorEnPuntoEncuentro;
    public bool RutaPrincipalBloqueada => bloqueoRutaPrincipal != null && bloqueoRutaPrincipal.RutaBloqueada;

    // Metodo FueRescatado: realiza esta tarea usando los parametros (TipoPersonaImportante tipo).
    public bool FueRescatado(TipoPersonaImportante tipo)
    {
        foreach (PersonaEvacuando persona in rescatadosRegistrados)
        {
            // Comprueba (persona != null && persona.TipoImportante == tipo) para ejecutar el bloque solo cuando el estado sea valido.
            if (persona != null && persona.TipoImportante == tipo) return true;
        }
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return false;
    }

    // Metodo ContarRescatados: realiza esta tarea usando los parametros (TipoPersonaImportante tipo).
    int ContarRescatados(TipoPersonaImportante tipo)
    {
        int total = 0;
        foreach (PersonaEvacuando persona in rescatadosRegistrados)
        {
            // Comprueba (persona != null && persona.TipoImportante == tipo) para ejecutar el bloque solo cuando el estado sea valido.
            if (persona != null && persona.TipoImportante == tipo) total++;
        }
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return total;
    }

    public event Action AlCambiarProgreso;
    public event Action<string> AlCompletarMision;

    // Unity ejecuta OnEnable al activar el componente; aqui se conectan los eventos.
    void OnEnable()
    {
        PersonaEvacuando.AlRescatarPersona += RegistrarPersonaRescatada;
        PersonaEvacuando.AlEvacuarPersona += RegistrarNpcEvacuado;

        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlActivarPulsadorManual += RegistrarAlarmaManual;
            // Comprueba (gestorEmergencia.ActivadaManualmentePorJugador) para ejecutar el bloque solo cuando el estado sea valido.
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

    // Unity ejecuta OnDisable al desactivar el componente; aqui se desconectan los eventos.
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

    // Unity ejecuta Update en cada frame para actualizar el comportamiento durante la partida.
    void Update()
    {
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        if (Time.time < siguienteChequeoPatio)
        {
            return;
        }
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        siguienteChequeoPatio = Time.time + 0.25f;

        // Comprueba (jugador == null || puntoEncuentro == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (jugador == null || puntoEncuentro == null)
        {
            return;
        }

        bool dentroAhora = EstaEnZonaPatio(jugador.position);
        // Comprueba (dentroAhora != jugadorEnPuntoEncuentro) para ejecutar el bloque solo cuando el estado sea valido.
        if (dentroAhora != jugadorEnPuntoEncuentro)
        {
            jugadorEnPuntoEncuentro = dentroAhora;
            AlCambiarProgreso?.Invoke();
        }
    }

    // Metodo EstaEnZonaPatio: realiza esta tarea usando los parametros (Vector3 pos).
    bool EstaEnZonaPatio(Vector3 pos)
    {
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        if (Mathf.Abs(pos.y - puntoEncuentro.position.y) > 2.0f)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return false;
        }

        Vector2 delta = new Vector2(pos.x - puntoEncuentro.position.x, pos.z - puntoEncuentro.position.z);
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return delta.sqrMagnitude <= radioPuntoEncuentro * radioPuntoEncuentro;
    }

    // Metodo RegistrarAlarmaManual: agrupa las instrucciones necesarias para esta tarea.
    void RegistrarAlarmaManual()
    {
        // Comprueba (misionAlarmaCompletada) para ejecutar el bloque solo cuando el estado sea valido.
        if (misionAlarmaCompletada)
        {
            return;
        }

        misionAlarmaCompletada = true;
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        AlCompletarMision?.Invoke("Mision completada: Pulsador de alarma activado");
        AlCambiarProgreso?.Invoke();
    }

    // Metodo RegistrarPersonaRescatada: realiza esta tarea usando los parametros (PersonaEvacuando persona).
    void RegistrarPersonaRescatada(PersonaEvacuando persona)
    {
        // Comprueba (persona == null || !persona.EsRescatable) para ejecutar el bloque solo cuando el estado sea valido.
        if (persona == null || !persona.EsRescatable)
        {
            return;
        }

        // Comprueba (!rescatadosRegistrados.Add(persona)) para ejecutar el bloque solo cuando el estado sea valido.
        if (!rescatadosRegistrados.Add(persona))
        {
            return;
        }

        // Comprueba (!misionRescateCompletada && PersonasAyudadas >= totalPersonasARescatar) para ejecutar el bloque solo cuando el estado sea valido.
        if (!misionRescateCompletada && PersonasAyudadas >= totalPersonasARescatar)
        {
            misionRescateCompletada = true;
            // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
            AlCompletarMision?.Invoke($"Misiones de ayuda completadas: {totalPersonasARescatar}/{totalPersonasARescatar}");
        }
        // Ejecuta la alternativa cuando la condicion anterior no se cumplio.
        else
        {
            string rol = persona.TipoImportante == TipoPersonaImportante.Ninguna
                ? "Persona"
                : persona.TipoImportante.ToString();
            // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
            AlCompletarMision?.Invoke($"{rol} rescatado: +{persona.PuntajeRescate} puntos ({PersonasAyudadas}/{totalPersonasARescatar})");
        }

        AlCambiarProgreso?.Invoke();
    }

    // Metodo RegistrarNpcEvacuado: realiza esta tarea usando los parametros (PersonaEvacuando persona).
    void RegistrarNpcEvacuado(PersonaEvacuando persona)
    {
        // Comprueba (persona == null || persona.EsRescatable) para ejecutar el bloque solo cuando el estado sea valido.
        if (persona == null || persona.EsRescatable)
        {
            return;
        }

        // Comprueba (evacuadosPropiosRegistrados.Add(persona)) para ejecutar el bloque solo cuando el estado sea valido.
        if (evacuadosPropiosRegistrados.Add(persona))
        {
            // Comprueba (persona.EsDesorientadoEnEmergencia && desorientadosEvacuadosRegistrados.Add(persona)) para ejecutar el bloque solo cuando el estado sea valido.
            if (persona.EsDesorientadoEnEmergencia && desorientadosEvacuadosRegistrados.Add(persona))
            {
                // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
                AlCompletarMision?.Invoke($"Estudiante desorientado evacuado: +100 puntos ({DesorientadosEvacuados}/2)");
            }
            // Comprueba (!misionRescateCompletada && PersonasAyudadas >= totalPersonasARescatar) para ejecutar el bloque solo cuando el estado sea valido.
            if (!misionRescateCompletada && PersonasAyudadas >= totalPersonasARescatar)
            {
                misionRescateCompletada = true;
            }
            AlCambiarProgreso?.Invoke();
        }
    }

    // Metodo OnRutaBloqueada: realiza esta tarea usando los parametros (BloqueoRuta bloqueo).
    void OnRutaBloqueada(BloqueoRuta bloqueo)
    {
        AlCambiarProgreso?.Invoke();
    }
}
