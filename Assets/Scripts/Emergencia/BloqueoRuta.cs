// DEFENSA: Bloquea dinamicamente la salida principal despues de iniciar la emergencia.
// NavMeshObstacle con carving recorta esa zona del NavMesh y obliga a los agentes a recalcular caminos.
// Antes de activarse verifica que no haya una persona dentro para evitar atraparla en el obstaculo.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bloquea dinamicamente una ruta durante la emergencia mediante collider solido
/// y NavMeshObstacle con Carve habilitado. Comprueba antes que no haya personajes dentro,
/// solicita el recalculo a los NPCs y verifica de forma diferida la conectividad del NavMesh.
/// </summary>
public class BloqueoRuta : MonoBehaviour
{
    [Header("Referencias")]
    // Variable visible en el Inspector que guarda gestor emergencia para configurar el sistema.
    [SerializeField] GestorEmergencia gestorEmergencia;
    // Variable visible en el Inspector que guarda punto encuentro para configurar el sistema.
    [SerializeField] Transform puntoEncuentro;
    // Variable visible en el Inspector que guarda visuales bloqueo para configurar el sistema.
    [SerializeField] GameObject visualesBloqueo;
    // Variable visible en el Inspector que guarda collider solido para configurar el sistema.
    [SerializeField] Collider colliderSolido;
    // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
    [SerializeField] NavMeshObstacle obstaculoNav;

    [Header("Configuracion Temporal")]
    // Variable visible en el Inspector que guarda retraso tras emergencia para configurar el sistema.
    [SerializeField] float retrasoTrasEmergencia = 25f;
    // Variable visible en el Inspector que guarda intervalo reintento si ocupado para configurar el sistema.
    [SerializeField] float intervaloReintentoSiOcupado = 0.75f;
    // Variable visible en el Inspector que guarda espera post carve segundos para configurar el sistema.
    [SerializeField] float esperaPostCarveSegundos = 0.25f;

    [Header("Deteccion de Ocupacion")]
    // Variable visible en el Inspector que guarda centro comprobacion local para configurar el sistema.
    [SerializeField] Vector3 centroComprobacionLocal = new Vector3(0f, 1.2f, 0f);
    // Variable visible en el Inspector que guarda half extents comprobacion para configurar el sistema.
    [SerializeField] Vector3 halfExtentsComprobacion = new Vector3(0.75f, 1.2f, 1.2f);

    bool rutaBloqueada;
    Coroutine rutinaBloqueo;

    public bool RutaBloqueada => rutaBloqueada;

    public event Action<BloqueoRuta> AlBloquearRuta;

    // Unity ejecuta Awake al crear el objeto; aqui se preparan referencias antes de iniciar.
    void Awake()
    {
        rutaBloqueada = false;
        // Comprueba (visualesBloqueo != null) visualesBloqueo.SetActive(false) para ejecutar el bloque solo cuando el estado sea valido.
        if (visualesBloqueo != null) visualesBloqueo.SetActive(false);
        // Comprueba (colliderSolido != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (colliderSolido != null) colliderSolido.enabled = false;
        if (obstaculoNav != null)
        {
            obstaculoNav.carving = true;
            obstaculoNav.carveOnlyStationary = true;
            obstaculoNav.enabled = false;
        }
    }

    // Unity ejecuta OnEnable al activar el componente; aqui se conectan los eventos.
    void OnEnable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia += ProgramarBloqueo;
        }
    }

    // Unity ejecuta OnDisable al desactivar el componente; aqui se desconectan los eventos.
    void OnDisable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia -= ProgramarBloqueo;
        }
        // Comprueba (rutinaBloqueo != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (rutinaBloqueo != null)
        {
            StopCoroutine(rutinaBloqueo);
            rutinaBloqueo = null;
        }
    }

    // Metodo ProgramarBloqueo: agrupa las instrucciones necesarias para esta tarea.
    public void ProgramarBloqueo()
    {
        // Comprueba (rutaBloqueada || rutinaBloqueo != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (rutaBloqueada || rutinaBloqueo != null)
        {
            return;
        }

        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        rutinaBloqueo = StartCoroutine(CorrutinaBloquearConReintento());
    }

    // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
    IEnumerator CorrutinaBloquearConReintento()
    {
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        yield return new WaitForSeconds(retrasoTrasEmergencia);

        // Repite el bloque mientras se cumpla (HayPersonajesEnVolumen()).
        while (HayPersonajesEnVolumen())
        {
            Debug.Log("[BloqueoRuta] Zona ocupada por jugador o NPC; reintentando bloqueo en " + intervaloReintentoSiOcupado + "s.");
            // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
            yield return new WaitForSeconds(intervaloReintentoSiOcupado);
        }

        ActivarObstaculo();
        rutinaBloqueo = null;

        // El carving de NavMeshObstacle se aplica en frames posteriores; esperar antes de recalcular y validar.
        yield return new WaitForSeconds(esperaPostCarveSegundos);

        RecalcularRutasNPCs();
        VerificarRutasDinamicasDiferidas();
    }

    // Metodo HayPersonajesEnVolumen: agrupa las instrucciones necesarias para esta tarea.
    bool HayPersonajesEnVolumen()
    {
        Vector3 centroMundo = transform.TransformPoint(centroComprobacionLocal);
        Collider[] hits = Physics.OverlapBox(
            centroMundo,
            halfExtentsComprobacion,
            transform.rotation,
            ~(1 << 2),
            QueryTriggerInteraction.Ignore);

        // Repite el bloque controlando el indice (int i = 0; i < hits.Length; i++).
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i];
            // Comprueba (c == colliderSolido) para ejecutar el bloque solo cuando el estado sea valido.
            if (c == colliderSolido)
            {
                continue;
            }

            // Comprueba (c.GetComponentInParent<ControladorPrimeraPersona>() para ejecutar el bloque solo cuando el estado sea valido.
            if (c.GetComponentInParent<ControladorPrimeraPersona>() != null ||
                c.GetComponentInParent<PersonaEvacuando>() != null)
            {
                // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
                return true;
            }
        }
        // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
        return false;
    }

    // Metodo ActivarObstaculo: agrupa las instrucciones necesarias para esta tarea.
    void ActivarObstaculo()
    {
        rutaBloqueada = true;
        // Comprueba (visualesBloqueo != null) visualesBloqueo.SetActive(true) para ejecutar el bloque solo cuando el estado sea valido.
        if (visualesBloqueo != null) visualesBloqueo.SetActive(true);
        // Comprueba (colliderSolido != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (colliderSolido != null) colliderSolido.enabled = true;
        if (obstaculoNav != null)
        {
            obstaculoNav.carving = true;
            obstaculoNav.enabled = true;
        }

        Debug.Log("[BloqueoRuta] Salida Principal bloqueada dinamicamente. Salida de Emergencia disponible.");
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        AlBloquearRuta?.Invoke(this);
    }

    // Metodo RecalcularRutasNPCs: agrupa las instrucciones necesarias para esta tarea.
    void RecalcularRutasNPCs()
    {
        PersonaEvacuando[] npcs = FindObjectsByType<PersonaEvacuando>();
        // Repite el bloque controlando el indice (int i = 0; i < npcs.Length; i++).
        for (int i = 0; i < npcs.Length; i++)
        {
            // Comprueba (npcs[i] != null) para ejecutar el bloque solo cuando el estado sea valido.
            if (npcs[i] != null)
            {
                npcs[i].SolicitarRecalculoRuta();
            }
        }
    }

    // Metodo VerificarRutasDinamicasDiferidas: agrupa las instrucciones necesarias para esta tarea.
    void VerificarRutasDinamicasDiferidas()
    {
        // Comprueba (puntoEncuentro == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (puntoEncuentro == null)
        {
            return;
        }

        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
        if (!NavMesh.SamplePosition(puntoEncuentro.position, out NavMeshHit hitPatio, 2.5f, NavMesh.AllAreas))
        {
            // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
            Debug.LogWarning("[BloqueoRuta-ValidacionDinamica] PuntoEncuentro no esta sobre NavMesh.");
            return;
        }

        Vector3[] puntosPrueba =
        {
            // Metodo Vector3: realiza esta tarea usando los parametros (21.5f, 0.0f, 9.0f).
            new Vector3(21.5f, 0.0f, 9.0f),   // Pasillo P1 frente a salida principal bloqueada
            // Metodo Vector3: realiza esta tarea usando los parametros (3.0f, 0.0f, 3.0f).
            new Vector3(3.0f, 0.0f, 3.0f),    // Piso 1 Sala_Inicial
            // Metodo Vector3: realiza esta tarea usando los parametros (12.0f, 3.2f, 13.1f).
            new Vector3(12.0f, 3.2f, 13.1f),  // Piso 2 Laboratorio_Computo
            // Metodo Vector3: realiza esta tarea usando los parametros (21.0f, 6.4f, 13.4f).
            new Vector3(21.0f, 6.4f, 13.4f),  // Piso 3 Aula_303
            // Metodo Vector3: realiza esta tarea usando los parametros (12.0f, 9.6f, 13.1f).
            new Vector3(12.0f, 9.6f, 13.1f)   // Piso 4 Laboratorio_Redes
        };

        int completas = 0;
        // Repite el bloque controlando el indice (int i = 0; i < puntosPrueba.Length; i++).
        for (int i = 0; i < puntosPrueba.Length; i++)
        {
            // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
            if (!NavMesh.SamplePosition(puntosPrueba[i], out NavMeshHit hitOrigen, 2.0f, NavMesh.AllAreas))
            {
                continue;
            }

            NavMeshPath path = new NavMeshPath();
            // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
            bool ok = NavMesh.CalculatePath(hitOrigen.position, hitPatio.position, NavMesh.AllAreas, path);
            // Comprueba (ok && path.status == NavMeshPathStatus.PathComplete) para ejecutar el bloque solo cuando el estado sea valido.
            if (ok && path.status == NavMeshPathStatus.PathComplete)
            {
                completas++;
            }
            // Ejecuta la alternativa cuando la condicion anterior no se cumplio.
            else
            {
                Debug.LogWarning("[BloqueoRuta-ValidacionDinamica] Ruta incompleta tras bloqueo desde " + puntosPrueba[i] + " (" + path.status + ").");
            }
        }

        // Usa NavMesh para colocar al agente, buscar un camino transitable o recalcular su ruta.
        Debug.Log($"[BloqueoRuta-ValidacionDinamica] Post-carving completado: {completas}/{puntosPrueba.Length} rutas completas hacia PuntoEncuentro por salida alternativa.");
    }
}
