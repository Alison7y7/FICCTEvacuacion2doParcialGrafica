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

    // Unity ejecuta OnDestroy al destruir el objeto; aqui se liberan texturas y sprites procedurales.
    void OnDestroy()
    {
        LiberarRecursosVisuales();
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
            AjustarEscalaResponsive();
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
        FinalizarPartida(victoria: false, motivoDerrota: "Perdiste toda tu vida por fuego o inhalación de humo.");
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

        OcultarHudJuego();
        panelResultados.SetActive(true);
        panelResultados.transform.SetAsLastSibling();

        int ayudadas = gestorMisiones != null ? gestorMisiones.PersonasAyudadas : 0;
        int totalRescatables = gestorMisiones != null ? gestorMisiones.TotalPersonasARescatar : 11;
        int misionesCumplidas = gestorMisiones != null ? gestorMisiones.MisionesCompletadas : 0;
        int totalMisiones = gestorMisiones != null ? gestorMisiones.TotalMisiones : 5;
        bool mAlarma = gestorMisiones != null && gestorMisiones.MisionAlarmaCompletada;
        bool mDecano = gestorMisiones != null && gestorMisiones.MisionDecanoCompletada;
        bool mDocentes = gestorMisiones != null && gestorMisiones.MisionDocentesCompletada;
        bool mAuxiliares = gestorMisiones != null && gestorMisiones.MisionAuxiliaresCompletada;
        bool mDesorientados = gestorMisiones != null && gestorMisiones.MisionDesorientadosCompletada;
        int decanos = gestorMisiones != null ? gestorMisiones.DecanosRescatados : 0;
        int docentes = gestorMisiones != null ? gestorMisiones.DocentesRescatados : 0;
        int auxiliares = gestorMisiones != null ? gestorMisiones.AuxiliaresRescatados : 0;
        int desorientados = gestorMisiones != null ? gestorMisiones.DesorientadosEvacuados : 0;
        int evacuados = gestorMisiones != null ? gestorMisiones.NpcsEvacuadosPorSuCuenta : 0;
        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        int vidaRestante = saludJugador != null ? Mathf.Clamp(Mathf.CeilToInt(saludJugador.VidaActual), 0, 100) : 0;
        int puntaje = gestorMisiones != null ? gestorMisiones.PuntajeTotalObtenido : 0;
        bool tieneDecano = gestorMisiones != null && gestorMisiones.FueRescatado(TipoPersonaImportante.Decano);
        int puntosDecano = tieneDecano ? 500 : 0;
        int puntosDocentes = docentes * 300;
        int puntosAuxiliares = auxiliares * 200;
        int puntosDesorientados = gestorMisiones != null ? gestorMisiones.PuntajeDesorientados : 0;

        ActualizarReferenciasLegado(
            victoria, motivoDerrota, ayudadas, totalRescatables,
            misionesCumplidas, totalMisiones, mAlarma,
            decanos, docentes, auxiliares, desorientados,
            evacuados, vidaRestante, puntaje,
            puntosDecano, puntosDocentes, puntosAuxiliares, puntosDesorientados);

        ConstruirDisenoResultadosSiFalta();
        AplicarDatosYEstiloResultados(
            victoria, motivoDerrota, ayudadas, totalRescatables,
            misionesCumplidas, totalMisiones, mAlarma, mDecano,
            mDocentes, mAuxiliares, mDesorientados,
            decanos, docentes, auxiliares, desorientados,
            evacuados, vidaRestante, puntaje,
            puntosDecano, puntosDocentes, puntosAuxiliares, puntosDesorientados);
        AjustarEscalaResponsive();
    }

    // Oculta todo el HUD de juego y advertencias cuando aparece la pantalla final.
    void OcultarHudJuego()
    {
        HudEmergencia hud = FindFirstObjectByType<HudEmergencia>();
        if (hud != null)
        {
            hud.OcultarHudPorFinPartida();
        }

        if (saludJugador != null)
        {
            saludJugador.DetenerDanoPorFinPartida();
        }

        Transform canvasHud = panelResultados.transform.parent;
        if (canvasHud == null) return;

        for (int i = 0; i < canvasHud.childCount; i++)
        {
            Transform hijo = canvasHud.GetChild(i);
            if (hijo != null && hijo != panelResultados.transform)
            {
                hijo.gameObject.SetActive(false);
            }
        }
    }

    // Mantiene actualizadas las referencias legadas (ocultas en la nueva UI) por compatibilidad.
    void ActualizarReferenciasLegado(
        bool victoria, string motivoDerrota, int ayudadas, int totalRescatables,
        int misionesCumplidas, int totalMisiones, bool mAlarma,
        int decanos, int docentes, int auxiliares, int desorientados,
        int evacuados, int vidaRestante, int puntaje,
        int puntosDecano, int puntosDocentes, int puntosAuxiliares, int puntosDesorientados)
    {
        if (textoTituloResultado != null) textoTituloResultado.text = victoria ? "SIMULACRO EXITOSO" : "SIMULACRO FALLIDO";
        if (textoTiempoResultado != null) textoTiempoResultado.text = "Tiempo de evacuación: " + FormatearTiempo(tiempoEvacuacion);
        if (textoRescatadosResultado != null) textoRescatadosResultado.text = $"Personas ayudadas: {ayudadas}/{totalRescatables}";
        if (textoMisionesResultado != null) textoMisionesResultado.text = $"Misiones cumplidas: {misionesCumplidas}/{totalMisiones}";
        if (textoDetalleMisionesResultado != null)
        {
            textoDetalleMisionesResultado.text =
                $"Alarma: {(mAlarma ? "COMPLETADA" : "PENDIENTE")}  |  Decano: {decanos}/1\n" +
                $"Docentes: {docentes}/4  |  Auxiliares: {auxiliares}/4  |  Desorientados: {desorientados}/2";
        }
        if (textoPuntajeResultado != null) textoPuntajeResultado.text = $"Puntaje final: {puntaje}/2700";
        if (textoDesglosePuntajeResultado != null)
        {
            textoDesglosePuntajeResultado.text =
                $"Decano rescatado: +{puntosDecano}\n" +
                $"Docentes rescatados: +{puntosDocentes}\n" +
                $"Auxiliares rescatados: +{puntosAuxiliares}\n" +
                $"Estudiantes desorientados: +{puntosDesorientados}";
        }
        if (textoAdicionalResultado != null)
        {
            textoAdicionalResultado.text = $"Estudiantes evacuados autónomamente: {evacuados}  |  Vida restante: {vidaRestante}%";
        }
        if (textoMotivoDerrota != null)
        {
            textoMotivoDerrota.text = motivoDerrota;
        }
    }

    #region Diseno Visual Pantalla de Resultados

    struct TemaResultados
    {
        public Color fondoTarjeta;
        public Color bordeTarjeta;
        public Color sombraTarjeta;
        public Color fondoBanner;
        public Color bordeBanner;
        public Color acentoPrincipal;
        public Color acentoSuave;
        public Color textoTitulo;
        public Color insigniaFondo;
        public Color insigniaTexto;
        public Color subTarjetaFondo;
        public Color subTarjetaBorde;
        public Color botonNormal;
        public Color botonHover;
        public Color botonPresionado;
        public Color botonBorde;
    }

    struct FilaMisionTablaUI
    {
        public Image fondo;
        public Image borde;
        public Image insigniaIcono;
        public Image icono;
        public TMP_Text nombre;
        public TMP_Text progreso;
        public TMP_Text puntos;
        public Image insigniaEstado;
        public TMP_Text textoEstado;
    }

    struct TarjetaKpiUI
    {
        public Image fondo;
        public Image borde;
        public Image insigniaIcono;
        public Image icono;
        public TMP_Text etiqueta;
        public TMP_Text valor;
        public TMP_Text subtitulo;
        public Image barraFondo;
        public Image barraRelleno;
    }

    bool uiResultadosConstruida;
    TMP_FontAsset fuenteResultados;
    readonly List<UnityEngine.Object> recursosVisualesCreados = new List<UnityEngine.Object>();

    Sprite sprRectRedondeado;
    Sprite sprBordeRedondeado;
    Sprite sprCirculo;
    Sprite sprAnillo;
    Sprite sprIconoVictoria;
    Sprite sprIconoDerrota;
    Sprite sprIconoEstrella;
    Sprite sprIconoReloj;
    Sprite sprIconoPersonas;
    Sprite sprIconoVida;
    Sprite sprIconoCheck;
    Sprite sprIconoPendiente;
    Sprite sprIconoSalida;
    Sprite sprIconoAlerta;
    Sprite sprIconoReiniciar;

    RectTransform uiTarjetaRect;
    Image uiSombraTarjeta;
    Image uiBordeTarjeta;
    Image uiFranjaSuperior;

    Image uiBannerFondo;
    Image uiBannerBorde;
    Image uiBannerIconoInsignia;
    Image uiBannerIcono;
    TMP_Text uiInstitucion;
    TMP_Text uiTitulo;
    TMP_Text uiSubtitulo;
    Image uiEstadoPillFondo;
    Image uiEstadoPillBorde;
    TMP_Text uiEstadoPillTexto;

    Image uiScoreFondo;
    Image uiScoreBorde;
    Image uiScoreInsignia;
    Image uiScoreIcono;
    TMP_Text uiScoreValor;
    TMP_Text uiScorePorcentaje;
    Image uiScoreBarraRelleno;

    TarjetaKpiUI[] uiKpis;

    Image uiTablaFondo;
    Image uiTablaBorde;
    Image uiTablaPillFondo;
    TMP_Text uiTablaPillTexto;
    FilaMisionTablaUI[] uiFilasMision;

    Image uiAutonomosFondo;
    Image uiAutonomosBorde;
    Image uiAutonomosIconoInsignia;
    Image uiAutonomosIcono;
    TMP_Text uiAutonomosValor;

    Image uiDetalleFondo;
    Image uiDetalleBorde;
    Image uiDetalleFranja;
    Image uiDetalleIcono;
    TMP_Text uiDetalleTitulo;
    TMP_Text uiDetalleTexto;

    Image uiBotonBorde;
    Image uiBotonIcono;
    TMP_Text uiBotonTexto;

    void ConstruirDisenoResultadosSiFalta()
    {
        if (uiResultadosConstruida || panelResultados == null)
        {
            return;
        }

        uiResultadosConstruida = true;
        PrepararFuenteYRecursos();

        Image fondoOverlay = panelResultados.GetComponent<Image>();
        if (fondoOverlay != null)
        {
            fondoOverlay.color = new Color(0.02f, 0.03f, 0.05f, 0.88f);
            fondoOverlay.raycastTarget = true;
        }

        Transform tarjetaTr = fondoTarjetaResultados != null
            ? fondoTarjetaResultados.transform
            : panelResultados.transform.Find("Tarjeta_Resultados");

        if (tarjetaTr == null)
        {
            GameObject tarjetaGo = new GameObject("Tarjeta_Resultados", typeof(RectTransform), typeof(Image));
            tarjetaGo.transform.SetParent(panelResultados.transform, false);
            tarjetaTr = tarjetaGo.transform;
            fondoTarjetaResultados = tarjetaGo.GetComponent<Image>();
        }

        // Ocultar absolutamente todos los hijos legados dentro de Tarjeta_Resultados salvo el boton de reiniciar
        for (int i = 0; i < tarjetaTr.childCount; i++)
        {
            Transform hijo = tarjetaTr.GetChild(i);
            if (botonReiniciar == null || hijo != botonReiniciar.transform)
            {
                hijo.gameObject.SetActive(false);
            }
        }
        OcultarTextosLegado();

        uiTarjetaRect = tarjetaTr.GetComponent<RectTransform>();
        uiTarjetaRect.anchorMin = new Vector2(0.5f, 0.5f);
        uiTarjetaRect.anchorMax = new Vector2(0.5f, 0.5f);
        uiTarjetaRect.pivot = new Vector2(0.5f, 0.5f);
        uiTarjetaRect.anchoredPosition = Vector2.zero;
        uiTarjetaRect.sizeDelta = new Vector2(1380f, 900f);

        if (fondoTarjetaResultados != null)
        {
            fondoTarjetaResultados.sprite = sprRectRedondeado;
            fondoTarjetaResultados.type = Image.Type.Sliced;
            fondoTarjetaResultados.raycastTarget = true;
        }

        GameObject sombraGo = new GameObject("Sombra_Tarjeta", typeof(RectTransform), typeof(Image));
        sombraGo.transform.SetParent(panelResultados.transform, false);
        sombraGo.transform.SetSiblingIndex(tarjetaTr.GetSiblingIndex());
        RectTransform rtSombra = sombraGo.GetComponent<RectTransform>();
        rtSombra.anchorMin = new Vector2(0.5f, 0.5f);
        rtSombra.anchorMax = new Vector2(0.5f, 0.5f);
        rtSombra.pivot = new Vector2(0.5f, 0.5f);
        rtSombra.anchoredPosition = new Vector2(0f, -8f);
        rtSombra.sizeDelta = new Vector2(1412f, 932f);
        uiSombraTarjeta = sombraGo.GetComponent<Image>();
        uiSombraTarjeta.sprite = sprRectRedondeado;
        uiSombraTarjeta.type = Image.Type.Sliced;
        uiSombraTarjeta.raycastTarget = false;

        RectTransform root = CrearRect("UI_Resultados_Moderno", tarjetaTr,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        RectTransform franjaRt = CrearRect("Franja_Acento_Superior", root,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -1f), new Vector2(-24f, 6f));
        uiFranjaSuperior = franjaRt.gameObject.AddComponent<Image>();
        uiFranjaSuperior.sprite = sprRectRedondeado;
        uiFranjaSuperior.type = Image.Type.Sliced;
        uiFranjaSuperior.raycastTarget = false;

        uiBordeTarjeta = CrearCapaBorde("Borde_Tarjeta", root, sprBordeRedondeado, Color.white);

        ConstruirEncabezado(root);
        ConstruirTarjetaPuntuacionHero(root);
        ConstruirFilaKpis(root);
        ConstruirTablaMisiones(root);
        ConstruirColumnaDerecha(root);
        ConfigurarBotonReiniciar(root);

        uiBordeTarjeta.transform.SetAsLastSibling();
    }

    void AjustarEscalaResponsive()
    {
        if (uiTarjetaRect == null || panelResultados == null)
        {
            return;
        }

        RectTransform rtPanel = panelResultados.GetComponent<RectTransform>();
        if (rtPanel == null)
        {
            return;
        }

        Rect rect = rtPanel.rect;
        if (rect.width <= 1f || rect.height <= 1f)
        {
            return;
        }

        float escala = Mathf.Min(rect.width / 1460f, rect.height / 950f);
        escala = Mathf.Clamp(escala, 0.45f, 1.12f);
        uiTarjetaRect.localScale = new Vector3(escala, escala, 1f);
        if (uiSombraTarjeta != null)
        {
            uiSombraTarjeta.rectTransform.localScale = new Vector3(escala, escala, 1f);
        }
    }

    void PrepararFuenteYRecursos()
    {
        if (textoTituloResultado != null && textoTituloResultado.font != null)
        {
            fuenteResultados = textoTituloResultado.font;
        }
        else if (textoPuntajeResultado != null && textoPuntajeResultado.font != null)
        {
            fuenteResultados = textoPuntajeResultado.font;
        }
        else
        {
            fuenteResultados = TMP_Settings.defaultFontAsset;
        }

        sprRectRedondeado = CrearSpriteRectRedondeado(64, 14f, 0f, false);
        sprBordeRedondeado = CrearSpriteRectRedondeado(64, 14f, 2.2f, true);
        sprCirculo = CrearSpriteCirculo(64, false, 0f);
        sprAnillo = CrearSpriteCirculo(64, true, 0.14f);

        sprIconoVictoria = CrearSpriteIcono(64, TipoIconoUI.Victoria);
        sprIconoDerrota = CrearSpriteIcono(64, TipoIconoUI.Derrota);
        sprIconoEstrella = CrearSpriteIcono(64, TipoIconoUI.Estrella);
        sprIconoReloj = CrearSpriteIcono(64, TipoIconoUI.Reloj);
        sprIconoPersonas = CrearSpriteIcono(64, TipoIconoUI.Personas);
        sprIconoVida = CrearSpriteIcono(64, TipoIconoUI.Vida);
        sprIconoCheck = CrearSpriteIcono(64, TipoIconoUI.Check);
        sprIconoPendiente = CrearSpriteIcono(64, TipoIconoUI.Pendiente);
        sprIconoSalida = CrearSpriteIcono(64, TipoIconoUI.Salida);
        sprIconoAlerta = CrearSpriteIcono(64, TipoIconoUI.Alerta);
        sprIconoReiniciar = CrearSpriteIcono(64, TipoIconoUI.Reiniciar);
    }

    void OcultarTextosLegado()
    {
        TMP_Text[] textosLegado =
        {
            textoTituloResultado,
            textoTiempoResultado,
            textoRescatadosResultado,
            textoMisionesResultado,
            textoDetalleMisionesResultado,
            textoPuntajeResultado,
            textoDesglosePuntajeResultado,
            textoAdicionalResultado,
            textoMotivoDerrota
        };

        for (int i = 0; i < textosLegado.Length; i++)
        {
            if (textosLegado[i] != null)
            {
                textosLegado[i].gameObject.SetActive(false);
            }
        }
    }

    void ConstruirEncabezado(RectTransform root)
    {
        RectTransform banner = CrearRect("Banner_Encabezado", root,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(32f, -24f), new Vector2(1316f, 114f));
        uiBannerFondo = banner.gameObject.AddComponent<Image>();
        uiBannerFondo.sprite = sprRectRedondeado;
        uiBannerFondo.type = Image.Type.Sliced;
        uiBannerFondo.raycastTarget = false;

        uiBannerBorde = CrearCapaBorde("Banner_Borde", banner, sprBordeRedondeado, Color.white);

        RectTransform insignia = CrearRect("Banner_Icono_Insignia", banner,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(22f, 0f), new Vector2(72f, 72f));
        uiBannerIconoInsignia = insignia.gameObject.AddComponent<Image>();
        uiBannerIconoInsignia.sprite = sprCirculo;
        uiBannerIconoInsignia.raycastTarget = false;

        Image anilloBanner = CrearCapaBorde("Banner_Icono_Anillo", insignia, sprAnillo, new Color(1f, 1f, 1f, 0.35f));
        anilloBanner.type = Image.Type.Simple;

        RectTransform iconRt = CrearRect("Banner_Icono", insignia,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(40f, 40f));
        uiBannerIcono = iconRt.gameObject.AddComponent<Image>();
        uiBannerIcono.raycastTarget = false;

        uiInstitucion = CrearTexto("Texto_Institucion", banner,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(114f, -14f), new Vector2(920f, 24f),
            "FICCT - MÓDULO 236", 17f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white);
        uiInstitucion.characterSpacing = 3.5f;

        uiTitulo = CrearTexto("Texto_Titulo_Principal", banner,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(114f, -38f), new Vector2(920f, 48f),
            "SIMULACRO EXITOSO", 42f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white);

        uiSubtitulo = CrearTexto("Texto_Subtitulo", banner,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(114f, -84f), new Vector2(920f, 22f),
            string.Empty, 17f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Color(0.75f, 0.81f, 0.88f));

        RectTransform pillRt = CrearRect("Pill_Estado", banner,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-22f, 0f), new Vector2(196f, 46f));
        uiEstadoPillFondo = pillRt.gameObject.AddComponent<Image>();
        uiEstadoPillFondo.sprite = sprRectRedondeado;
        uiEstadoPillFondo.type = Image.Type.Sliced;
        uiEstadoPillFondo.raycastTarget = false;

        uiEstadoPillBorde = CrearCapaBorde("Pill_Estado_Borde", pillRt, sprBordeRedondeado, Color.white);

        uiEstadoPillTexto = CrearTexto("Pill_Estado_Texto", pillRt,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero,
            "VICTORIA", 19f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        uiEstadoPillTexto.characterSpacing = 2.5f;
    }

    void ConstruirTarjetaPuntuacionHero(RectTransform root)
    {
        RectTransform card = CrearRect("Tarjeta_Puntuacion_Final", root,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(32f, -152f), new Vector2(1316f, 100f));
        uiScoreFondo = card.gameObject.AddComponent<Image>();
        uiScoreFondo.sprite = sprRectRedondeado;
        uiScoreFondo.type = Image.Type.Sliced;
        uiScoreFondo.raycastTarget = false;

        uiScoreBorde = CrearCapaBorde("Score_Borde", card, sprBordeRedondeado, Color.white);

        RectTransform badge = CrearRect("Score_Insignia", card,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(22f, 0f), new Vector2(54f, 54f));
        uiScoreInsignia = badge.gameObject.AddComponent<Image>();
        uiScoreInsignia.sprite = sprCirculo;
        uiScoreInsignia.raycastTarget = false;

        RectTransform iconRt = CrearRect("Score_Icono", badge,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(30f, 30f));
        uiScoreIcono = iconRt.gameObject.AddComponent<Image>();
        uiScoreIcono.sprite = sprIconoEstrella;
        uiScoreIcono.raycastTarget = false;

        TMP_Text lbl = CrearTexto("Score_Etiqueta", card,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(92f, -14f), new Vector2(440f, 24f),
            "PUNTUACIÓN OBTENIDA", 16f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.68f, 0.75f, 0.82f));
        lbl.characterSpacing = 1.6f;

        uiScoreValor = CrearTexto("Score_Valor", card,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(92f, -38f), new Vector2(460f, 48f),
            "0 / 2700", 42f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white);
        uiScoreValor.richText = true;

        uiScorePorcentaje = CrearTexto("Score_Porcentaje", card,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-24f, -18f), new Vector2(240f, 32f),
            "0% del máximo", 21f, FontStyles.Bold, TextAlignmentOptions.MidlineRight, Color.white);

        RectTransform barBgRt = CrearRect("Score_Barra_Fondo", card,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(560f, -58f), new Vector2(-584f, 18f));
        Image barBg = barBgRt.gameObject.AddComponent<Image>();
        barBg.sprite = sprRectRedondeado;
        barBg.type = Image.Type.Sliced;
        barBg.color = new Color(1f, 1f, 1f, 0.10f);
        barBg.raycastTarget = false;

        RectTransform barFillRt = CrearRect("Score_Barra_Relleno", barBgRt,
            Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
            Vector2.zero, Vector2.zero);
        uiScoreBarraRelleno = barFillRt.gameObject.AddComponent<Image>();
        uiScoreBarraRelleno.sprite = sprRectRedondeado;
        uiScoreBarraRelleno.type = Image.Type.Sliced;
        uiScoreBarraRelleno.raycastTarget = false;
    }

    void ConstruirFilaKpis(RectTransform root)
    {
        string[] etiquetas =
        {
            "TIEMPO EVACUACIÓN",
            "PERSONAS AYUDADAS",
            "MISIONES CUMPLIDAS",
            "VIDA RESTANTE"
        };
        Sprite[] iconos =
        {
            sprIconoReloj,
            sprIconoPersonas,
            sprIconoCheck,
            sprIconoVida
        };
        bool[] conBarra = { false, true, true, true };

        uiKpis = new TarjetaKpiUI[4];
        const float ancho = 317f;
        const float alto = 116f;
        const float espacio = 16f;

        for (int i = 0; i < 4; i++)
        {
            float x = 32f + i * (ancho + espacio);
            RectTransform card = CrearRect($"KPI_{i}", root,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, -266f), new Vector2(ancho, alto));

            Image fondo = card.gameObject.AddComponent<Image>();
            fondo.sprite = sprRectRedondeado;
            fondo.type = Image.Type.Sliced;
            fondo.raycastTarget = false;

            Image borde = CrearCapaBorde($"KPI_Borde_{i}", card, sprBordeRedondeado, Color.white);

            RectTransform badge = CrearRect("Insignia_Icono", card,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -14f), new Vector2(34f, 34f));
            Image badgeImg = badge.gameObject.AddComponent<Image>();
            badgeImg.sprite = sprCirculo;
            badgeImg.raycastTarget = false;

            RectTransform iconRt = CrearRect("Icono", badge,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(19f, 19f));
            Image iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = iconos[i];
            iconImg.raycastTarget = false;

            TMP_Text lbl = CrearTexto("Etiqueta", card,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(58f, -15f), new Vector2(ancho - 72f, 30f),
                etiquetas[i], 15f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.68f, 0.75f, 0.82f));
            lbl.characterSpacing = 1.1f;

            TMP_Text val = CrearTexto("Valor", card,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -48f), new Vector2(ancho - 32f, 40f),
                "0", 34f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white);
            val.richText = true;

            TMP_Text sub = null;
            Image barBg = null;
            Image barFill = null;

            if (conBarra[i])
            {
                RectTransform barRt = CrearRect("Barra_Fondo", card,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 14f), new Vector2(-32f, 9f));
                barBg = barRt.gameObject.AddComponent<Image>();
                barBg.sprite = sprRectRedondeado;
                barBg.type = Image.Type.Sliced;
                barBg.color = new Color(1f, 1f, 1f, 0.10f);
                barBg.raycastTarget = false;

                RectTransform fillRt = CrearRect("Barra_Relleno", barRt,
                    Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                barFill = fillRt.gameObject.AddComponent<Image>();
                barFill.sprite = sprRectRedondeado;
                barFill.type = Image.Type.Sliced;
                barFill.raycastTarget = false;
            }
            else
            {
                sub = CrearTexto("Subtitulo", card,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 12f), new Vector2(-32f, 20f),
                    "Duración del simulacro", 15f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Color(0.60f, 0.68f, 0.75f));
            }

            uiKpis[i] = new TarjetaKpiUI
            {
                fondo = fondo,
                borde = borde,
                insigniaIcono = badgeImg,
                icono = iconImg,
                etiqueta = lbl,
                valor = val,
                subtitulo = sub,
                barraFondo = barBg,
                barraRelleno = barFill
            };
        }
    }

    void ConstruirTablaMisiones(RectTransform root)
    {
        RectTransform panel = CrearRect("Tabla_Misiones", root,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(32f, -396f), new Vector2(826f, 386f));

        uiTablaFondo = panel.gameObject.AddComponent<Image>();
        uiTablaFondo.sprite = sprRectRedondeado;
        uiTablaFondo.type = Image.Type.Sliced;
        uiTablaFondo.raycastTarget = false;

        uiTablaBorde = CrearCapaBorde("Tabla_Misiones_Borde", panel, sprBordeRedondeado, Color.white);

        TMP_Text header = CrearTexto("Titulo_Misiones", panel,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -14f), new Vector2(520f, 30f),
            "DESGLOSE DE MISIONES Y PUNTUACIÓN", 17f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.86f, 0.91f, 0.96f));
        header.characterSpacing = 1.4f;

        RectTransform pill = CrearRect("Pill_Misiones", panel,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -14f), new Vector2(126f, 30f));
        uiTablaPillFondo = pill.gameObject.AddComponent<Image>();
        uiTablaPillFondo.sprite = sprRectRedondeado;
        uiTablaPillFondo.type = Image.Type.Sliced;
        uiTablaPillFondo.raycastTarget = false;

        uiTablaPillTexto = CrearTexto("Pill_Misiones_Texto", pill,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero,
            "0 / 5", 16f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);

        // Encabezados de la tabla
        CrearTexto("Col_Mision", panel,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(68f, -50f), new Vector2(340f, 22f),
            "MISIÓN", 14f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.56f, 0.64f, 0.72f));
        CrearTexto("Col_Progreso", panel,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(416f, -50f), new Vector2(100f, 22f),
            "PROGRESO", 14f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.56f, 0.64f, 0.72f));
        CrearTexto("Col_Puntos", panel,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(522f, -50f), new Vector2(142f, 22f),
            "PUNTOS", 14f, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Color(0.56f, 0.64f, 0.72f));
        CrearTexto("Col_Estado", panel,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(676f, -50f), new Vector2(128f, 22f),
            "ESTADO", 14f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.56f, 0.64f, 0.72f));

        CrearSeparador(panel, new Vector2(20f, -76f), 786f);

        uiFilasMision = new FilaMisionTablaUI[5];
        for (int i = 0; i < 5; i++)
        {
            float y = -86f - i * 58f;
            RectTransform filaRt = CrearRect($"Fila_Mision_{i}", panel,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, y), new Vector2(790f, 52f));

            Image filaFondo = filaRt.gameObject.AddComponent<Image>();
            filaFondo.sprite = sprRectRedondeado;
            filaFondo.type = Image.Type.Sliced;
            filaFondo.raycastTarget = false;

            Image filaBorde = CrearCapaBorde($"Fila_Mision_Borde_{i}", filaRt, sprBordeRedondeado, Color.white);

            RectTransform badge = CrearRect("Insignia", filaRt,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(30f, 30f));
            Image badgeImg = badge.gameObject.AddComponent<Image>();
            badgeImg.sprite = sprCirculo;
            badgeImg.raycastTarget = false;

            RectTransform icoRt = CrearRect("Icono", badge,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(17f, 17f));
            Image icoImg = icoRt.gameObject.AddComponent<Image>();
            icoImg.raycastTarget = false;

            TMP_Text nom = CrearTexto("Nombre", filaRt,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(54f, 0f), new Vector2(342f, 34f),
                string.Empty, 19f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white);

            TMP_Text prog = CrearTexto("Progreso", filaRt,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(398f, 0f), new Vector2(100f, 34f),
                "0/1", 18f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);

            TMP_Text pts = CrearTexto("Puntos", filaRt,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(504f, 0f), new Vector2(142f, 34f),
                "+0", 18f, FontStyles.Bold, TextAlignmentOptions.MidlineRight, Color.white);

            RectTransform estPill = CrearRect("Estado_Pill", filaRt,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-10f, 0f), new Vector2(128f, 30f));
            Image estImg = estPill.gameObject.AddComponent<Image>();
            estImg.sprite = sprRectRedondeado;
            estImg.type = Image.Type.Sliced;
            estImg.raycastTarget = false;

            TMP_Text estTxt = CrearTexto("Estado_Texto", estPill,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                "PENDIENTE", 14f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            estTxt.characterSpacing = 0.8f;

            uiFilasMision[i] = new FilaMisionTablaUI
            {
                fondo = filaFondo,
                borde = filaBorde,
                insigniaIcono = badgeImg,
                icono = icoImg,
                nombre = nom,
                progreso = prog,
                puntos = pts,
                insigniaEstado = estImg,
                textoEstado = estTxt
            };
        }
    }

    void ConstruirColumnaDerecha(RectTransform root)
    {
        RectTransform col = CrearRect("Columna_Derecha", root,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(874f, -396f), new Vector2(474f, 386f));

        // 1. Estudiantes evacuados autonomamente
        RectTransform autRt = CrearRect("Panel_Evacuados_Autonomos", col,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            Vector2.zero, new Vector2(474f, 168f));
        uiAutonomosFondo = autRt.gameObject.AddComponent<Image>();
        uiAutonomosFondo.sprite = sprRectRedondeado;
        uiAutonomosFondo.type = Image.Type.Sliced;
        uiAutonomosFondo.raycastTarget = false;
        uiAutonomosBorde = CrearCapaBorde("Panel_Autonomos_Borde", autRt, sprBordeRedondeado, Color.white);

        RectTransform badgeAut = CrearRect("Insignia_Salida", autRt,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -20f), new Vector2(48f, 48f));
        uiAutonomosIconoInsignia = badgeAut.gameObject.AddComponent<Image>();
        uiAutonomosIconoInsignia.sprite = sprCirculo;
        uiAutonomosIconoInsignia.raycastTarget = false;

        RectTransform icoAut = CrearRect("Icono_Salida", badgeAut,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(26f, 26f));
        uiAutonomosIcono = icoAut.gameObject.AddComponent<Image>();
        uiAutonomosIcono.sprite = sprIconoSalida;
        uiAutonomosIcono.raycastTarget = false;

        TMP_Text autTit = CrearTexto("Titulo_Autonomos", autRt,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(84f, -18f), new Vector2(368f, 52f),
            "Estudiantes evacuados autónomamente", 20f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white);
        autTit.textWrappingMode = TextWrappingModes.Normal;

        CrearTexto("Sub_Autonomos", autRt,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(22f, 22f), new Vector2(300f, 44f),
            "Evacuaron por cuenta propia\n(sin requerir rescate)", 15f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Color(0.64f, 0.72f, 0.80f)).textWrappingMode = TextWrappingModes.Normal;

        uiAutonomosValor = CrearTexto("Valor_Autonomos", autRt,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-24f, 18f), new Vector2(120f, 64f),
            "0", 48f, FontStyles.Bold, TextAlignmentOptions.MidlineRight, Color.white);

        // 2. Tarjeta Detalle Final (Motivo de derrota en derrota o Resumen en victoria)
        RectTransform detRt = CrearRect("Panel_Detalle_Resultado", col,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, -184f), new Vector2(474f, 202f));
        uiDetalleFondo = detRt.gameObject.AddComponent<Image>();
        uiDetalleFondo.sprite = sprRectRedondeado;
        uiDetalleFondo.type = Image.Type.Sliced;
        uiDetalleFondo.raycastTarget = false;
        uiDetalleBorde = CrearCapaBorde("Panel_Detalle_Borde", detRt, sprBordeRedondeado, Color.white);

        RectTransform franjaDet = CrearRect("Franja_Detalle", detRt,
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            new Vector2(2f, 0f), new Vector2(6f, -24f));
        uiDetalleFranja = franjaDet.gameObject.AddComponent<Image>();
        uiDetalleFranja.sprite = sprRectRedondeado;
        uiDetalleFranja.type = Image.Type.Sliced;
        uiDetalleFranja.raycastTarget = false;

        RectTransform icoDetRt = CrearRect("Icono_Detalle", detRt,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -22f), new Vector2(36f, 36f));
        uiDetalleIcono = icoDetRt.gameObject.AddComponent<Image>();
        uiDetalleIcono.raycastTarget = false;

        uiDetalleTitulo = CrearTexto("Titulo_Detalle", detRt,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(72f, -22f), new Vector2(378f, 34f),
            "MOTIVO DEL FRACASO", 17f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white);
        uiDetalleTitulo.characterSpacing = 1.4f;

        uiDetalleTexto = CrearTexto("Texto_Detalle", detRt,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -72f), new Vector2(426f, 110f),
            string.Empty, 19f, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Color(0.88f, 0.92f, 0.96f));
        uiDetalleTexto.textWrappingMode = TextWrappingModes.Normal;
    }

    void ConfigurarBotonReiniciar(RectTransform root)
    {
        if (botonReiniciar == null)
        {
            GameObject btnGo = new GameObject("Boton_Reiniciar", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(root, false);
            botonReiniciar = btnGo.GetComponent<Button>();
            botonReiniciar.onClick.AddListener(ReiniciarPartida);
        }
        else
        {
            botonReiniciar.transform.SetParent(root, false);
        }

        RectTransform rtBtn = botonReiniciar.GetComponent<RectTransform>();
        rtBtn.anchorMin = new Vector2(0.5f, 0f);
        rtBtn.anchorMax = new Vector2(0.5f, 0f);
        rtBtn.pivot = new Vector2(0.5f, 0f);
        rtBtn.anchoredPosition = new Vector2(0f, 26f);
        rtBtn.sizeDelta = new Vector2(450f, 64f);

        Image btnImg = botonReiniciar.GetComponent<Image>();
        if (btnImg != null)
        {
            btnImg.sprite = sprRectRedondeado;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = Color.white;
            btnImg.raycastTarget = true;
            botonReiniciar.targetGraphic = btnImg;
        }

        for (int i = 0; i < botonReiniciar.transform.childCount; i++)
        {
            botonReiniciar.transform.GetChild(i).gameObject.SetActive(false);
        }

        uiBotonBorde = CrearCapaBorde("Boton_Borde", rtBtn, sprBordeRedondeado, Color.white);

        RectTransform icoRt = CrearRect("Icono_Reiniciar", rtBtn,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-170f, 0f), new Vector2(26f, 26f));
        uiBotonIcono = icoRt.gameObject.AddComponent<Image>();
        uiBotonIcono.sprite = sprIconoReiniciar;
        uiBotonIcono.color = Color.white;
        uiBotonIcono.raycastTarget = false;

        uiBotonTexto = CrearTexto("Texto_Reiniciar", rtBtn,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            new Vector2(16f, 0f), new Vector2(-48f, 0f),
            "REINICIAR SIMULACRO [R]", 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        uiBotonTexto.characterSpacing = 1.2f;
    }

    void AplicarDatosYEstiloResultados(
        bool victoria, string motivoDerrota, int ayudadas, int totalRescatables,
        int misionesCumplidas, int totalMisiones, bool mAlarma, bool mDecano,
        bool mDocentes, bool mAuxiliares, bool mDesorientados,
        int decanos, int docentes, int auxiliares, int desorientados,
        int evacuados, int vidaRestante, int puntaje,
        int puntosDecano, int puntosDocentes, int puntosAuxiliares, int puntosDesorientados)
    {
        TemaResultados tema = CrearTema(victoria);

        if (fondoTarjetaResultados != null) fondoTarjetaResultados.color = tema.fondoTarjeta;
        if (uiSombraTarjeta != null) uiSombraTarjeta.color = tema.sombraTarjeta;
        if (uiFranjaSuperior != null) uiFranjaSuperior.color = tema.acentoPrincipal;
        if (uiBordeTarjeta != null) uiBordeTarjeta.color = tema.bordeTarjeta;

        if (uiBannerFondo != null) uiBannerFondo.color = tema.fondoBanner;
        if (uiBannerBorde != null) uiBannerBorde.color = tema.bordeBanner;
        if (uiBannerIconoInsignia != null) uiBannerIconoInsignia.color = tema.acentoSuave;
        if (uiBannerIcono != null)
        {
            uiBannerIcono.sprite = victoria ? sprIconoVictoria : sprIconoDerrota;
            uiBannerIcono.color = tema.acentoPrincipal;
        }
        if (uiInstitucion != null) uiInstitucion.color = tema.acentoPrincipal;
        if (uiTitulo != null)
        {
            uiTitulo.text = victoria ? "SIMULACRO EXITOSO" : "SIMULACRO FALLIDO";
            uiTitulo.color = tema.textoTitulo;
        }
        if (uiSubtitulo != null)
        {
            uiSubtitulo.text = victoria
                ? "Evacuación completada con éxito en el punto de encuentro"
                : "El simulacro finalizó antes de completar la evacuación";
        }
        if (uiEstadoPillFondo != null) uiEstadoPillFondo.color = tema.insigniaFondo;
        if (uiEstadoPillBorde != null) uiEstadoPillBorde.color = tema.bordeBanner;
        if (uiEstadoPillTexto != null)
        {
            uiEstadoPillTexto.text = victoria ? "VICTORIA" : "DERROTA";
            uiEstadoPillTexto.color = tema.insigniaTexto;
        }

        ActualizarScoreHero(tema, puntaje);
        ActualizarKpis(tema, victoria, ayudadas, totalRescatables, misionesCumplidas, totalMisiones, vidaRestante);
        ActualizarTablaMisiones(
            tema, misionesCumplidas, totalMisiones,
            mAlarma, mDecano, mDocentes, mAuxiliares, mDesorientados,
            decanos, docentes, auxiliares, desorientados,
            puntosDecano, puntosDocentes, puntosAuxiliares, puntosDesorientados);
        ActualizarColumnaDerecha(tema, victoria, motivoDerrota, evacuados);
        ActualizarEstiloBoton(tema);
    }

    void ActualizarScoreHero(TemaResultados tema, int puntaje)
    {
        float proporcion = Mathf.Clamp01(puntaje / 2700f);
        int pct = Mathf.RoundToInt(proporcion * 100f);
        Color colorPuntos = tema.acentoPrincipal;

        if (uiScoreFondo != null) uiScoreFondo.color = tema.subTarjetaFondo;
        if (uiScoreBorde != null) uiScoreBorde.color = tema.bordeBanner;
        if (uiScoreInsignia != null) uiScoreInsignia.color = tema.acentoSuave;
        if (uiScoreIcono != null) uiScoreIcono.color = colorPuntos;
        if (uiScoreValor != null)
        {
            uiScoreValor.text = $"<b>{puntaje}</b><size=24><color=#8D99A6> / 2700 pts</color></size>";
        }
        if (uiScorePorcentaje != null)
        {
            uiScorePorcentaje.text = $"{pct}% completado";
            uiScorePorcentaje.color = colorPuntos;
        }
        if (uiScoreBarraRelleno != null)
        {
            uiScoreBarraRelleno.color = colorPuntos;
            uiScoreBarraRelleno.rectTransform.anchorMax = new Vector2(proporcion, 1f);
            uiScoreBarraRelleno.enabled = proporcion > 0f;
        }
    }

    void ActualizarKpis(TemaResultados tema, bool victoria, int ayudadas, int totalRescatables, int misionesCumplidas, int totalMisiones, int vidaRestante)
    {
        Color colorVida = vidaRestante >= 60
            ? new Color(0.28f, 0.90f, 0.52f)
            : (vidaRestante >= 25 ? new Color(1f, 0.78f, 0.28f) : new Color(0.98f, 0.36f, 0.36f));

        Color acento = tema.acentoPrincipal;
        string hexMudo = "#8D99A6";

        ConfigurarKpi(0, tema, acento, FormatearTiempo(tiempoEvacuacion), -1f);
        ConfigurarKpi(1, tema, acento, $"<b>{ayudadas}</b><size=21><color={hexMudo}> / {totalRescatables}</color></size>", totalRescatables > 0 ? ayudadas / (float)totalRescatables : 0f);
        ConfigurarKpi(2, tema, acento, $"<b>{misionesCumplidas}</b><size=21><color={hexMudo}> / {totalMisiones}</color></size>", totalMisiones > 0 ? misionesCumplidas / (float)totalMisiones : 0f);
        ConfigurarKpi(3, tema, colorVida, $"{vidaRestante}%", vidaRestante / 100f);

        if (uiKpis[0].subtitulo != null)
        {
            uiKpis[0].subtitulo.text = victoria ? "Evacuación completada" : "Tiempo transcurrido";
        }
    }

    void ConfigurarKpi(int indice, TemaResultados tema, Color acento, string textoValor, float proporcion)
    {
        if (uiKpis == null || indice < 0 || indice >= uiKpis.Length) return;
        TarjetaKpiUI kpi = uiKpis[indice];

        if (kpi.fondo != null) kpi.fondo.color = tema.subTarjetaFondo;
        if (kpi.borde != null) kpi.borde.color = tema.subTarjetaBorde;
        if (kpi.insigniaIcono != null) kpi.insigniaIcono.color = new Color(acento.r, acento.g, acento.b, 0.16f);
        if (kpi.icono != null) kpi.icono.color = acento;
        if (kpi.valor != null)
        {
            kpi.valor.text = textoValor;
            kpi.valor.color = Color.white;
        }
        if (kpi.barraRelleno != null)
        {
            float p = Mathf.Clamp01(proporcion);
            kpi.barraRelleno.color = acento;
            kpi.barraRelleno.rectTransform.anchorMax = new Vector2(p, 1f);
            kpi.barraRelleno.enabled = p > 0f;
        }
    }

    void ActualizarTablaMisiones(
        TemaResultados tema, int misionesCumplidas, int totalMisiones,
        bool mAlarma, bool mDecano, bool mDocentes, bool mAuxiliares, bool mDesorientados,
        int decanos, int docentes, int auxiliares, int desorientados,
        int puntosDecano, int puntosDocentes, int puntosAuxiliares, int puntosDesorientados)
    {
        if (uiTablaFondo != null) uiTablaFondo.color = tema.subTarjetaFondo;
        if (uiTablaBorde != null) uiTablaBorde.color = tema.subTarjetaBorde;
        if (uiTablaPillFondo != null) uiTablaPillFondo.color = tema.insigniaFondo;
        if (uiTablaPillTexto != null)
        {
            uiTablaPillTexto.text = $"{misionesCumplidas} / {totalMisiones}";
            uiTablaPillTexto.color = tema.insigniaTexto;
        }

        ActualizarFilaMision(0, "Activar pulsador de alarma", mAlarma ? "1/1" : "0/1", "Requerida", mAlarma, false);
        ActualizarFilaMision(1, "Rescatar al decano", $"{decanos}/1", $"+{puntosDecano} / 500", mDecano, puntosDecano > 0);
        ActualizarFilaMision(2, "Rescatar docentes", $"{docentes}/4", $"+{puntosDocentes} / 1200", mDocentes, puntosDocentes > 0);
        ActualizarFilaMision(3, "Rescatar auxiliares", $"{auxiliares}/4", $"+{puntosAuxiliares} / 800", mAuxiliares, puntosAuxiliares > 0);
        ActualizarFilaMision(4, "Guiar desorientados", $"{desorientados}/2", $"+{puntosDesorientados} / 200", mDesorientados, puntosDesorientados > 0);
    }

    void ActualizarFilaMision(int indice, string nombre, string progreso, string textoPuntos, bool completada, bool tienePuntos)
    {
        if (uiFilasMision == null || indice < 0 || indice >= uiFilasMision.Length) return;
        FilaMisionTablaUI f = uiFilasMision[indice];

        Color fondoOk = new Color(0.08f, 0.14f, 0.12f, 0.94f);
        Color bordeOk = new Color(0.20f, 0.78f, 0.45f, 0.55f);
        Color acentoOk = new Color(0.32f, 0.92f, 0.56f, 1f);
        Color pillOk = new Color(0.10f, 0.30f, 0.20f, 0.95f);

        Color fondoPend = (indice % 2 == 0)
            ? new Color(0.08f, 0.10f, 0.14f, 0.90f)
            : new Color(0.09f, 0.11f, 0.15f, 0.90f);
        Color bordePend = new Color(0.30f, 0.35f, 0.42f, 0.30f);
        Color acentoPend = new Color(0.60f, 0.66f, 0.74f, 1f);
        Color pillPend = new Color(0.22f, 0.13f, 0.14f, 0.92f);
        Color txtPend = new Color(0.96f, 0.54f, 0.54f, 1f);

        if (f.fondo != null) f.fondo.color = completada ? fondoOk : fondoPend;
        if (f.borde != null) f.borde.color = completada ? bordeOk : bordePend;
        if (f.insigniaIcono != null) f.insigniaIcono.color = completada ? new Color(0.18f, 0.72f, 0.40f, 0.24f) : new Color(1f, 1f, 1f, 0.06f);
        if (f.icono != null)
        {
            f.icono.sprite = completada ? sprIconoCheck : sprIconoPendiente;
            f.icono.color = completada ? acentoOk : acentoPend;
        }
        if (f.nombre != null)
        {
            f.nombre.text = nombre;
            f.nombre.color = completada ? Color.white : new Color(0.84f, 0.88f, 0.92f);
        }
        if (f.progreso != null)
        {
            f.progreso.text = progreso;
            f.progreso.color = completada ? acentoOk : acentoPend;
        }
        if (f.puntos != null)
        {
            f.puntos.text = textoPuntos;
            f.puntos.color = tienePuntos ? new Color(1f, 0.85f, 0.38f) : (completada ? acentoOk : acentoPend);
        }
        if (f.insigniaEstado != null) f.insigniaEstado.color = completada ? pillOk : pillPend;
        if (f.textoEstado != null)
        {
            f.textoEstado.text = completada ? "COMPLETADO" : "PENDIENTE";
            f.textoEstado.color = completada ? acentoOk : txtPend;
        }
    }

    void ActualizarColumnaDerecha(TemaResultados tema, bool victoria, string motivoDerrota, int evacuados)
    {
        if (uiAutonomosFondo != null) uiAutonomosFondo.color = tema.subTarjetaFondo;
        if (uiAutonomosBorde != null) uiAutonomosBorde.color = tema.subTarjetaBorde;
        if (uiAutonomosIconoInsignia != null) uiAutonomosIconoInsignia.color = tema.acentoSuave;
        if (uiAutonomosIcono != null) uiAutonomosIcono.color = tema.acentoPrincipal;
        if (uiAutonomosValor != null)
        {
            uiAutonomosValor.text = evacuados.ToString();
            uiAutonomosValor.color = tema.acentoPrincipal;
        }

        bool mostrarMotivo = !victoria && !string.IsNullOrEmpty(motivoDerrota);

        if (uiDetalleFondo != null) uiDetalleFondo.color = tema.subTarjetaFondo;
        if (uiDetalleBorde != null) uiDetalleBorde.color = mostrarMotivo ? tema.bordeBanner : tema.subTarjetaBorde;
        if (uiDetalleFranja != null) uiDetalleFranja.color = tema.acentoPrincipal;

        if (uiDetalleIcono != null)
        {
            uiDetalleIcono.sprite = mostrarMotivo ? sprIconoAlerta : sprIconoVictoria;
            uiDetalleIcono.color = tema.acentoPrincipal;
        }

        if (uiDetalleTitulo != null)
        {
            uiDetalleTitulo.text = mostrarMotivo ? "MOTIVO DEL FRACASO" : "EVACUACIÓN COMPLETA";
            uiDetalleTitulo.color = tema.acentoPrincipal;
        }

        if (uiDetalleTexto != null)
        {
            uiDetalleTexto.text = mostrarMotivo
                ? motivoDerrota
                : "Todas las misiones del simulacro fueron completadas con éxito en el punto de encuentro.";
            uiDetalleTexto.color = mostrarMotivo
                ? new Color(1f, 0.88f, 0.88f)
                : new Color(0.84f, 0.92f, 0.88f);
        }
    }

    void ActualizarEstiloBoton(TemaResultados tema)
    {
        if (botonReiniciar == null) return;

        ColorBlock cb = botonReiniciar.colors;
        cb.normalColor = tema.botonNormal;
        cb.highlightedColor = tema.botonHover;
        cb.pressedColor = tema.botonPresionado;
        cb.selectedColor = tema.botonHover;
        cb.disabledColor = new Color(0.25f, 0.25f, 0.28f, 0.6f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        botonReiniciar.colors = cb;

        if (uiBotonBorde != null) uiBotonBorde.color = tema.botonBorde;
    }

    static TemaResultados CrearTema(bool victoria)
    {
        // Fondo oscuro moderno comun; verde o rojo unicamente como colores de enfasis.
        Color fondoBase = new Color(0.05f, 0.07f, 0.10f, 0.97f);
        Color fondoSub = new Color(0.08f, 0.11f, 0.15f, 0.95f);

        if (victoria)
        {
            return new TemaResultados
            {
                fondoTarjeta = fondoBase,
                bordeTarjeta = new Color(0.20f, 0.82f, 0.46f, 0.85f),
                sombraTarjeta = new Color(0.01f, 0.03f, 0.04f, 0.65f),
                fondoBanner = new Color(0.07f, 0.12f, 0.12f, 0.96f),
                bordeBanner = new Color(0.22f, 0.84f, 0.48f, 0.55f),
                acentoPrincipal = new Color(0.28f, 0.90f, 0.54f, 1f),
                acentoSuave = new Color(0.18f, 0.72f, 0.42f, 0.18f),
                textoTitulo = Color.white,
                insigniaFondo = new Color(0.09f, 0.28f, 0.18f, 0.96f),
                insigniaTexto = new Color(0.42f, 0.96f, 0.64f, 1f),
                subTarjetaFondo = fondoSub,
                subTarjetaBorde = new Color(0.24f, 0.34f, 0.38f, 0.42f),
                botonNormal = new Color(0.13f, 0.56f, 0.32f, 1f),
                botonHover = new Color(0.18f, 0.70f, 0.40f, 1f),
                botonPresionado = new Color(0.09f, 0.42f, 0.24f, 1f),
                botonBorde = new Color(0.40f, 0.95f, 0.62f, 0.85f)
            };
        }

        return new TemaResultados
        {
            fondoTarjeta = fondoBase,
            bordeTarjeta = new Color(0.92f, 0.28f, 0.30f, 0.85f),
            sombraTarjeta = new Color(0.02f, 0.01f, 0.02f, 0.65f),
            fondoBanner = new Color(0.11f, 0.08f, 0.10f, 0.96f),
            bordeBanner = new Color(0.94f, 0.32f, 0.34f, 0.55f),
            acentoPrincipal = new Color(0.98f, 0.38f, 0.40f, 1f),
            acentoSuave = new Color(0.86f, 0.24f, 0.26f, 0.18f),
            textoTitulo = Color.white,
            insigniaFondo = new Color(0.32f, 0.10f, 0.12f, 0.96f),
            insigniaTexto = new Color(1f, 0.54f, 0.54f, 1f),
            subTarjetaFondo = fondoSub,
            subTarjetaBorde = new Color(0.36f, 0.25f, 0.28f, 0.42f),
            botonNormal = new Color(0.68f, 0.18f, 0.20f, 1f),
            botonHover = new Color(0.84f, 0.24f, 0.26f, 1f),
            botonPresionado = new Color(0.52f, 0.13f, 0.15f, 1f),
            botonBorde = new Color(1f, 0.48f, 0.48f, 0.85f)
        };
    }

    static RectTransform CrearRect(
        string nombre, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return rt;
    }

    static Image CrearCapaBorde(string nombre, RectTransform parent, Sprite sprite, Color color)
    {
        RectTransform rt = CrearRect(nombre, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static RectTransform CrearSeparador(RectTransform parent, Vector2 pos, float ancho)
    {
        RectTransform rt = CrearRect("Separador", parent,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            pos, new Vector2(ancho, 1.5f));
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.10f);
        img.raycastTarget = false;
        return rt;
    }

    TMP_Text CrearTexto(
        string nombre, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 sizeDelta,
        string contenido, float fontSize, FontStyles estilo, TextAlignmentOptions align, Color color)
    {
        RectTransform rt = CrearRect(nombre, parent, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuenteResultados != null) tmp.font = fuenteResultados;
        tmp.text = contenido;
        tmp.fontSize = fontSize;
        tmp.fontStyle = estilo;
        tmp.alignment = align;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    enum TipoIconoUI
    {
        Victoria,
        Derrota,
        Estrella,
        Reloj,
        Personas,
        Vida,
        Check,
        Pendiente,
        Salida,
        Alerta,
        Reiniciar
    }

    Sprite CrearSpriteRectRedondeado(int size, float radius, float grosorBorde, bool soloBorde)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        float half = (size - 2f) * 0.5f;
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        Vector2 halfBox = new Vector2(half, half);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float d = SdCajaRedondeada(p, halfBox, radius);
                float alfa;
                if (soloBorde)
                {
                    float ext = 1f - Mathf.Clamp01(d + 0.5f);
                    float inte = Mathf.Clamp01(d + grosorBorde + 0.5f);
                    alfa = ext * inte;
                }
                else
                {
                    alfa = 1f - Mathf.Clamp01(d + 0.5f);
                }
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alfa) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        float pad = radius + 2f;
        Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
        recursosVisualesCreados.Add(tex);
        recursosVisualesCreados.Add(sp);
        return sp;
    }

    Sprite CrearSpriteCirculo(int size, bool soloAnillo, float grosorRelativo)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        float aa = 2.4f / size;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float d = p.magnitude - 0.90f;
                if (soloAnillo)
                {
                    d = Mathf.Abs(p.magnitude - (0.90f - grosorRelativo * 0.5f)) - grosorRelativo * 0.5f;
                }
                float alfa = 1f - Mathf.Clamp01((d + aa * 0.5f) / aa);
                byte a = (byte)Mathf.RoundToInt(alfa * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        recursosVisualesCreados.Add(tex);
        recursosVisualesCreados.Add(sp);
        return sp;
    }

    Sprite CrearSpriteIcono(int size, TipoIconoUI tipo)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        float aa = 3.0f / size;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float d = EvaluarSdfIcono(p, tipo);
                float alfa = 1f - Mathf.Clamp01((d + aa * 0.5f) / aa);
                byte a = (byte)Mathf.RoundToInt(alfa * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        recursosVisualesCreados.Add(tex);
        recursosVisualesCreados.Add(sp);
        return sp;
    }

    static float EvaluarSdfIcono(Vector2 p, TipoIconoUI tipo)
    {
        switch (tipo)
        {
            case TipoIconoUI.Check:
            {
                float d1 = SdSegmento(p, new Vector2(-0.50f, -0.02f), new Vector2(-0.14f, -0.38f)) - 0.13f;
                float d2 = SdSegmento(p, new Vector2(-0.14f, -0.38f), new Vector2(0.52f, 0.38f)) - 0.13f;
                return Mathf.Min(d1, d2);
            }
            case TipoIconoUI.Pendiente:
                return Mathf.Abs(p.magnitude - 0.52f) - 0.13f;

            case TipoIconoUI.Victoria:
            {
                float anillo = Mathf.Abs(p.magnitude - 0.80f) - 0.10f;
                float d1 = SdSegmento(p, new Vector2(-0.36f, -0.02f), new Vector2(-0.10f, -0.30f)) - 0.105f;
                float d2 = SdSegmento(p, new Vector2(-0.10f, -0.30f), new Vector2(0.40f, 0.28f)) - 0.105f;
                return Mathf.Min(anillo, Mathf.Min(d1, d2));
            }
            case TipoIconoUI.Derrota:
            {
                float anillo = Mathf.Abs(p.magnitude - 0.80f) - 0.10f;
                float d1 = SdSegmento(p, new Vector2(-0.34f, -0.34f), new Vector2(0.34f, 0.34f)) - 0.105f;
                float d2 = SdSegmento(p, new Vector2(-0.34f, 0.34f), new Vector2(0.34f, -0.34f)) - 0.105f;
                return Mathf.Min(anillo, Mathf.Min(d1, d2));
            }
            case TipoIconoUI.Estrella:
                return SdEstrella5(p, 0.82f, 0.44f);

            case TipoIconoUI.Reloj:
            {
                float anillo = Mathf.Abs(p.magnitude - 0.78f) - 0.105f;
                float m1 = SdSegmento(p, Vector2.zero, new Vector2(0f, 0.44f)) - 0.09f;
                float m2 = SdSegmento(p, Vector2.zero, new Vector2(0.34f, -0.14f)) - 0.09f;
                return Mathf.Min(anillo, Mathf.Min(m1, m2));
            }
            case TipoIconoUI.Personas:
            {
                float p1 = SdPersona(p - new Vector2(-0.28f, 0.05f), 0.78f);
                float p2 = SdPersona(p - new Vector2(0.28f, -0.04f), 0.88f);
                return Mathf.Min(p1, p2);
            }
            case TipoIconoUI.Vida:
            {
                float c1 = (p - new Vector2(-0.26f, 0.22f)).magnitude - 0.32f;
                float c2 = (p - new Vector2(0.26f, 0.22f)).magnitude - 0.32f;
                float tri = SdTriangulo(p, new Vector2(-0.56f, 0.08f), new Vector2(0.56f, 0.08f), new Vector2(0f, -0.62f));
                return Mathf.Min(tri, Mathf.Min(c1, c2));
            }
            case TipoIconoUI.Salida:
            {
                float marcoTop = SdSegmento(p, new Vector2(0.05f, 0.66f), new Vector2(0.64f, 0.66f)) - 0.09f;
                float marcoDer = SdSegmento(p, new Vector2(0.64f, 0.66f), new Vector2(0.64f, -0.66f)) - 0.09f;
                float marcoBot = SdSegmento(p, new Vector2(0.05f, -0.66f), new Vector2(0.64f, -0.66f)) - 0.09f;
                float flecha = SdSegmento(p, new Vector2(-0.68f, 0f), new Vector2(0.20f, 0f)) - 0.095f;
                float punta = SdTriangulo(p, new Vector2(-0.04f, 0.26f), new Vector2(0.34f, 0f), new Vector2(-0.04f, -0.26f));
                return Mathf.Min(Mathf.Min(marcoTop, marcoDer), Mathf.Min(marcoBot, Mathf.Min(flecha, punta)));
            }
            case TipoIconoUI.Alerta:
            {
                float tri = SdTriangulo(p, new Vector2(0f, 0.74f), new Vector2(0.76f, -0.60f), new Vector2(-0.76f, -0.60f)) - 0.07f;
                float barra = SdSegmento(p, new Vector2(0f, 0.28f), new Vector2(0f, -0.14f)) - 0.085f;
                float punto = (p - new Vector2(0f, -0.38f)).magnitude - 0.085f;
                return Mathf.Max(tri, -Mathf.Min(barra, punto));
            }
            case TipoIconoUI.Reiniciar:
            {
                float ang = Mathf.Atan2(p.y, p.x);
                bool enHueco = ang > -0.38f && ang < 0.68f;
                float arco = enHueco ? 1f : Mathf.Abs(p.magnitude - 0.58f) - 0.11f;
                float punta = SdTriangulo(p, new Vector2(0.28f, 0.23f), new Vector2(0.62f, 0.50f), new Vector2(0.63f, 0.14f));
                return Mathf.Min(arco, punta);
            }
            default:
                return 1f;
        }
    }

    static float SdPersona(Vector2 p, float s)
    {
        float cabeza = (p - new Vector2(0f, 0.36f * s)).magnitude - 0.23f * s;
        float cuerpo = SdCajaRedondeada(p - new Vector2(0f, -0.26f * s), new Vector2(0.34f * s, 0.26f * s), 0.20f * s);
        return Mathf.Min(cabeza, cuerpo);
    }

    static float SdSegmento(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float denom = Mathf.Max(0.0001f, Vector2.Dot(ba, ba));
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / denom);
        return (pa - ba * h).magnitude;
    }

    static float SdCajaRedondeada(Vector2 p, Vector2 halfSize, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(r, r);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - r;
    }

    static float SdTriangulo(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0;
        Vector2 e1 = p2 - p1;
        Vector2 e2 = p0 - p2;
        Vector2 v0 = p - p0;
        Vector2 v1 = p - p1;
        Vector2 v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(0.0001f, Vector2.Dot(e0, e0)));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(0.0001f, Vector2.Dot(e1, e1)));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(0.0001f, Vector2.Dot(e2, e2)));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d0 = new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x));
        Vector2 d1 = new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x));
        Vector2 d2 = new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x));
        Vector2 d = new Vector2(Mathf.Min(d0.x, Mathf.Min(d1.x, d2.x)), Mathf.Min(d0.y, Mathf.Min(d1.y, d2.y)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    static float SdEstrella5(Vector2 p, float r, float rf)
    {
        Vector2 k1 = new Vector2(0.809016994375f, -0.587785252292f);
        Vector2 k2 = new Vector2(-k1.x, k1.y);
        p.x = Mathf.Abs(p.x);
        p -= 2f * Mathf.Max(Vector2.Dot(k1, p), 0f) * k1;
        p -= 2f * Mathf.Max(Vector2.Dot(k2, p), 0f) * k2;
        p.x = Mathf.Abs(p.x);
        p.y -= r;
        Vector2 ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0f, 1f);
        float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0f, r);
        return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
    }

    void LiberarRecursosVisuales()
    {
        for (int i = 0; i < recursosVisualesCreados.Count; i++)
        {
            if (recursosVisualesCreados[i] != null)
            {
                Destroy(recursosVisualesCreados[i]);
            }
        }
        recursosVisualesCreados.Clear();
    }

    #endregion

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
