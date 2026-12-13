// Evita que el jugador salga del area permitida del escenario.
// Cuando cruza el limite, el script lo devuelve a una posicion segura configurada.
using UnityEngine;

// Red de seguridad: si el jugador cae o sale del escenario, vuelve al punto de inicio.
public class LimiteEscenario : MonoBehaviour
{
    // Variable editable en el Inspector que guarda controlador para configurar este sistema.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Variable editable en el Inspector que guarda limites para configurar este sistema.
    [SerializeField] Bounds limites = new Bounds(new Vector3(9f, 5f, 3f), new Vector3(30f, 20f, 20f));

    Vector3 puntoInicio;

    // Unity llama Start una vez antes del primer frame; aqui se prepara el estado inicial.
    void Start()
    {
        puntoInicio = transform.position;
    }

    // Unity llama Update en cada frame; aqui se actualiza el comportamiento que cambia durante la partida.
    void Update()
    {
        // Comprueba la condicion (!limites.Contains(transform.position)) antes de ejecutar este bloque y evita estados no validos.
        if (!limites.Contains(transform.position))
        {
            controlador.Teletransportar(puntoInicio);
            Debug.Log("El jugador volvió al punto de inicio.");
        }
    }

    // Dibuja los límites en la vista Scene cuando el objeto está seleccionado.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireCube(limites.center, limites.size);
    }
}
