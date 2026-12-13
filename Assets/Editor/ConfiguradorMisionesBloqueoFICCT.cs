// DEFENSA: Configura las personas rescatables, las misiones, el HUD y el bloqueo de la salida.
// Asigna los destinos NavMesh y enlaza los contadores de decano, docentes, auxiliares y estudiantes.
// El obstaculo con carving obliga a los agentes a recalcular una ruta alternativa segura.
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

        [MenuItem("FICCT/Fases Individuales/Configurar Rescate Misiones y Bloqueo")]
        public static void ConfigurarTodo()
        {
            ConfigurarTodoInterno(true);
        }

        public static bool ConfigurarTodoInterno(bool ejecutarValidacion)
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Misiones] Sal del Modo Play antes de ejecutar esta configuracion.");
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
            GameObject emergencia = GameObject.Find("Emergencia");
            GameObject gestorGo = GameObject.Find("Emergencia/GestorEmergencia");
            GameObject jugador = GameObject.Find("Jugador");
            GameObject hud = GameObject.Find("HUD");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;

            if (edificio == null || emergencia == null || gestorGo == null ||
                jugador == null || hud == null || puntoEncuentro == null)
            {
                Debug.LogError("[FICCT-Misiones] Faltan objetos base en Escenario.unity (Edificio, Emergencia, Jugador, HUD o PuntoEncuentro).");
                return false;
            }

            GameObject personaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPersonaPath);
            Material matPared = AssetDatabase.LoadAssetAtPath<Material>(MatParedPath);
            Material matPiso = AssetDatabase.LoadAssetAtPath<Material>(MatPisoPath);
            Material matSalida = AssetDatabase.LoadAssetAtPath<Material>(MatSalidaPath);
            // Comprueba la condicion (personaPrefab == null || matPared == null || matPiso == null || matSalida == null) antes de ejecutar este bloque y evita estados no validos.
            if (personaPrefab == null || matPared == null || matPiso == null || matSalida == null)
            {
                Debug.LogError("[FICCT-Misiones] No se pudieron cargar Persona.prefab o los materiales base.");
                return false;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Rescate Misiones y Bloqueo FICCT");

            // Asegurar prefab humanoide antes de instanciar rescatables
            ConfiguradorEvacuacionFICCT.AsegurarPrefabPersonaHumanoide();
            personaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPersonaPath);

            Material matRescatable = ObtenerOCrearMaterialRescatable();

            // 1. Mantener 27 NPC: tres instancias adicionales y seis roles asignados a NPC existentes.
            GenerarTresRescatables(escena, personaPrefab, puntoEncuentro, matRescatable, matSalida);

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
            // Comprueba la condicion (ejecutarValidacion) antes de ejecutar este bloque y evita estados no validos.
            if (ejecutarValidacion)
            {
                ValidarTodo();
            }
            return true;
        }

        [MenuItem("FICCT/Fases Individuales/Validar Rescate Misiones y Bloqueo")]
        public static void ValidarTodo()
        {
            List<string> errores = new List<string>();
            List<string> info = new List<string>();
            ValidarInterno(info, errores);

            // Recorre uno por uno los elementos de la coleccion (string line in info).
            foreach (string line in info)
                Debug.Log("[FICCT-Misiones-Validacion] " + line);

            // Comprueba la condicion (errores.Count == 0) antes de ejecutar este bloque y evita estados no validos.
            if (errores.Count == 0)
                Debug.Log("[FICCT-Misiones-Validacion] EXITO: Rescate (3 personas), GestorMisiones, HUD y BloqueoRuta validados estaticamente sin errores.");
            else
                // Recorre uno por uno los elementos de la coleccion (string err in errores).
                foreach (string err in errores)
                    Debug.LogError("[FICCT-Misiones-Validacion] ERROR: " + err);
        }

        public static void ValidarInterno(List<string> info, List<string> errores)
        {
            Scene escena = SceneManager.GetActiveScene();

            // 1. NPCs (24 originales + 3 rescatables = 27) y posicion valida en NavMesh
            PersonaEvacuando[] todosNpcs = Object.FindObjectsByType<PersonaEvacuando>();
            int regulares = 0;
            int rescatables = 0;
            int decanos = 0;
            int docentesImportantes = 0;
            int auxiliares = 0;
            GameObject edificio = GameObject.Find("Edificio");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;

            NavMeshHit hitPatio = default;
            bool patioEnNavMesh = puntoEncuentro != null &&
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                NavMesh.SamplePosition(puntoEncuentro.position, out hitPatio, 2.5f, NavMesh.AllAreas);
            // Comprueba la condicion (!patioEnNavMesh) antes de ejecutar este bloque y evita estados no validos.
            if (!patioEnNavMesh)
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                errores.Add("PuntoEncuentro no esta sobre una zona valida del NavMesh.");

            // Repite este bloque controlando el indice del ciclo (int i = 0; i < todosNpcs.Length; i++).
            for (int i = 0; i < todosNpcs.Length; i++)
            {
                PersonaEvacuando p = todosNpcs[i];
                // Comprueba la condicion (p.EsRescatable) antes de ejecutar este bloque y evita estados no validos.
                if (p.EsRescatable)
                {
                    rescatables++;
                    // Comprueba la condicion (p.TipoImportante == TipoPersonaImportante.Decano) antes de ejecutar este bloque y evita estados no validos.
                    if (p.TipoImportante == TipoPersonaImportante.Decano) decanos++;
                    // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (p.TipoImportante == TipoPersonaImportante.Docente).
                    else if (p.TipoImportante == TipoPersonaImportante.Docente) docentesImportantes++;
                    // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (p.TipoImportante == TipoPersonaImportante.Auxiliar).
                    else if (p.TipoImportante == TipoPersonaImportante.Auxiliar) auxiliares++;
                    // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                    if (!NavMesh.SamplePosition(p.transform.position, out NavMeshHit hitResc, 1.5f, NavMesh.AllAreas))
                    {
                        // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                        errores.Add("Rescatable '" + p.name + "' no esta sobre el NavMesh.");
                    }
                    // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (patioEnNavMesh).
                    else if (patioEnNavMesh)
                    {
                        NavMeshPath path = new NavMeshPath();
                        // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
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
            // Comprueba la condicion (regulares < 24) errores.Add("Faltan NPCs originales (encontrados " + regulares + "/24).") antes de ejecutar este bloque y evita estados no validos.
            if (regulares < 24) errores.Add("Faltan NPCs originales (encontrados " + regulares + "/24).");
            // Comprueba la condicion (rescatables < 3) errores.Add("Faltan NPCs rescatables (encontrados " + rescatables + "/3).") antes de ejecutar este bloque y evita estados no validos.
            if (rescatables < 3) errores.Add("Faltan NPCs rescatables (encontrados " + rescatables + "/3).");
            // Comprueba la condicion (decanos != 1 || docentesImportantes != 1 || auxiliares != 1) antes de ejecutar este bloque y evita estados no validos.
            if (decanos != 1 || docentesImportantes != 1 || auxiliares != 1)
                errores.Add($"Clasificacion de rescatables invalida (Decano:{decanos}, Docente:{docentesImportantes}, Auxiliar:{auxiliares}; esperado 1 de cada tipo).");
            else
                info.Add("Rescatables principales clasificados: 1 Decano (500), 1 Docente (300), 1 Auxiliar (200).");

            // 2. GestorMisiones y conexiones
            GameObject gmGo = GameObject.Find("Emergencia/GestorMisiones");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorMisiones gm = gmGo != null ? gmGo.GetComponent<GestorMisiones>() : null;
            if (gm == null)
            {
                errores.Add("Falta Emergencia/GestorMisiones.");
            }
            else
            {
                SerializedObject soGm = new SerializedObject(gm);
                // Comprueba la condicion (soGm.FindProperty("gestorEmergencia").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                if (soGm.FindProperty("gestorEmergencia").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a GestorEmergencia.");
                // Comprueba la condicion (soGm.FindProperty("jugador").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                if (soGm.FindProperty("jugador").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a Jugador.");
                // Comprueba la condicion (soGm.FindProperty("puntoEncuentro").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                if (soGm.FindProperty("puntoEncuentro").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a PuntoEncuentro.");
                // Comprueba la condicion (soGm.FindProperty("bloqueoRutaPrincipal").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                if (soGm.FindProperty("bloqueoRutaPrincipal").objectReferenceValue == null)
                    errores.Add("GestorMisiones sin referencia a BloqueoRuta.");
                info.Add("GestorMisiones configurado -> Total misiones: " + gm.TotalMisiones + ", rescatables objetivo: " + gm.TotalPersonasARescatar + ".");
            }

            // 3. BloqueoRuta y NavMeshObstacle con Carve + validacion estatica pre-bloqueo y ruta alternativa
            GameObject bloqGo = GameObject.Find("Emergencia/Bloqueo_SalidaPrincipal");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            BloqueoRuta bloq = bloqGo != null ? bloqGo.GetComponent<BloqueoRuta>() : null;
            // Comprueba la condicion (bloq == null) antes de ejecutar este bloque y evita estados no validos.
            if (bloq == null)
            {
                errores.Add("Falta Emergencia/Bloqueo_SalidaPrincipal.");
            }
            else
            {
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                NavMeshObstacle obs = bloqGo.GetComponent<NavMeshObstacle>();
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Collider col = bloqGo.GetComponent<Collider>();
                // Comprueba la condicion (obs == null) antes de ejecutar este bloque y evita estados no validos.
                if (obs == null)
                {
                    errores.Add("Bloqueo_SalidaPrincipal no tiene NavMeshObstacle.");
                }
                else
                {
                    // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                    if (!obs.carving)
                        errores.Add("NavMeshObstacle en Bloqueo_SalidaPrincipal no tiene Carving habilitado.");
                    // Comprueba la condicion (obs.enabled) antes de ejecutar este bloque y evita estados no validos.
                    if (obs.enabled)
                        errores.Add("NavMeshObstacle deberia iniciar deshabilitado antes de la emergencia.");
                }
                // Comprueba la condicion (col == null || col.isTrigger) antes de ejecutar este bloque y evita estados no validos.
                if (col == null || col.isTrigger)
                    errores.Add("Bloqueo_SalidaPrincipal requiere un Collider solido (isTrigger = false).");
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (col.enabled).
                else if (col.enabled)
                    errores.Add("Collider solido del bloqueo deberia iniciar deshabilitado antes de la emergencia.");

                SerializedObject soB = new SerializedObject(bloq);
                // Comprueba la condicion (soB.FindProperty("gestorEmergencia").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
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
                // Repite este bloque controlando el indice del ciclo (int i = 0; i < puntos4Pisos.Length; i++).
                for (int i = 0; i < puntos4Pisos.Length; i++)
                {
                    // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                    if (NavMesh.SamplePosition(puntos4Pisos[i], out NavMeshHit hOrig, 2.0f, NavMesh.AllAreas))
                    {
                        NavMeshPath path = new NavMeshPath();
                        // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                        if (NavMesh.CalculatePath(hOrig.position, hitPatio.position, NavMesh.AllAreas, path) &&
                            path.status == NavMeshPathStatus.PathComplete)
                        {
                            completasPre++;
                        }
                    }
                }
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                info.Add($"Rutas NavMesh pre-bloqueo verificadas (4 pisos + salida alternativa): {completasPre}/{puntos4Pisos.Length} completas.");
                // Comprueba la condicion (completasPre < puntos4Pisos.Length) antes de ejecutar este bloque y evita estados no validos.
                if (completasPre < puntos4Pisos.Length)
                    // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                    errores.Add("Existen rutas incompletas en el NavMesh estatico.");
            }

            // 4. HUD conectado
            GameObject hud = GameObject.Find("HUD");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            HudEmergencia hudEm = hud != null ? hud.GetComponent<HudEmergencia>() : null;
            if (hudEm == null)
            {
                errores.Add("HUD no tiene HudEmergencia.");
            }
            else
            {
                SerializedObject soH = new SerializedObject(hudEm);
                // Comprueba la condicion (soH.FindProperty("gestorMisiones") antes de ejecutar este bloque y evita estados no validos.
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
            // Comprueba la condicion (Object.FindObjectsByType<ExtintorRecogible>().Length < 4) antes de ejecutar este bloque y evita estados no validos.
            if (Object.FindObjectsByType<ExtintorRecogible>().Length < 4)
                errores.Add("Faltan extintores de la fase anterior.");
            // Comprueba la condicion (Object.FindObjectsByType<Fuego>().Length < 6) antes de ejecutar este bloque y evita estados no validos.
            if (Object.FindObjectsByType<Fuego>().Length < 6)
                errores.Add("Faltan focos de fuego de la fase anterior.");

            GameObject jugador = GameObject.Find("Jugador");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            if (jugador == null || jugador.GetComponent<SistemaInteraccion>() == null ||
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                jugador.GetComponent<SistemaExtintor>() == null || jugador.GetComponent<SaludJugador>() == null ||
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                jugador.GetComponent<ControladorPrimeraPersona>() == null)
            {
                errores.Add("Faltan componentes esenciales en Jugador.");
            }

            // 6. Missing scripts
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
                errores.Add("Se detectaron " + missingScripts + " componentes con script faltante.");

            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            info.Add("Nota tecnica: El carving en tiempo real del NavMeshObstacle se verifica en ejecucion diferida al activar el bloqueo durante Play Mode ([BloqueoRuta-ValidacionDinamica]).");
        }

        private static Material ObtenerOCrearMaterialRescatable()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatRescatablePath);
            // Comprueba la condicion (mat == null) antes de ejecutar este bloque y evita estados no validos.
            if (mat == null)
            {
                Material baseMat = AssetDatabase.LoadAssetAtPath<Material>(MatPersonaBasePath);
                Shader sh = baseMat != null ? baseMat.shader : Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(sh);
                Color colorAlertaRescate = new Color(0.95f, 0.28f, 0.18f);
                // Comprueba la condicion (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colorAlertaRescate) antes de ejecutar este bloque y evita estados no validos.
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colorAlertaRescate);
                // Ejecuta esta alternativa cuando la condicion anterior no se cumplio.
                else mat.color = colorAlertaRescate;
                // Comprueba la condicion (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f) antes de ejecutar este bloque y evita estados no validos.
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

            (string nombre, TipoPersonaImportante tipo, Vector3 pos, Vector3 slotPatio, float rotY)[] configs =
            {
                ("Rescatable_Decano_Oficina_P4", TipoPersonaImportante.Decano, new Vector3(21.0f, 9.6f, 4.78f), new Vector3(31.5f, 0f, 4.0f), 180f),
                ("Rescatable_Auxiliar_P3_Aula306", TipoPersonaImportante.Auxiliar, new Vector3(22.6f, 6.4f, 4.6f), new Vector3(33.0f, 0f, 4.0f), -45f),
                ("Rescatable_Auxiliar_P4_LabRedes", TipoPersonaImportante.Auxiliar, new Vector3(16.8f, 9.6f, 16.6f), new Vector3(34.5f, 0f, 4.0f), 195f)
            };

            List<PersonaEvacuando> lista = new List<PersonaEvacuando>(configs.Length);

            // Repite este bloque controlando el indice del ciclo (int i = 0; i < configs.Length; i++).
            for (int i = 0; i < configs.Length; i++)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(personaPrefab, root.transform);
                inst.name = configs[i].nombre;
                inst.transform.position = AjustarANavMesh(configs[i].pos, 2.0f);
                inst.transform.rotation = Quaternion.Euler(0f, configs[i].rotY, 0f);
                Undo.RegisterCreatedObjectUndo(inst, "Crear " + configs[i].nombre);

                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                NavMeshAgent ag = inst.GetComponent<NavMeshAgent>();
                ag.radius = 0.28f;
                ag.height = 1.8f;
                ag.speed = 3.6f;
                ag.acceleration = 10f;
                ag.angularSpeed = 360f;
                ag.avoidancePriority = 15 + i * 5;
                ag.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                ag.autoRepath = true;

                Transform cuerpo = inst.transform.Find("Cuerpo");
                // Comprueba la condicion (cuerpo != null) antes de ejecutar este bloque y evita estados no validos.
                if (cuerpo != null)
                {
                    cuerpo.localPosition = Vector3.zero;
                    cuerpo.localScale = Vector3.one;
                    cuerpo.localRotation = Quaternion.identity;
                }

                ConfiguradorEvacuacionFICCT.AplicarMaterialRopa(inst, matRescatable);
                AgregarInsigniaRescateEnTorso(cuerpo);

                GameObject indicador = GameObject.CreatePrimitive(PrimitiveType.Cube);
                indicador.name = "Indicador_Rescate";
                indicador.transform.SetParent(inst.transform, false);
                indicador.transform.localPosition = new Vector3(0f, 2.05f, 0f);
                indicador.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                indicador.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Collider colInd = indicador.GetComponent<Collider>();
                // Comprueba la condicion (colInd != null) Object.DestroyImmediate(colInd) antes de ejecutar este bloque y evita estados no validos.
                if (colInd != null) Object.DestroyImmediate(colInd);
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Renderer rInd = indicador.GetComponent<Renderer>();
                // Comprueba la condicion (rInd != null) antes de ejecutar este bloque y evita estados no validos.
                if (rInd != null) rInd.sharedMaterial = matIndicador;

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                PersonaEvacuando npc = inst.GetComponent<PersonaEvacuando>();
                SerializedObject so = new SerializedObject(npc);
                so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
                so.FindProperty("destinoEnPatio").vector3Value = AjustarANavMesh(configs[i].slotPatio, 2.0f);
                so.FindProperty("usarDestinoEnPatio").boolValue = true;
                so.FindProperty("estadoActual").enumValueIndex = (int)EstadoNPC.ActividadNormal;
                so.FindProperty("desorientadoEnEmergencia").boolValue = false;
                so.FindProperty("esRescatable").boolValue = true;
                so.FindProperty("tipoPersonaImportante").enumValueIndex = (int)configs[i].tipo;
                so.FindProperty("velocidadEvacuacion").floatValue = 3.6f;
                so.FindProperty("distanciaSeguimiento").floatValue = 1.8f;
                so.FindProperty("incrementoDistanciaPorSeguidor").floatValue = 1.15f;
                so.FindProperty("indicadorRescate").objectReferenceValue = indicador;
                so.ApplyModifiedProperties();

                lista.Add(npc);
            }

            return lista;
        }

        private static void AgregarInsigniaRescateEnTorso(Transform cuerpo)
        {
            // Comprueba la condicion (cuerpo == null) antes de ejecutar este bloque y evita estados no validos.
            if (cuerpo == null) return;
            Transform torso = cuerpo.Find("Torso");
            // Comprueba la condicion (torso == null) antes de ejecutar este bloque y evita estados no validos.
            if (torso == null) return;

            Transform antiguo = torso.Find("Cruz_Rescate");
            // Comprueba la condicion (antiguo != null) Object.DestroyImmediate(antiguo.gameObject) antes de ejecutar este bloque y evita estados no validos.
            if (antiguo != null) Object.DestroyImmediate(antiguo.gameObject);

            string matCruzPath = "Assets/Materiales/NPC/Mat_Persona_CruzBlanca.mat";
            Material matCruz = AssetDatabase.LoadAssetAtPath<Material>(matCruzPath);
            // Comprueba la condicion (matCruz == null) antes de ejecutar este bloque y evita estados no validos.
            if (matCruz == null)
            {
                Material baseMat = AssetDatabase.LoadAssetAtPath<Material>(MatPersonaBasePath);
                Shader sh = baseMat != null ? baseMat.shader : Shader.Find("Universal Render Pipeline/Lit");
                matCruz = new Material(sh);
                // Comprueba la condicion (matCruz.HasProperty("_BaseColor")) matCruz.SetColor("_BaseColor", new Color(0.96f, 0.97f, 0.98f)) antes de ejecutar este bloque y evita estados no validos.
                if (matCruz.HasProperty("_BaseColor")) matCruz.SetColor("_BaseColor", new Color(0.96f, 0.97f, 0.98f));
                // Ejecuta esta alternativa cuando la condicion anterior no se cumplio.
                else matCruz.color = new Color(0.96f, 0.97f, 0.98f);
                // Comprueba la condicion (matCruz.HasProperty("_Smoothness")) matCruz.SetFloat("_Smoothness", 0.25f) antes de ejecutar este bloque y evita estados no validos.
                if (matCruz.HasProperty("_Smoothness")) matCruz.SetFloat("_Smoothness", 0.25f);
                AssetDatabase.CreateAsset(matCruz, matCruzPath);
                AssetDatabase.SaveAssets();
            }

            GameObject cruzRoot = new GameObject("Cruz_Rescate");
            cruzRoot.transform.SetParent(torso, false);

            // Escala inversa parcial respecto a Torso (0.42, 0.56, 0.22) para formar una cruz visible en pecho y espalda
            CrearBarraCruz("Barra_V", cruzRoot.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.14f, 0.44f, 1.08f), matCruz);
            CrearBarraCruz("Barra_H", cruzRoot.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.46f, 0.12f, 1.08f), matCruz);
        }

        private static void CrearBarraCruz(string nombre, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static void ActualizarListaNpcsEnGestorEmergencia(GestorEmergencia gestor)
        {
            PersonaEvacuando[] todos = Object.FindObjectsByType<PersonaEvacuando>();
            SerializedObject so = new SerializedObject(gestor);
            SerializedProperty prop = so.FindProperty("personasEvacuacion");
            prop.arraySize = todos.Length;
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < todos.Length; i++).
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

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            BoxCollider colSolido = bloqueoGo.AddComponent<BoxCollider>();
            colSolido.isTrigger = false;
            colSolido.center = new Vector3(0f, 1.1f, 0f);
            colSolido.size = new Vector3(1.1f, 2.2f, 1.8f);
            colSolido.enabled = false;

            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            NavMeshObstacle obstaculo = bloqueoGo.AddComponent<NavMeshObstacle>();
            obstaculo.shape = NavMeshObstacleShape.Box;
            obstaculo.center = new Vector3(0f, 1.1f, 0f);
            obstaculo.size = new Vector3(1.3f, 2.2f, 2.0f);
            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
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

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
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
            // Comprueba la condicion (tr == null) antes de ejecutar este bloque y evita estados no validos.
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

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorMisiones gm = go.GetComponent<GestorMisiones>();
            if (gm == null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                gm = Undo.AddComponent<GestorMisiones>(go);
            }

            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("gestorEmergencia").objectReferenceValue = gestorEmergencia;
            so.FindProperty("jugador").objectReferenceValue = jugador;
            so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
            so.FindProperty("bloqueoRutaPrincipal").objectReferenceValue = bloqueo;
            so.FindProperty("totalPersonasARescatar").intValue = 11;
            so.ApplyModifiedProperties();

            return gm;
        }

        private static void ConfigurarHudMisiones(GameObject hud, GestorMisiones gestorMisiones)
        {
            Transform antiguoPanel = hud.transform.Find("Panel_Misiones");
            // Comprueba la condicion (antiguoPanel != null) Undo.DestroyObjectImmediate(antiguoPanel.gameObject) antes de ejecutar este bloque y evita estados no validos.
            if (antiguoPanel != null) Undo.DestroyObjectImmediate(antiguoPanel.gameObject);

            Transform antiguaNotif = hud.transform.Find("Notificacion_Mision");
            if (antiguaNotif != null) Undo.DestroyObjectImmediate(antiguaNotif.gameObject);

            // Panel superior derecho (no choca con BarraVida ni alertas ni panel extintor)
            GameObject panel = new GameObject("Panel_Misiones", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(hud.transform, false);
            Undo.RegisterCreatedObjectUndo(panel, "Crear Panel_Misiones");

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            RectTransform rtPanel = panel.GetComponent<RectTransform>();
            rtPanel.anchorMin = new Vector2(1f, 1f);
            rtPanel.anchorMax = new Vector2(1f, 1f);
            rtPanel.pivot = new Vector2(1f, 1f);
            rtPanel.anchoredPosition = new Vector2(-24f, -24f);
            rtPanel.sizeDelta = new Vector2(420f, 252f);

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Image bg = panel.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.09f, 0.68f);
            bg.raycastTarget = false;

            CrearTextoHud("Titulo_Objetivos", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(-24f, 28f),
                "OBJETIVOS", 18f, TextAlignmentOptions.Left, new Color(1f, 0.88f, 0.45f));

            TMP_Text txtAlarma = CrearTextoHud("Texto_Mision_Alarma", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -38f), new Vector2(-24f, 24f),
                "[ ] Activar pulsador de alarma [E]", 16f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtDecano = CrearTextoHud("Texto_Mision_Decano", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -65f), new Vector2(-24f, 22f),
                "[ ] Rescatar al decano: 0/1", 16f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtDocentes = CrearTextoHud("Texto_Mision_Docentes", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -91f), new Vector2(-24f, 22f),
                "[ ] Rescatar docentes: 0/4", 16f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtAuxiliares = CrearTextoHud("Texto_Mision_Auxiliares", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -117f), new Vector2(-24f, 22f),
                "[ ] Rescatar auxiliares: 0/4", 16f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtDesorientados = CrearTextoHud("Texto_Mision_Desorientados", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -143f), new Vector2(-24f, 22f),
                "[ ] Guiar desorientados: 0/2", 16f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtResumen = CrearTextoHud("Texto_Resumen_Ayuda", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -171f), new Vector2(-24f, 23f),
                "Ayudadas 0/11   |   Puntos 0/2700", 16f, TextAlignmentOptions.Left, new Color(1f, 0.88f, 0.45f));

            TMP_Text txtPatio = CrearTextoHud("Texto_Objetivo_Patio", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -198f), new Vector2(-24f, 22f),
                "[ ] Llegar al punto de encuentro", 16f, TextAlignmentOptions.Left, new Color(0.90f, 0.92f, 0.98f));

            TMP_Text txtRuta = CrearTextoHud("Texto_Estado_Ruta", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -224f), new Vector2(-24f, 22f),
                "Ruta: salidas habilitadas", 15f, TextAlignmentOptions.Left, new Color(0.75f, 0.95f, 0.80f));

            TMP_Text txtNotif = CrearTextoHud("Notificacion_Mision", hud.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(760f, 42f),
                string.Empty, 25f, TextAlignmentOptions.Center, new Color(0.45f, 1f, 0.58f));
            txtNotif.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(txtNotif.gameObject, "Crear Notificacion_Mision");

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            HudEmergencia hudEm = hud.GetComponent<HudEmergencia>();
            if (hudEm == null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                hudEm = Undo.AddComponent<HudEmergencia>(hud);
            }

            SerializedObject so = new SerializedObject(hudEm);
            so.FindProperty("gestorMisiones").objectReferenceValue = gestorMisiones;
            so.FindProperty("textoMisionAlarma").objectReferenceValue = txtAlarma;
            so.FindProperty("textoMisionRescate").objectReferenceValue = null;
            so.FindProperty("textoMisionDecano").objectReferenceValue = txtDecano;
            so.FindProperty("textoMisionDocentes").objectReferenceValue = txtDocentes;
            so.FindProperty("textoMisionAuxiliares").objectReferenceValue = txtAuxiliares;
            so.FindProperty("textoMisionDesorientados").objectReferenceValue = txtDesorientados;
            so.FindProperty("textoResumenAyuda").objectReferenceValue = txtResumen;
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

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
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
            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, radio, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return candidato;
        }
    }
}
