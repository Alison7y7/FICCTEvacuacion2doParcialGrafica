using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Configuracion y validacion idempotente para:
    /// - 3 personas atrapadas/heridas rescatables (conservando los 24 NPC originales)
    /// - Sistema centralizado GestorMisiones (2 misiones obligatorias + punto de encuentro)
    /// - HUD de misiones y estado de ruta sin superposiciones
    /// - Bloqueo dinamico de la salida principal con NavMeshObstacle (Carve) tras 25s
    /// </summary>
    public static class ConfiguradorMisionesBloqueoFICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";
        private const string PrefabPersonaPath = "Assets/Prefabs/Persona.prefab";
        private const string MatPersonaBasePath = "Assets/Materiales/Mat_Persona.mat";
        private const string MatRescatablePath = "Assets/Materiales/NPC/Mat_NPC_Rescatable.mat";
        private const string MatParedPath = "Assets/Materiales/Mat_Pared.mat";
        private const string MatPisoPath = "Assets/Materiales/Mat_Piso.mat";
        private const string MatSalidaPath = "Assets/Materiales/Mat_Salida.mat";

        [MenuItem("FICCT/Configurar Rescate Misiones y Bloqueo")]
        public static void ConfigurarTodo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Misiones] Sal del Modo Play antes de ejecutar esta configuracion.");
                return;
            }

            Scene escena = SceneManager.GetActiveScene();
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;

                escena = EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            GameObject edificio = GameObject.Find("Edificio");
            GameObject emergencia = GameObject.Find("Emergencia");
            GameObject gestorGo = GameObject.Find("Emergencia/GestorEmergencia");
            GameObject jugador = GameObject.Find("Jugador");
            GameObject hud = GameObject.Find("HUD");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;

            if (edificio == null || emergencia == null || gestorGo == null ||
                jugador == null || hud == null || puntoEncuentro == null)
            {
                Debug.LogError("[FICCT-Misiones] Faltan objetos base en Escenario.unity (Edificio, Emergencia, Jugador, HUD o PuntoEncuentro).");
                return;
            }

            GameObject personaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPersonaPath);
            Material matPared = AssetDatabase.LoadAssetAtPath<Material>(MatParedPath);
            Material matPiso = AssetDatabase.LoadAssetAtPath<Material>(MatPisoPath);
            Material matSalida = AssetDatabase.LoadAssetAtPath<Material>(MatSalidaPath);
            if (personaPrefab == null || matPared == null || matPiso == null || matSalida == null)
            {
                Debug.LogError("[FICCT-Misiones] No se pudieron cargar Persona.prefab o los materiales base.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Rescate Misiones y Bloqueo FICCT");

            Material matRescatable = ObtenerOCrearMaterialRescatable();

            // 1. Generar las 3 personas rescatables en pisos 2, 3 y 4 (conservando los 24 NPC existentes)
            List<PersonaEvacuando> rescatables = GenerarTresRescatables(
                escena, personaPrefab, puntoEncuentro, matRescatable, matSalida);

            // Actualizar lista de GestorEmergencia para incluir todos los NPCs (24 + 3) sin perder referencias
            GestorEmergencia gestorEm = gestorGo.GetComponent<GestorEmergencia>();
            ActualizarListaNpcsEnGestorEmergencia(gestorEm);

            // 2. Configurar BloqueoRuta dinamico en Salida Principal (x=23.5, y=0, z=9)
            BloqueoRuta bloqueo = ConfigurarBloqueoRuta(emergencia.transform, gestorEm, puntoEncuentro, matPared, matPiso);

            // 3. Configurar GestorMisiones
            GestorMisiones gestorMisiones = ConfigurarGestorMisiones(
                emergencia.transform, gestorEm, jugador.transform, puntoEncuentro, bloqueo);

            // 4. Ampliar HUD con objetivos, contador de rescates, estado de ruta y notificacion
            ConfigurarHudMisiones(hud, gestorMisiones);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("[FICCT-Misiones] Configuracion de rescate, misiones, HUD y bloqueo dinamico guardada correctamente.");
            ValidarTodo();
        }

        [MenuItem("FICCT/Validar Rescate Misiones y Bloqueo")]
        public static void ValidarTodo()
        {
            Scene escena = SceneManager.GetActiveScene();
            List<string> errores = new List<string>();
            List<string> info = new List<string>();

            // 1. NPCs (24 originales + 3 rescatables = 27) y posicion valida en NavMesh
            PersonaEvacuando[] todosNpcs = Object.FindObjectsByType<PersonaEvacuando>();
            int regulares = 0;
            int rescatables = 0;
            GameObject edificio = GameObject.Find("Edificio");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;

            NavMeshHit hitPatio = default;
            bool patioEnNavMesh = puntoEncuentro != null &&
                NavMesh.SamplePosition(puntoEncuentro.position, out hitPatio, 2.5f, NavMesh.AllAreas);
            if (!patioEnNavMesh)
                errores.Add("PuntoEncuentro no esta sobre una zona valida del NavMesh.");

            for (int i = 0; i < todosNpcs.Length; i++)
            {
                PersonaEvacuando p = todosNpcs[i];
                if (p.EsRescatable)
                {
                    rescatables++;
                    if (!NavMesh.SamplePosition(p.transform.position, out NavMeshHit hitResc, 1.5f, NavMesh.AllAreas))
                    {
                        errores.Add("Rescatable '" + p.name + "' no esta sobre el NavMesh.");
                    }
                    else if (patioEnNavMesh)
                    {
                        NavMeshPath path = new NavMeshPath();
                        if (!NavMesh.CalculatePath(hitResc.position, hitPatio.position, NavMesh.AllAreas, path) ||
                            path.status != NavMeshPathStatus.PathComplete)
                        {
                            errores.Add("Rescatable '" + p.name + "' no tiene ruta completa hasta PuntoEncuentro.");
                        }
                    }
                }
                else
                {
                    regulares++;
                }
            }

            info.Add($"NPCs regulares: {regulares} (esperado >=24) | Rescatables: {rescatables} (esperado 3) | Total: {todosNpcs.Length}.");
            if (regulares < 24) errores.Add("Faltan NPCs originales (encontrados " + regulares + "/24).");
            if (rescatables < 3) errores.Add("Faltan NPCs rescatables (encontrados " + rescatables + "/3).");

            // 2. GestorMisiones y conexiones
            GameObject gmGo = GameObject.Find("Emergencia/GestorMisiones");
            GestorMisiones gm = gmGo != null ? gmGo.GetComponent<GestorMisiones>() : null;
            if (gm == null)
            {
                errores.Add("Falta Emergencia/GestorMisiones.");
            }
            else
            {
                SerializedObject soGm = new SerializedObject(gm);
                if (soGm.FindProperty("gestorEmergencia").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a GestorEmergencia.");
                if (soGm.FindProperty("jugador").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a Jugador.");
                if (soGm.FindProperty("puntoEncuentro").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a PuntoEncuentro.");
                if (soGm.FindProperty("bloqueoRutaPrincipal").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a BloqueoRuta.");
                info.Add("GestorMisiones configurado -> Total misiones: " + gm.TotalMisiones + ", rescatables objetivo: " + gm.TotalPersonasARescatar + ".");
            }

            // 3. BloqueoRuta y NavMeshObstacle con Carve + validacion estatica pre-bloqueo y ruta alternativa
            GameObject bloqGo = GameObject.Find("Emergencia/Bloqueo_SalidaPrincipal");
            BloqueoRuta bloq = bloqGo != null ? bloqGo.GetComponent<BloqueoRuta>() : null;
            if (bloq == null)
            {
                errores.Add("Falta Emergencia/Bloqueo_SalidaPrincipal.");
            }
            else
            {
                NavMeshObstacle obs = bloqGo.GetComponent<NavMeshObstacle>();
                Collider col = bloqGo.GetComponent<Collider>();
                if (obs == null)
                {
                    errores.Add("Bloqueo_SalidaPrincipal no tiene NavMeshObstacle.");
                }
                else
                {
                    if (!obs.carving)
                        errores.Add("NavMeshObstacle en Bloqueo_SalidaPrincipal no tiene Carving habilitado.");
                    if (obs.enabled)
                        errores.Add("NavMeshObstacle deberia iniciar deshabilitado antes de la emergencia.");
                }
                if (col == null || col.isTrigger)
                    errores.Add("Bloqueo_SalidaPrincipal requiere un Collider solido (isTrigger = false).");
                else if (col.enabled)
                    errores.Add("Collider solido del bloqueo deberia iniciar deshabilitado antes de la emergencia.");

                SerializedObject soB = new SerializedObject(bloq);
                if (soB.FindProperty("gestorEmergencia").objectReferenceValue == null)
                    errores.Add("BloqueoRuta sin referencia a GestorEmergencia.");
                info.Add("BloqueoRuta configurado con Carve (" + soB.FindProperty("retrasoTrasEmergencia").floatValue + "s tras emergencia).");
            }

            // Verificar rutas estaticas pre-bloqueo desde los 4 pisos y ruta alternativa por Salida de Emergencia
            if (patioEnNavMesh)
            {
                Vector3[] puntos4Pisos =
                {
                    new Vector3(3.0f, 0.0f, 3.0f),
                    new Vector3(12.0f, 3.2f, 13.1f),
                    new Vector3(21.0f, 6.4f, 13.4f),
                    new Vector3(12.0f, 9.6f, 13.1f),
                    new Vector3(21.0f, 0.0f, 3.0f) // Vestibulo -> Salida de Emergencia (ruta alternativa)
                };

                int completasPre = 0;
                for (int i = 0; i < puntos4Pisos.Length; i++)
                {
                    if (NavMesh.SamplePosition(puntos4Pisos[i], out NavMeshHit hOrig, 2.0f, NavMesh.AllAreas))
                    {
                        NavMeshPath path = new NavMeshPath();
                        if (NavMesh.CalculatePath(hOrig.position, hitPatio.position, NavMesh.AllAreas, path) &&
                            path.status == NavMeshPathStatus.PathComplete)
                        {
                            completasPre++;
                        }
                    }
                }
                info.Add($"Rutas NavMesh pre-bloqueo verificadas (4 pisos + salida alternativa): {completasPre}/{puntos4Pisos.Length} completas.");
                if (completasPre < puntos4Pisos.Length)
                    errores.Add("Existen rutas incompletas en el NavMesh estatico.");
            }

            // 4. HUD conectado
            GameObject hud = GameObject.Find("HUD");
            HudEmergencia hudEm = hud != null ? hud.GetComponent<HudEmergencia>() : null;
            if (hudEm == null)
            {
                errores.Add("HUD no tiene HudEmergencia.");
            }
            else
            {
                SerializedObject soH = new SerializedObject(hudEm);
                if (soH.FindProperty("gestorMisiones").objectReferenceValue == null ||
                    soH.FindProperty("textoMisionAlarma").objectReferenceValue == null ||
                    soH.FindProperty("textoMisionRescate").objectReferenceValue == null ||
                    soH.FindProperty("textoObjetivoPatio").objectReferenceValue == null ||
                    soH.FindProperty("textoEstadoRuta").objectReferenceValue == null)
                {
                    errores.Add("HudEmergencia tiene referencias nulas hacia el HUD de misiones.");
                }
            }

            // 5. Conservacion de sistemas anteriores
            if (edificio == null || edificio.GetComponent<NavMeshSurface>() == null || edificio.GetComponent<NavMeshSurface>().navMeshData == null)
                errores.Add("NavMeshSurface no esta disponible en Edificio.");
            if (Object.FindObjectsByType<ExtintorRecogible>().Length < 4)
                errores.Add("Faltan extintores de la fase anterior.");
            if (Object.FindObjectsByType<Fuego>().Length < 6)
                errores.Add("Faltan focos de fuego de la fase anterior.");

            GameObject jugador = GameObject.Find("Jugador");
            if (jugador == null || jugador.GetComponent<SistemaInteraccion>() == null ||
                jugador.GetComponent<SistemaExtintor>() == null || jugador.GetComponent<SaludJugador>() == null ||
                jugador.GetComponent<ControladorPrimeraPersona>() == null)
            {
                errores.Add("Faltan componentes esenciales en Jugador.");
            }

            // 6. Missing scripts
            int missingScripts = 0;
            foreach (GameObject root in escena.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            if (missingScripts > 0)
                errores.Add("Se detectaron " + missingScripts + " componentes con script faltante.");

            info.Add("Nota tecnica: El carving en tiempo real del NavMeshObstacle se verifica en ejecucion diferida al activar el bloqueo durante Play Mode ([BloqueoRuta-ValidacionDinamica]).");

            foreach (string line in info)
                Debug.Log("[FICCT-Misiones-Validacion] " + line);

            if (errores.Count == 0)
                Debug.Log("[FICCT-Misiones-Validacion] EXITO: Rescate (3 personas), GestorMisiones, HUD y BloqueoRuta validados estaticamente sin errores.");
            else
                foreach (string err in errores)
                    Debug.LogError("[FICCT-Misiones-Validacion] ERROR: " + err);
        }

        private static Material ObtenerOCrearMaterialRescatable()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatRescatablePath);
            if (mat == null)
            {
                Material baseMat = AssetDatabase.LoadAssetAtPath<Material>(MatPersonaBasePath);
                Shader sh = baseMat != null ? baseMat.shader : Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(sh);
                Color colorAlertaRescate = new Color(0.95f, 0.28f, 0.18f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colorAlertaRescate);
                else mat.color = colorAlertaRescate;
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
                AssetDatabase.CreateAsset(mat, MatRescatablePath);
                AssetDatabase.SaveAssets();
            }
            return mat;
        }

        private static List<PersonaEvacuando> GenerarTresRescatables(
            Scene escena,
            GameObject personaPrefab,
            Transform puntoEncuentro,
            Material matRescatable,
            Material matIndicador)
        {
            GameObject antiguo = GameObject.Find("Rescatables");
            if (antiguo != null)
            {
                Undo.DestroyObjectImmediate(antiguo);
            }

            GameObject root = new GameObject("Rescatables");
            SceneManager.MoveGameObjectToScene(root, escena);
            Undo.RegisterCreatedObjectUndo(root, "Crear contenedor Rescatables");

            (string nombre, Vector3 pos, Vector3 slotPatio, float rotY)[] configs =
            {
                ("Rescatable_P2_LabComputo", new Vector3(7.4f, 3.2f, 16.6f), new Vector3(31.5f, 0f, 4.0f), 145f),
                ("Rescatable_P3_Aula306", new Vector3(22.6f, 6.4f, 4.6f), new Vector3(33.0f, 0f, 4.0f), -45f),
                ("Rescatable_P4_LabRedes", new Vector3(16.8f, 9.6f, 16.6f), new Vector3(34.5f, 0f, 4.0f), 195f)
            };

            List<PersonaEvacuando> lista = new List<PersonaEvacuando>(configs.Length);

            for (int i = 0; i < configs.Length; i++)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(personaPrefab, root.transform);
                inst.name = configs[i].nombre;
                inst.transform.position = AjustarANavMesh(configs[i].pos, 2.0f);
                inst.transform.rotation = Quaternion.Euler(0f, configs[i].rotY, 0f);
                Undo.RegisterCreatedObjectUndo(inst, "Crear " + configs[i].nombre);

                NavMeshAgent ag = inst.GetComponent<NavMeshAgent>();
                ag.radius = 0.28f;
                ag.height = 1.8f;
                ag.speed = 3.6f;
                ag.acceleration = 10f;
                ag.angularSpeed = 360f;
                ag.avoidancePriority = 15 + i * 5;
                ag.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                ag.autoRepath = true;

                // Postura y color diferenciados (herido/atrapado) + marcador visual superior
                Transform cuerpo = inst.transform.Find("Cuerpo");
                if (cuerpo != null)
                {
                    cuerpo.localPosition = new Vector3(0f, 0.74f, 0f);
                    cuerpo.localScale = new Vector3(0.55f, 0.72f, 0.55f);
                    cuerpo.localRotation = Quaternion.Euler(12f, 0f, 0f);

                    Renderer rend = cuerpo.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        rend.sharedMaterial = matRescatable;
                    }
                }

                GameObject indicador = GameObject.CreatePrimitive(PrimitiveType.Cube);
                indicador.name = "Indicador_Rescate";
                indicador.transform.SetParent(inst.transform, false);
                indicador.transform.localPosition = new Vector3(0f, 2.05f, 0f);
                indicador.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                indicador.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
                Collider colInd = indicador.GetComponent<Collider>();
                if (colInd != null) Object.DestroyImmediate(colInd);
                Renderer rInd = indicador.GetComponent<Renderer>();
                if (rInd != null) rInd.sharedMaterial = matIndicador;

                PersonaEvacuando npc = inst.GetComponent<PersonaEvacuando>();
                SerializedObject so = new SerializedObject(npc);
                so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
                so.FindProperty("destinoEnPatio").vector3Value = AjustarANavMesh(configs[i].slotPatio, 2.0f);
                so.FindProperty("usarDestinoEnPatio").boolValue = true;
                so.FindProperty("estadoActual").enumValueIndex = (int)EstadoNPC.Desorientado;
                so.FindProperty("desorientadoEnEmergencia").boolValue = false;
                so.FindProperty("esRescatable").boolValue = true;
                so.FindProperty("velocidadEvacuacion").floatValue = 3.6f;
                so.FindProperty("distanciaSeguimiento").floatValue = 1.8f;
                so.FindProperty("incrementoDistanciaPorSeguidor").floatValue = 1.15f;
                so.FindProperty("indicadorRescate").objectReferenceValue = indicador;
                so.ApplyModifiedProperties();

                lista.Add(npc);
            }

            return lista;
        }

        private static void ActualizarListaNpcsEnGestorEmergencia(GestorEmergencia gestor)
        {
            PersonaEvacuando[] todos = Object.FindObjectsByType<PersonaEvacuando>();
            SerializedObject so = new SerializedObject(gestor);
            SerializedProperty prop = so.FindProperty("personasEvacuacion");
            prop.arraySize = todos.Length;
            for (int i = 0; i < todos.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = todos[i];
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(gestor);
        }

        private static BloqueoRuta ConfigurarBloqueoRuta(
            Transform emergenciaRoot,
            GestorEmergencia gestorEmergencia,
            Transform puntoEncuentro,
            Material matPared,
            Material matPiso)
        {
            Transform antiguo = emergenciaRoot.Find("Bloqueo_SalidaPrincipal");
            if (antiguo != null)
            {
                Undo.DestroyObjectImmediate(antiguo.gameObject);
            }

            GameObject bloqueoGo = new GameObject("Bloqueo_SalidaPrincipal");
            int layerEscenario = LayerMask.NameToLayer("Escenario");
            bloqueoGo.layer = layerEscenario >= 0 ? layerEscenario : 0;
            bloqueoGo.transform.SetParent(emergenciaRoot, false);
            // En la Salida_Principal (24, 0, 9), dejando libre Pasillo -> Vestibulo -> Salida_Emergencia (24, 0, 3)
            bloqueoGo.transform.position = new Vector3(23.5f, 0f, 9.0f);
            Undo.RegisterCreatedObjectUndo(bloqueoGo, "Crear Bloqueo_SalidaPrincipal");

            BoxCollider colSolido = bloqueoGo.AddComponent<BoxCollider>();
            colSolido.isTrigger = false;
            colSolido.center = new Vector3(0f, 1.1f, 0f);
            colSolido.size = new Vector3(1.1f, 2.2f, 1.8f);
            colSolido.enabled = false;

            NavMeshObstacle obstaculo = bloqueoGo.AddComponent<NavMeshObstacle>();
            obstaculo.shape = NavMeshObstacleShape.Box;
            obstaculo.center = new Vector3(0f, 1.1f, 0f);
            obstaculo.size = new Vector3(1.3f, 2.2f, 2.0f);
            obstaculo.carving = true;
            obstaculo.carveOnlyStationary = true;
            obstaculo.enabled = false;

            // Escombros visuales sencillos (sin colliders extras)
            GameObject visuales = new GameObject("Visuales_Escombros");
            visuales.transform.SetParent(bloqueoGo.transform, false);

            CrearEscombro("Escombro_Base", visuales.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0f, 8f, 0f), new Vector3(1.0f, 0.9f, 1.6f), matPiso);
            CrearEscombro("Viga_Caida_1", visuales.transform, new Vector3(-0.1f, 1.15f, -0.25f), new Vector3(18f, -15f, 28f), new Vector3(0.45f, 1.6f, 0.45f), matPared);
            CrearEscombro("Viga_Caida_2", visuales.transform, new Vector3(0.12f, 1.05f, 0.30f), new Vector3(-22f, 12f, -24f), new Vector3(0.45f, 1.5f, 0.45f), matPiso);
            visuales.SetActive(false);

            BloqueoRuta bloq = bloqueoGo.AddComponent<BloqueoRuta>();
            SerializedObject so = new SerializedObject(bloq);
            so.FindProperty("gestorEmergencia").objectReferenceValue = gestorEmergencia;
            so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
            so.FindProperty("visualesBloqueo").objectReferenceValue = visuales;
            so.FindProperty("colliderSolido").objectReferenceValue = colSolido;
            so.FindProperty("obstaculoNav").objectReferenceValue = obstaculo;
            so.FindProperty("retrasoTrasEmergencia").floatValue = 25f;
            so.FindProperty("intervaloReintentoSiOcupado").floatValue = 0.75f;
            so.ApplyModifiedProperties();

            return bloq;
        }

        private static void CrearEscombro(
            string nombre,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static GestorMisiones ConfigurarGestorMisiones(
            Transform emergenciaRoot,
            GestorEmergencia gestorEmergencia,
            Transform jugador,
            Transform puntoEncuentro,
            BloqueoRuta bloqueo)
        {
            Transform tr = emergenciaRoot.Find("GestorMisiones");
            GameObject go;
            if (tr == null)
            {
                go = new GameObject("GestorMisiones");
                go.transform.SetParent(emergenciaRoot, false);
                Undo.RegisterCreatedObjectUndo(go, "Crear GestorMisiones");
            }
            else
            {
                go = tr.gameObject;
            }

            GestorMisiones gm = go.GetComponent<GestorMisiones>();
            if (gm == null)
            {
                gm = Undo.AddComponent<GestorMisiones>(go);
            }

            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("gestorEmergencia").objectReferenceValue = gestorEmergencia;
            so.FindProperty("jugador").objectReferenceValue = jugador;
            so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
            so.FindProperty("bloqueoRutaPrincipal").objectReferenceValue = bloqueo;
            so.FindProperty("totalPersonasARescatar").intValue = 3;
            so.ApplyModifiedProperties();

            return gm;
        }

        private static void ConfigurarHudMisiones(GameObject hud, GestorMisiones gestorMisiones)
        {
            Transform antiguoPanel = hud.transform.Find("Panel_Misiones");
            if (antiguoPanel != null) Undo.DestroyObjectImmediate(antiguoPanel.gameObject);

            Transform antiguaNotif = hud.transform.Find("Notificacion_Mision");
            if (antiguaNotif != null) Undo.DestroyObjectImmediate(antiguaNotif.gameObject);

            // Panel superior derecho (no choca con BarraVida ni alertas ni panel extintor)
            GameObject panel = new GameObject("Panel_Misiones", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(hud.transform, false);
            Undo.RegisterCreatedObjectUndo(panel, "Crear Panel_Misiones");

            RectTransform rtPanel = panel.GetComponent<RectTransform>();
            rtPanel.anchorMin = new Vector2(1f, 1f);
            rtPanel.anchorMax = new Vector2(1f, 1f);
            rtPanel.pivot = new Vector2(1f, 1f);
            rtPanel.anchoredPosition = new Vector2(-24f, -24f);
            rtPanel.sizeDelta = new Vector2(430f, 178f);

            Image bg = panel.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.09f, 0.68f);
            bg.raycastTarget = false;

            CrearTextoHud("Titulo_Objetivos", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(-24f, 28f),
                "OBJETIVOS DE EVACUACION", 21f, TextAlignmentOptions.Left, new Color(1f, 0.88f, 0.45f));

            TMP_Text txtAlarma = CrearTextoHud("Texto_Mision_Alarma", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(-24f, 26f),
                "[ ] Activar pulsador de alarma [E]", 19f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtRescate = CrearTextoHud("Texto_Mision_Rescate", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -74f), new Vector2(-24f, 26f),
                "[ ] Rescatar personas: 0/3", 19f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtPatio = CrearTextoHud("Texto_Objetivo_Patio", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(-24f, 26f),
                "[ ] Llegar al punto de encuentro", 19f, TextAlignmentOptions.Left, new Color(0.90f, 0.92f, 0.98f));

            TMP_Text txtRuta = CrearTextoHud("Texto_Estado_Ruta", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -138f), new Vector2(-24f, 28f),
                "Ruta de evacuacion: Salidas habilitadas", 18f, TextAlignmentOptions.Left, new Color(0.75f, 0.95f, 0.80f));

            TMP_Text txtNotif = CrearTextoHud("Notificacion_Mision", hud.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(760f, 42f),
                string.Empty, 25f, TextAlignmentOptions.Center, new Color(0.45f, 1f, 0.58f));
            txtNotif.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(txtNotif.gameObject, "Crear Notificacion_Mision");

            HudEmergencia hudEm = hud.GetComponent<HudEmergencia>();
            if (hudEm == null)
            {
                hudEm = Undo.AddComponent<HudEmergencia>(hud);
            }

            SerializedObject so = new SerializedObject(hudEm);
            so.FindProperty("gestorMisiones").objectReferenceValue = gestorMisiones;
            so.FindProperty("textoMisionAlarma").objectReferenceValue = txtAlarma;
            so.FindProperty("textoMisionRescate").objectReferenceValue = txtRescate;
            so.FindProperty("textoObjetivoPatio").objectReferenceValue = txtPatio;
            so.FindProperty("textoEstadoRuta").objectReferenceValue = txtRuta;
            so.FindProperty("textoNotificacionMision").objectReferenceValue = txtNotif;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(hudEm);
        }

        private static TMP_Text CrearTextoHud(
            string nombre,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            string texto,
            float fontSize,
            TextAlignmentOptions align,
            Color color)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = texto;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Vector3 AjustarANavMesh(Vector3 candidato, float radio)
        {
            if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, radio, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return candidato;
        }
    }
}
