// DEFENSA: Permite al jugador activar manualmente la alarma mediante la tecla E.
// La interaccion informa al GestorEmergencia y queda deshabilitada para no registrar la mision dos veces.
using UnityEngine;

/// <summary>
/// Pulsador de alarma interactivo mediante tecla E.
/// Permite activar la emergencia manualmente o completar la mision del pulsador
/// aunque la emergencia ya haya iniciado automaticamente.
/// </summary>
public class PulsadorAlarma : MonoBehaviour, IInteractuable
{
    // Variable visible en el Inspector que guarda gestor emergencia para configurar el sistema.
    [SerializeField] GestorEmergencia gestorEmergencia;
    // Variable visible en el Inspector que guarda texto prompt antes para configurar el sistema.
    [SerializeField] string textoPromptAntes = "[E] Activar alarma de emergencia";
    // Variable visible en el Inspector que guarda texto prompt durante para configurar el sistema.
    [SerializeField] string textoPromptDurante = "[E] Confirmar pulsador de alarma";

    // Metodo PuedeInteractuar: agrupa las instrucciones necesarias para esta tarea.
    public bool PuedeInteractuar()
    {
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return gestorEmergencia != null && !gestorEmergencia.ActivadaManualmentePorJugador;
    }

    // Metodo ObtenerTextoInteraccion: agrupa las instrucciones necesarias para esta tarea.
    public string ObtenerTextoInteraccion()
    {
        if (!PuedeInteractuar())
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return string.Empty;
        }

        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return gestorEmergencia.EmergenciaIniciada ? textoPromptDurante : textoPromptAntes;
    }

    // Metodo Interactuar: realiza esta tarea usando los parametros (GameObject interactor).
    public void Interactuar(GameObject interactor)
    {
        if (!PuedeInteractuar())
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return;
        }

        gestorEmergencia.ActivarManualmentePorJugador();
    }
}
