// Prepara los NPC, el punto de encuentro y las rutas de evacuacion basadas en NavMesh.
// NavMesh permite que cada agente busque un camino transitable evitando paredes y obstaculos.
// Los metodos de configuracion asignan referencias, velocidades, destinos y elementos de interaccion.
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Configuracion automatica e idempotente de NavMesh, 24 NPCs distribuidos en los 4 pisos,
    /// persona desorientada, alarma sonora/interactiva y sistema de interaccion por Raycast + tecla E.
    /// </summary>
    public static class ConfiguradorEvacuacionFICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";
        private const string NavMeshAssetFolder = "Assets/Scenes/Escenario";
        // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
        private const string NavMeshAssetPath = "Assets/Scenes/Escenario/NavMesh-Edificio.asset";

        private const string PrefabPersonaPath = "Assets/Prefabs/Persona.prefab";
        private const string AudioAlarmaPath = "Assets/Audio/Alarma.wav";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string MatPersonaBasePath = "Assets/Materiales/Mat_Persona.mat";
        private const string CarpetaMatNpc = "Assets/Materiales/NPC";

        private const float AlturaPiso = 3.2f;

        private struct SpawnNpcConfig
        {
            public int Piso;
            public string Nombre;
            public Vector3 Posicion;
            public bool Desorientado;
            public float VelocidadNormal;
            public float VelocidadEvacuacion;
            public float TiempoEsperaMin;
            public float TiempoEsperaMax;
            public int ColorIndex;
        }

        [MenuItem("FICCT/Fases Individuales/Configurar NPC y Evacuacion")]
        public static void ConfigurarTodo()
        {
            ConfigurarTodoInterno(true);
        }

        public static bool ConfigurarTodoInterno(bool ejecutarValidacion)
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Evacuacion] Sal del Modo Play antes de ejecutar la configuracion.");
                return false;
            }

            Scene escena = SceneManager.GetActiveScene();
            // Comprueba la condicion (!escena.IsValid() || escena.path != EscenaPrincipalPath) antes de ejecutar este bloque y evita estados no validos.
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                // Comprueba la condicion (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) antes de ejecutar este bloque y evita estados no validos.
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return false;

                escena = EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            GameObject edificio = GameObject.Find("Edificio");
            GameObject jugador = GameObject.Find("Jugador");
            GameObject gestorGo = GameObject.Find("Emergencia/GestorEmergencia");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;
            Transform alarmaBase = edificio != null ? edificio.transform.Find("Marcador_Alarma_Base") : null;

            // Comprueba la condicion (edificio == null || jugador == null || gestorGo == null || puntoEncuentro == null || alarmaBase == null) antes de ejecutar este bloque y evita estados no validos.
            if (edificio == null || jugador == null || gestorGo == null || puntoEncuentro == null || alarmaBase == null)
            {
                Debug.LogError("[FICCT-Evacuacion] Faltan objetos base en la escena (Edificio, Jugador, GestorEmergencia, PuntoEncuentro o Marcador_Alarma_Base). Ejecuta primero la generacion del edificio.");
                return false;
            }

            GameObject personaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPersonaPath);
            AudioClip clipAlarma = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioAlarmaPath);
            // Comprueba la condicion (personaPrefab == null || clipAlarma == null) antes de ejecutar este bloque y evita estados no validos.
            if (personaPrefab == null || clipAlarma == null)
            {
                Debug.LogError("[FICCT-Evacuacion] No se pudo cargar Persona.prefab o Assets/Audio/Alarma.wav.");
                return false;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar NPC y Evacuacion FICCT");

            // 1. Configurar y hornear NavMeshSurface
            NavMeshSurface surface = ConfigurarYHornearNavMesh(edificio);

            // 2. Actualizar Persona.prefab a modelo humanoide low-poly + crear materiales ligeros de diferenciacion
            AsegurarPrefabPersonaHumanoide();
            personaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPersonaPath);
            Material[] materialesNpc = PrepararMaterialesNpc(out Material materialDesorientado);

            // 3. Crear puntos de patrulla validados sobre el NavMesh por piso
            Dictionary<int, Transform[]> puntosPorPiso = CrearPuntosNavegacion(edificio.transform);

            // 4. Generar los 24 NPCs distribuidos (6 por piso) con rutas y slots unicos en patio
            PersonaEvacuando[] npcs = GenerarNpcs(
                escena,
                personaPrefab,
                puntoEncuentro,
                puntosPorPiso,
                materialesNpc,
                materialDesorientado);

            // 5. Configurar GestorEmergencia (audio, 20s respaldo, lista NPCs incluyendo rescatables existentes) y PulsadorAlarma
            GestorEmergencia gestor = ConfigurarEmergenciaYAlarma(gestorGo, alarmaBase.gameObject, clipAlarma, npcs);

            // 6. Configurar Prompt HUD y SistemaInteraccion en Jugador
            ConfigurarSistemaInteraccion(jugador);

            Undo.CollapseUndoOperations(undoGroup);
            EditorUtility.SetDirty(surface);
            EditorUtility.SetDirty(gestor);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("[FICCT-Evacuacion] Configuracion completa guardada en " + EscenaPrincipalPath);
            // Comprueba la condicion (ejecutarValidacion) antes de ejecutar este bloque y evita estados no validos.
            if (ejecutarValidacion)
            {
                ValidarTodo();
            }
            return true;
        }

        [MenuItem("FICCT/Fases Individuales/Validar NPC y Evacuacion")]
        public static void ValidarTodo()
        {
            List<string> errores = new List<string>();
            List<string> info = new List<string>();
            ValidarInterno(info, errores);

            // Recorre uno por uno los elementos de la coleccion (string line in info).
            foreach (string line in info)
                Debug.Log("[FICCT-Evacuacion-Validacion] " + line);

            // Comprueba la condicion (errores.Count == 0) antes de ejecutar este bloque y evita estados no validos.
            if (errores.Count == 0)
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                Debug.Log("[FICCT-Evacuacion-Validacion] EXITO: NavMesh, 24 NPCs, alarma y sistema de interaccion validados sin errores.");
            else
                // Recorre uno por uno los elementos de la coleccion (string err in errores).
                foreach (string err in errores)
                    Debug.LogError("[FICCT-Evacuacion-Validacion] ERROR: " + err);
        }

        public static void ValidarInterno(List<string> info, List<string> errores)
        {
            Scene escena = SceneManager.GetActiveScene();

            GameObject edificio = GameObject.Find("Edificio");
            GameObject jugador = GameObject.Find("Jugador");
            GameObject gestorGo = GameObject.Find("Emergencia/GestorEmergencia");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;
            Transform alarmaBase = edificio != null ? edificio.transform.Find("Marcador_Alarma_Base") : null;

            // 1. NavMesh y rutas desde los 4 pisos hasta PuntoEncuentro
            if (edificio == null)
            {
                errores.Add("No existe 'Edificio'.");
            }
            else
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                NavMeshSurface surface = edificio.GetComponent<NavMeshSurface>();
                // Comprueba la condicion (surface == null) antes de ejecutar este bloque y evita estados no validos.
                if (surface == null)
                {
                    errores.Add("Edificio no tiene componente NavMeshSurface.");
                }
                else
                {
                    // Comprueba la condicion (surface.navMeshData == null) antes de ejecutar este bloque y evita estados no validos.
                    if (surface.navMeshData == null)
                        errores.Add("NavMeshSurface no tiene NavMeshData horneado.");
                    // Ejecuta esta alternativa cuando la condicion anterior no se cumplio.
                    else
                        info.Add("NavMeshSurface activo (TileSize=" + surface.tileSize + ", VoxelSize=" + surface.voxelSize + ").");
                }
            }

            // Comprueba la condicion (puntoEncuentro != null) antes de ejecutar este bloque y evita estados no validos.
            if (puntoEncuentro != null)
            {
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                if (!NavMesh.SamplePosition(puntoEncuentro.position, out NavMeshHit hitDestino, 2.5f, NavMesh.AllAreas))
                {
                    // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                    errores.Add("PuntoEncuentro no esta sobre una zona valida del NavMesh.");
                }
                else
                {
                    Vector3[] origenesPrueba =
                    {
                        new Vector3(3.0f, 0.0f, 3.0f),     // Piso 1 Sala_Inicial
                        new Vector3(9.0f, 0.0f, 13.3f),    // Piso 1 Aula_101
                        new Vector3(12.0f, 3.2f, 13.1f),   // Piso 2 Laboratorio_Computo
                        new Vector3(21.0f, 6.4f, 13.4f),   // Piso 3 Aula_303
                        new Vector3(12.0f, 9.6f, 13.1f)    // Piso 4 Laboratorio_Redes
                    };

                    // Repite este bloque controlando el indice del ciclo (int i = 0; i < origenesPrueba.Length; i++).
                    for (int i = 0; i < origenesPrueba.Length; i++)
                    {
                        // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                        if (!NavMesh.SamplePosition(origenesPrueba[i], out NavMeshHit hitOrigen, 2.0f, NavMesh.AllAreas))
                        {
                            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                            errores.Add("Origen de prueba #" + (i + 1) + " en " + origenesPrueba[i] + " no cae sobre el NavMesh.");
                            continue;
                        }

                        NavMeshPath path = new NavMeshPath();
                        // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                        bool ok = NavMesh.CalculatePath(hitOrigen.position, hitDestino.position, NavMesh.AllAreas, path);
                        // Comprueba la condicion (!ok || path.status != NavMeshPathStatus.PathComplete) antes de ejecutar este bloque y evita estados no validos.
                        if (!ok || path.status != NavMeshPathStatus.PathComplete)
                        {
                            errores.Add("Ruta incompleta hacia PuntoEncuentro desde " + origenesPrueba[i] + " (status=" + path.status + ").");
                        }
                        // Ejecuta esta alternativa cuando la condicion anterior no se cumplio.
                        else
                        {
                            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                            info.Add("Ruta NavMesh COMPLETA (" + path.corners.Length + " nodos) desde " + origenesPrueba[i] + " hacia PuntoEncuentro.");
                        }
                    }
                }
            }

            // 2. NPCs (24 autonomos minimo, 6 por piso, mas posibles rescatables sin patrulla)
            PersonaEvacuando[] npcs = Object.FindObjectsByType<PersonaEvacuando>();
            int[] conteoAutonomosPorPiso = new int[4];
            int totalAutonomos = 0;
            int totalRescatables = 0;
            int desorientados = 0;

            // Repite este bloque controlando el indice del ciclo (int i = 0; i < npcs.Length; i++).
            for (int i = 0; i < npcs.Length; i++)
            {
                PersonaEvacuando p = npcs[i];
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                NavMeshAgent ag = p.GetComponent<NavMeshAgent>();
                // Comprueba la condicion (ag == null) antes de ejecutar este bloque y evita estados no validos.
                if (ag == null)
                    errores.Add("NPC '" + p.name + "' no tiene NavMeshAgent.");

                SerializedObject soNpc = new SerializedObject(p);
                // Comprueba la condicion (soNpc.FindProperty("puntoEncuentro").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                if (soNpc.FindProperty("puntoEncuentro").objectReferenceValue == null)
                    errores.Add("NPC '" + p.name + "' no tiene puntoEncuentro asignado.");

                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                if (!NavMesh.SamplePosition(p.transform.position, out NavMeshHit hitNpc, 1.8f, NavMesh.AllAreas))
                    // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                    errores.Add("NPC '" + p.name + "' no se encuentra sobre el NavMesh.");

                Transform cuerpoTr = p.transform.Find("Cuerpo");
                if (cuerpoTr == null ||
                    cuerpoTr.Find("Torso") == null ||
                    cuerpoTr.Find("Cabeza") == null ||
                    cuerpoTr.Find("Pierna_Izq") == null ||
                    cuerpoTr.Find("Brazo_Izq") == null)
                {
                    errores.Add("NPC '" + p.name + "' no tiene estructura humanoide completa (cabeza, torso, brazos, piernas).");
                }
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                else if (cuerpoTr.GetComponent<MeshFilter>() != null)
                {
                    errores.Add("NPC '" + p.name + "' aun conserva malla capsula en Cuerpo.");
                }

                // Comprueba la condicion (p.EsRescatable) antes de ejecutar este bloque y evita estados no validos.
                if (p.EsRescatable)
                {
                    totalRescatables++;
                }
                else
                {
                    totalAutonomos++;
                    // Comprueba la condicion (soNpc.FindProperty("puntosPatrulla").arraySize == 0) antes de ejecutar este bloque y evita estados no validos.
                    if (soNpc.FindProperty("puntosPatrulla").arraySize == 0)
                        errores.Add("NPC autonomo '" + p.name + "' no tiene puntosPatrulla asignados.");

                    // Comprueba la condicion (p.EsDesorientadoEnEmergencia) antes de ejecutar este bloque y evita estados no validos.
                    if (p.EsDesorientadoEnEmergencia)
                        desorientados++;

                    int pisoIdx = Mathf.Clamp(Mathf.RoundToInt(p.transform.position.y / AlturaPiso), 0, 3);
                    conteoAutonomosPorPiso[pisoIdx]++;
                }
            }

            info.Add($"Total NPCs en escena: {npcs.Length} (Autonomos: {totalAutonomos}, Rescatables: {totalRescatables})");
            info.Add($"Distribucion autonomos por piso -> P1:{conteoAutonomosPorPiso[0]}, P2:{conteoAutonomosPorPiso[1]}, P3:{conteoAutonomosPorPiso[2]}, P4:{conteoAutonomosPorPiso[3]} | Desorientados: {desorientados}");

            // Comprueba la condicion (totalAutonomos < 24) antes de ejecutar este bloque y evita estados no validos.
            if (totalAutonomos < 24)
                errores.Add("Se requieren al menos 24 NPCs autonomos; encontrados: " + totalAutonomos);

            // Repite este bloque controlando el indice del ciclo (int p = 0; p < 4; p++).
            for (int p = 0; p < 4; p++)
            {
                // Comprueba la condicion (conteoAutonomosPorPiso[p] < 6) antes de ejecutar este bloque y evita estados no validos.
                if (conteoAutonomosPorPiso[p] < 6)
                    errores.Add($"Piso {p + 1} tiene menos de 6 NPCs autonomos ({conteoAutonomosPorPiso[p]}).");
            }
            // Comprueba la condicion (desorientados < 1) antes de ejecutar este bloque y evita estados no validos.
            if (desorientados < 1)
                errores.Add("Debe existir al menos 1 NPC configurado como desorientado.");

            // 3. Alarma y GestorEmergencia
            if (gestorGo == null)
            {
                errores.Add("Falta GestorEmergencia.");
            }
            else
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                GestorEmergencia g = gestorGo.GetComponent<GestorEmergencia>();
                // Comprueba la condicion (g == null) antes de ejecutar este bloque y evita estados no validos.
                if (g == null)
                {
                    errores.Add("GestorEmergencia no tiene script GestorEmergencia.");
                }
                else
                {
                    SerializedObject soG = new SerializedObject(g);
                    // Comprueba la condicion (soG.FindProperty("clipAlarma").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                    if (soG.FindProperty("clipAlarma").objectReferenceValue == null)
                        errores.Add("GestorEmergencia no tiene clipAlarma asignado.");
                    // Comprueba la condicion (soG.FindProperty("fuenteAlarma").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                    if (soG.FindProperty("fuenteAlarma").objectReferenceValue == null)
                        errores.Add("GestorEmergencia no tiene fuenteAlarma asignada.");
                    // Comprueba la condicion (soG.FindProperty("personasEvacuacion").arraySize < 24) antes de ejecutar este bloque y evita estados no validos.
                    if (soG.FindProperty("personasEvacuacion").arraySize < 24)
                        errores.Add("GestorEmergencia tiene menos de 24 NPCs enlazados.");
                    // Comprueba la condicion (soG.FindProperty("alIniciarEmergencia").FindPropertyRelative("m_PersistentCalls.m_Calls").arraySize < 4) antes de ejecutar este bloque y evita estados no validos.
                    if (soG.FindProperty("alIniciarEmergencia").FindPropertyRelative("m_PersistentCalls.m_Calls").arraySize < 4)
                        errores.Add("Se perdieron llamadas persistentes de alIniciarEmergencia (Fuego/Luces/Humo).");
                    info.Add("GestorEmergencia configurado: tiempo respaldo = " + soG.FindProperty("segundosAntesDeEmpezar").floatValue + "s.");
                }
            }

            // Comprueba la condicion (alarmaBase == null) antes de ejecutar este bloque y evita estados no validos.
            if (alarmaBase == null)
            {
                errores.Add("Falta Marcador_Alarma_Base.");
            }
            else
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                PulsadorAlarma pa = alarmaBase.GetComponent<PulsadorAlarma>();
                // Comprueba la condicion (pa == null) antes de ejecutar este bloque y evita estados no validos.
                if (pa == null)
                    errores.Add("Marcador_Alarma_Base no tiene PulsadorAlarma.");
                else
                {
                    SerializedObject soPa = new SerializedObject(pa);
                    // Comprueba la condicion (soPa.FindProperty("gestorEmergencia").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                    if (soPa.FindProperty("gestorEmergencia").objectReferenceValue == null)
                        errores.Add("PulsadorAlarma no tiene referencia a GestorEmergencia.");
                }
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                if (alarmaBase.GetComponent<Collider>() == null)
                    // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
                    errores.Add("Marcador_Alarma_Base requiere Collider para deteccion de Raycast.");
            }

            // 4. SistemaInteraccion en Jugador
            if (jugador == null)
            {
                errores.Add("Falta Jugador.");
            }
            else
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                SistemaInteraccion si = jugador.GetComponent<SistemaInteraccion>();
                // Comprueba la condicion (si == null) antes de ejecutar este bloque y evita estados no validos.
                if (si == null)
                {
                    errores.Add("Jugador no tiene SistemaInteraccion.");
                }
                else
                {
                    SerializedObject soSi = new SerializedObject(si);
                    // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
                    if (soSi.FindProperty("camara").objectReferenceValue == null)
                        errores.Add("SistemaInteraccion no tiene camara asignada.");
                    // Comprueba la condicion (soSi.FindProperty("accionInteractuar").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                    if (soSi.FindProperty("accionInteractuar").objectReferenceValue == null)
                        errores.Add("SistemaInteraccion no tiene accionInteractuar (InputActionReference) asignada.");
                    // Comprueba la condicion (soSi.FindProperty("textoPrompt").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                    if (soSi.FindProperty("textoPrompt").objectReferenceValue == null)
                        errores.Add("SistemaInteraccion no tiene textoPrompt (HUD) asignado.");
                }
            }

            // 5. Missing Scripts en toda la escena
            int missingScripts = 0;
            // Recorre uno por uno los elementos de la coleccion (GameObject root in escena.GetRootGameObjects()).
            foreach (GameObject root in escena.GetRootGameObjects())
            {
                // Recorre uno por uno los elementos de la coleccion (Transform t in root.GetComponentsInChildren<Transform>(true)).
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            // Comprueba la condicion (missingScripts > 0) antes de ejecutar este bloque y evita estados no validos.
            if (missingScripts > 0)
                errores.Add("Se detectaron " + missingScripts + " componentes con script faltante (Missing Script).");
        }

        private static NavMeshSurface ConfigurarYHornearNavMesh(GameObject edificio)
        {
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            NavMeshSurface surface = edificio.GetComponent<NavMeshSurface>();
            // Comprueba la condicion (surface == null) antes de ejecutar este bloque y evita estados no validos.
            if (surface == null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                surface = Undo.AddComponent<NavMeshSurface>(edificio);
            }

            int layerEscenario = LayerMask.NameToLayer("Escenario");
            surface.agentTypeID = 0; // Humanoid (radius=0.3, height=1.8, slope=45, climb=0.75)
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = layerEscenario >= 0 ? (1 << layerEscenario) : ~0;
            surface.defaultArea = 0; // Walkable
            surface.ignoreNavMeshAgent = true;
            surface.ignoreNavMeshObstacle = true; // Compatibilidad con futuro NavMeshObstacle Carve
            surface.overrideTileSize = true;
            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            surface.tileSize = 128; // Optimizado para carving futuro y rendimiento en GPU integrada
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.08f; // Precision en puertas de 1.0m y rampas de escaleras
            surface.minRegionArea = 1.0f;
            surface.buildHeightMesh = false;

            surface.BuildNavMesh();

            // Comprueba la condicion (!AssetDatabase.IsValidFolder(NavMeshAssetFolder)) antes de ejecutar este bloque y evita estados no validos.
            if (!AssetDatabase.IsValidFolder(NavMeshAssetFolder))
            {
                AssetDatabase.CreateFolder("Assets/Scenes", "Escenario");
            }

            NavMeshData data = surface.navMeshData;
            // Comprueba la condicion (data != null) antes de ejecutar este bloque y evita estados no validos.
            if (data != null)
            {
                surface.RemoveData();
                if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath) != null)
                {
                    AssetDatabase.DeleteAsset(NavMeshAssetPath);
                }

                AssetDatabase.CreateAsset(data, NavMeshAssetPath);
                AssetDatabase.SaveAssets();

                surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath);
                surface.AddData();
            }

            return surface;
        }

        private static Material[] PrepararMaterialesNpc(out Material materialDesorientado)
        {
            if (!AssetDatabase.IsValidFolder(CarpetaMatNpc))
            {
                AssetDatabase.CreateFolder("Assets/Materiales", "NPC");
            }

            Material matBase = AssetDatabase.LoadAssetAtPath<Material>(MatPersonaBasePath);
            Shader urpLit = matBase != null ? matBase.shader : Shader.Find("Universal Render Pipeline/Lit");

            (string nombre, Color color)[] paleta =
            {
                ("Mat_NPC_Azul", new Color(0.22f, 0.45f, 0.78f)),
                ("Mat_NPC_Verde", new Color(0.22f, 0.62f, 0.42f)),
                ("Mat_NPC_Terracota", new Color(0.76f, 0.36f, 0.28f)),
                ("Mat_NPC_Indigo", new Color(0.45f, 0.34f, 0.70f)),
                ("Mat_NPC_GrisAzulado", new Color(0.44f, 0.52f, 0.58f))
            };

            Material[] resultado = new Material[paleta.Length];
            for (int i = 0; i < paleta.Length; i++)
            {
                resultado[i] = ObtenerOCrearMaterial(urpLit, $"{CarpetaMatNpc}/{paleta[i].nombre}.mat", paleta[i].color);
            }

            materialDesorientado = ObtenerOCrearMaterial(urpLit, $"{CarpetaMatNpc}/Mat_NPC_Desorientado.mat", new Color(0.95f, 0.75f, 0.15f));
            AssetDatabase.SaveAssets();
            return resultado;
        }

        public static void AsegurarPrefabPersonaHumanoide()
        {
            ConfiguradorPersonasMovimientoFICCT.AsegurarPrefabPersonaArticulado();
        }

        private static void AsegurarPrefabPersonaHumanoideLegacy_NoUsado()
        {
            if (!AssetDatabase.IsValidFolder(CarpetaMatNpc))
            {
                AssetDatabase.CreateFolder("Assets/Materiales", "NPC");
            }

            Material matBase = AssetDatabase.LoadAssetAtPath<Material>(MatPersonaBasePath);
            Shader urpLit = matBase != null ? matBase.shader : Shader.Find("Universal Render Pipeline/Lit");

            Material matRopaDefault = matBase != null
                ? matBase
                : ObtenerOCrearMaterial(urpLit, $"{CarpetaMatNpc}/Mat_NPC_Azul.mat", new Color(0.22f, 0.45f, 0.78f));
            Material matPiel = ObtenerOCrearMaterial(urpLit, $"{CarpetaMatNpc}/Mat_Persona_Piel.mat", new Color(0.87f, 0.70f, 0.56f));
            Material matCabello = ObtenerOCrearMaterial(urpLit, $"{CarpetaMatNpc}/Mat_Persona_Cabello.mat", new Color(0.14f, 0.12f, 0.11f));
            Material matPantalon = ObtenerOCrearMaterial(urpLit, $"{CarpetaMatNpc}/Mat_Persona_Pantalon.mat", new Color(0.16f, 0.21f, 0.30f));
            AssetDatabase.SaveAssets();

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPersonaPath);
            if (prefabRoot == null)
            {
                Debug.LogError("[FICCT-Evacuacion] No se pudo abrir " + PrefabPersonaPath);
                return;
            }

            try
            {
                Transform cuerpoTr = prefabRoot.transform.Find("Cuerpo");
                GameObject cuerpoGo;
                if (cuerpoTr == null)
                {
                    cuerpoGo = new GameObject("Cuerpo");
                    cuerpoGo.transform.SetParent(prefabRoot.transform, false);
                    cuerpoTr = cuerpoGo.transform;
                }
                else
                {
                    cuerpoGo = cuerpoTr.gameObject;
                }

                // Quitar malla capsula antigua pero conservar Cuerpo y CapsuleCollider para animacion e interaccion
                MeshFilter antiguoMf = cuerpoGo.GetComponent<MeshFilter>();
                if (antiguoMf != null) Object.DestroyImmediate(antiguoMf);
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                MeshRenderer antiguoMr = cuerpoGo.GetComponent<MeshRenderer>();
                if (antiguoMr != null) Object.DestroyImmediate(antiguoMr);

                cuerpoTr.localPosition = Vector3.zero;
                cuerpoTr.localRotation = Quaternion.identity;
                cuerpoTr.localScale = Vector3.one;

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                CapsuleCollider col = cuerpoGo.GetComponent<CapsuleCollider>();
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                if (col == null) col = cuerpoGo.AddComponent<CapsuleCollider>();
                col.isTrigger = false;
                col.center = new Vector3(0f, 0.90f, 0f);
                col.radius = 0.34f;
                col.height = 1.80f;
                col.direction = 1;

                // Reconstruir partes humanas de forma idempotente
                for (int i = cuerpoTr.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(cuerpoTr.GetChild(i).gameObject);
                }

                // Torso (camisa/chaqueta)
                CrearParteHumanoide("Torso", cuerpoTr, PrimitiveType.Cube,
                    new Vector3(0f, 1.04f, 0f), Vector3.zero, new Vector3(0.42f, 0.56f, 0.22f), matRopaDefault);

                // Cuello, cabeza, cabello y ojos para distinguir orientacion
                CrearParteHumanoide("Cuello", cuerpoTr, PrimitiveType.Cylinder,
                    new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(0.12f, 0.05f, 0.12f), matPiel);
                CrearParteHumanoide("Cabeza", cuerpoTr, PrimitiveType.Sphere,
                    new Vector3(0f, 1.54f, 0f), Vector3.zero, new Vector3(0.28f, 0.31f, 0.28f), matPiel);
                CrearParteHumanoide("Cabello", cuerpoTr, PrimitiveType.Sphere,
                    new Vector3(0f, 1.62f, -0.02f), Vector3.zero, new Vector3(0.29f, 0.17f, 0.29f), matCabello);
                CrearParteHumanoide("Ojo_Izq", cuerpoTr, PrimitiveType.Cube,
                    new Vector3(-0.055f, 1.56f, 0.125f), Vector3.zero, new Vector3(0.04f, 0.04f, 0.03f), matCabello);
                CrearParteHumanoide("Ojo_Der", cuerpoTr, PrimitiveType.Cube,
                    new Vector3(0.055f, 1.56f, 0.125f), Vector3.zero, new Vector3(0.04f, 0.04f, 0.03f), matCabello);

                // Piernas con pivote en cadera (y=0.76) y zapatos apoyados exactamente en y=0
                Transform pIzq = CrearPivoteHumanoide("Pierna_Izq", cuerpoTr, new Vector3(-0.11f, 0.76f, 0f), Vector3.zero);
                CrearParteHumanoide("Malla_Pierna_Izq", pIzq, PrimitiveType.Cube,
                    new Vector3(0f, -0.33f, 0f), Vector3.zero, new Vector3(0.16f, 0.66f, 0.18f), matPantalon);
                CrearParteHumanoide("Zapato_Izq", pIzq, PrimitiveType.Cube,
                    new Vector3(0f, -0.71f, 0.04f), Vector3.zero, new Vector3(0.17f, 0.10f, 0.26f), matCabello);

                Transform pDer = CrearPivoteHumanoide("Pierna_Der", cuerpoTr, new Vector3(0.11f, 0.76f, 0f), Vector3.zero);
                CrearParteHumanoide("Malla_Pierna_Der", pDer, PrimitiveType.Cube,
                    new Vector3(0f, -0.33f, 0f), Vector3.zero, new Vector3(0.16f, 0.66f, 0.18f), matPantalon);
                CrearParteHumanoide("Zapato_Der", pDer, PrimitiveType.Cube,
                    new Vector3(0f, -0.71f, 0.04f), Vector3.zero, new Vector3(0.17f, 0.10f, 0.26f), matCabello);

                // Brazos con pivote en hombros (y=1.28)
                Transform bIzq = CrearPivoteHumanoide("Brazo_Izq", cuerpoTr, new Vector3(-0.29f, 1.28f, 0f), new Vector3(0f, 0f, 5f));
                CrearParteHumanoide("Manga_Izq", bIzq, PrimitiveType.Cube,
                    new Vector3(0f, -0.18f, 0f), Vector3.zero, new Vector3(0.13f, 0.36f, 0.14f), matRopaDefault);
                CrearParteHumanoide("Mano_Izq", bIzq, PrimitiveType.Sphere,
                    new Vector3(0f, -0.41f, 0f), Vector3.zero, new Vector3(0.11f, 0.12f, 0.11f), matPiel);

                Transform bDer = CrearPivoteHumanoide("Brazo_Der", cuerpoTr, new Vector3(0.29f, 1.28f, 0f), new Vector3(0f, 0f, -5f));
                CrearParteHumanoide("Manga_Der", bDer, PrimitiveType.Cube,
                    new Vector3(0f, -0.18f, 0f), Vector3.zero, new Vector3(0.13f, 0.36f, 0.14f), matRopaDefault);
                CrearParteHumanoide("Mano_Der", bDer, PrimitiveType.Sphere,
                    new Vector3(0f, -0.41f, 0f), Vector3.zero, new Vector3(0.11f, 0.12f, 0.11f), matPiel);

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                PersonaEvacuando script = prefabRoot.GetComponent<PersonaEvacuando>();
                if (script != null)
                {
                    SerializedObject so = new SerializedObject(script);
                    so.FindProperty("cuerpo").objectReferenceValue = cuerpoTr;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPersonaPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        public static void AplicarMaterialRopa(GameObject npcObj, Material matRopa)
        {
            if (npcObj == null || matRopa == null) return;

            Transform cuerpo = npcObj.transform.Find("Cuerpo");
            if (cuerpo == null) return;

            string[] rutasRopa =
            {
                "Torso",
                "Brazo_Izq/Manga_Izq",
                "Brazo_Der/Manga_Der"
            };

            bool aplicado = false;
            for (int i = 0; i < rutasRopa.Length; i++)
            {
                Transform parte = cuerpo.Find(rutasRopa[i]);
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Renderer r = parte != null ? parte.GetComponent<Renderer>() : null;
                if (r != null)
                {
                    r.sharedMaterial = matRopa;
                    aplicado = true;
                }
            }

            if (!aplicado)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Renderer rend = cuerpo.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = matRopa;
            }
        }

        private static Transform CrearPivoteHumanoide(string nombre, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            return go.transform;
        }

        private static void CrearParteHumanoide(
            string nombre,
            Transform parent,
            PrimitiveType tipo,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
        private static Material ObtenerOCrearMaterial(Shader shader, string path, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                else mat.color = color;
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Dictionary<int, Transform[]> CrearPuntosNavegacion(Transform edificio)
        {
            Transform existente = edificio.Find("PuntosNavegacion");
            if (existente != null)
            {
                Undo.DestroyObjectImmediate(existente.gameObject);
            }

            GameObject rootPuntos = new GameObject("PuntosNavegacion");
            rootPuntos.transform.SetParent(edificio, false);
            Undo.RegisterCreatedObjectUndo(rootPuntos, "Crear PuntosNavegacion");

            Dictionary<int, Transform[]> mapa = new Dictionary<int, Transform[]>();

            for (int piso = 1; piso <= 4; piso++)
            {
                float y = (piso - 1) * AlturaPiso;
                GameObject contenedorPiso = new GameObject("Puntos_Piso_" + piso);
                contenedorPiso.transform.SetParent(rootPuntos.transform, false);

                List<Vector3> candidatos = new List<Vector3>
                {
                    new Vector3(4.5f, y, 9.0f),    // Pasillo Oeste
                    new Vector3(12.0f, y, 9.0f),   // Pasillo Centro
                    new Vector3(19.5f, y, 9.0f),   // Pasillo Este
                    new Vector3(9.0f, y, 13.3f),   // Aula/Lab N1
                    new Vector3(15.0f, y, 13.3f),  // Aula/Lab N2
                    new Vector3(21.0f, y, 13.3f),  // Aula N3
                };

                if (piso == 1)
                {
                    candidatos.Add(new Vector3(2.2f, y, 4.3f));  // Sala_Inicial segura lejos de Fuego_1
                    candidatos.Add(new Vector3(7.8f, y, 3.0f));  // Aula_104 lejos de Fuego_2
                    candidatos.Add(new Vector3(21.0f, y, 3.5f)); // Vestibulo_Emergencia
                }
                else
                {
                    candidatos.Add(new Vector3(3.0f, y, 4.6f));  // Aula Sur 1
                    candidatos.Add(new Vector3(9.0f, y, 4.6f));  // Aula Sur 2
                    candidatos.Add(new Vector3(21.0f, y, 4.6f)); // Aula Sur 3
                }

                Transform[] puntosPiso = new Transform[candidatos.Count];
                for (int i = 0; i < candidatos.Count; i++)
                {
                    Vector3 posNav = AjustarANavMesh(candidatos[i], 2.0f);
                    GameObject wp = new GameObject($"WP_P{piso}_{i + 1}");
                    wp.transform.SetParent(contenedorPiso.transform, false);
                    wp.transform.position = posNav;
                    puntosPiso[i] = wp.transform;
                }

                mapa[piso] = puntosPiso;
            }

            return mapa;
        }

        private static PersonaEvacuando[] GenerarNpcs(
            Scene escena,
            GameObject personaPrefab,
            Transform puntoEncuentro,
            Dictionary<int, Transform[]> puntosPorPiso,
            Material[] materialesNpc,
            Material materialDesorientado)
        {
            GameObject antiguo = GameObject.Find("NPCs");
            if (antiguo != null)
            {
                Undo.DestroyObjectImmediate(antiguo);
            }

            GameObject rootNpcs = new GameObject("NPCs");
            SceneManager.MoveGameObjectToScene(rootNpcs, escena);
            Undo.RegisterCreatedObjectUndo(rootNpcs, "Crear contenedor NPCs");

            SpawnNpcConfig[] configuraciones = ObtenerConfiguracion24Npcs();
            Vector3[] slotsPatio = Generar24SlotsPatio();

            PersonaEvacuando[] resultado = new PersonaEvacuando[configuraciones.Length];

            for (int i = 0; i < configuraciones.Length; i++)
            {
                SpawnNpcConfig cfg = configuraciones[i];
                GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(personaPrefab, rootNpcs.transform);
                instancia.name = cfg.Nombre;
                instancia.transform.position = AjustarANavMesh(cfg.Posicion, 2.0f);
                instancia.transform.rotation = Quaternion.Euler(0f, (i * 53) % 360, 0f);
                Undo.RegisterCreatedObjectUndo(instancia, "Crear " + cfg.Nombre);

                // Configurar NavMeshAgent optimizado para puertas de 1m y Radeon Vega 8
                NavMeshAgent agente = instancia.GetComponent<NavMeshAgent>();
                agente.radius = 0.28f;
                agente.height = 1.8f;
                agente.speed = cfg.VelocidadNormal;
                agente.acceleration = 10f;
                agente.angularSpeed = 360f;
                agente.stoppingDistance = 0.55f;
                agente.avoidancePriority = 20 + (i % 12) * 5;
                agente.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                agente.autoRepath = true;

                // Material diferenciador en torso y mangas del humanoide
                AplicarMaterialRopa(
                    instancia,
                    cfg.Desorientado
                        ? materialDesorientado
                        : materialesNpc[cfg.ColorIndex % materialesNpc.Length]);

                // Subconjunto rotado de puntos de patrulla del piso correspondiente
                Transform[] todosPuntosPiso = puntosPorPiso[cfg.Piso];
                Transform[] patrullaPersonal = ConstruirPatrullaRotada(todosPuntosPiso, i, 5);

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                PersonaEvacuando scriptNpc = instancia.GetComponent<PersonaEvacuando>();
                SerializedObject so = new SerializedObject(scriptNpc);
                so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
                so.FindProperty("destinoEnPatio").vector3Value = AjustarANavMesh(slotsPatio[i], 2.0f);
                so.FindProperty("usarDestinoEnPatio").boolValue = true;
                so.FindProperty("estadoActual").enumValueIndex = (int)EstadoNPC.ActividadNormal;
                so.FindProperty("desorientadoEnEmergencia").boolValue = cfg.Desorientado;
                so.FindProperty("velocidadNormal").floatValue = cfg.VelocidadNormal;
                so.FindProperty("velocidadEvacuacion").floatValue = cfg.VelocidadEvacuacion;
                so.FindProperty("tiempoEsperaMin").floatValue = cfg.TiempoEsperaMin;
                so.FindProperty("tiempoEsperaMax").floatValue = cfg.TiempoEsperaMax;

                SerializedProperty propPatrulla = so.FindProperty("puntosPatrulla");
                propPatrulla.arraySize = patrullaPersonal.Length;
                for (int w = 0; w < patrullaPersonal.Length; w++)
                {
                    propPatrulla.GetArrayElementAtIndex(w).objectReferenceValue = patrullaPersonal[w];
                }

                so.ApplyModifiedProperties();
                resultado[i] = scriptNpc;
            }

            return resultado;
        }

        // DEFENSA: Aqui nacen los 24 NPCs base del edificio (los 3 rescatables extra se crean en ConfiguradorMisionesBloqueoFICCT).
        // Para aumentar +1 estudiante que evacue solo (de 16 a 17), se agrega una entrada aqui con Desorientado=false,
        // un slot extra en Generar24SlotsPatio() y su perfil visual en ConfiguradorPersonasMovimientoFICCT.ObtenerPerfiles27Npcs().
        private static SpawnNpcConfig[] ObtenerConfiguracion24Npcs()
        {
            return new[]
            {
                // Piso 1 (y = 0) - 6 NPCs (aulas, vestibulo, pasillo y 1 desorientado facil de hallar)
                new SpawnNpcConfig { Piso = 1, Nombre = "NPC_P1_01_Aula101", Posicion = new Vector3(8.6f, 0f, 13.4f), Desorientado = false, VelocidadNormal = 1.45f, VelocidadEvacuacion = 3.5f, TiempoEsperaMin = 1.5f, TiempoEsperaMax = 4.0f, ColorIndex = 0 },
                new SpawnNpcConfig { Piso = 1, Nombre = "NPC_P1_02_Aula102", Posicion = new Vector3(14.6f, 0f, 16.4f), Desorientado = false, VelocidadNormal = 1.75f, VelocidadEvacuacion = 4.1f, TiempoEsperaMin = 2.0f, TiempoEsperaMax = 4.5f, ColorIndex = 1 },
                new SpawnNpcConfig { Piso = 1, Nombre = "NPC_P1_03_Aula103", Posicion = new Vector3(21.4f, 0f, 13.4f), Desorientado = false, VelocidadNormal = 1.55f, VelocidadEvacuacion = 3.7f, TiempoEsperaMin = 1.2f, TiempoEsperaMax = 3.2f, ColorIndex = 2 },
                new SpawnNpcConfig { Piso = 1, Nombre = "NPC_P1_04_Vestibulo", Posicion = new Vector3(21.2f, 0f, 2.2f), Desorientado = false, VelocidadNormal = 1.85f, VelocidadEvacuacion = 4.2f, TiempoEsperaMin = 1.8f, TiempoEsperaMax = 3.8f, ColorIndex = 3 },
                new SpawnNpcConfig { Piso = 1, Nombre = "NPC_P1_05_Pasillo", Posicion = new Vector3(13.5f, 0f, 9.6f), Desorientado = false, VelocidadNormal = 1.65f, VelocidadEvacuacion = 3.8f, TiempoEsperaMin = 1.4f, TiempoEsperaMax = 3.5f, ColorIndex = 4 },
                new SpawnNpcConfig { Piso = 1, Nombre = "NPC_P1_06_Desorientado", Posicion = new Vector3(7.2f, 0f, 9.4f), Desorientado = true, VelocidadNormal = 1.35f, VelocidadEvacuacion = 3.6f, TiempoEsperaMin = 2.5f, TiempoEsperaMax = 5.0f, ColorIndex = 0 },

                // Piso 2 (y = 3.2) - 6 NPCs (Laboratorio_Computo, aulas, pasillo y 1 desorientado)
                new SpawnNpcConfig { Piso = 2, Nombre = "NPC_P2_01_LabComputoA", Posicion = new Vector3(8.8f, 3.2f, 13.1f), Desorientado = false, VelocidadNormal = 1.50f, VelocidadEvacuacion = 3.6f, TiempoEsperaMin = 2.0f, TiempoEsperaMax = 4.5f, ColorIndex = 1 },
                new SpawnNpcConfig { Piso = 2, Nombre = "NPC_P2_02_LabComputoB", Posicion = new Vector3(14.8f, 3.2f, 13.1f), Desorientado = false, VelocidadNormal = 1.70f, VelocidadEvacuacion = 4.0f, TiempoEsperaMin = 1.6f, TiempoEsperaMax = 3.6f, ColorIndex = 2 },
                new SpawnNpcConfig { Piso = 2, Nombre = "NPC_P2_03_Aula201", Posicion = new Vector3(20.6f, 3.2f, 16.4f), Desorientado = false, VelocidadNormal = 1.40f, VelocidadEvacuacion = 3.4f, TiempoEsperaMin = 2.2f, TiempoEsperaMax = 4.8f, ColorIndex = 3 },
                new SpawnNpcConfig { Piso = 2, Nombre = "NPC_P2_04_Aula202", Posicion = new Vector3(3.2f, 3.2f, 4.5f), Desorientado = false, VelocidadNormal = 1.80f, VelocidadEvacuacion = 4.2f, TiempoEsperaMin = 1.2f, TiempoEsperaMax = 3.0f, ColorIndex = 4 },
                new SpawnNpcConfig { Piso = 2, Nombre = "NPC_P2_05_Aula203", Posicion = new Vector3(9.4f, 3.2f, 4.5f), Desorientado = false, VelocidadNormal = 1.60f, VelocidadEvacuacion = 3.9f, TiempoEsperaMin = 1.8f, TiempoEsperaMax = 4.2f, ColorIndex = 0 },
                new SpawnNpcConfig { Piso = 2, Nombre = "NPC_P2_06_Desorientado", Posicion = new Vector3(12.0f, 3.2f, 9.5f), Desorientado = true, VelocidadNormal = 1.40f, VelocidadEvacuacion = 3.7f, TiempoEsperaMin = 2.4f, TiempoEsperaMax = 4.8f, ColorIndex = 1 },

                // Piso 3 (y = 6.4) - 6 NPCs (aulas y pasillo)
                new SpawnNpcConfig { Piso = 3, Nombre = "NPC_P3_01_Aula301", Posicion = new Vector3(9.2f, 6.4f, 13.4f), Desorientado = false, VelocidadNormal = 1.55f, VelocidadEvacuacion = 3.8f, TiempoEsperaMin = 1.5f, TiempoEsperaMax = 3.8f, ColorIndex = 2 },
                new SpawnNpcConfig { Piso = 3, Nombre = "NPC_P3_02_Aula302", Posicion = new Vector3(15.2f, 6.4f, 16.4f), Desorientado = false, VelocidadNormal = 1.75f, VelocidadEvacuacion = 4.1f, TiempoEsperaMin = 1.8f, TiempoEsperaMax = 4.0f, ColorIndex = 3 },
                new SpawnNpcConfig { Piso = 3, Nombre = "NPC_P3_03_Aula303", Posicion = new Vector3(21.2f, 6.4f, 13.4f), Desorientado = false, VelocidadNormal = 1.45f, VelocidadEvacuacion = 3.5f, TiempoEsperaMin = 2.1f, TiempoEsperaMax = 4.6f, ColorIndex = 4 },
                new SpawnNpcConfig { Piso = 3, Nombre = "NPC_P3_04_Aula304", Posicion = new Vector3(3.2f, 6.4f, 4.5f), Desorientado = false, VelocidadNormal = 1.85f, VelocidadEvacuacion = 4.3f, TiempoEsperaMin = 1.3f, TiempoEsperaMax = 3.4f, ColorIndex = 0 },
                new SpawnNpcConfig { Piso = 3, Nombre = "NPC_P3_05_Aula306", Posicion = new Vector3(21.2f, 6.4f, 4.5f), Desorientado = false, VelocidadNormal = 1.65f, VelocidadEvacuacion = 3.9f, TiempoEsperaMin = 1.6f, TiempoEsperaMax = 3.9f, ColorIndex = 1 },
                new SpawnNpcConfig { Piso = 3, Nombre = "NPC_P3_06_Pasillo", Posicion = new Vector3(10.5f, 6.4f, 8.6f), Desorientado = false, VelocidadNormal = 1.50f, VelocidadEvacuacion = 3.7f, TiempoEsperaMin = 1.9f, TiempoEsperaMax = 4.4f, ColorIndex = 2 },

                // Piso 4 (y = 9.6) - 6 NPCs (Laboratorio_Redes, aulas y pasillo)
                new SpawnNpcConfig { Piso = 4, Nombre = "NPC_P4_01_LabRedesA", Posicion = new Vector3(9.2f, 9.6f, 13.1f), Desorientado = false, VelocidadNormal = 1.60f, VelocidadEvacuacion = 3.9f, TiempoEsperaMin = 1.7f, TiempoEsperaMax = 4.1f, ColorIndex = 3 },
                new SpawnNpcConfig { Piso = 4, Nombre = "NPC_P4_02_LabRedesB", Posicion = new Vector3(14.8f, 9.6f, 13.1f), Desorientado = false, VelocidadNormal = 1.80f, VelocidadEvacuacion = 4.2f, TiempoEsperaMin = 1.4f, TiempoEsperaMax = 3.5f, ColorIndex = 4 },
                new SpawnNpcConfig { Piso = 4, Nombre = "NPC_P4_03_Aula401", Posicion = new Vector3(20.8f, 9.6f, 16.4f), Desorientado = false, VelocidadNormal = 1.45f, VelocidadEvacuacion = 3.5f, TiempoEsperaMin = 2.0f, TiempoEsperaMax = 4.7f, ColorIndex = 0 },
                new SpawnNpcConfig { Piso = 4, Nombre = "NPC_P4_04_Aula402", Posicion = new Vector3(3.2f, 9.6f, 4.5f), Desorientado = false, VelocidadNormal = 1.70f, VelocidadEvacuacion = 4.0f, TiempoEsperaMin = 1.5f, TiempoEsperaMax = 3.6f, ColorIndex = 1 },
                new SpawnNpcConfig { Piso = 4, Nombre = "NPC_P4_05_Aula404", Posicion = new Vector3(21.2f, 9.6f, 4.5f), Desorientado = false, VelocidadNormal = 1.55f, VelocidadEvacuacion = 3.7f, TiempoEsperaMin = 1.9f, TiempoEsperaMax = 4.3f, ColorIndex = 2 },
                new SpawnNpcConfig { Piso = 4, Nombre = "NPC_P4_06_Pasillo", Posicion = new Vector3(16.5f, 9.6f, 9.2f), Desorientado = false, VelocidadNormal = 1.90f, VelocidadEvacuacion = 4.4f, TiempoEsperaMin = 1.2f, TiempoEsperaMax = 3.1f, ColorIndex = 3 }
            };
        }

        private static Transform[] ConstruirPatrullaRotada(Transform[] basePuntos, int offset, int cantidad)
        {
            int count = Mathf.Min(cantidad, basePuntos.Length);
            Transform[] res = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                res[i] = basePuntos[(offset + i * 2) % basePuntos.Length];
            }
            return res;
        }

        private static Vector3[] Generar24SlotsPatio()
        {
            // Cuadricula 6x4 distribuida alrededor de PuntoEncuentro (33,0,6) dentro del patio [24..42, -3..21]
            float[] xs = { 27.5f, 29.5f, 31.5f, 34.5f, 36.5f, 38.5f };
            float[] zs = { 0.0f, 2.5f, 10.5f, 13.5f };
            Vector3[] slots = new Vector3[xs.Length * zs.Length];
            int idx = 0;
            for (int r = 0; r < zs.Length; r++)
            {
                for (int c = 0; c < xs.Length; c++)
                {
                    slots[idx++] = new Vector3(xs[c], 0f, zs[r]);
                }
            }
            return slots;
        }

        private static GestorEmergencia ConfigurarEmergenciaYAlarma(
            GameObject gestorGo,
            GameObject alarmaBase,
            AudioClip clipAlarma,
            PersonaEvacuando[] npcs)
        {
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorEmergencia gestor = gestorGo.GetComponent<GestorEmergencia>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            AudioSource fuente = gestorGo.GetComponent<AudioSource>();
            if (fuente == null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                fuente = Undo.AddComponent<AudioSource>(gestorGo);
            }
            fuente.playOnAwake = false;
            fuente.loop = true;
            fuente.spatialBlend = 0f;
            fuente.clip = clipAlarma;

            SerializedObject soGestor = new SerializedObject(gestor);
            soGestor.FindProperty("segundosAntesDeEmpezar").floatValue = 20f;
            soGestor.FindProperty("activacionAutomatica").boolValue = true;
            soGestor.FindProperty("fuenteAlarma").objectReferenceValue = fuente;
            soGestor.FindProperty("clipAlarma").objectReferenceValue = clipAlarma;
            soGestor.FindProperty("volumenAlarma").floatValue = 0.65f;
            soGestor.FindProperty("repetirAlarmaEnBucle").boolValue = true;

            List<PersonaEvacuando> todos = new List<PersonaEvacuando>(npcs);
            PersonaEvacuando[] enEscena = Object.FindObjectsByType<PersonaEvacuando>();
            for (int i = 0; i < enEscena.Length; i++)
            {
                if (enEscena[i] != null && !todos.Contains(enEscena[i]))
                {
                    todos.Add(enEscena[i]);
                }
            }

            SerializedProperty propNpcs = soGestor.FindProperty("personasEvacuacion");
            propNpcs.arraySize = todos.Count;
            for (int i = 0; i < todos.Count; i++)
            {
                propNpcs.GetArrayElementAtIndex(i).objectReferenceValue = todos[i];
            }
            soGestor.ApplyModifiedProperties();

            // Configurar Marcador_Alarma_Base como pulsador interactivo
            int layerInteractuable = LayerMask.NameToLayer("Interactuable");
            if (layerInteractuable >= 0)
            {
                alarmaBase.layer = layerInteractuable;
            }

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            if (alarmaBase.GetComponent<Collider>() == null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Undo.AddComponent<BoxCollider>(alarmaBase);
            }

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            PulsadorAlarma pulsador = alarmaBase.GetComponent<PulsadorAlarma>();
            if (pulsador == null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                pulsador = Undo.AddComponent<PulsadorAlarma>(alarmaBase);
            }

            SerializedObject soPulsador = new SerializedObject(pulsador);
            soPulsador.FindProperty("gestorEmergencia").objectReferenceValue = gestor;
            soPulsador.ApplyModifiedProperties();

            return gestor;
        }

        private static void ConfigurarSistemaInteraccion(GameObject jugador)
        {
            // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
            Transform mainCam = jugador.transform.Find("Main Camera");
            // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
            if (mainCam == null && Camera.main != null)
            {
                // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
                mainCam = Camera.main.transform;
            }

            // Buscar InputActionReference para Player/Interact del asset existente
            InputActionReference interactRef = BuscarAccionInteractuar();

            // Crear o reutilizar texto de prompt en HUD
            TMP_Text promptTexto = ObtenerOCrearPromptHud();

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            SistemaInteraccion si = jugador.GetComponent<SistemaInteraccion>();
            if (si == null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                si = Undo.AddComponent<SistemaInteraccion>(jugador);
            }

            int layerJugador = LayerMask.NameToLayer("Jugador");
            int mask = ~(1 << 2);
            if (layerJugador >= 0)
            {
                mask &= ~(1 << layerJugador);
            }

            SerializedObject so = new SerializedObject(si);
            so.FindProperty("camara").objectReferenceValue = mainCam;
            so.FindProperty("accionInteractuar").objectReferenceValue = interactRef;
            so.FindProperty("textoPrompt").objectReferenceValue = promptTexto;
            so.FindProperty("distanciaInteraccion").floatValue = 3.2f;
            so.FindProperty("capasInteraccion").intValue = mask;
            so.ApplyModifiedProperties();
        }

        private static InputActionReference BuscarAccionInteractuar()
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is InputActionReference actionRef &&
                    actionRef.action != null &&
                    actionRef.action.name == "Interact")
                {
                    return actionRef;
                }
            }
            return null;
        }

        private static TMP_Text ObtenerOCrearPromptHud()
        {
            GameObject hud = GameObject.Find("HUD");
            if (hud == null)
            {
                return null;
            }

            Transform existente = hud.transform.Find("PromptInteraccion");
            GameObject go;
            TextMeshProUGUI tmp;

            if (existente == null)
            {
                go = new GameObject("PromptInteraccion", typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(hud.transform, false);
                Undo.RegisterCreatedObjectUndo(go, "Crear PromptInteraccion");
                tmp = go.GetComponent<TextMeshProUGUI>();
            }
            else
            {
                go = existente.gameObject;
                tmp = go.GetComponent<TextMeshProUGUI>();
                if (tmp == null)
                {
                    // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                    tmp = Undo.AddComponent<TextMeshProUGUI>(go);
                }
            }

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.18f);
            rt.anchorMax = new Vector2(0.5f, 0.18f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(820f, 64f);

            tmp.text = string.Empty;
            tmp.fontSize = 30f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            go.SetActive(false);

            return tmp;
        }

        private static Vector3 AjustarANavMesh(Vector3 candidato, float radio)
        {
            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, radio, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return candidato;
        }
    }
}
