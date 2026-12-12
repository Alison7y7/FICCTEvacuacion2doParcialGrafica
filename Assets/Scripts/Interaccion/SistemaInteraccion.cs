using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sistema centralizado de interaccion mediante Raycast desde la camara del jugador
/// usando el New Input System (accion Interact / tecla E).
/// </summary>
public class SistemaInteraccion : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionInteractuar;
    [SerializeField] TMP_Text textoPrompt;

    [Header("Configuracion de Raycast")]
    [SerializeField] float distanciaInteraccion = 3.2f;
    [SerializeField] LayerMask capasInteraccion = ~0;

    IInteractuable interactuableActual;

    void Reset()
    {
        int layerJugador = LayerMask.NameToLayer("Jugador");
        int mask = ~(1 << 2); // Excluir Ignore Raycast
        if (layerJugador >= 0)
        {
            mask &= ~(1 << layerJugador);
        }
        capasInteraccion = mask;
    }

    void OnEnable()
    {
        if (accionInteractuar != null && accionInteractuar.action != null)
        {
            accionInteractuar.action.Enable();
        }
        ActualizarPrompt(null);
    }

    void OnDisable()
    {
        ActualizarPrompt(null);
    }

    void Update()
    {
        DetectarInteractuable();

        if (interactuableActual != null && PresionoInteractuar())
        {
            interactuableActual.Interactuar(gameObject);
            DetectarInteractuable();
        }
    }

    void DetectarInteractuable()
    {
        interactuableActual = null;
        if (camara == null)
        {
            ActualizarPrompt(null);
            return;
        }

        Ray ray = new Ray(camara.position, camara.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, distanciaInteraccion, capasInteraccion, QueryTriggerInteraction.Ignore))
        {
            IInteractuable candidato = hit.collider.GetComponentInParent<IInteractuable>();
            if (candidato != null && candidato.PuedeInteractuar())
            {
                interactuableActual = candidato;
            }
        }

        ActualizarPrompt(interactuableActual);
    }

    bool PresionoInteractuar()
    {
        if (accionInteractuar != null && accionInteractuar.action != null)
        {
            // WasPressedThisFrame responde de inmediato al pulsar E aunque el asset tenga Hold configurado.
            return accionInteractuar.action.WasPressedThisFrame();
        }

        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }

    void ActualizarPrompt(IInteractuable interactuable)
    {
        if (textoPrompt == null)
        {
            return;
        }

        if (interactuable == null)
        {
            if (textoPrompt.gameObject.activeSelf)
            {
                textoPrompt.gameObject.SetActive(false);
            }
            return;
        }

        string texto = interactuable.ObtenerTextoInteraccion();
        if (string.IsNullOrEmpty(texto))
        {
            if (textoPrompt.gameObject.activeSelf)
            {
                textoPrompt.gameObject.SetActive(false);
            }
            return;
        }

        if (!textoPrompt.gameObject.activeSelf)
        {
            textoPrompt.gameObject.SetActive(true);
        }

        if (textoPrompt.text != texto)
        {
            textoPrompt.text = texto;
        }
    }
}
