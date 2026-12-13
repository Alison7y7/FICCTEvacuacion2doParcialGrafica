// Controla movimiento, mirada, agachamiento y cambio entre primera y tercera persona.
// La camara usa los ejes de entrada para girar y el CharacterController desplaza al jugador con colisiones.
// Al agacharse se reduce la altura para disminuir la exposicion al humo y pasar por zonas bajas.
using UnityEngine;
using UnityEngine.InputSystem;

// Controla al jugador con CharacterController, vistas 1ra persona (estilo CS con manos y extintor)
// y 3ra persona con tecla G, zoom con rueda del raton, colision de camara y animacion corporal completa.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    // Variable editable en el Inspector que guarda camara para configurar este sistema.
    [SerializeField] Transform camara;
    // Variable editable en el Inspector que guarda pivote vista para configurar este sistema.
    [SerializeField] Transform pivoteVista;
    // Variable editable en el Inspector que guarda accion mover para configurar este sistema.
    [SerializeField] InputActionReference accionMover;
    // Variable editable en el Inspector que guarda accion mirar para configurar este sistema.
    [SerializeField] InputActionReference accionMirar;
    // Variable editable en el Inspector que guarda accion correr para configurar este sistema.
    [SerializeField] InputActionReference accionCorrer;
    // Variable editable en el Inspector que guarda accion agacharse para configurar este sistema.
    [SerializeField] InputActionReference accionAgacharse;
    // Variable editable en el Inspector que guarda sistema extintor para configurar este sistema.
    [SerializeField] SistemaExtintor sistemaExtintor;

    [Header("Modelos del Jugador (1ra y 3ra Persona)")]
    // Variable editable en el Inspector que guarda modelo cuerpo completo para configurar este sistema.
    [SerializeField] GameObject modeloCuerpoCompleto;
    // Variable editable en el Inspector que guarda rig brazos primera persona para configurar este sistema.
    [SerializeField] GameObject rigBrazosPrimeraPersona;
    // Variable editable en el Inspector que guarda extintor tercera persona para configurar este sistema.
    [SerializeField] GameObject extintorTerceraPersona;

    [Header("Velocidades (m/s)")]
    // Variable editable en el Inspector que guarda velocidad caminar para configurar este sistema.
    [SerializeField] float velocidadCaminar = 3.2f;
    // Variable editable en el Inspector que guarda velocidad correr para configurar este sistema.
    [SerializeField] float velocidadCorrer = 5.4f;
    // Variable editable en el Inspector que guarda velocidad agachado para configurar este sistema.
    [SerializeField] float velocidadAgachado = 1.8f;
    // Variable editable en el Inspector que guarda gravedad para configurar este sistema.
    [SerializeField] float gravedad = -20f;

    [Header("Agacharse")]
    // Variable editable en el Inspector que guarda altura de pie para configurar este sistema.
    [SerializeField] float alturaDePie = 1.8f;
    // Variable editable en el Inspector que guarda altura agachado para configurar este sistema.
    [SerializeField] float alturaAgachado = 1.0f;
    // Variable editable en el Inspector que guarda altura camara de pie para configurar este sistema.
    [SerializeField] float alturaCamaraDePie = 1.6f;
    // Variable editable en el Inspector que guarda altura camara agachado para configurar este sistema.
    [SerializeField] float alturaCamaraAgachado = 0.9f;
    // Variable editable en el Inspector que guarda velocidad transicion agachado para configurar este sistema.
    [SerializeField] float velocidadTransicionAgachado = 10f;

    [Header("Mirada y Tercera Persona (Tecla G)")]
    // Variable editable en el Inspector que guarda sensibilidad para configurar este sistema.
    [SerializeField] float sensibilidad = 0.12f;
    // Variable editable en el Inspector que guarda limite vertical para configurar este sistema.
    [SerializeField] float limiteVertical = 85f;
    // Variable editable en el Inspector que guarda distancia tercera persona para configurar este sistema.
    [SerializeField] float distanciaTerceraPersona = 3.0f;
    // Variable editable en el Inspector que guarda distancia minima3 p para configurar este sistema.
    [SerializeField] float distanciaMinima3P = 1.6f;
    // Variable editable en el Inspector que guarda distancia maxima3 p para configurar este sistema.
    [SerializeField] float distanciaMaxima3P = 4.8f;
    // Variable editable en el Inspector que guarda sensibilidad zoom para configurar este sistema.
    [SerializeField] float sensibilidadZoom = 0.25f;
    // Variable editable en el Inspector que guarda desplazamiento lateral3 p para configurar este sistema.
    [SerializeField] float desplazamientoLateral3P = 0.30f;
    // Variable editable en el Inspector que guarda desplazamiento vertical3 p para configurar este sistema.
    [SerializeField] float desplazamientoVertical3P = 0.22f;
    // Variable editable en el Inspector que guarda radio colision camara para configurar este sistema.
    [SerializeField] float radioColisionCamara = 0.22f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    bool estaAgachado;
    bool enTerceraPersona;
    float alturaOjosActual;
    float velocidadHorizontalSuave;
    float faseLocomocion;
    float factorParedFP;
    int maskSinJugador;

    // Cache del modelo corporal completo (3ra persona)
    Transform tpCuerpo;
    Vector3 tpCuerpoPosBase;
    Transform tpTorso;
    Transform tpCabeza;
    Transform tpPiernaIzq;
    Transform tpPiernaDer;
    Transform tpRodillaIzq;
    Transform tpRodillaDer;
    Transform tpBrazoIzq;
    Transform tpBrazoDer;
    Transform tpCodoIzq;
    Transform tpCodoDer;
    Quaternion tpRotBaseBrazoIzq = Quaternion.Euler(0f, 0f, 5f);
    Quaternion tpRotBaseBrazoDer = Quaternion.Euler(0f, 0f, -5f);

    // Cache del rig de manos estilo Counter-Strike (1ra persona)
    Vector3 fpRigPosBase;
    Transform fpBrazoIzq;
    Transform fpBrazoDer;
    Transform fpCodoIzq;
    Transform fpCodoDer;
    Transform fpExtintor;
    Vector3 fpPosBaseBrazoIzq;
    Vector3 fpPosBaseBrazoDer;
    Quaternion fpRotBaseBrazoIzq = Quaternion.identity;
    Quaternion fpRotBaseBrazoDer = Quaternion.identity;
    Vector3 fpPosBaseExtintor;
    Quaternion fpRotBaseExtintor = Quaternion.identity;
    float pesoAgarreExtintorFP;
    float pesoAgachadoFP;

    public bool EstaAgachado => estaAgachado;
    public bool EnTerceraPersona => enTerceraPersona;
    public float DistanciaTerceraPersona => distanciaTerceraPersona;
    public float VelocidadHorizontalActual => velocidadHorizontalSuave;
    public Transform PivoteVista => pivoteVista != null ? pivoteVista : camara;
    public GameObject ModeloCuerpoCompleto => modeloCuerpoCompleto;
    public GameObject RigBrazosPrimeraPersona => rigBrazosPrimeraPersona;

    // Unity llama Awake al crear el objeto; aqui se obtienen referencias necesarias antes de comenzar.
    void Awake()
    {
        // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
        controlador = GetComponent<CharacterController>();
        // Comprueba la condicion (sistemaExtintor == null) antes de ejecutar este bloque y evita estados no validos.
        if (sistemaExtintor == null)
        {
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            sistemaExtintor = GetComponent<SistemaExtintor>();
        }

        alturaDePie = Mathf.Max(alturaDePie, controlador.height);
        if (pivoteVista != null)
        {
            alturaCamaraDePie = pivoteVista.localPosition.y;
        }
        // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
        else if (camara != null)
        {
            alturaCamaraDePie = camara.localPosition.y;
        }
        alturaOjosActual = alturaCamaraDePie;

        int layerJugador = gameObject.layer;
        maskSinJugador = ~(1 << 2);
        // Comprueba la condicion (layerJugador >= 0) antes de ejecutar este bloque y evita estados no validos.
        if (layerJugador >= 0)
        {
            maskSinJugador &= ~(1 << layerJugador);
        }

        CachearRigTerceraPersona();
        CachearRigPrimeraPersona();
        AplicarModoPerspectiva();
    }

    // Unity llama OnEnable al activar el componente; aqui se conectan eventos y referencias temporales.
    void OnEnable()
    {
        // Comprueba la condicion (accionMover != null && accionMover.action != null) accionMover.action.Enable() antes de ejecutar este bloque y evita estados no validos.
        if (accionMover != null && accionMover.action != null) accionMover.action.Enable();
        // Comprueba la condicion (accionMirar != null && accionMirar.action != null) accionMirar.action.Enable() antes de ejecutar este bloque y evita estados no validos.
        if (accionMirar != null && accionMirar.action != null) accionMirar.action.Enable();
        // Comprueba la condicion (accionCorrer != null && accionCorrer.action != null) accionCorrer.action.Enable() antes de ejecutar este bloque y evita estados no validos.
        if (accionCorrer != null && accionCorrer.action != null) accionCorrer.action.Enable();
        // Comprueba la condicion (accionAgacharse != null && accionAgacharse.action != null) accionAgacharse.action.Enable() antes de ejecutar este bloque y evita estados no validos.
        if (accionAgacharse != null && accionAgacharse.action != null) accionAgacharse.action.Enable();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Unity llama OnDisable al desactivar el componente; aqui se desconectan eventos para evitar llamadas duplicadas.
    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Unity llama Update en cada frame; aqui se actualiza el comportamiento que cambia durante la partida.
    void Update()
    {
        ProcesarCambioPerspectivaYZoom();
        Mirar();
        ActualizarAgachado();
        Mover();
    }

    void LateUpdate()
    {
        ActualizarPosicionCamara();
        ActualizarAnimacionPrimeraPersona();
        ActualizarAnimacionTerceraPersona();
    }

    public void AlternarPerspectiva()
    {
        EstablecerTerceraPersona(!enTerceraPersona);
    }

    public void EstablecerTerceraPersona(bool tercera)
    {
        enTerceraPersona = tercera;
        AplicarModoPerspectiva();
        ActualizarPosicionCamara();
    }

    void AplicarModoPerspectiva()
    {
        // Comprueba la condicion (modeloCuerpoCompleto != null) antes de ejecutar este bloque y evita estados no validos.
        if (modeloCuerpoCompleto != null)
        {
            modeloCuerpoCompleto.SetActive(enTerceraPersona);
        }

        // Comprueba la condicion (rigBrazosPrimeraPersona != null) antes de ejecutar este bloque y evita estados no validos.
        if (rigBrazosPrimeraPersona != null)
        {
            rigBrazosPrimeraPersona.SetActive(!enTerceraPersona);
        }

        // Comprueba la condicion (extintorTerceraPersona != null && sistemaExtintor != null) antes de ejecutar este bloque y evita estados no validos.
        if (extintorTerceraPersona != null && sistemaExtintor != null)
        {
            extintorTerceraPersona.SetActive(enTerceraPersona && sistemaExtintor.TieneExtintor);
        }
    }

    void ProcesarCambioPerspectivaYZoom()
    {
        // Comprueba la condicion (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame) antes de ejecutar este bloque y evita estados no validos.
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            AlternarPerspectiva();
        }

        // Comprueba la condicion (enTerceraPersona && Mouse.current != null) antes de ejecutar este bloque y evita estados no validos.
        if (enTerceraPersona && Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                float pasos = Mathf.Sign(scrollY) * Mathf.Min(Mathf.Abs(scrollY), 120f) / 120f;
                distanciaTerceraPersona = Mathf.Clamp(
                    distanciaTerceraPersona - pasos * sensibilidadZoom * 4f,
                    distanciaMinima3P,
                    distanciaMaxima3P);
            }
        }
    }

    void Mirar()
    {
        // Comprueba la condicion (accionMirar == null || accionMirar.action == null) antes de ejecutar este bloque y evita estados no validos.
        if (accionMirar == null || accionMirar.action == null)
        {
            return;
        }

        Transform objetivoPitch = pivoteVista != null ? pivoteVista : camara;
        // Comprueba la condicion (objetivoPitch == null) antes de ejecutar este bloque y evita estados no validos.
        if (objetivoPitch == null)
        {
            return;
        }

        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y el pivote/camara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        objetivoPitch.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void ActualizarAgachado()
    {
        bool quiereAgacharse = QuiereAgacharse();

        // Comprueba la condicion (quiereAgacharse) antes de ejecutar este bloque y evita estados no validos.
        if (quiereAgacharse)
        {
            estaAgachado = true;
        }
        // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (estaAgachado && PuedeLevantarse().
        else if (estaAgachado && PuedeLevantarse())
        {
            estaAgachado = false;
        }

        float alturaObjetivo = estaAgachado ? alturaAgachado : alturaDePie;
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        controlador.height = Mathf.MoveTowards(controlador.height, alturaObjetivo, velocidadTransicionAgachado * Time.deltaTime);
        controlador.center = new Vector3(0f, controlador.height * 0.5f, 0f);

        float yObjetivo = estaAgachado ? alturaCamaraAgachado : alturaCamaraDePie;
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        alturaOjosActual = Mathf.MoveTowards(alturaOjosActual, yObjetivo, velocidadTransicionAgachado * Time.deltaTime);

        if (pivoteVista != null)
        {
            Vector3 p = pivoteVista.localPosition;
            p.y = alturaOjosActual;
            pivoteVista.localPosition = p;
        }
        // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
        else if (camara != null && !enTerceraPersona)
        {
            Vector3 posCam = camara.localPosition;
            posCam.y = alturaOjosActual;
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
        // Comprueba la condicion (distanciaExtra <= 0.02f) antes de ejecutar este bloque y evita estados no validos.
        if (distanciaExtra <= 0.02f)
        {
            return true;
        }

        float radio = Mathf.Max(0.1f, controlador.radius * 0.9f);
        Vector3 inicioEsfera = transform.position + Vector3.up * Mathf.Max(radio, controlador.height - radio);
        return !Physics.SphereCast(inicioEsfera, radio, Vector3.up, out _, distanciaExtra, maskSinJugador, QueryTriggerInteraction.Ignore);
    }

    void Mover()
    {
        Vector2 entrada = accionMover != null && accionMover.action != null ? accionMover.action.ReadValue<Vector2>() : Vector2.zero;

        float velocidad;
        // Comprueba la condicion (estaAgachado) antes de ejecutar este bloque y evita estados no validos.
        if (estaAgachado)
        {
            velocidad = velocidadAgachado;
        }
        else
        {
            bool corriendo = accionCorrer != null && accionCorrer.action != null && accionCorrer.action.IsPressed();
            velocidad = corriendo ? velocidadCorrer : velocidadCaminar;
        }

        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        // Comprueba la condicion (direccion.sqrMagnitude > 1f) antes de ejecutar este bloque y evita estados no validos.
        if (direccion.sqrMagnitude > 1f)
        {
            direccion.Normalize();
        }
        Vector3 movimiento = direccion * velocidad;

        // Comprueba la condicion (controlador.isGrounded && velocidadVertical < 0f) antes de ejecutar este bloque y evita estados no validos.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        Vector3 posAntes = transform.position;
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        controlador.Move(movimiento * Time.deltaTime);
        Vector3 deltaXZ = transform.position - posAntes;
        deltaXZ.y = 0f;

        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        float velRealXZ = Time.deltaTime > 0.0001f ? (deltaXZ.magnitude / Time.deltaTime) : 0f;
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        velocidadHorizontalSuave = Mathf.Lerp(velocidadHorizontalSuave, velRealXZ, Mathf.Clamp01(14f * Time.deltaTime));

        // Comprueba la condicion (velocidadHorizontalSuave > 0.1f) antes de ejecutar este bloque y evita estados no validos.
        if (velocidadHorizontalSuave > 0.1f)
        {
            float freq = (velocidadHorizontalSuave / 0.90f) * Mathf.PI;
            // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
            faseLocomocion += freq * Time.deltaTime;
        }
    }

    void ActualizarPosicionCamara()
    {
        // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
        if (camara == null)
        {
            return;
        }

        Transform pivote = PivoteVista;
        // Comprueba la condicion (!enTerceraPersona) antes de ejecutar este bloque y evita estados no validos.
        if (!enTerceraPersona)
        {
            // Comprueba la condicion (pivoteVista != null) antes de ejecutar este bloque y evita estados no validos.
            if (pivoteVista != null)
            {
                camara.localPosition = Vector3.zero;
                camara.localRotation = Quaternion.identity;
            }
            // Ejecuta esta alternativa cuando la condicion anterior no se cumplio.
            else
            {
                camara.localPosition = new Vector3(0f, alturaOjosActual, 0f);
                camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
            }
            return;
        }

        Vector3 origen = pivote != null ? pivote.position : (transform.position + Vector3.up * alturaOjosActual);
        Quaternion rotVista = Quaternion.Euler(giroVertical, transform.eulerAngles.y, 0f);
        Vector3 offsetLocal = new Vector3(desplazamientoLateral3P, desplazamientoVertical3P, -distanciaTerceraPersona);
        Vector3 vectorDeseado = rotVista * offsetLocal;
        float distanciaDeseada = vectorDeseado.magnitude;
        Vector3 dir = distanciaDeseada > 0.001f ? (vectorDeseado / distanciaDeseada) : -transform.forward;

        float distanciaFinal = distanciaDeseada;
        // Comprueba la condicion (Physics.SphereCast(origen, radioColisionCamara, dir, out RaycastHit hit, distanciaDeseada, maskSinJugador, QueryTriggerInteraction.Ignore)) antes de ejecutar este bloque y evita estados no validos.
        if (Physics.SphereCast(origen, radioColisionCamara, dir, out RaycastHit hit, distanciaDeseada, maskSinJugador, QueryTriggerInteraction.Ignore))
        {
            distanciaFinal = Mathf.Max(0.42f, hit.distance - 0.08f);
        }

        camara.position = origen + dir * distanciaFinal;
        camara.rotation = rotVista;
    }

    /// <summary>
    /// Devuelve un rayo preciso desde los ojos del jugador hacia el punto apuntado por la mira,
    /// asegurando que en tercera persona no se interactue ni apague fuego a traves de paredes.
    /// </summary>
    public Ray ObtenerRayoApuntado(float alcanceMaximo)
    {
        Transform pivote = PivoteVista;
        Vector3 origenOjos = pivote != null ? pivote.position : (transform.position + Vector3.up * alturaOjosActual);

        // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
        if (camara == null || !enTerceraPersona)
        {
            Vector3 origen = camara != null ? camara.position : origenOjos;
            Vector3 dir = camara != null ? camara.forward : transform.forward;
            return new Ray(origen, dir);
        }

        // Proyectar desde la mira de camara iniciando en el plano del personaje (no detras)
        float avancePlanoJugador = Mathf.Max(0f, Vector3.Dot(origenOjos - camara.position, camara.forward));
        Vector3 inicioMira = camara.position + camara.forward * avancePlanoJugador;
        float rangoMira = Mathf.Max(alcanceMaximo, 6f) + 18f;
        Vector3 puntoObjetivo = inicioMira + camara.forward * rangoMira;

        // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
        if (Physics.Raycast(inicioMira, camara.forward, out RaycastHit hitMira, rangoMira, maskSinJugador, QueryTriggerInteraction.Ignore))
        {
            puntoObjetivo = hitMira.point;
        }

        Vector3 dirDesdeJugador = (puntoObjetivo - origenOjos);
        // Comprueba la condicion (dirDesdeJugador.sqrMagnitude < 0.0001f) antes de ejecutar este bloque y evita estados no validos.
        if (dirDesdeJugador.sqrMagnitude < 0.0001f)
        {
            dirDesdeJugador = camara.forward;
        }
        else
        {
            dirDesdeJugador.Normalize();
        }

        return new Ray(origenOjos, dirDesdeJugador);
    }

    void ActualizarAnimacionPrimeraPersona()
    {
        // Comprueba la condicion (enTerceraPersona || rigBrazosPrimeraPersona == null) antes de ejecutar este bloque y evita estados no validos.
        if (enTerceraPersona || rigBrazosPrimeraPersona == null)
        {
            return;
        }

        bool tieneExt = sistemaExtintor != null && sistemaExtintor.TieneExtintor;
        bool descargando = sistemaExtintor != null && sistemaExtintor.EstaDescargando;

        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        pesoAgarreExtintorFP = Mathf.MoveTowards(pesoAgarreExtintorFP, tieneExt ? 1f : 0f, 10f * Time.deltaTime);
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        pesoAgachadoFP = Mathf.MoveTowards(pesoAgachadoFP, estaAgachado ? 1f : 0f, 8f * Time.deltaTime);

        // Detectar pared muy cercana al frente para retraer los brazos suavemente sin atravesarla
        Transform origen = PivoteVista;
        float objetivoPared = 0f;
        // Comprueba la condicion (origen != null && Physics.SphereCast(origen.position, 0.12f, origen.forward, out RaycastHit hitPared, 0.68f, maskSinJugador, QueryTriggerInteraction.Ignore)) antes de ejecutar este bloque y evita estados no validos.
        if (origen != null && Physics.SphereCast(origen.position, 0.12f, origen.forward, out RaycastHit hitPared, 0.68f, maskSinJugador, QueryTriggerInteraction.Ignore))
        {
            objetivoPared = Mathf.Clamp01((0.68f - hitPared.distance) / 0.45f);
        }
        // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
        factorParedFP = Mathf.MoveTowards(factorParedFP, objetivoPared, 10f * Time.deltaTime);

        float factorVel = Mathf.Clamp01(velocidadHorizontalSuave / velocidadCorrer);
        float bobX = Mathf.Sin(faseLocomocion) * (0.012f + factorVel * 0.014f) * Mathf.Clamp01(velocidadHorizontalSuave / 1.0f);
        float bobY = Mathf.Abs(Mathf.Cos(faseLocomocion)) * -(0.010f + factorVel * 0.016f) * Mathf.Clamp01(velocidadHorizontalSuave / 1.0f);
        float resp = Mathf.Sin(Time.time * 2.1f) * 0.003f;

        Vector3 offsetAgachado = new Vector3(-0.01f * pesoAgachadoFP, -0.032f * pesoAgachadoFP, -0.018f * pesoAgachadoFP);
        Vector3 offsetPared = new Vector3(0f, -0.055f * factorParedFP, -0.22f * factorParedFP);
        Vector3 vibracionDisparo = descargando
            ? new Vector3(Mathf.Sin(Time.time * 42f) * 0.004f, Mathf.Cos(Time.time * 48f) * 0.004f, -0.014f)
            : Vector3.zero;

        rigBrazosPrimeraPersona.transform.localPosition =
            fpRigPosBase + new Vector3(bobX, bobY + resp, 0f) + offsetAgachado + offsetPared + vibracionDisparo;
        rigBrazosPrimeraPersona.transform.localRotation = Quaternion.Euler(
            factorParedFP * 16f + (descargando ? -2.5f : 0f),
            0f,
            pesoAgachadoFP * -4f);

        // Pose de brazos: relajados CS-style vs sujetando extintor
        if (fpBrazoIzq != null)
        {
            Vector3 posLibre = fpPosBaseBrazoIzq;
            Vector3 posExt = fpPosBaseBrazoIzq + new Vector3(0.14f, -0.02f, 0.09f);
            fpBrazoIzq.localPosition = Vector3.Lerp(posLibre, posExt, pesoAgarreExtintorFP);

            Quaternion rotLibre = fpRotBaseBrazoIzq * Quaternion.Euler(bobY * 180f, 0f, pesoAgachadoFP * 5f);
            Quaternion rotExt = fpRotBaseBrazoIzq * Quaternion.Euler(-8f, 22f, -10f);
            fpBrazoIzq.localRotation = Quaternion.Slerp(rotLibre, rotExt, pesoAgarreExtintorFP);
        }

        if (fpBrazoDer != null)
        {
            Vector3 posLibre = fpPosBaseBrazoDer;
            Vector3 posExt = fpPosBaseBrazoDer + new Vector3(-0.02f, 0.01f, 0.02f);
            fpBrazoDer.localPosition = Vector3.Lerp(posLibre, posExt, pesoAgarreExtintorFP);

            Quaternion rotLibre = fpRotBaseBrazoDer * Quaternion.Euler(-bobY * 180f, 0f, pesoAgachadoFP * -5f);
            Quaternion rotExt = fpRotBaseBrazoDer * Quaternion.Euler(-12f - (descargando ? 4f : 0f), -6f, 6f);
            fpBrazoDer.localRotation = Quaternion.Slerp(rotLibre, rotExt, pesoAgarreExtintorFP);
        }

        // Comprueba la condicion (fpExtintor != null && fpExtintor.gameObject.activeSelf) antes de ejecutar este bloque y evita estados no validos.
        if (fpExtintor != null && fpExtintor.gameObject.activeSelf)
        {
            Vector3 empujeDescarga = descargando ? new Vector3(0f, 0.01f, 0.03f) : Vector3.zero;
            fpExtintor.localPosition = fpPosBaseExtintor + empujeDescarga;
            fpExtintor.localRotation = fpRotBaseExtintor * Quaternion.Euler(descargando ? -3.5f : 0f, 0f, 0f);
        }
    }

    void ActualizarAnimacionTerceraPersona()
    {
        // Comprueba la condicion (!enTerceraPersona || tpCuerpo == null) antes de ejecutar este bloque y evita estados no validos.
        if (!enTerceraPersona || tpCuerpo == null)
        {
            return;
        }

        bool tieneExt = sistemaExtintor != null && sistemaExtintor.TieneExtintor;
        bool descargando = sistemaExtintor != null && sistemaExtintor.EstaDescargando;
        // Comprueba la condicion (extintorTerceraPersona != null && extintorTerceraPersona.activeSelf != tieneExt) antes de ejecutar este bloque y evita estados no validos.
        if (extintorTerceraPersona != null && extintorTerceraPersona.activeSelf != tieneExt)
        {
            extintorTerceraPersona.SetActive(tieneExt);
        }

        float t = Time.time;
        float factorAgachado = Mathf.Clamp01((alturaDePie - controlador.height) / Mathf.Max(0.1f, alturaDePie - alturaAgachado));
        float bajadaAgachado = -0.30f * factorAgachado;

        // Comprueba la condicion (tpCabeza != null) antes de ejecutar este bloque y evita estados no validos.
        if (tpCabeza != null)
        {
            tpCabeza.localRotation = Quaternion.Euler(Mathf.Clamp(giroVertical * 0.45f, -32f, 32f), 0f, 0f);
        }

        // Comprueba la condicion (velocidadHorizontalSuave > 0.14f) antes de ejecutar este bloque y evita estados no validos.
        if (velocidadHorizontalSuave > 0.14f)
        {
            bool corriendo = velocidadHorizontalSuave > 3.7f && !estaAgachado;
            float s = Mathf.Sin(faseLocomocion);
            float c = Mathf.Cos(faseLocomocion);
            float intensidad = Mathf.Clamp(velocidadHorizontalSuave / (corriendo ? velocidadCorrer : velocidadCaminar), 0.35f, 1.2f);
            float ampPierna = (corriendo ? 42f : 26f) * intensidad * (1f - factorAgachado * 0.35f);
            float rebote = Mathf.Abs(s) * (corriendo ? 0.055f : 0.028f) * intensidad;

            tpCuerpo.localPosition = tpCuerpoPosBase + Vector3.up * (bajadaAgachado + rebote);
            // Comprueba la condicion (tpTorso != null) antes de ejecutar este bloque y evita estados no validos.
            if (tpTorso != null)
            {
                tpTorso.localRotation = Quaternion.Euler((corriendo ? 10f : 3f) + factorAgachado * 14f, s * 4f, 0f);
            }

            // Comprueba la condicion (tpPiernaIzq != null) tpPiernaIzq.localRotation = Quaternion.Euler(s * ampPierna - factorAgachado * 46f, 0f, 0f) antes de ejecutar este bloque y evita estados no validos.
            if (tpPiernaIzq != null) tpPiernaIzq.localRotation = Quaternion.Euler(s * ampPierna - factorAgachado * 46f, 0f, 0f);
            // Comprueba la condicion (tpPiernaDer != null) tpPiernaDer.localRotation = Quaternion.Euler(-s * ampPierna - factorAgachado * 46f, 0f, 0f) antes de ejecutar este bloque y evita estados no validos.
            if (tpPiernaDer != null) tpPiernaDer.localRotation = Quaternion.Euler(-s * ampPierna - factorAgachado * 46f, 0f, 0f);
            // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
            if (tpRodillaIzq != null) tpRodillaIzq.localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * 40f + factorAgachado * 82f, 0f, 0f);
            // Realiza un calculo independiente de los FPS o limita el valor a un rango seguro.
            if (tpRodillaDer != null) tpRodillaDer.localRotation = Quaternion.Euler(Mathf.Max(0f, c) * 40f + factorAgachado * 82f, 0f, 0f);

            AplicarAnimacionBrazosTP(tieneExt, descargando, s * (corriendo ? 40f : 22f) * intensidad);
        }
        else
        {
            float resp = Mathf.Sin(t * 2.0f) * 0.006f;
            tpCuerpo.localPosition = tpCuerpoPosBase + Vector3.up * (bajadaAgachado + resp);
            // Comprueba la condicion (tpTorso != null) tpTorso.localRotation = Quaternion.Euler(factorAgachado * 14f, 0f, 0f) antes de ejecutar este bloque y evita estados no validos.
            if (tpTorso != null) tpTorso.localRotation = Quaternion.Euler(factorAgachado * 14f, 0f, 0f);

            // Comprueba la condicion (tpPiernaIzq != null) tpPiernaIzq.localRotation = Quaternion.Euler(-factorAgachado * 46f, 0f, 0f) antes de ejecutar este bloque y evita estados no validos.
            if (tpPiernaIzq != null) tpPiernaIzq.localRotation = Quaternion.Euler(-factorAgachado * 46f, 0f, 0f);
            // Comprueba la condicion (tpPiernaDer != null) tpPiernaDer.localRotation = Quaternion.Euler(-factorAgachado * 46f, 0f, 0f) antes de ejecutar este bloque y evita estados no validos.
            if (tpPiernaDer != null) tpPiernaDer.localRotation = Quaternion.Euler(-factorAgachado * 46f, 0f, 0f);
            if (tpRodillaIzq != null) tpRodillaIzq.localRotation = Quaternion.Euler(factorAgachado * 82f, 0f, 0f);
            if (tpRodillaDer != null) tpRodillaDer.localRotation = Quaternion.Euler(factorAgachado * 82f, 0f, 0f);

            AplicarAnimacionBrazosTP(tieneExt, descargando, Mathf.Sin(t * 1.9f) * 2f);
        }
    }

    void AplicarAnimacionBrazosTP(bool tieneExt, bool descargando, float balanceo)
    {
        if (tieneExt)
        {
            float vib = descargando ? Mathf.Sin(Time.time * 40f) * 2.5f : 0f;
            if (tpBrazoIzq != null) tpBrazoIzq.localRotation = tpRotBaseBrazoIzq * Quaternion.Euler(-48f + vib, 18f, 0f);
            if (tpBrazoDer != null) tpBrazoDer.localRotation = tpRotBaseBrazoDer * Quaternion.Euler(-56f + vib, -12f, 0f);
            if (tpCodoIzq != null) tpCodoIzq.localRotation = Quaternion.Euler(-44f, 0f, 0f);
            if (tpCodoDer != null) tpCodoDer.localRotation = Quaternion.Euler(-38f, 0f, 0f);
        }
        else
        {
            if (tpBrazoIzq != null) tpBrazoIzq.localRotation = tpRotBaseBrazoIzq * Quaternion.Euler(-balanceo, 0f, 0f);
            if (tpBrazoDer != null) tpBrazoDer.localRotation = tpRotBaseBrazoDer * Quaternion.Euler(balanceo, 0f, 0f);
            if (tpCodoIzq != null) tpCodoIzq.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            if (tpCodoDer != null) tpCodoDer.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        }
    }

    void CachearRigTerceraPersona()
    {
        if (modeloCuerpoCompleto == null)
        {
            return;
        }

        tpCuerpo = modeloCuerpoCompleto.transform.Find("Cuerpo");
        if (tpCuerpo == null) tpCuerpo = modeloCuerpoCompleto.transform;
        tpCuerpoPosBase = tpCuerpo.localPosition;
        tpTorso = tpCuerpo.Find("Torso");
        tpCabeza = tpCuerpo.Find("Cabeza");
        tpPiernaIzq = tpCuerpo.Find("Pierna_Izq");
        tpPiernaDer = tpCuerpo.Find("Pierna_Der");
        if (tpPiernaIzq != null) tpRodillaIzq = tpPiernaIzq.Find("Rodilla_Izq");
        if (tpPiernaDer != null) tpRodillaDer = tpPiernaDer.Find("Rodilla_Der");
        tpBrazoIzq = tpCuerpo.Find("Brazo_Izq");
        tpBrazoDer = tpCuerpo.Find("Brazo_Der");
        if (tpBrazoIzq != null)
        {
            tpRotBaseBrazoIzq = tpBrazoIzq.localRotation;
            tpCodoIzq = tpBrazoIzq.Find("Codo_Izq");
        }
        if (tpBrazoDer != null)
        {
            tpRotBaseBrazoDer = tpBrazoDer.localRotation;
            tpCodoDer = tpBrazoDer.Find("Codo_Der");
        }
    }

    void CachearRigPrimeraPersona()
    {
        if (rigBrazosPrimeraPersona == null)
        {
            return;
        }

        Transform tr = rigBrazosPrimeraPersona.transform;
        fpRigPosBase = tr.localPosition;
        fpBrazoIzq = tr.Find("FP_Brazo_Izq");
        fpBrazoDer = tr.Find("FP_Brazo_Der");
        if (fpBrazoIzq != null)
        {
            fpPosBaseBrazoIzq = fpBrazoIzq.localPosition;
            fpRotBaseBrazoIzq = fpBrazoIzq.localRotation;
            fpCodoIzq = fpBrazoIzq.Find("FP_Codo_Izq");
        }
        if (fpBrazoDer != null)
        {
            fpPosBaseBrazoDer = fpBrazoDer.localPosition;
            fpRotBaseBrazoDer = fpBrazoDer.localRotation;
            fpCodoDer = fpBrazoDer.Find("FP_Codo_Der");
        }
        fpExtintor = tr.Find("Extintor_PrimeraPersona");
        if (fpExtintor != null)
        {
            fpPosBaseExtintor = fpExtintor.localPosition;
            fpRotBaseExtintor = fpExtintor.localRotation;
        }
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
