using UnityEngine;

/// <summary>
/// Extintor fisico recogible mediante el sistema centralizado IInteractuable (tecla E).
/// </summary>
public class ExtintorRecogible : MonoBehaviour, IInteractuable
{
    [SerializeField] float capacidadCarga = 100f;
    [SerializeField] string textoInteraccion = "[E] Recoger extintor";

    bool recogido;

    public bool PuedeInteractuar()
    {
        return !recogido && gameObject.activeInHierarchy;
    }

    public string ObtenerTextoInteraccion()
    {
        return PuedeInteractuar() ? textoInteraccion : string.Empty;
    }

    public void Interactuar(GameObject interactor)
    {
        if (!PuedeInteractuar() || interactor == null)
        {
            return;
        }

        SistemaExtintor sistema = interactor.GetComponent<SistemaExtintor>();
        if (sistema == null)
        {
            return;
        }

        if (sistema.TieneExtintor && sistema.PorcentajeCarga >= 0.99f)
        {
            return;
        }

        recogido = true;
        sistema.EquiparExtintor(capacidadCarga);
        gameObject.SetActive(false);
    }
}
