// DEFENSA: Busca objetos interactuables frente a la camara mediante un Raycast.
// Si encuentra IInteractuable muestra su etiqueta y, al pulsar E, llama al metodo Interactuar.
// La distancia maxima evita activar objetos que se encuentren demasiado lejos.
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sistema centralizado de interaccion mediante Raycast preciso desde los ojos/camara del jugador
/// usando el New Input System (accion Interact / tecla E), compatible con 1ra y 3ra persona.
/// </summary>
public class SistemaInteraccion : MonoBehaviour
{
    [Header("Referencias")]
    // Variable editable en el Inspector que guarda camara para configurar este sistema.
    [SerializeField] Transform camara;
    // Variable editable en el Inspector que guarda controlador para configurar este sistema.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Variable editable en el Inspector que guarda accion interactuar para configurar este sistema.
    [SerializeField] InputActionReference accionInteractuar;
    // Variable editable en el Inspector que guarda texto prompt para configurar este sistema.
    [SerializeField] TMP_Text textoPrompt;

    // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
    [Header("Configuracion de Raycast")]
    // Variable editable en el Inspector que guarda distancia interaccion para configurar este sistema.
    [SerializeField] float distanciaInteraccion = 3.2f;
    // Variable editable en el Inspector que guarda capas interaccion para configurar este sistema.
    [SerializeField] LayerMask capasInteraccion = ~0;

    IInteractuable interactuableActual;

    // Metodo Reset: agrupa las instrucciones necesarias para realizar esta tarea.
    void Reset()
    {
        int layerJugador = LayerMask.NameToLayer("Jugador");
        // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
        int mask = ~(1 << 2); // Excluir Ignore Raycast
        // Comprueba la condicion (layerJugador >= 0) antes de ejecutar este bloque y evita estados no validos.
        if (layerJugador >= 0)
        {
            mask &= ~(1 << layerJugador);
        }
        capasInteraccion = mask;
    }

    // Unity llama Awake al crear el objeto; aqui se obtienen referencias necesarias antes de comenzar.
    void Awake()
    {
        // Comprueba la condicion (controlador == null) antes de ejecutar este bloque y evita estados no validos.
        if (controlador == null)
        {
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            controlador = GetComponent<ControladorPrimeraPersona>();
        }
    }

    // Unity llama OnEnable al activar el componente; aqui se conectan eventos y referencias temporales.
    void OnEnable()
    {
        if (accionInteractuar != null && accionInteractuar.action != null)
        {
            accionInteractuar.action.Enable();
        }
        ActualizarPrompt(null);
    }

    // Unity llama OnDisable al desactivar el componente; aqui se desconectan eventos para evitar llamadas duplicadas.
    void OnDisable()
    {
        ActualizarPrompt(null);
    }

    // Unity llama Update en cada frame; aqui se actualiza el comportamiento que cambia durante la partida.
    void Update()
    {
        DetectarInteractuable();

        // Comprueba la condicion (interactuableActual != null && PresionoInteractuar()) antes de ejecutar este bloque y evita estados no validos.
        if (interactuableActual != null && PresionoInteractuar())
        {
            interactuableActual.Interactuar(gameObject);
            DetectarInteractuable();
        }
    }

    // Metodo DetectarInteractuable: agrupa las instrucciones necesarias para realizar esta tarea.
    void DetectarInteractuable()
    {
        interactuableActual = null;
        // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
        if (camara == null && controlador == null)
        {
            ActualizarPrompt(null);
            return;
        }

        // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
        Ray ray = controlador != null
            ? controlador.ObtenerRayoApuntado(distanciaInteraccion)
            // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
            : new Ray(camara.position, camara.forward);

        // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
        if (Physics.Raycast(ray, out RaycastHit hit, distanciaInteraccion, capasInteraccion, QueryTriggerInteraction.Ignore))
        {
            IInteractuable candidato = hit.collider.GetComponentInParent<IInteractuable>();
            // Comprueba la condicion (candidato != null && candidato.PuedeInteractuar()) antes de ejecutar este bloque y evita estados no validos.
            if (candidato != null && candidato.PuedeInteractuar())
            {
                interactuableActual = candidato;
            }
        }

        ActualizarPrompt(interactuableActual);
    }

    // Metodo PresionoInteractuar: agrupa las instrucciones necesarias para realizar esta tarea.
    bool PresionoInteractuar()
    {
        if (accionInteractuar != null && accionInteractuar.action != null)
        {
            // WasPressedThisFrame responde de inmediato al pulsar E aunque el asset tenga Hold configurado.
            return accionInteractuar.action.WasPressedThisFrame();
        }

        // Devuelve el resultado al metodo que realizo la llamada y finaliza esta ejecucion.
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }

    // Metodo ActualizarPrompt: ejecuta esta parte del sistema usando los parametros recibidos (IInteractuable interactuable).
    void ActualizarPrompt(IInteractuable interactuable)
    {
        // Comprueba la condicion (textoPrompt == null) antes de ejecutar este bloque y evita estados no validos.
        if (textoPrompt == null)
        {
            return;
        }

        // Comprueba la condicion (interactuable == null) antes de ejecutar este bloque y evita estados no validos.
        if (interactuable == null)
        {
            if (textoPrompt.gameObject.activeSelf)
            {
                textoPrompt.gameObject.SetActive(false);
            }
            return;
        }

        string texto = interactuable.ObtenerTextoInteraccion();
        // Comprueba la condicion (string.IsNullOrEmpty(texto)) antes de ejecutar este bloque y evita estados no validos.
        if (string.IsNullOrEmpty(texto))
        {
            if (textoPrompt.gameObject.activeSelf)
            {
                textoPrompt.gameObject.SetActive(false);
            }
            return;
        }

        // Comprueba la condicion (!textoPrompt.gameObject.activeSelf) antes de ejecutar este bloque y evita estados no validos.
        if (!textoPrompt.gameObject.activeSelf)
        {
            textoPrompt.gameObject.SetActive(true);
        }

        // Comprueba la condicion (textoPrompt.text != texto) antes de ejecutar este bloque y evita estados no validos.
        if (textoPrompt.text != texto)
        {
            textoPrompt.text = texto;
        }
    }
}
