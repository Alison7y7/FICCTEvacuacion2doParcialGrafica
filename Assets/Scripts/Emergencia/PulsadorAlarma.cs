using UnityEngine;

/// <summary>
/// Pulsador de alarma interactivo mediante tecla E.
/// Permite activar la emergencia manualmente o completar la mision del pulsador
/// aunque la emergencia ya haya iniciado automaticamente.
/// </summary>
public class PulsadorAlarma : MonoBehaviour, IInteractuable
{
    [SerializeField] GestorEmergencia gestorEmergencia;
    [SerializeField] string textoPromptAntes = "[E] Activar alarma de emergencia";
    [SerializeField] string textoPromptDurante = "[E] Confirmar pulsador de alarma";

    public bool PuedeInteractuar()
    {
        return gestorEmergencia != null && !gestorEmergencia.ActivadaManualmentePorJugador;
    }

    public string ObtenerTextoInteraccion()
    {
        if (!PuedeInteractuar())
        {
            return string.Empty;
        }

        return gestorEmergencia.EmergenciaIniciada ? textoPromptDurante : textoPromptAntes;
    }

    public void Interactuar(GameObject interactor)
    {
        if (!PuedeInteractuar())
        {
            return;
        }

        gestorEmergencia.ActivarManualmentePorJugador();
    }
}
