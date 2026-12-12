using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;
    [SerializeField] InputActionReference accionAgacharse;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float velocidadAgachado = 1.8f;
    [SerializeField] float gravedad = -20f;

    [Header("Agacharse")]
    [SerializeField] float alturaDePie = 1.8f;
    [SerializeField] float alturaAgachado = 1.0f;
    [SerializeField] float alturaCamaraDePie = 1.6f;
    [SerializeField] float alturaCamaraAgachado = 0.9f;
    [SerializeField] float velocidadTransicionAgachado = 10f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    bool estaAgachado;

    public bool EstaAgachado => estaAgachado;

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaDePie = Mathf.Max(alturaDePie, controlador.height);
        if (camara != null)
        {
            alturaCamaraDePie = camara.localPosition.y;
        }
    }

    void OnEnable()
    {
        if (accionMover != null && accionMover.action != null) accionMover.action.Enable();
        if (accionMirar != null && accionMirar.action != null) accionMirar.action.Enable();
        if (accionCorrer != null && accionCorrer.action != null) accionCorrer.action.Enable();
        if (accionAgacharse != null && accionAgacharse.action != null) accionAgacharse.action.Enable();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Mirar();
        ActualizarAgachado();
        Mover();
    }

    void Mirar()
    {
        if (accionMirar == null || accionMirar.action == null || camara == null)
        {
            return;
        }

        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void ActualizarAgachado()
    {
        bool quiereAgacharse = QuiereAgacharse();

        if (quiereAgacharse)
        {
            estaAgachado = true;
        }
        else if (estaAgachado && PuedeLevantarse())
        {
            estaAgachado = false;
        }

        float alturaObjetivo = estaAgachado ? alturaAgachado : alturaDePie;
        controlador.height = Mathf.MoveTowards(controlador.height, alturaObjetivo, velocidadTransicionAgachado * Time.deltaTime);
        controlador.center = new Vector3(0f, controlador.height * 0.5f, 0f);

        if (camara != null)
        {
            float yObjetivo = estaAgachado ? alturaCamaraAgachado : alturaCamaraDePie;
            Vector3 posCam = camara.localPosition;
            posCam.y = Mathf.MoveTowards(posCam.y, yObjetivo, velocidadTransicionAgachado * Time.deltaTime);
            camara.localPosition = posCam;
        }
    }

    bool QuiereAgacharse()
    {
        bool accionPresionada = accionAgacharse != null && accionAgacharse.action != null && accionAgacharse.action.IsPressed();
        bool ctrlPresionado = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
        return accionPresionada || ctrlPresionado;
    }

    bool PuedeLevantarse()
    {
        float distanciaExtra = alturaDePie - controlador.height;
        if (distanciaExtra <= 0.02f)
        {
            return true;
        }

        float radio = Mathf.Max(0.1f, controlador.radius * 0.9f);
        Vector3 inicioEsfera = transform.position + Vector3.up * Mathf.Max(radio, controlador.height - radio);
        int layerJugador = gameObject.layer;
        int mask = ~(1 << 2);
        if (layerJugador >= 0)
        {
            mask &= ~(1 << layerJugador);
        }

        return !Physics.SphereCast(inicioEsfera, radio, Vector3.up, out _, distanciaExtra, mask, QueryTriggerInteraction.Ignore);
    }

    void Mover()
    {
        Vector2 entrada = accionMover != null && accionMover.action != null ? accionMover.action.ReadValue<Vector2>() : Vector2.zero;

        float velocidad;
        if (estaAgachado)
        {
            velocidad = velocidadAgachado;
        }
        else
        {
            bool corriendo = accionCorrer != null && accionCorrer.action != null && accionCorrer.action.IsPressed();
            velocidad = corriendo ? velocidadCorrer : velocidadCaminar;
        }

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}
