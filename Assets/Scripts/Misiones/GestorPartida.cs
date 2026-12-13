// Controla los estados Preparacion, Emergencia, Victoria y Derrota del simulacro.
// Cuenta el tiempo, comprueba vida, misiones y llegada al patio, y completa la pantalla de resultados.
// ReiniciarPartida vuelve a cargar la escena para restablecer todos los sistemas.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum EstadoPartida
{
    Preparacion,
    Emergencia,
    Victoria,
    Derrota
}

/// <summary>
/// Centraliza el ciclo completo de la partida (Preparacion, Emergencia, Victoria y Derrota),
/// cronometro de evacuacion, pantalla final de resultados y reinicio limpio de la escena.
/// </summary>
public class GestorPartida : MonoBehaviour
{
    [Header("Sistemas")]
    // Variable visible en el Inspector que guarda gestor emergencia para configurar el sistema.
    [SerializeField] GestorEmergencia gestorEmergencia;
    // Variable visible en el Inspector que guarda salud jugador para configurar el sistema.
    [SerializeField] SaludJugador saludJugador;
    // Variable visible en el Inspector que guarda gestor misiones para configurar el sistema.
    [SerializeField] GestorMisiones gestorMisiones;
    // Variable visible en el Inspector que guarda propagador fuego para configurar el sistema.
    [SerializeField] PropagadorFuego propagadorFuego;
    // Variable visible en el Inspector que guarda humo ambiente para configurar el sistema.
    [SerializeField] HumoAmbiente humoAmbiente;
    // Variable visible en el Inspector que guarda controlador para configurar el sistema.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Variable visible en el Inspector que guarda sistema interaccion para configurar el sistema.
    [SerializeField] SistemaInteraccion sistemaInteraccion;
    // Variable visible en el Inspector que guarda sistema extintor para configurar el sistema.
    [SerializeField] SistemaExtintor sistemaExtintor;
    // Variable visible en el Inspector que guarda fuente alarma para configurar el sistema.
    [SerializeField] AudioSource fuenteAlarma;

    [Header("Pantalla de Resultados")]
    // Variable visible en el Inspector que guarda panel resultados para configurar el sistema.
    [SerializeField] GameObject panelResultados;
    // Variable visible en el Inspector que guarda fondo tarjeta resultados para configurar el sistema.
    [SerializeField] Image fondoTarjetaResultados;
    // Variable visible en el Inspector que guarda texto titulo resultado para configurar el sistema.
    [SerializeField] TMP_Text textoTituloResultado;
    // Variable visible en el Inspector que guarda texto tiempo resultado para configurar el sistema.
    [SerializeField] TMP_Text textoTiempoResultado;
    // Variable visible en el Inspector que guarda texto rescatados resultado para configurar el sistema.
    [SerializeField] TMP_Text textoRescatadosResultado;
    // Variable visible en el Inspector que guarda texto misiones resultado para configurar el sistema.
    [SerializeField] TMP_Text textoMisionesResultado;
    // Variable visible en el Inspector que guarda texto detalle misiones resultado para configurar el sistema.
    [SerializeField] TMP_Text textoDetalleMisionesResultado;
    // Variable visible en el Inspector que guarda texto puntaje resultado para configurar el sistema.
    [SerializeField] TMP_Text textoPuntajeResultado;
    // Variable visible en el Inspector que guarda texto desglose puntaje resultado para configurar el sistema.
    [SerializeField] TMP_Text textoDesglosePuntajeResultado;
    // Variable visible en el Inspector que guarda texto adicional resultado para configurar el sistema.
    [SerializeField] TMP_Text textoAdicionalResultado;
    // Variable visible en el Inspector que guarda texto motivo derrota para configurar el sistema.
    [SerializeField] TMP_Text textoMotivoDerrota;
    // Variable visible en el Inspector que guarda boton reiniciar para configurar el sistema.
    [SerializeField] Button botonReiniciar;

    EstadoPartida estadoActual = EstadoPartida.Preparacion;
    float tiempoEvacuacion;
    bool partidaFinalizada;

    public EstadoPartida EstadoActual => estadoActual;
    public float TiempoEvacuacion => tiempoEvacuacion;
    public bool PartidaFinalizada => partidaFinalizada;

    public event Action<EstadoPartida> AlCambiarEstadoPartida;

    // Unity ejecuta OnEnable al activar el componente; aqui se conectan los eventos.
    void OnEnable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia += AlIniciarEmergencia;
            // Comprueba (gestorEmergencia.EmergenciaIniciada && estadoActual == EstadoPartida.Preparacion) para ejecutar el bloque solo cuando el estado sea valido.
            if (gestorEmergencia.EmergenciaIniciada && estadoActual == EstadoPartida.Preparacion)
            {
                AlIniciarEmergencia();
            }
        }

        if (saludJugador != null)
        {
            saludJugador.AlDerrotar += AlDerrotarJugador;
        }

        if (botonReiniciar != null)
        {
            botonReiniciar.onClick.RemoveListener(ReiniciarPartida);
            botonReiniciar.onClick.AddListener(ReiniciarPartida);
        }
    }

    // Unity ejecuta OnDisable al desactivar el componente; aqui se desconectan los eventos.
    void OnDisable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia -= AlIniciarEmergencia;
        }

        if (saludJugador != null)
        {
            saludJugador.AlDerrotar -= AlDerrotarJugador;
        }

        if (botonReiniciar != null)
        {
            botonReiniciar.onClick.RemoveListener(ReiniciarPartida);
        }
    }

    // Unity ejecuta Start una sola vez antes del primer frame para fijar el estado inicial.
    void Start()
    {
        Time.timeScale = 1f;
        // Comprueba (panelResultados != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (panelResultados != null)
        {
            panelResultados.SetActive(false);
        }
        AlCambiarEstadoPartida?.Invoke(estadoActual);
    }

    // Unity ejecuta Update en cada frame para actualizar el comportamiento durante la partida.
    void Update()
    {
        if (partidaFinalizada)
        {
            // Comprueba (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) para ejecutar el bloque solo cuando el estado sea valido.
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                ReiniciarPartida();
            }
            return;
        }

        // Comprueba (estadoActual == EstadoPartida.Emergencia) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoPartida.Emergencia)
        {
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            tiempoEvacuacion += Time.deltaTime;
            ComprobarVictoria();
        }
    }

    // Metodo AlIniciarEmergencia: agrupa las instrucciones necesarias para esta tarea.
    void AlIniciarEmergencia()
    {
        // Comprueba (partidaFinalizada || estadoActual != EstadoPartida.Preparacion) para ejecutar el bloque solo cuando el estado sea valido.
        if (partidaFinalizada || estadoActual != EstadoPartida.Preparacion)
        {
            return;
        }

        estadoActual = EstadoPartida.Emergencia;
        tiempoEvacuacion = 0f;
        AlCambiarEstadoPartida?.Invoke(estadoActual);
    }

    // Metodo AlDerrotarJugador: agrupa las instrucciones necesarias para esta tarea.
    void AlDerrotarJugador()
    {
        FinalizarPartida(victoria: false, motivoDerrota: "Perdiste toda tu vida por fuego o inhalacion de humo.");
    }

    // Metodo ComprobarVictoria: agrupa las instrucciones necesarias para esta tarea.
    void ComprobarVictoria()
    {
        // Comprueba (gestorEmergencia == null || !gestorEmergencia.EmergenciaIniciada) para ejecutar el bloque solo cuando el estado sea valido.
        if (gestorEmergencia == null || !gestorEmergencia.EmergenciaIniciada)
        {
            return;
        }

        // Comprueba (saludJugador != null && saludJugador.EstaDerrotado) para ejecutar el bloque solo cuando el estado sea valido.
        if (saludJugador != null && saludJugador.EstaDerrotado)
        {
            return;
        }

        // Comprueba (gestorMisiones == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (gestorMisiones == null)
        {
            return;
        }

        // Victoria: jugador vivo en el punto de encuentro y las cinco misiones completas.
        if (gestorMisiones.JugadorEnPuntoEncuentro &&
            gestorMisiones.TodasMisionesCompletadas)
        {
            FinalizarPartida(victoria: true, motivoDerrota: string.Empty);
        }
    }

    // Metodo ObtenerMensajePendientesEnPatio: agrupa las instrucciones necesarias para esta tarea.
    public string ObtenerMensajePendientesEnPatio()
    {
        // Comprueba (partidaFinalizada || gestorMisiones == null || !gestorMisiones.JugadorEnPuntoEncuentro) para ejecutar el bloque solo cuando el estado sea valido.
        if (partidaFinalizada || gestorMisiones == null || !gestorMisiones.JugadorEnPuntoEncuentro)
        {
            return string.Empty;
        }

        List<string> pendientes = new List<string>();
        // Comprueba (!gestorMisiones.MisionRescateCompletada) para ejecutar el bloque solo cuando el estado sea valido.
        if (!gestorMisiones.MisionRescateCompletada)
        {
            pendientes.Add($"Rescatar personas ({gestorMisiones.PersonasRescatadas}/{gestorMisiones.TotalPersonasARescatar})");
        }
        // Comprueba (!gestorMisiones.MisionAlarmaCompletada) para ejecutar el bloque solo cuando el estado sea valido.
        if (!gestorMisiones.MisionAlarmaCompletada)
        {
            pendientes.Add("Activar el pulsador de alarma [E]");
        }

        // Comprueba (pendientes.Count == 0) para ejecutar el bloque solo cuando el estado sea valido.
        if (pendientes.Count == 0)
        {
            return string.Empty;
        }

        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return "En punto de encuentro, pero aun falta: " + string.Join(" | ", pendientes);
    }

    // Metodo FinalizarPartida: realiza esta tarea usando los parametros (bool victoria, string motivoDerrota).
    void FinalizarPartida(bool victoria, string motivoDerrota)
    {
        if (partidaFinalizada)
        {
            return;
        }

        partidaFinalizada = true;
        estadoActual = victoria ? EstadoPartida.Victoria : EstadoPartida.Derrota;

        DetenerSistemasPeligroYControles();
        MostrarPantallaResultados(victoria, motivoDerrota);
        AlCambiarEstadoPartida?.Invoke(estadoActual);
    }

    // Metodo DetenerSistemasPeligroYControles: agrupa las instrucciones necesarias para esta tarea.
    void DetenerSistemasPeligroYControles()
    {
        // Comprueba (propagadorFuego != null) propagadorFuego.DetenerPropagacion() para ejecutar el bloque solo cuando el estado sea valido.
        if (propagadorFuego != null) propagadorFuego.DetenerPropagacion();
        // Comprueba (humoAmbiente != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (humoAmbiente != null) humoAmbiente.enabled = false;
        // Comprueba (saludJugador != null) saludJugador.DetenerDanoPorFinPartida() para ejecutar el bloque solo cuando el estado sea valido.
        if (saludJugador != null) saludJugador.DetenerDanoPorFinPartida();

        // Comprueba (controlador != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (controlador != null) controlador.enabled = false;
        // Comprueba (sistemaInteraccion != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (sistemaInteraccion != null) sistemaInteraccion.enabled = false;
        // Comprueba (sistemaExtintor != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (sistemaExtintor != null) sistemaExtintor.enabled = false;

        // Comprueba (fuenteAlarma != null && fuenteAlarma.isPlaying) para ejecutar el bloque solo cuando el estado sea valido.
        if (fuenteAlarma != null && fuenteAlarma.isPlaying)
        {
            fuenteAlarma.Stop();
        }

        // Silenciar audios de focos de fuego activos al mostrar la pantalla final
        Fuego[] fuegos = FindObjectsByType<Fuego>();
        // Repite el bloque controlando el indice (int i = 0; i < fuegos.Length; i++).
        for (int i = 0; i < fuegos.Length; i++)
        {
            // Comprueba (fuegos[i] == null) para ejecutar el bloque solo cuando el estado sea valido.
            if (fuegos[i] == null) continue;
            // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
            AudioSource aud = fuegos[i].GetComponent<AudioSource>();
            // Comprueba (aud != null && aud.isPlaying) aud.Stop() para ejecutar el bloque solo cuando el estado sea valido.
            if (aud != null && aud.isPlaying) aud.Stop();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Metodo MostrarPantallaResultados: realiza esta tarea usando los parametros (bool victoria, string motivoDerrota).
    void MostrarPantallaResultados(bool victoria, string motivoDerrota)
    {
        // Comprueba (panelResultados == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (panelResultados == null)
        {
            return;
        }

        panelResultados.SetActive(true);

        Color colorTema = victoria ? new Color(0.12f, 0.48f, 0.22f, 0.94f) : new Color(0.54f, 0.12f, 0.12f, 0.94f);
        // Comprueba (fondoTarjetaResultados != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (fondoTarjetaResultados != null)
        {
            fondoTarjetaResultados.color = colorTema;
        }

        // Comprueba (textoTituloResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoTituloResultado != null)
        {
            textoTituloResultado.text = victoria ? "SIMULACRO EXITOSO" : "SIMULACRO FALLIDO";
        }

        // Comprueba (textoTiempoResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoTiempoResultado != null)
        {
            textoTiempoResultado.text = "Tiempo de evacuacion: " + FormatearTiempo(tiempoEvacuacion);
        }

        int rescatados = gestorMisiones != null ? gestorMisiones.PersonasRescatadas : 0;
        int totalRescatables = gestorMisiones != null ? gestorMisiones.TotalPersonasARescatar : 11;
        int misionesCumplidas = gestorMisiones != null ? gestorMisiones.MisionesCompletadas : 0;
        int totalMisiones = gestorMisiones != null ? gestorMisiones.TotalMisiones : 5;
        bool mAlarma = gestorMisiones != null && gestorMisiones.MisionAlarmaCompletada;
        bool mRescate = gestorMisiones != null && gestorMisiones.MisionRescateCompletada;
        int evacuados = gestorMisiones != null ? gestorMisiones.NpcsEvacuadosPorSuCuenta : 0;
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        int vidaRestante = saludJugador != null ? Mathf.CeilToInt(saludJugador.VidaActual) : 0;
        int puntaje = gestorMisiones != null ? gestorMisiones.PuntajeTotalObtenido : 0;

        // Comprueba (textoRescatadosResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoRescatadosResultado != null)
        {
            textoRescatadosResultado.text = $"Personas ayudadas: {(gestorMisiones != null ? gestorMisiones.PersonasAyudadas : 0)}/{totalRescatables}";
        }

        // Comprueba (textoMisionesResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoMisionesResultado != null)
        {
            textoMisionesResultado.text = $"Misiones cumplidas: {misionesCumplidas}/{totalMisiones}";
        }

        // Comprueba (textoDetalleMisionesResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoDetalleMisionesResultado != null)
        {
            textoDetalleMisionesResultado.text =
                $"Alarma: {(mAlarma ? "COMPLETADA" : "PENDIENTE")}  |  Decano: {gestorMisiones.DecanosRescatados}/1\n" +
                $"Docentes: {gestorMisiones.DocentesRescatados}/4  |  Auxiliares: {gestorMisiones.AuxiliaresRescatados}/4  |  Desorientados: {gestorMisiones.DesorientadosEvacuados}/2";
        }

        // Comprueba (textoPuntajeResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoPuntajeResultado != null)
        {
            textoPuntajeResultado.text = $"Puntaje final: {puntaje}/2700";
        }

        // Comprueba (textoDesglosePuntajeResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoDesglosePuntajeResultado != null)
        {
            bool decano = gestorMisiones != null && gestorMisiones.FueRescatado(TipoPersonaImportante.Decano);
            int puntosDesorientados = gestorMisiones != null ? gestorMisiones.PuntajeDesorientados : 0;
            textoDesglosePuntajeResultado.text =
                $"Decano rescatado: {(decano ? "+500" : "+0")}\n" +
                $"Docentes rescatados: +{gestorMisiones.DocentesRescatados * 300}\n" +
                $"Auxiliares rescatados: +{gestorMisiones.AuxiliaresRescatados * 200}\n" +
                $"Estudiantes desorientados: +{puntosDesorientados}";
        }

        // Comprueba (textoAdicionalResultado != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoAdicionalResultado != null)
        {
            textoAdicionalResultado.text = $"NPC evacuados autonomamente: {evacuados}  |  Vida restante: {vidaRestante}%";
        }

        // Comprueba (textoMotivoDerrota != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoMotivoDerrota != null)
        {
            textoMotivoDerrota.gameObject.SetActive(!victoria && !string.IsNullOrEmpty(motivoDerrota));
            textoMotivoDerrota.text = motivoDerrota;
        }
    }

    // Metodo ReiniciarPartida: agrupa las instrucciones necesarias para esta tarea.
    public void ReiniciarPartida()
    {
        Time.timeScale = 1f;
        PersonaEvacuando.LimpiarEventosEstaticos();
        Scene escenaActual = SceneManager.GetActiveScene();
        SceneManager.LoadScene(escenaActual.buildIndex);
    }

    // Metodo FormatearTiempo: realiza esta tarea usando los parametros (float segundos).
    public static string FormatearTiempo(float segundos)
    {
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        int total = Mathf.Max(0, Mathf.FloorToInt(segundos));
        int min = total / 60;
        int seg = total % 60;
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return $"{min:00}:{seg:00}";
    }
}
