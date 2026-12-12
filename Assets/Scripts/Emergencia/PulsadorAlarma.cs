using UnityEngine;

/// <summary>
/// Pulsador de alarma interactivo mediante tecla E.
/// Activa la emergencia de forma manual y registra la accion del jugador.
/// </summary>
public class PulsadorAlarma : MonoBehaviour, IInteractuable
{
    [SerializeField] GestorEmergencia gestorEmergencia;
    [SerializeField] string textoPrompt = "[E] Activar alarma de emergencia";

    public bool PuedeInteractuar()
    {
        return gestorEmergencia != null && !gestorEmergencia.EmergenciaIniciada;
    }

    public string ObtenerTextoInteraccion()
    {
        return PuedeInteractuar() ? textoPrompt : string.Empty;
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
