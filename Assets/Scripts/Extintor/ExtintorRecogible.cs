// DEFENSA: Representa un extintor que el jugador puede recoger con la tecla de interaccion.
// Interactuar entrega la carga al SistemaExtintor y oculta el objeto para evitar recogerlo dos veces.
using UnityEngine;

/// <summary>
/// Extintor fisico recogible mediante el sistema centralizado IInteractuable (tecla E).
/// </summary>
public class ExtintorRecogible : MonoBehaviour, IInteractuable
{
    // Variable visible en el Inspector que guarda capacidad carga para configurar el sistema.
    [SerializeField] float capacidadCarga = 100f;
    // Variable visible en el Inspector que guarda texto interaccion para configurar el sistema.
    [SerializeField] string textoInteraccion = "[E] Recoger extintor";

    bool recogido;

    // Metodo PuedeInteractuar: agrupa las instrucciones necesarias para esta tarea.
    public bool PuedeInteractuar()
    {
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return !recogido && gameObject.activeInHierarchy;
    }

    // Metodo ObtenerTextoInteraccion: agrupa las instrucciones necesarias para esta tarea.
    public string ObtenerTextoInteraccion()
    {
        // Metodo PuedeInteractuar: agrupa las instrucciones necesarias para esta tarea.
        return PuedeInteractuar() ? textoInteraccion : string.Empty;
    }

    // Metodo Interactuar: realiza esta tarea usando los parametros (GameObject interactor).
    public void Interactuar(GameObject interactor)
    {
        // Comprueba (!PuedeInteractuar() || interactor == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (!PuedeInteractuar() || interactor == null)
        {
            return;
        }

        // Obtiene o agrega un componente de Unity para usar sus propiedades y metodos.
        SistemaExtintor sistema = interactor.GetComponent<SistemaExtintor>();
        // Comprueba (sistema == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (sistema == null)
        {
            return;
        }

        // Comprueba (sistema.TieneExtintor && sistema.PorcentajeCarga >= 0.99f) para ejecutar el bloque solo cuando el estado sea valido.
        if (sistema.TieneExtintor && sistema.PorcentajeCarga >= 0.99f)
        {
            return;
        }

        recogido = true;
        sistema.EquiparExtintor(capacidadCarga);
        gameObject.SetActive(false);
    }
}
