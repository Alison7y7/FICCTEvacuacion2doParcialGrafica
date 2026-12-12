using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla los indicadores del HUD: extintor equipado, carga, postura, alertas de humo/fuego,
/// lista de misiones y estado dinamico de la ruta de evacuacion.
/// </summary>
public class HudEmergencia : MonoBehaviour
{
    [Header("Sistemas")]
    [SerializeField] SistemaExtintor sistemaExtintor;
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] HumoAmbiente humoAmbiente;
    [SerializeField] GestorMisiones gestorMisiones;

    [Header("Elementos UI Extintor y Postura")]
    [SerializeField] TMP_Text textoExtintorEstado;
    [SerializeField] Slider barraExtintor;
    [SerializeField] TMP_Text textoExtintorPorcentaje;
    [SerializeField] TMP_Text textoPostura;
    [SerializeField] TMP_Text textoPeligroHumo;
    [SerializeField] TMP_Text textoFuegoGrande;

    [Header("Elementos UI Misiones y Ruta")]
    [SerializeField] TMP_Text textoMisionAlarma;
    [SerializeField] TMP_Text textoMisionRescate;
    [SerializeField] TMP_Text textoObjetivoPatio;
    [SerializeField] TMP_Text textoEstadoRuta;
    [SerializeField] TMP_Text textoNotificacionMision;
    [SerializeField] float duracionNotificacion = 3.5f;

    float finNotificacion;

    void OnEnable()
    {
        if (gestorMisiones != null)
        {
            gestorMisiones.AlCambiarProgreso += RefrescarMisiones;
            gestorMisiones.AlCompletarMision += MostrarNotificacionMision;
        }
    }

    void OnDisable()
    {
        if (gestorMisiones != null)
        {
            gestorMisiones.AlCambiarProgreso -= RefrescarMisiones;
            gestorMisiones.AlCompletarMision -= MostrarNotificacionMision;
        }
    }

    void Start()
    {
        if (textoNotificacionMision != null)
        {
            textoNotificacionMision.gameObject.SetActive(false);
        }
        RefrescarMisiones();
    }

    void Update()
    {
        ActualizarExtintor();
        ActualizarPostura();
        ActualizarAlertas();
        ActualizarTemporizadorNotificacion();
    }

    void ActualizarExtintor()
    {
        if (sistemaExtintor == null)
        {
            return;
        }

        bool equipado = sistemaExtintor.TieneExtintor;
        float pct = sistemaExtintor.PorcentajeCarga;

        if (textoExtintorEstado != null)
        {
            textoExtintorEstado.text = equipado
                ? (pct > 0f ? "Extintor: Equipado (Clic Izq)" : "Extintor: Vacio (Busca otro)")
                : "Extintor: Sin equipar";
        }

        if (barraExtintor != null)
        {
            barraExtintor.gameObject.SetActive(equipado);
            barraExtintor.value = pct;
        }

        if (textoExtintorPorcentaje != null)
        {
            textoExtintorPorcentaje.gameObject.SetActive(equipado);
            textoExtintorPorcentaje.text = Mathf.RoundToInt(pct * 100f) + "%";
        }
    }

    void ActualizarPostura()
    {
        if (textoPostura == null || controlador == null)
        {
            return;
        }

        bool agachado = controlador.EstaAgachado;
        textoPostura.text = agachado ? "Postura: AGACHADO [Ctrl]" : "Postura: De pie [Ctrl]";
        textoPostura.color = agachado ? new Color(0.45f, 0.95f, 0.95f) : new Color(0.85f, 0.85f, 0.85f);
    }

    void ActualizarAlertas()
    {
        if (textoPeligroHumo != null && humoAmbiente != null)
        {
            bool enHumo = humoAmbiente.JugadorEnZonaHumo;
            if (textoPeligroHumo.gameObject.activeSelf != enHumo)
            {
                textoPeligroHumo.gameObject.SetActive(enHumo);
            }
        }

        if (textoFuegoGrande != null && sistemaExtintor != null)
        {
            bool fuegoGrande = sistemaExtintor.MostrarAvisoFuegoGrande;
            if (textoFuegoGrande.gameObject.activeSelf != fuegoGrande)
            {
                textoFuegoGrande.gameObject.SetActive(fuegoGrande);
            }
        }
    }

    public void RefrescarMisiones()
    {
        if (gestorMisiones == null)
        {
            return;
        }

        if (textoMisionAlarma != null)
        {
            bool ok = gestorMisiones.MisionAlarmaCompletada;
            textoMisionAlarma.text = ok
                ? "[OK] Pulsador de alarma activado"
                : "[ ] Activar pulsador de alarma [E]";
            textoMisionAlarma.color = ok ? new Color(0.45f, 0.95f, 0.55f) : Color.white;
        }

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

        if (textoObjetivoPatio != null)
        {
            bool ok = gestorMisiones.JugadorEnPuntoEncuentro;
            textoObjetivoPatio.text = ok
                ? "[OK] En punto de encuentro"
                : "[ ] Llegar al punto de encuentro";
            textoObjetivoPatio.color = ok ? new Color(0.45f, 0.95f, 0.55f) : new Color(0.90f, 0.92f, 0.98f);
        }

        if (textoEstadoRuta != null)
        {
            bool bloq = gestorMisiones.RutaPrincipalBloqueada;
            textoEstadoRuta.text = bloq
                ? "Ruta principal: BLOQUEADA -> Usa Salida Emergencia"
                : "Ruta de evacuacion: Salidas habilitadas";
            textoEstadoRuta.color = bloq ? new Color(1f, 0.55f, 0.25f) : new Color(0.75f, 0.95f, 0.80f);
        }
    }

    void MostrarNotificacionMision(string mensaje)
    {
        if (textoNotificacionMision == null || string.IsNullOrEmpty(mensaje))
        {
            return;
        }

        textoNotificacionMision.text = mensaje;
        textoNotificacionMision.gameObject.SetActive(true);
        finNotificacion = Time.time + duracionNotificacion;
    }

    void ActualizarTemporizadorNotificacion()
    {
        if (textoNotificacionMision != null && textoNotificacionMision.gameObject.activeSelf && Time.time >= finNotificacion)
        {
            textoNotificacionMision.gameObject.SetActive(false);
        }
    }
}
