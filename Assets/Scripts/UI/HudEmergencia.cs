// DEFENSA: Actualiza en pantalla tiempo, estado, vida, extintor, ruta y progreso de misiones.
// Las referencias TMP_Text y Slider apuntan a los elementos visuales; solo se cambia su contenido.
// RefrescarMisiones consulta al GestorMisiones y colorea cada objetivo cuando se completa.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla los indicadores del HUD durante la partida:
/// cronometro, estado de emergencia, extintor, carga, postura, alertas, misiones y ruta bloqueada.
/// </summary>
public class HudEmergencia : MonoBehaviour
{
    [Header("Sistemas")]
    // Variable editable en el Inspector que guarda sistema extintor para configurar este sistema.
    [SerializeField] SistemaExtintor sistemaExtintor;
    // Variable editable en el Inspector que guarda controlador para configurar este sistema.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Variable editable en el Inspector que guarda humo ambiente para configurar este sistema.
    [SerializeField] HumoAmbiente humoAmbiente;
    // Variable editable en el Inspector que guarda gestor misiones para configurar este sistema.
    [SerializeField] GestorMisiones gestorMisiones;
    // Variable editable en el Inspector que guarda gestor partida para configurar este sistema.
    [SerializeField] GestorPartida gestorPartida;

    [Header("Elementos UI Estado Partida")]
    // Variable editable en el Inspector que guarda texto estado partida para configurar este sistema.
    [SerializeField] TMP_Text textoEstadoPartida;
    // Variable editable en el Inspector que guarda texto cronometro para configurar este sistema.
    [SerializeField] TMP_Text textoCronometro;
    // Variable editable en el Inspector que guarda texto aviso objetivos patio para configurar este sistema.
    [SerializeField] TMP_Text textoAvisoObjetivosPatio;

    [Header("Elementos UI Extintor y Postura")]
    // Variable editable en el Inspector que guarda texto extintor estado para configurar este sistema.
    [SerializeField] TMP_Text textoExtintorEstado;
    // Variable editable en el Inspector que guarda barra extintor para configurar este sistema.
    [SerializeField] Slider barraExtintor;
    // Variable editable en el Inspector que guarda texto extintor porcentaje para configurar este sistema.
    [SerializeField] TMP_Text textoExtintorPorcentaje;
    // Variable editable en el Inspector que guarda texto postura para configurar este sistema.
    [SerializeField] TMP_Text textoPostura;
    // Variable editable en el Inspector que guarda texto peligro humo para configurar este sistema.
    [SerializeField] TMP_Text textoPeligroHumo;
    // Variable editable en el Inspector que guarda texto fuego grande para configurar este sistema.
    [SerializeField] TMP_Text textoFuegoGrande;

    [Header("Elementos UI Misiones y Ruta")]
    // Variable editable en el Inspector que guarda texto mision alarma para configurar este sistema.
    [SerializeField] TMP_Text textoMisionAlarma;
    // Variable editable en el Inspector que guarda texto mision rescate para configurar este sistema.
    [SerializeField] TMP_Text textoMisionRescate;
    // Variable editable en el Inspector que guarda texto mision decano para configurar este sistema.
    [SerializeField] TMP_Text textoMisionDecano;
    // Variable editable en el Inspector que guarda texto mision docentes para configurar este sistema.
    [SerializeField] TMP_Text textoMisionDocentes;
    // Variable editable en el Inspector que guarda texto mision auxiliares para configurar este sistema.
    [SerializeField] TMP_Text textoMisionAuxiliares;
    // Variable editable en el Inspector que guarda texto mision desorientados para configurar este sistema.
    [SerializeField] TMP_Text textoMisionDesorientados;
    // Variable editable en el Inspector que guarda texto resumen ayuda para configurar este sistema.
    [SerializeField] TMP_Text textoResumenAyuda;
    // Variable editable en el Inspector que guarda texto objetivo patio para configurar este sistema.
    [SerializeField] TMP_Text textoObjetivoPatio;
    // Variable editable en el Inspector que guarda texto estado ruta para configurar este sistema.
    [SerializeField] TMP_Text textoEstadoRuta;
    // Variable editable en el Inspector que guarda texto notificacion mision para configurar este sistema.
    [SerializeField] TMP_Text textoNotificacionMision;
    // Variable editable en el Inspector que guarda duracion notificacion para configurar este sistema.
    [SerializeField] float duracionNotificacion = 3.5f;

    float finNotificacion;

    bool hudOcultoPorFinPartida;

    // Unity llama OnEnable al activar el componente; aqui se conectan eventos y referencias temporales.
    void OnEnable()
    {
        if (gestorMisiones != null)
        {
            gestorMisiones.AlCambiarProgreso += RefrescarMisiones;
            gestorMisiones.AlCompletarMision += MostrarNotificacionMision;
        }
        if (gestorPartida != null)
        {
            gestorPartida.AlCambiarEstadoPartida += OnCambiarEstadoPartida;
        }
    }

    // Unity llama OnDisable al desactivar el componente; aqui se desconectan eventos para evitar llamadas duplicadas.
    void OnDisable()
    {
        if (gestorMisiones != null)
        {
            gestorMisiones.AlCambiarProgreso -= RefrescarMisiones;
            gestorMisiones.AlCompletarMision -= MostrarNotificacionMision;
        }
        if (gestorPartida != null)
        {
            gestorPartida.AlCambiarEstadoPartida -= OnCambiarEstadoPartida;
        }
    }

    void OnCambiarEstadoPartida(EstadoPartida nuevoEstado)
    {
        if (nuevoEstado == EstadoPartida.Victoria || nuevoEstado == EstadoPartida.Derrota)
        {
            OcultarHudPorFinPartida();
        }
    }

    /// <summary>
    /// Oculta indicadores de juego y advertencias de humo/fuego cuando aparece la pantalla de resultados.
    /// </summary>
    public void OcultarHudPorFinPartida()
    {
        hudOcultoPorFinPartida = true;
        if (textoPeligroHumo != null) textoPeligroHumo.gameObject.SetActive(false);
        if (textoFuegoGrande != null) textoFuegoGrande.gameObject.SetActive(false);
        if (textoAvisoObjetivosPatio != null) textoAvisoObjetivosPatio.gameObject.SetActive(false);
        if (textoNotificacionMision != null) textoNotificacionMision.gameObject.SetActive(false);
    }

    // Unity llama Start una vez antes del primer frame; aqui se prepara el estado inicial.
    void Start()
    {
        // Comprueba la condicion (textoNotificacionMision != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoNotificacionMision != null)
        {
            textoNotificacionMision.gameObject.SetActive(false);
        }
        if (textoAvisoObjetivosPatio != null)
        {
            textoAvisoObjetivosPatio.gameObject.SetActive(false);
        }
        RefrescarMisiones();
    }

    // Unity llama Update en cada frame; aqui se actualiza el comportamiento que cambia durante la partida.
    void Update()
    {
        if (gestorPartida != null && gestorPartida.PartidaFinalizada)
        {
            if (!hudOcultoPorFinPartida)
            {
                OcultarHudPorFinPartida();
            }
            return;
        }

        ActualizarEstadoYCronometro();
        ActualizarExtintor();
        ActualizarPostura();
        ActualizarAlertas();
        ActualizarTemporizadorNotificacion();
    }

    // Metodo ActualizarEstadoYCronometro: agrupa las instrucciones necesarias para realizar esta tarea.
    void ActualizarEstadoYCronometro()
    {
        // Comprueba la condicion (gestorPartida == null) antes de ejecutar este bloque y evita estados no validos.
        if (gestorPartida == null)
        {
            return;
        }

        // Comprueba la condicion (textoCronometro != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoCronometro != null)
        {
            textoCronometro.text = "Tiempo: " + GestorPartida.FormatearTiempo(gestorPartida.TiempoEvacuacion);
        }

        // Comprueba la condicion (textoEstadoPartida != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoEstadoPartida != null)
        {
            // Selecciona una rama de comportamiento segun el valor de gestorPartida.EstadoActual.
            switch (gestorPartida.EstadoActual)
            {
                case EstadoPartida.Preparacion:
                    textoEstadoPartida.text = "Estado: Normal (Explora o activa alarma [E])";
                    textoEstadoPartida.color = new Color(0.75f, 0.95f, 0.80f);
                    break;
                case EstadoPartida.Emergencia:
                    textoEstadoPartida.text = "Estado: EMERGENCIA EN CURSO";
                    textoEstadoPartida.color = new Color(1f, 0.50f, 0.30f);
                    break;
                case EstadoPartida.Victoria:
                    textoEstadoPartida.text = "Estado: SIMULACRO EXITOSO";
                    textoEstadoPartida.color = new Color(0.45f, 1f, 0.55f);
                    break;
                case EstadoPartida.Derrota:
                    textoEstadoPartida.text = "Estado: SIMULACRO FALLIDO";
                    textoEstadoPartida.color = new Color(1f, 0.35f, 0.35f);
                    break;
            }
        }

        if (textoAvisoObjetivosPatio != null)
        {
            string aviso = gestorPartida.ObtenerMensajePendientesEnPatio();
            bool mostrar = !string.IsNullOrEmpty(aviso);
            // Comprueba la condicion (textoAvisoObjetivosPatio.gameObject.activeSelf != mostrar) antes de ejecutar este bloque y evita estados no validos.
            if (textoAvisoObjetivosPatio.gameObject.activeSelf != mostrar)
            {
                textoAvisoObjetivosPatio.gameObject.SetActive(mostrar);
            }
            // Comprueba la condicion (mostrar && textoAvisoObjetivosPatio.text != aviso) antes de ejecutar este bloque y evita estados no validos.
            if (mostrar && textoAvisoObjetivosPatio.text != aviso)
            {
                textoAvisoObjetivosPatio.text = aviso;
            }
        }
    }

    // Metodo ActualizarExtintor: agrupa las instrucciones necesarias para realizar esta tarea.
    void ActualizarExtintor()
    {
        // Comprueba la condicion (sistemaExtintor == null) antes de ejecutar este bloque y evita estados no validos.
        if (sistemaExtintor == null)
        {
            return;
        }

        bool equipado = sistemaExtintor.TieneExtintor;
        float pct = sistemaExtintor.PorcentajeCarga;

        // Comprueba la condicion (textoExtintorEstado != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoExtintorEstado != null)
        {
            textoExtintorEstado.text = equipado
                ? (pct > 0f ? "Extintor: Equipado (Clic Izq)" : "Extintor: Vacio (Busca otro)")
                : "Extintor: Sin equipar";
        }

        // Comprueba la condicion (barraExtintor != null) antes de ejecutar este bloque y evita estados no validos.
        if (barraExtintor != null)
        {
            barraExtintor.gameObject.SetActive(equipado);
            barraExtintor.value = pct;
        }

        // Comprueba la condicion (textoExtintorPorcentaje != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoExtintorPorcentaje != null)
        {
            textoExtintorPorcentaje.gameObject.SetActive(equipado);
            // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
            textoExtintorPorcentaje.text = Mathf.RoundToInt(pct * 100f) + "%";
        }
    }

    // Metodo ActualizarPostura: agrupa las instrucciones necesarias para realizar esta tarea.
    void ActualizarPostura()
    {
        // Comprueba la condicion (textoPostura == null || controlador == null) antes de ejecutar este bloque y evita estados no validos.
        if (textoPostura == null || controlador == null)
        {
            return;
        }

        bool agachado = controlador.EstaAgachado;
        string vista = controlador.EnTerceraPersona ? "3P [G]" : "1P [G]";
        textoPostura.text = agachado ? $"AGACHADO [Ctrl] | {vista}" : $"De pie [Ctrl] | {vista}";
        textoPostura.color = agachado ? new Color(0.45f, 0.95f, 0.95f) : new Color(0.85f, 0.85f, 0.85f);
    }

    // Metodo ActualizarAlertas: agrupa las instrucciones necesarias para realizar esta tarea.
    void ActualizarAlertas()
    {
        // Comprueba la condicion (textoPeligroHumo != null && humoAmbiente != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoPeligroHumo != null && humoAmbiente != null)
        {
            bool enHumo = humoAmbiente.JugadorEnZonaHumo;
            // Comprueba la condicion (textoPeligroHumo.gameObject.activeSelf != enHumo) antes de ejecutar este bloque y evita estados no validos.
            if (textoPeligroHumo.gameObject.activeSelf != enHumo)
            {
                textoPeligroHumo.gameObject.SetActive(enHumo);
            }
        }

        // Comprueba la condicion (textoFuegoGrande != null && sistemaExtintor != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoFuegoGrande != null && sistemaExtintor != null)
        {
            bool fuegoGrande = sistemaExtintor.MostrarAvisoFuegoGrande;
            // Comprueba la condicion (textoFuegoGrande.gameObject.activeSelf != fuegoGrande) antes de ejecutar este bloque y evita estados no validos.
            if (textoFuegoGrande.gameObject.activeSelf != fuegoGrande)
            {
                textoFuegoGrande.gameObject.SetActive(fuegoGrande);
            }
        }
    }

    // Metodo RefrescarMisiones: agrupa las instrucciones necesarias para realizar esta tarea.
    public void RefrescarMisiones()
    {
        // Comprueba la condicion (gestorMisiones == null) antes de ejecutar este bloque y evita estados no validos.
        if (gestorMisiones == null)
        {
            return;
        }

        // Comprueba la condicion (textoMisionAlarma != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoMisionAlarma != null)
        {
            bool ok = gestorMisiones.MisionAlarmaCompletada;
            textoMisionAlarma.text = ok
                ? "[OK] Pulsador de alarma activado"
                : "[ ] Activar pulsador de alarma [E]";
            textoMisionAlarma.color = ok ? new Color(0.45f, 0.95f, 0.55f) : Color.white;
        }

        // Comprueba la condicion (textoMisionRescate != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoMisionRescate != null)
        {
            bool ok = gestorMisiones.MisionRescateCompletada;
            int resc = gestorMisiones.PersonasRescatadas;
            int tot = gestorMisiones.TotalPersonasARescatar;
            textoMisionRescate.text = ok
                ? $"[OK] Personas rescatadas: {resc}/{tot}"
                : $"[ ] Rescatar personas: {resc}/{tot}";
            textoMisionRescate.color = ok ? new Color(0.45f, 0.95f, 0.55f) : Color.white;
        }

        ActualizarLinea(textoMisionDecano, "Rescatar al decano", gestorMisiones.DecanosRescatados, 1);
        ActualizarLinea(textoMisionDocentes, "Rescatar docentes", gestorMisiones.DocentesRescatados, 4);
        ActualizarLinea(textoMisionAuxiliares, "Rescatar auxiliares", gestorMisiones.AuxiliaresRescatados, 4);
        ActualizarLinea(textoMisionDesorientados, "Guiar desorientados", gestorMisiones.DesorientadosEvacuados, 2);
        // Comprueba la condicion (textoResumenAyuda != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoResumenAyuda != null)
        {
            textoResumenAyuda.text = $"Ayudadas {gestorMisiones.PersonasAyudadas}/11   |   Puntos {gestorMisiones.PuntajeTotalObtenido}/2700";
        }

        // Comprueba la condicion (textoObjetivoPatio != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoObjetivoPatio != null)
        {
            bool ok = gestorMisiones.JugadorEnPuntoEncuentro;
            textoObjetivoPatio.text = ok
                ? "[OK] En punto de encuentro"
                : "[ ] Llegar al punto de encuentro";
            textoObjetivoPatio.color = ok ? new Color(0.45f, 0.95f, 0.55f) : new Color(0.90f, 0.92f, 0.98f);
        }

        // Comprueba la condicion (textoEstadoRuta != null) antes de ejecutar este bloque y evita estados no validos.
        if (textoEstadoRuta != null)
        {
            bool bloq = gestorMisiones.RutaPrincipalBloqueada;
            textoEstadoRuta.text = bloq
                ? "Ruta principal: BLOQUEADA -> Usa Salida Emergencia"
                : "Ruta de evacuacion: Salidas habilitadas";
            textoEstadoRuta.color = bloq ? new Color(1f, 0.55f, 0.25f) : new Color(0.75f, 0.95f, 0.80f);
        }
    }

    // Metodo ActualizarLinea: ejecuta esta parte del sistema usando los parametros recibidos (TMP_Text texto, string etiqueta, int actual, int total).
    void ActualizarLinea(TMP_Text texto, string etiqueta, int actual, int total)
    {
        // Comprueba la condicion (texto == null) antes de ejecutar este bloque y evita estados no validos.
        if (texto == null) return;
        bool ok = actual >= total;
        texto.text = $"{(ok ? "[OK]" : "[ ]")} {etiqueta}: {actual}/{total}";
        texto.color = ok ? new Color(0.45f, 0.95f, 0.55f) : Color.white;
    }

    // Metodo MostrarNotificacionMision: ejecuta esta parte del sistema usando los parametros recibidos (string mensaje).
    void MostrarNotificacionMision(string mensaje)
    {
        // Comprueba la condicion (textoNotificacionMision == null || string.IsNullOrEmpty(mensaje)) antes de ejecutar este bloque y evita estados no validos.
        if (textoNotificacionMision == null || string.IsNullOrEmpty(mensaje))
        {
            return;
        }

        textoNotificacionMision.text = mensaje;
        textoNotificacionMision.gameObject.SetActive(true);
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        finNotificacion = Time.time + duracionNotificacion;
    }

    // Metodo ActualizarTemporizadorNotificacion: agrupa las instrucciones necesarias para realizar esta tarea.
    void ActualizarTemporizadorNotificacion()
    {
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        if (textoNotificacionMision != null && textoNotificacionMision.gameObject.activeSelf && Time.time >= finNotificacion)
        {
            textoNotificacionMision.gameObject.SetActive(false);
        }
    }
}
