using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla los nuevos indicadores del HUD: extintor equipado, barra/porcentaje de carga,
/// postura agachada, alerta de peligro por humo y aviso de fuego demasiado grande.
/// </summary>
public class HudEmergencia : MonoBehaviour
{
    [Header("Sistemas")]
    [SerializeField] SistemaExtintor sistemaExtintor;
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] HumoAmbiente humoAmbiente;

    [Header("Elementos UI")]
    [SerializeField] TMP_Text textoExtintorEstado;
    [SerializeField] Slider barraExtintor;
    [SerializeField] TMP_Text textoExtintorPorcentaje;
    [SerializeField] TMP_Text textoPostura;
    [SerializeField] TMP_Text textoPeligroHumo;
    [SerializeField] TMP_Text textoFuegoGrande;

    void Update()
    {
        ActualizarExtintor();
        ActualizarPostura();
        ActualizarAlertas();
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
}
