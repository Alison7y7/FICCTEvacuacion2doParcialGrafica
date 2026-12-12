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
    [SerializeField] GestorEmergencia gestorEmergencia;
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] GameObject visualesBloqueo;
    [SerializeField] Collider colliderSolido;
    [SerializeField] NavMeshObstacle obstaculoNav;

    [Header("Configuracion Temporal")]
    [SerializeField] float retrasoTrasEmergencia = 25f;
    [SerializeField] float intervaloReintentoSiOcupado = 0.75f;
    [SerializeField] float esperaPostCarveSegundos = 0.25f;

    [Header("Deteccion de Ocupacion")]
    [SerializeField] Vector3 centroComprobacionLocal = new Vector3(0f, 1.2f, 0f);
    [SerializeField] Vector3 halfExtentsComprobacion = new Vector3(0.75f, 1.2f, 1.2f);

    bool rutaBloqueada;
    Coroutine rutinaBloqueo;

    public bool RutaBloqueada => rutaBloqueada;

    public event Action<BloqueoRuta> AlBloquearRuta;

    void Awake()
    {
        rutaBloqueada = false;
        if (visualesBloqueo != null) visualesBloqueo.SetActive(false);
        if (colliderSolido != null) colliderSolido.enabled = false;
        if (obstaculoNav != null)
        {
            obstaculoNav.carving = true;
            obstaculoNav.carveOnlyStationary = true;
            obstaculoNav.enabled = false;
        }
    }

    void OnEnable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia += ProgramarBloqueo;
        }
    }

    void OnDisable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia -= ProgramarBloqueo;
        }
        if (rutinaBloqueo != null)
        {
            StopCoroutine(rutinaBloqueo);
            rutinaBloqueo = null;
        }
    }

    public void ProgramarBloqueo()
    {
        if (rutaBloqueada || rutinaBloqueo != null)
        {
            return;
        }

        rutinaBloqueo = StartCoroutine(CorrutinaBloquearConReintento());
    }

    IEnumerator CorrutinaBloquearConReintento()
    {
        yield return new WaitForSeconds(retrasoTrasEmergencia);

        while (HayPersonajesEnVolumen())
        {
            Debug.Log("[BloqueoRuta] Zona ocupada por jugador o NPC; reintentando bloqueo en " + intervaloReintentoSiOcupado + "s.");
            yield return new WaitForSeconds(intervaloReintentoSiOcupado);
        }

        ActivarObstaculo();
        rutinaBloqueo = null;

        // El carving de NavMeshObstacle se aplica en frames posteriores; esperar antes de recalcular y validar.
        yield return new WaitForSeconds(esperaPostCarveSegundos);

        RecalcularRutasNPCs();
        VerificarRutasDinamicasDiferidas();
    }

    bool HayPersonajesEnVolumen()
    {
        Vector3 centroMundo = transform.TransformPoint(centroComprobacionLocal);
        Collider[] hits = Physics.OverlapBox(
            centroMundo,
            halfExtentsComprobacion,
            transform.rotation,
            ~(1 << 2),
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i];
            if (c == colliderSolido)
            {
                continue;
            }

            if (c.GetComponentInParent<ControladorPrimeraPersona>() != null ||
                c.GetComponentInParent<PersonaEvacuando>() != null)
            {
                return true;
            }
        }
        return false;
    }

    void ActivarObstaculo()
    {
        rutaBloqueada = true;
        if (visualesBloqueo != null) visualesBloqueo.SetActive(true);
        if (colliderSolido != null) colliderSolido.enabled = true;
        if (obstaculoNav != null)
        {
            obstaculoNav.carving = true;
            obstaculoNav.enabled = true;
        }

        Debug.Log("[BloqueoRuta] Salida Principal bloqueada dinamicamente. Salida de Emergencia disponible.");
        AlBloquearRuta?.Invoke(this);
    }

    void RecalcularRutasNPCs()
    {
        PersonaEvacuando[] npcs = FindObjectsByType<PersonaEvacuando>();
        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] != null)
            {
                npcs[i].SolicitarRecalculoRuta();
            }
        }
    }

    void VerificarRutasDinamicasDiferidas()
    {
        if (puntoEncuentro == null)
        {
            return;
        }

        if (!NavMesh.SamplePosition(puntoEncuentro.position, out NavMeshHit hitPatio, 2.5f, NavMesh.AllAreas))
        {
            Debug.LogWarning("[BloqueoRuta-ValidacionDinamica] PuntoEncuentro no esta sobre NavMesh.");
            return;
        }

        Vector3[] puntosPrueba =
        {
            new Vector3(21.5f, 0.0f, 9.0f),   // Pasillo P1 frente a salida principal bloqueada
            new Vector3(3.0f, 0.0f, 3.0f),    // Piso 1 Sala_Inicial
            new Vector3(12.0f, 3.2f, 13.1f),  // Piso 2 Laboratorio_Computo
            new Vector3(21.0f, 6.4f, 13.4f),  // Piso 3 Aula_303
            new Vector3(12.0f, 9.6f, 13.1f)   // Piso 4 Laboratorio_Redes
        };

        int completas = 0;
        for (int i = 0; i < puntosPrueba.Length; i++)
        {
            if (!NavMesh.SamplePosition(puntosPrueba[i], out NavMeshHit hitOrigen, 2.0f, NavMesh.AllAreas))
            {
                continue;
            }

            NavMeshPath path = new NavMeshPath();
            bool ok = NavMesh.CalculatePath(hitOrigen.position, hitPatio.position, NavMesh.AllAreas, path);
            if (ok && path.status == NavMeshPathStatus.PathComplete)
            {
                completas++;
            }
            else
            {
                Debug.LogWarning("[BloqueoRuta-ValidacionDinamica] Ruta incompleta tras bloqueo desde " + puntosPrueba[i] + " (" + path.status + ").");
            }
        }

        Debug.Log($"[BloqueoRuta-ValidacionDinamica] Post-carving completado: {completas}/{puntosPrueba.Length} rutas completas hacia PuntoEncuentro por salida alternativa.");
    }
}
