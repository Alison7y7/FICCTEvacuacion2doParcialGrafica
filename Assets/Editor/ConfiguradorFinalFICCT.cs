// Conecta la etapa final: senales, Shader Graph, luces de emergencia, HUD y resultados.
// El Shader Graph produce el aspecto visible de las senales y LucesAlarma alterna la iluminacion.
// Tambien asigna al GestorPartida los textos y botones que se muestran al ganar o perder.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Configuracion y validacion idempotente de la fase final:
    /// - Shader Graph SG_SenalEmergencia (17.4.0 URP) + Mat_SenalEmergencia
    /// - Senalizacion en los 4 pisos conectada a GestorEmergencia y BloqueoRuta
    /// - Iluminacion_Normal e Iluminacion_Emergencia conectadas a LucesAlarma
    /// - GestorPartida, HUD ampliado (cronometro/estado) y Pantalla de Resultados + Reinicio
    /// </summary>
    public static class ConfiguradorFinalFICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";
        private const string ShaderFolder = "Assets/Shaders";
        private const string ShaderGraphPath = "Assets/Shaders/SG_SenalEmergencia.shadergraph";
        private const string MaterialSenalPath = "Assets/Materiales/Mat_SenalEmergencia.mat";
        private const string PrefabMarcadorSalidaPath = "Assets/Prefabs/Marcador_Salida.prefab";

        [MenuItem("FICCT/Fases Individuales/Configurar Senales Luces y Resultados")]
        public static void ConfigurarTodo()
        {
            ConfigurarTodoInterno(true);
        }

        public static bool ConfigurarTodoInterno(bool ejecutarValidacion)
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Final] Sal del Modo Play antes de ejecutar esta configuracion.");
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
            GameObject gestorEmGo = GameObject.Find("Emergencia/GestorEmergencia");
            GameObject lucesGo = GameObject.Find("Emergencia/LucesAlarma");
            GameObject bloqueoGo = GameObject.Find("Emergencia/Bloqueo_SalidaPrincipal");
            GameObject misionesGo = GameObject.Find("Emergencia/GestorMisiones");
            GameObject propGo = GameObject.Find("Emergencia/PropagadorFuego");
            GameObject humoGo = GameObject.Find("Emergencia/HumoAmbiente");
            GameObject jugador = GameObject.Find("Jugador");
            GameObject hud = GameObject.Find("HUD");

            if (edificio == null || emergencia == null || gestorEmGo == null || lucesGo == null ||
                bloqueoGo == null || misionesGo == null || propGo == null || humoGo == null ||
                jugador == null || hud == null)
            {
                Debug.LogError("[FICCT-Final] Faltan objetos base en Escenario.unity de las fases anteriores.");
                return false;
            }

            // 1. Generar Shader Graph real URP 17.4.0 y Material vinculado
            Shader shaderSenal = CrearOActualizarShaderGraph();
            // Comprueba la condicion (shaderSenal == null) antes de ejecutar este bloque y evita estados no validos.
            if (shaderSenal == null)
            {
                Debug.LogError("[FICCT-Final] No se pudo generar/importar SG_SenalEmergencia.shadergraph.");
                return false;
            }

            Material matSenal = CrearOActualizarMaterialSenal(shaderSenal);

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Senales Luces y Resultados FICCT");

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorEmergencia gestorEm = gestorEmGo.GetComponent<GestorEmergencia>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            BloqueoRuta bloqueo = bloqueoGo.GetComponent<BloqueoRuta>();

            // 2. Senalizacion en los 4 pisos + Patio
            ConfigurarSenalesEdificio(edificio.transform, gestorEm, bloqueo, matSenal);

            // 3. Iluminacion_Normal e Iluminacion_Emergencia en los 4 pisos + Patio
            ConfigurarIluminacion(edificio.transform, lucesGo.GetComponent<LucesAlarma>());

            // 4. Pantalla de Resultados, HUD de estado/cronometro y GestorPartida
            ConfigurarGestorPartidaYHud(
                emergencia.transform,
                gestorEm,
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                gestorEmGo.GetComponent<AudioSource>(),
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                misionesGo.GetComponent<GestorMisiones>(),
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                propGo.GetComponent<PropagadorFuego>(),
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                humoGo.GetComponent<HumoAmbiente>(),
                jugador,
                hud);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("[FICCT-Final] Configuracion completa guardada en " + EscenaPrincipalPath);
            // Comprueba la condicion (ejecutarValidacion) antes de ejecutar este bloque y evita estados no validos.
            if (ejecutarValidacion)
            {
                ValidarTodo();
            }
            return true;
        }

        [MenuItem("FICCT/Fases Individuales/Validar Senales Luces y Resultados")]
        public static void ValidarTodo()
        {
            List<string> info = new List<string>();
            List<string> errores = new List<string>();
            ValidarInterno(info, errores);

            // Recorre uno por uno los elementos de la coleccion (string line in info).
            foreach (string line in info)
                Debug.Log("[FICCT-Final-Validacion] " + line);

            // Comprueba la condicion (errores.Count == 0) antes de ejecutar este bloque y evita estados no validos.
            if (errores.Count == 0)
                // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
                Debug.Log("[FICCT-Final-Validacion] EXITO: Shader Graph, senalizacion, iluminacion, GestorPartida y resultados validados estaticamente sin errores.");
            else
                // Recorre uno por uno los elementos de la coleccion (string err in errores).
                foreach (string err in errores)
                    Debug.LogError("[FICCT-Final-Validacion] ERROR: " + err);
        }

        public static void ValidarInterno(List<string> info, List<string> errores)
        {
            Scene escena = SceneManager.GetActiveScene();

            // 1. Shader Graph real y material
            Shader sgShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderGraphPath);
            Material sgMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialSenalPath);
            // Comprueba la condicion (sgShader == null) antes de ejecutar este bloque y evita estados no validos.
            if (sgShader == null)
            {
                // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
                errores.Add("No existe o no se pudo cargar el Shader Graph en " + ShaderGraphPath);
            }
            else
            {
                // Comprueba la condicion (ShaderUtil.ShaderHasError(sgShader)) antes de ejecutar este bloque y evita estados no validos.
                if (ShaderUtil.ShaderHasError(sgShader))
                    errores.Add("SG_SenalEmergencia.shadergraph tiene errores de compilacion de shader.");
                else
                    // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
                    info.Add("Shader Graph SG_SenalEmergencia compilado sin errores (" + sgShader.name + ").");

                string[] propsRequeridas = { "_ColorNormal", "_ColorEmergencia", "_ColorBloqueado", "_IntensidadEmision", "_FrecuenciaParpadeo", "_Estado" };
                // Repite este bloque controlando el indice del ciclo (int i = 0; i < propsRequeridas.Length; i++).
                for (int i = 0; i < propsRequeridas.Length; i++)
                {
                    // Comprueba la condicion (sgShader.FindPropertyIndex(propsRequeridas[i]) < 0) antes de ejecutar este bloque y evita estados no validos.
                    if (sgShader.FindPropertyIndex(propsRequeridas[i]) < 0)
                        errores.Add("SG_SenalEmergencia no expone la propiedad " + propsRequeridas[i]);
                }
            }

            // Comprueba la condicion (sgMat == null) antes de ejecutar este bloque y evita estados no validos.
            if (sgMat == null)
            {
                errores.Add("Falta Material " + MaterialSenalPath);
            }
            // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
            else if (sgShader != null && sgMat.shader != sgShader)
            {
                // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
                errores.Add("Mat_SenalEmergencia no utiliza el Shader Graph SG_SenalEmergencia.");
            }

            // 2. Senales en los 4 pisos y conexion a BloqueoRuta
            SenalEmergencia[] senales = Object.FindObjectsByType<SenalEmergencia>();
            int conBloqueo = 0;
            int sinBloqueo = 0;
            int[] senalesPorPiso = new int[4];
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < senales.Length; i++).
            for (int i = 0; i < senales.Length; i++)
            {
                SerializedObject soS = new SerializedObject(senales[i]);
                // Comprueba la condicion (soS.FindProperty("gestorEmergencia").objectReferenceValue == null) antes de ejecutar este bloque y evita estados no validos.
                if (soS.FindProperty("gestorEmergencia").objectReferenceValue == null)
                    errores.Add("Senal '" + senales[i].name + "' sin referencia a GestorEmergencia.");
                // Comprueba la condicion (soS.FindProperty("bloqueoVinculado").objectReferenceValue != null) antes de ejecutar este bloque y evita estados no validos.
                if (soS.FindProperty("bloqueoVinculado").objectReferenceValue != null)
                    conBloqueo++;
                else
                    sinBloqueo++;

                int piso = Mathf.FloorToInt(Mathf.Clamp(senales[i].transform.position.y, 0f, 12.7f) / 3.2f);
                senalesPorPiso[piso]++;
            }
            info.Add($"Senales totales: {senales.Length} (P1:{senalesPorPiso[0]}, P2:{senalesPorPiso[1]}, P3:{senalesPorPiso[2]}, P4:{senalesPorPiso[3]} | Vinculadas a bloqueo:{conBloqueo}, Ruta alternativa:{sinBloqueo}).");
            // Repite este bloque controlando el indice del ciclo (int p = 0; p < 4; p++).
            for (int p = 0; p < 4; p++)
            {
                // Comprueba la condicion (senalesPorPiso[p] < 1) antes de ejecutar este bloque y evita estados no validos.
                if (senalesPorPiso[p] < 1)
                    errores.Add($"Faltan senales en Piso {p + 1}.");
            }
            // Comprueba la condicion (conBloqueo < 1 || sinBloqueo < 1) antes de ejecutar este bloque y evita estados no validos.
            if (conBloqueo < 1 || sinBloqueo < 1)
                errores.Add("Debe haber senales conectadas al bloqueo principal y senales activas para la salida de emergencia.");

            // 3. Iluminacion normal y emergencia en LucesAlarma
            GameObject lucesGo = GameObject.Find("Emergencia/LucesAlarma");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            LucesAlarma la = lucesGo != null ? lucesGo.GetComponent<LucesAlarma>() : null;
            // Comprueba la condicion (la == null) antes de ejecutar este bloque y evita estados no validos.
            if (la == null)
            {
                errores.Add("Falta Emergencia/LucesAlarma.");
            }
            else
            {
                SerializedObject soLa = new SerializedObject(la);
                SerializedProperty pNormales = soLa.FindProperty("lucesNormales");
                SerializedProperty pEmerg = soLa.FindProperty("luces");
                info.Add($"LucesAlarma -> Normales:{pNormales.arraySize} | Emergencia:{pEmerg.arraySize}.");
                // Comprueba la condicion (pNormales.arraySize < 4) errores.Add("Faltan luces normales asignadas en LucesAlarma.") antes de ejecutar este bloque y evita estados no validos.
                if (pNormales.arraySize < 4) errores.Add("Faltan luces normales asignadas en LucesAlarma.");
                // Comprueba la condicion (pEmerg.arraySize < 6) errores.Add("Faltan luces de emergencia asignadas en LucesAlarma.") antes de ejecutar este bloque y evita estados no validos.
                if (pEmerg.arraySize < 6) errores.Add("Faltan luces de emergencia asignadas en LucesAlarma.");

                int normalesEncendidas = 0;
                // Repite este bloque controlando el indice del ciclo (int i = 0; i < pNormales.arraySize; i++).
                for (int i = 0; i < pNormales.arraySize; i++)
                {
                    Light l = pNormales.GetArrayElementAtIndex(i).objectReferenceValue as Light;
                    // Comprueba la condicion (l != null && l.enabled) antes de ejecutar este bloque y evita estados no validos.
                    if (l != null && l.enabled) normalesEncendidas++;
                }
                // Comprueba la condicion (normalesEncendidas == 0) errores.Add("Las luces normales deberian iniciar encendidas antes de la emergencia.") antes de ejecutar este bloque y evita estados no validos.
                if (normalesEncendidas == 0) errores.Add("Las luces normales deberian iniciar encendidas antes de la emergencia.");

                int emergEncendidas = 0;
                // Repite este bloque controlando el indice del ciclo (int i = 0; i < pEmerg.arraySize; i++).
                for (int i = 0; i < pEmerg.arraySize; i++)
                {
                    Light l = pEmerg.GetArrayElementAtIndex(i).objectReferenceValue as Light;
                    // Comprueba la condicion (l != null && l.enabled) antes de ejecutar este bloque y evita estados no validos.
                    if (l != null && l.enabled) emergEncendidas++;
                }
                // Comprueba la condicion (emergEncendidas > 0) errores.Add("Las luces de emergencia deberian iniciar apagadas antes de la alarma.") antes de ejecutar este bloque y evita estados no validos.
                if (emergEncendidas > 0) errores.Add("Las luces de emergencia deberian iniciar apagadas antes de la alarma.");
            }

            // 4. GestorPartida y Pantalla de Resultados
            GameObject gpGo = GameObject.Find("Emergencia/GestorPartida");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorPartida gp = gpGo != null ? gpGo.GetComponent<GestorPartida>() : null;
            // Comprueba la condicion (gp == null) antes de ejecutar este bloque y evita estados no validos.
            if (gp == null)
            {
                errores.Add("Falta Emergencia/GestorPartida.");
            }
            else
            {
                SerializedObject soGp = new SerializedObject(gp);
                // Comprueba la condicion (soGp.FindProperty("gestorEmergencia") antes de ejecutar este bloque y evita estados no validos.
                if (soGp.FindProperty("gestorEmergencia").objectReferenceValue == null ||
                    soGp.FindProperty("saludJugador").objectReferenceValue == null ||
                    soGp.FindProperty("gestorMisiones").objectReferenceValue == null ||
                    soGp.FindProperty("panelResultados").objectReferenceValue == null ||
                    soGp.FindProperty("textoPuntajeResultado").objectReferenceValue == null ||
                    soGp.FindProperty("textoDesglosePuntajeResultado").objectReferenceValue == null ||
                    soGp.FindProperty("botonReiniciar").objectReferenceValue == null)
                {
                    errores.Add("GestorPartida tiene referencias nulas obligatorias (sistemas o UI de resultados).");
                }

                GameObject panelRes = soGp.FindProperty("panelResultados").objectReferenceValue as GameObject;
                // Comprueba la condicion (panelRes != null && panelRes.activeSelf) antes de ejecutar este bloque y evita estados no validos.
                if (panelRes != null && panelRes.activeSelf)
                    errores.Add("Panel_Resultados debe iniciar oculto (inactive) antes de finalizar la partida.");
            }

            // Verificar SaludJugador.usarMensajeFinalInterno == false
            GameObject jugador = GameObject.Find("Jugador");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            SaludJugador salud = jugador != null ? jugador.GetComponent<SaludJugador>() : null;
            if (salud != null)
            {
                SerializedObject soS = new SerializedObject(salud);
                // Comprueba la condicion (soS.FindProperty("usarMensajeFinalInterno").boolValue) antes de ejecutar este bloque y evita estados no validos.
                if (soS.FindProperty("usarMensajeFinalInterno").boolValue)
                    errores.Add("SaludJugador.usarMensajeFinalInterno deberia estar desactivado para evitar conflicto con Panel_Resultados.");
            }

            // 5. Conservacion fases anteriores
            int npcs = Object.FindObjectsByType<PersonaEvacuando>().Length;
            info.Add("NPCs conservados en escena: " + npcs + " (esperado 27).");
            // Comprueba la condicion (npcs < 27) errores.Add("Se perdieron NPCs (" + npcs + "/27).") antes de ejecutar este bloque y evita estados no validos.
            if (npcs < 27) errores.Add("Se perdieron NPCs (" + npcs + "/27).");
            GameObject edificio = GameObject.Find("Edificio");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            if (edificio == null || edificio.GetComponent<NavMeshSurface>()?.navMeshData == null)
                errores.Add("NavMeshSurface no disponible en Edificio.");
            // Comprueba la condicion (Object.FindObjectsByType<ExtintorRecogible>().Length < 4) antes de ejecutar este bloque y evita estados no validos.
            if (Object.FindObjectsByType<ExtintorRecogible>().Length < 4)
                errores.Add("Faltan extintores en escena.");
            // Comprueba la condicion (Object.FindObjectsByType<Fuego>().Length < 6) antes de ejecutar este bloque y evita estados no validos.
            if (Object.FindObjectsByType<Fuego>().Length < 6)
                errores.Add("Faltan focos de fuego en escena.");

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
                errores.Add("Se detectaron " + missingScripts + " Missing Scripts.");

            // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
            info.Add("Nota tecnica: El parpadeo visual del Shader Graph, apagado de luces en Play Mode, condiciones de victoria/derrota y boton Reiniciar requieren ejecucion en Play Mode.");
        }

        // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
        private static Shader CrearOActualizarShaderGraph()
        {
            // Comprueba la condicion (!AssetDatabase.IsValidFolder(ShaderFolder)) antes de ejecutar este bloque y evita estados no validos.
            if (!AssetDatabase.IsValidFolder(ShaderFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Shaders");
            }

            Assembly sgAsm = null;
            Assembly urpEditorAsm = null;
            // Recorre uno por uno los elementos de la coleccion (Assembly a in AppDomain.CurrentDomain.GetAssemblies()).
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                string n = a.GetName().Name;
                // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
                if (n == "Unity.ShaderGraph.Editor") sgAsm = a;
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (n == "Unity.RenderPipelines.Universal.Editor").
                else if (n == "Unity.RenderPipelines.Universal.Editor") urpEditorAsm = a;
            }

            // Comprueba la condicion (sgAsm == null || urpEditorAsm == null) antes de ejecutar este bloque y evita estados no validos.
            if (sgAsm == null || urpEditorAsm == null)
            {
                Debug.LogError("[FICCT-Final] No se encontraron ensamblados Unity.ShaderGraph.Editor o Unity.RenderPipelines.Universal.Editor.");
                return null;
            }

            Type tGraphData = sgAsm.GetType("UnityEditor.ShaderGraph.GraphData");
            Type tTarget = sgAsm.GetType("UnityEditor.ShaderGraph.Target");
            Type tUniversalTarget = urpEditorAsm.GetType("UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget");
            Type tUniversalLitSubTarget = urpEditorAsm.GetType("UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget");
            Type tBlockDesc = sgAsm.GetType("UnityEditor.ShaderGraph.BlockFieldDescriptor");
            Type tBlockSurface = sgAsm.GetType("UnityEditor.ShaderGraph.BlockFields+SurfaceDescription");
            Type tBlockVertex = sgAsm.GetType("UnityEditor.ShaderGraph.BlockFields+VertexDescription");
            Type tCategoryData = sgAsm.GetType("UnityEditor.ShaderGraph.CategoryData");
            Type tColorProp = sgAsm.GetType("UnityEditor.ShaderGraph.Internal.ColorShaderProperty");
            Type tFloatProp = sgAsm.GetType("UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty");
            Type tPropNode = sgAsm.GetType("UnityEditor.ShaderGraph.PropertyNode");
            Type tTimeNode = sgAsm.GetType("UnityEditor.ShaderGraph.TimeNode");
            Type tSineNode = sgAsm.GetType("UnityEditor.ShaderGraph.SineNode");
            Type tMultNode = sgAsm.GetType("UnityEditor.ShaderGraph.MultiplyNode");
            Type tAddNode = sgAsm.GetType("UnityEditor.ShaderGraph.AddNode");
            Type tCompNode = sgAsm.GetType("UnityEditor.ShaderGraph.ComparisonNode");
            Type tCompType = sgAsm.GetType("UnityEditor.ShaderGraph.ComparisonType");
            Type tBranchNode = sgAsm.GetType("UnityEditor.ShaderGraph.BranchNode");
            Type tFileUtils = sgAsm.GetType("UnityEditor.ShaderGraph.FileUtilities");

            object graph = Activator.CreateInstance(tGraphData);
            tGraphData.GetMethod("AddContexts", BindingFlags.Public | BindingFlags.Instance).Invoke(graph, null);

            object target = Activator.CreateInstance(tUniversalTarget);
            tUniversalTarget.GetMethod("TrySetActiveSubTarget", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(target, new object[] { tUniversalLitSubTarget });

            Array targetArray = Array.CreateInstance(tTarget, 1);
            targetArray.SetValue(target, 0);

            Array blockArray = Array.CreateInstance(tBlockDesc, 6);
            blockArray.SetValue(tBlockVertex.GetField("Position").GetValue(null), 0);
            blockArray.SetValue(tBlockVertex.GetField("Normal").GetValue(null), 1);
            blockArray.SetValue(tBlockVertex.GetField("Tangent").GetValue(null), 2);
            blockArray.SetValue(tBlockSurface.GetField("BaseColor").GetValue(null), 3);
            blockArray.SetValue(tBlockSurface.GetField("Smoothness").GetValue(null), 4);
            blockArray.SetValue(tBlockSurface.GetField("Emission").GetValue(null), 5);

            tGraphData.GetMethod("InitializeOutputs", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(graph, new object[] { targetArray, blockArray });

            object defCat = tCategoryData.GetMethod("DefaultCategory", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { null });
            tGraphData.GetMethod("AddCategory", BindingFlags.Public | BindingFlags.Instance).Invoke(graph, new[] { defCat });
            MethodInfo mCatInsert = tCategoryData.GetMethod("InsertItemIntoCategory", BindingFlags.Public | BindingFlags.Instance);
            // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
            tGraphData.GetProperty("path", BindingFlags.Public | BindingFlags.Instance).SetValue(graph, "Shader Graphs");

            MethodInfo mAddInput = tGraphData.GetMethod("AddGraphInput", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo mAddNode = tGraphData.GetMethod("AddNode", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo mConnect = tGraphData.GetMethod("Connect", BindingFlags.Public | BindingFlags.Instance);

            object CrearPropColor(string disp, string refName, Color val)
            {
                object p = Activator.CreateInstance(tColorProp, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, null, null, null);
                p.GetType().GetProperty("displayName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, disp);
                p.GetType().GetProperty("overrideReferenceName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, refName);
                p.GetType().GetProperty("value", BindingFlags.Public | BindingFlags.Instance).SetValue(p, val);
                mAddInput.Invoke(graph, new[] { p, -1 });
                mCatInsert?.Invoke(defCat, new[] { p, -1 });
                return p;
            }

            object CrearPropFloat(string disp, string refName, float val)
            {
                object p = Activator.CreateInstance(tFloatProp, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, null, null, null);
                p.GetType().GetProperty("displayName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, disp);
                p.GetType().GetProperty("overrideReferenceName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, refName);
                p.GetType().GetProperty("value", BindingFlags.Public | BindingFlags.Instance).SetValue(p, val);
                mAddInput.Invoke(graph, new[] { p, -1 });
                mCatInsert?.Invoke(defCat, new[] { p, -1 });
                return p;
            }

            object pColorNormal = CrearPropColor("Color Normal", "_ColorNormal", new Color(0.08f, 0.78f, 0.25f, 1f));
            object pColorEmerg = CrearPropColor("Color Emergencia", "_ColorEmergencia", new Color(0.45f, 1.0f, 0.16f, 1f));
            object pColorBloq = CrearPropColor("Color Bloqueado", "_ColorBloqueado", new Color(0.95f, 0.10f, 0.10f, 1f));
            object pIntensidad = CrearPropFloat("Intensidad Emision", "_IntensidadEmision", 2.2f);
            object pFrec = CrearPropFloat("Frecuencia Parpadeo", "_FrecuenciaParpadeo", 4.0f);
            object pEstado = CrearPropFloat("Estado", "_Estado", 0.0f);

            object CrearNodo(Type t, Vector2 pos)
            {
                object n = Activator.CreateInstance(t, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, null, null);
                mAddNode.Invoke(graph, new[] { n, false });
                object ds = t.GetProperty("drawState", BindingFlags.Public | BindingFlags.Instance).GetValue(n);
                Type tDs = ds.GetType();
                tDs.GetProperty("position").SetValue(ds, new Rect(pos.x, pos.y, 0f, 0f));
                t.GetProperty("drawState", BindingFlags.Public | BindingFlags.Instance).SetValue(n, ds);
                return n;
            }

            object CrearPropNode(object prop, Vector2 pos)
            {
                object n = CrearNodo(tPropNode, pos);
                tPropNode.GetProperty("property", BindingFlags.Public | BindingFlags.Instance).SetValue(n, prop);
                return n;
            }

            object SlotRef(object node, int slotId) =>
                node.GetType().GetMethod("GetSlotReference", BindingFlags.Public | BindingFlags.Instance).Invoke(node, new object[] { slotId });

            void Conectar(object fromNode, int fromSlot, object toNode, int toSlot) =>
                mConnect.Invoke(graph, new[] { SlotRef(fromNode, fromSlot), SlotRef(toNode, toSlot) });

            void SetFloatSlot(object node, int slotId, float v)
            {
                MethodInfo mFind = node.GetType().GetMethod("FindSlot", BindingFlags.Public | BindingFlags.Instance);
                Type tMatSlot = sgAsm.GetType("UnityEditor.ShaderGraph.MaterialSlot");
                object slot = mFind.MakeGenericMethod(tMatSlot).Invoke(node, new object[] { slotId });
                PropertyInfo propVal = slot.GetType().GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
                // Comprueba la condicion (propVal.PropertyType == typeof(float)) antes de ejecutar este bloque y evita estados no validos.
                if (propVal.PropertyType == typeof(float))
                    propVal.SetValue(slot, v);
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (propVal.PropertyType == typeof(Vector4).
                else if (propVal.PropertyType == typeof(Vector4))
                    propVal.SetValue(slot, new Vector4(v, v, v, v));
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (propVal.PropertyType == typeof(Matrix4x4).
                else if (propVal.PropertyType == typeof(Matrix4x4))
                    propVal.SetValue(slot, new Matrix4x4(new Vector4(v, v, v, v), new Vector4(v, v, v, v), new Vector4(v, v, v, v), new Vector4(v, v, v, v)));
            }

            // Nodos de entrada
            object nColNorm = CrearPropNode(pColorNormal, new Vector2(-900, -320));
            object nColEmerg = CrearPropNode(pColorEmerg, new Vector2(-900, -180));
            object nColBloq = CrearPropNode(pColorBloq, new Vector2(-900, -40));
            object nEstado = CrearPropNode(pEstado, new Vector2(-1150, -240));
            object nFrec = CrearPropNode(pFrec, new Vector2(-1150, 220));
            object nIntensidad = CrearPropNode(pIntensidad, new Vector2(-420, 40));
            object nTime = CrearNodo(tTimeNode, new Vector2(-1150, 100));

            // Evaluacion de Estado: > 0.5 (Emergencia o Bloqueada), > 1.5 (Bloqueada)
            object cmpGreaterVal = Enum.Parse(tCompType, "Greater");

            object nCmpEm = CrearNodo(tCompNode, new Vector2(-900, -480));
            tCompNode.GetProperty("comparisonType").SetValue(nCmpEm, cmpGreaterVal);
            Conectar(nEstado, 0, nCmpEm, 0);
            SetFloatSlot(nCmpEm, 1, 0.5f);

            object nCmpBloq = CrearNodo(tCompNode, new Vector2(-900, -620));
            tCompNode.GetProperty("comparisonType").SetValue(nCmpBloq, cmpGreaterVal);
            Conectar(nEstado, 0, nCmpBloq, 0);
            SetFloatSlot(nCmpBloq, 1, 1.5f);

            // Seleccion de Color final
            object nBranchEmBloqColor = CrearNodo(tBranchNode, new Vector2(-640, -160));
            Conectar(nCmpBloq, 2, nBranchEmBloqColor, 0);
            Conectar(nColBloq, 0, nBranchEmBloqColor, 1);
            Conectar(nColEmerg, 0, nBranchEmBloqColor, 2);

            object nBranchColorFinal = CrearNodo(tBranchNode, new Vector2(-420, -240));
            Conectar(nCmpEm, 2, nBranchColorFinal, 0);
            Conectar(nBranchEmBloqColor, 3, nBranchColorFinal, 1);
            Conectar(nColNorm, 0, nBranchColorFinal, 2);

            // Onda de Emergencia (parpadeo suave: 0.35 + 0.65 * (0.5 + 0.5 * sin(Time * Frecuencia)))
            object nMulTimeEm = CrearNodo(tMultNode, new Vector2(-900, 140));
            Conectar(nTime, 0, nMulTimeEm, 0);
            Conectar(nFrec, 0, nMulTimeEm, 1);

            object nSinEm = CrearNodo(tSineNode, new Vector2(-720, 140));
            Conectar(nMulTimeEm, 2, nSinEm, 0);

            object nMulHalf = CrearNodo(tMultNode, new Vector2(-560, 140));
            Conectar(nSinEm, 1, nMulHalf, 0);
            SetFloatSlot(nMulHalf, 1, 0.5f);

            object nAddHalf = CrearNodo(tAddNode, new Vector2(-400, 140));
            Conectar(nMulHalf, 2, nAddHalf, 0);
            SetFloatSlot(nAddHalf, 1, 0.5f);

            object nMulAmp = CrearNodo(tMultNode, new Vector2(-240, 140));
            Conectar(nAddHalf, 2, nMulAmp, 0);
            SetFloatSlot(nMulAmp, 1, 0.65f);

            object nPulseEm = CrearNodo(tAddNode, new Vector2(-80, 140));
            Conectar(nMulAmp, 2, nPulseEm, 0);
            SetFloatSlot(nPulseEm, 1, 0.35f);

            // Onda de Ruta Bloqueada (destello rapido rojo bien marcado: (sin(Time * Frec * 2.4) > 0) ? 1.0 : 0.12)
            object nFrecBloq = CrearNodo(tMultNode, new Vector2(-920, 320));
            Conectar(nFrec, 0, nFrecBloq, 0);
            SetFloatSlot(nFrecBloq, 1, 2.4f);

            object nMulTimeBloq = CrearNodo(tMultNode, new Vector2(-740, 320));
            Conectar(nTime, 0, nMulTimeBloq, 0);
            Conectar(nFrecBloq, 2, nMulTimeBloq, 1);

            object nSinBloq = CrearNodo(tSineNode, new Vector2(-560, 320));
            Conectar(nMulTimeBloq, 2, nSinBloq, 0);

            object nCmpPulseBloq = CrearNodo(tCompNode, new Vector2(-400, 320));
            tCompNode.GetProperty("comparisonType").SetValue(nCmpPulseBloq, cmpGreaterVal);
            Conectar(nSinBloq, 1, nCmpPulseBloq, 0);
            SetFloatSlot(nCmpPulseBloq, 1, 0.0f);

            object nPulseBloq = CrearNodo(tBranchNode, new Vector2(-220, 320));
            Conectar(nCmpPulseBloq, 2, nPulseBloq, 0);
            SetFloatSlot(nPulseBloq, 1, 1.0f);
            SetFloatSlot(nPulseBloq, 2, 0.12f);

            // Pulso final segun estado
            object nBranchPulseAct = CrearNodo(tBranchNode, new Vector2(80, 220));
            Conectar(nCmpBloq, 2, nBranchPulseAct, 0);
            Conectar(nPulseBloq, 3, nBranchPulseAct, 1);
            Conectar(nPulseEm, 2, nBranchPulseAct, 2);

            object nPulseFinal = CrearNodo(tBranchNode, new Vector2(240, 140));
            Conectar(nCmpEm, 2, nPulseFinal, 0);
            Conectar(nBranchPulseAct, 3, nPulseFinal, 1);
            SetFloatSlot(nPulseFinal, 2, 0.35f);

            // Emision = ColorFinal * IntensidadEmision * PulsoFinal
            object nMulColInt = CrearNodo(tMultNode, new Vector2(180, -60));
            Conectar(nBranchColorFinal, 3, nMulColInt, 0);
            Conectar(nIntensidad, 0, nMulColInt, 1);

            object nMulEmision = CrearNodo(tMultNode, new Vector2(380, 40));
            Conectar(nMulColInt, 2, nMulEmision, 0);
            Conectar(nPulseFinal, 3, nMulEmision, 1);

            // Conectar al Fragment Context (BaseColor y Emission)
            object fragCtx = tGraphData.GetProperty("fragmentContext", BindingFlags.Public | BindingFlags.Instance).GetValue(graph);
            IList fragBlocks = (IList)fragCtx.GetType().GetProperty("blocks", BindingFlags.Public | BindingFlags.Instance).GetValue(fragCtx);
            object descBaseColor = tBlockSurface.GetField("BaseColor", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            object descEmission = tBlockSurface.GetField("Emission", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            object bBaseColor = null;
            object bEmission = null;
            // Recorre uno por uno los elementos de la coleccion (object item in fragBlocks).
            foreach (object item in fragBlocks)
            {
                // Comprueba la condicion (item == null) antes de ejecutar este bloque y evita estados no validos.
                if (item == null) continue;
                PropertyInfo pVal = item.GetType().GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
                object blk = pVal != null ? pVal.GetValue(item) : item;
                if (blk == null) continue;

                PropertyInfo pDesc = blk.GetType().GetProperty("descriptor", BindingFlags.Public | BindingFlags.Instance);
                object desc = pDesc != null ? pDesc.GetValue(blk) : null;
                if (Equals(desc, descBaseColor)) bBaseColor = blk;
                else if (Equals(desc, descEmission)) bEmission = blk;
            }

            if (bBaseColor != null) Conectar(nBranchColorFinal, 3, bBaseColor, 0);
            else Debug.LogWarning("[FICCT-Final] No se encontro BlockNode BaseColor en fragmentContext.");

            if (bEmission != null) Conectar(nMulEmision, 2, bEmission, 0);
            else Debug.LogWarning("[FICCT-Final] No se encontro BlockNode Emission en fragmentContext.");

            MethodInfo mValidateGraph = tGraphData.GetMethod("ValidateGraph", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            mValidateGraph?.Invoke(graph, null);

            tFileUtils.GetMethod("WriteShaderGraphToDisk", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { ShaderGraphPath, graph });

            AssetDatabase.ImportAsset(ShaderGraphPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();
            // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
            return AssetDatabase.LoadAssetAtPath<Shader>(ShaderGraphPath);
        }

        // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
        private static Material CrearOActualizarMaterialSenal(Shader shaderSenal)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialSenalPath);
            if (mat == null)
            {
                mat = new Material(shaderSenal);
                AssetDatabase.CreateAsset(mat, MaterialSenalPath);
            }
            else
            {
                mat.shader = shaderSenal;
            }

            mat.SetColor("_ColorNormal", new Color(0.08f, 0.78f, 0.25f, 1f));
            mat.SetColor("_ColorEmergencia", new Color(0.45f, 1.0f, 0.16f, 1f));
            mat.SetColor("_ColorBloqueado", new Color(0.95f, 0.10f, 0.10f, 1f));
            mat.SetFloat("_IntensidadEmision", 2.2f);
            mat.SetFloat("_FrecuenciaParpadeo", 4.0f);
            mat.SetFloat("_Estado", 0f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static void ConfigurarSenalesEdificio(
            Transform edificio,
            GestorEmergencia gestorEm,
            BloqueoRuta bloqueo,
            Material matSenal)
        {
            Transform antiguoSalidas = edificio.Find("Salidas");
            if (antiguoSalidas != null) Undo.DestroyObjectImmediate(antiguoSalidas.gameObject);

            Transform antiguoSenales = edificio.Find("Senales");
            if (antiguoSenales != null) Undo.DestroyObjectImmediate(antiguoSenales.gameObject);

            GameObject root = new GameObject("Senales");
            root.transform.SetParent(edificio, false);
            Undo.RegisterCreatedObjectUndo(root, "Crear Senales");

            GameObject prefabMarcador = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMarcadorSalidaPath);

            // Piso 1: Ruta principal (cambia a rojo al bloquearse) y Ruta de emergencia (verde siempre activa)
            CrearSenal("Senal_P1_SalidaPrincipal", root.transform, prefabMarcador, matSenal,
                new Vector3(23.86f, 2.4f, 9.0f), new Vector3(0f, 90f, 0f),
                gestorEm, bloqueo, "SALIDA", "SALIDA ->", "X BLOQUEADA");

            CrearSenal("Senal_P1_Pasillo_SalidaPrincipal", root.transform, prefabMarcador, matSenal,
                new Vector3(18.0f, 2.4f, 11.86f), new Vector3(0f, 0f, 0f),
                gestorEm, bloqueo, "SALIDA ->", "SALIDA ->", "X USA EMERGENCIA");

            CrearSenal("Senal_P1_Desvio_Emergencia", root.transform, prefabMarcador, matSenal,
                new Vector3(21.0f, 2.4f, 6.14f), new Vector3(0f, 180f, 0f),
                gestorEm, null, "SALIDA EMERGENCIA", "EMERGENCIA ->", "EMERGENCIA ->");

            CrearSenal("Senal_P1_Ruta_EscEmergencia", root.transform, prefabMarcador, matSenal,
                new Vector3(17.86f, 2.4f, 5.05f), new Vector3(0f, 90f, 0f),
                gestorEm, null, "EMERGENCIA ->", "SALIDA EMERGENCIA ->", "SALIDA EMERGENCIA ->");

            CrearSenal("Senal_P1_SalidaEmergencia", root.transform, prefabMarcador, matSenal,
                new Vector3(23.86f, 2.4f, 3.0f), new Vector3(0f, 90f, 0f),
                gestorEm, null, "SALIDA EMERGENCIA", "SALIDA LIBRE ->", "SALIDA LIBRE ->");

            // Piso 2 (y=3.2 + 2.4 = 5.6)
            CrearSenal("Senal_P2_EscPrincipal", root.transform, prefabMarcador, matSenal,
                new Vector3(7.2f, 5.6f, 11.86f), Vector3.zero,
                gestorEm, null, "<- ESCALERA", "<- BAJAR ESCALERA", "<- BAJAR ESCALERA");

            CrearSenal("Senal_P2_EscEmergencia", root.transform, prefabMarcador, matSenal,
                new Vector3(15.0f, 5.6f, 6.14f), new Vector3(0f, 180f, 0f),
                gestorEm, null, "ESCALERA EMERG.", "ESCALERA EMERG. ->", "ESCALERA EMERG. ->");

            // Piso 3 (y=6.4 + 2.4 = 8.8)
            CrearSenal("Senal_P3_EscPrincipal", root.transform, prefabMarcador, matSenal,
                new Vector3(7.2f, 8.8f, 11.86f), Vector3.zero,
                gestorEm, null, "<- ESCALERA", "<- BAJAR ESCALERA", "<- BAJAR ESCALERA");

            CrearSenal("Senal_P3_EscEmergencia", root.transform, prefabMarcador, matSenal,
                new Vector3(15.0f, 8.8f, 6.14f), new Vector3(0f, 180f, 0f),
                gestorEm, null, "ESCALERA EMERG.", "ESCALERA EMERG. ->", "ESCALERA EMERG. ->");

            // Piso 4 (y=9.6 + 2.4 = 12.0)
            CrearSenal("Senal_P4_EscPrincipal", root.transform, prefabMarcador, matSenal,
                new Vector3(7.2f, 12.0f, 11.86f), Vector3.zero,
                gestorEm, null, "<- ESCALERA", "<- BAJAR ESCALERA", "<- BAJAR ESCALERA");

            CrearSenal("Senal_P4_EscEmergencia", root.transform, prefabMarcador, matSenal,
                new Vector3(15.0f, 12.0f, 6.14f), new Vector3(0f, 180f, 0f),
                gestorEm, null, "ESCALERA EMERG.", "ESCALERA EMERG. ->", "ESCALERA EMERG. ->");

            // PuntoEncuentro en Patio Exterior
            Transform cartelPatio = edificio.Find("Patio_Exterior/PuntoEncuentro/Cartel_PuntoEncuentro");
            if (cartelPatio != null)
            {
                Undo.DestroyObjectImmediate(cartelPatio.gameObject);
            }
            Transform puntoTr = edificio.Find("Patio_Exterior/PuntoEncuentro");
            if (puntoTr != null)
            {
                CrearSenal("Cartel_PuntoEncuentro", puntoTr, prefabMarcador, matSenal,
                    new Vector3(33.0f, 2.3f, 8.0f), new Vector3(0f, 90f, 0f),
                    gestorEm, null, "PUNTO ENCUENTRO", "ZONA SEGURA", "ZONA SEGURA");
            }
        }

        private static void CrearSenal(
            string nombre,
            Transform parent,
            GameObject prefabMarcador,
            Material matSenal,
            Vector3 pos,
            Vector3 euler,
            GestorEmergencia gestorEm,
            BloqueoRuta bloqueo,
            string txtNormal,
            string txtEmergencia,
            string txtBloqueado)
        {
            GameObject go;
            if (prefabMarcador != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefabMarcador, parent);
                go.name = nombre;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = nombre;
                go.transform.SetParent(parent, false);
                go.transform.localScale = new Vector3(1.2f, 0.4f, 0.05f);
            }

            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Renderer rendPlaca = go.GetComponent<Renderer>();
            if (rendPlaca != null)
            {
                rendPlaca.sharedMaterial = matSenal;
            }

            // Texto legible en dos caras (frontal y trasera) usando TextMeshPro 3D
            TMP_Text txtFront = CrearTextoSenal3D("Texto_Front", go.transform, new Vector3(0f, 0f, -0.04f), new Vector3(0f, 0f, 0f));

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            SenalEmergencia senal = go.GetComponent<SenalEmergencia>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            if (senal == null) senal = go.AddComponent<SenalEmergencia>();

            SerializedObject so = new SerializedObject(senal);
            SerializedProperty pRends = so.FindProperty("renderizadores");
            pRends.arraySize = rendPlaca != null ? 1 : 0;
            if (rendPlaca != null) pRends.GetArrayElementAtIndex(0).objectReferenceValue = rendPlaca;

            so.FindProperty("textoSenal").objectReferenceValue = txtFront;
            so.FindProperty("gestorEmergencia").objectReferenceValue = gestorEm;
            so.FindProperty("bloqueoVinculado").objectReferenceValue = bloqueo;
            so.FindProperty("textoNormal").stringValue = txtNormal;
            so.FindProperty("textoEmergencia").stringValue = txtEmergencia;
            so.FindProperty("textoBloqueado").stringValue = txtBloqueado;
            so.ApplyModifiedProperties();
        }

        private static TMP_Text CrearTextoSenal3D(string nombre, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            GameObject tGo = new GameObject(nombre, typeof(TextMeshPro));
            tGo.transform.SetParent(parent, false);
            tGo.transform.localPosition = localPos;
            tGo.transform.localRotation = Quaternion.Euler(localEuler);

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            TextMeshPro tmp = tGo.GetComponent<TextMeshPro>();
            tmp.text = "SALIDA";
            tmp.fontSize = 1.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(1.15f, 0.36f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.7f;
            tmp.fontSizeMax = 1.7f;
            return tmp;
        }

        private static void ConfigurarIluminacion(Transform edificio, LucesAlarma lucesAlarma)
        {
            Transform antiguoComb = edificio.Find("Iluminacion_Edificio");
            if (antiguoComb != null) Undo.DestroyObjectImmediate(antiguoComb.gameObject);

            Transform antiguoNorm = edificio.Find("Iluminacion_Normal");
            if (antiguoNorm != null) Undo.DestroyObjectImmediate(antiguoNorm.gameObject);

            Transform antiguoEmerg = edificio.Find("Iluminacion_Emergencia");
            if (antiguoEmerg != null) Undo.DestroyObjectImmediate(antiguoEmerg.gameObject);

            Transform antiguoPatio = edificio.Find("Iluminacion_Patio");
            if (antiguoPatio != null) Undo.DestroyObjectImmediate(antiguoPatio.gameObject);

            GameObject rootNormal = new GameObject("Iluminacion_Normal");
            rootNormal.transform.SetParent(edificio, false);
            Undo.RegisterCreatedObjectUndo(rootNormal, "Crear Iluminacion_Normal");

            GameObject rootEmerg = new GameObject("Iluminacion_Emergencia");
            rootEmerg.transform.SetParent(edificio, false);
            Undo.RegisterCreatedObjectUndo(rootEmerg, "Crear Iluminacion_Emergencia");

            List<Light> listaNormales = new List<Light>();
            List<Light> listaEmergencia = new List<Light>();

            for (int piso = 1; piso <= 4; piso++)
            {
                float yLuz = (piso - 1) * 3.2f + 2.75f;

                // Luces normales (blanco neutro de interiores activos al inicio, se apagan en emergencia)
                Color luzBlanca = new Color(0.95f, 0.97f, 1.0f);
                listaNormales.Add(CrearLuz($"LuzNormal_PasilloOeste_P{piso}", rootNormal.transform, new Vector3(6f, yLuz, 9f), luzBlanca, 15f, 2.5f, true));
                listaNormales.Add(CrearLuz($"LuzNormal_PasilloEste_P{piso}", rootNormal.transform, new Vector3(18f, yLuz, 9f), luzBlanca, 15f, 2.5f, true));
                listaNormales.Add(CrearLuz($"LuzNormal_AlaNorte_P{piso}", rootNormal.transform, new Vector3(13f, yLuz, 15f), luzBlanca, 14f, 2.1f, true));
                listaNormales.Add(CrearLuz($"LuzNormal_EscPrincipal_P{piso}", rootNormal.transform, new Vector3(3f, yLuz, 15f), luzBlanca, 12f, 2.2f, true));
                listaNormales.Add(CrearLuz($"LuzNormal_EscEmergencia_P{piso}", rootNormal.transform, new Vector3(15f, yLuz, 3f), luzBlanca, 12f, 2.2f, true));

                // Luces de emergencia (apagadas al inicio, se encienden y parpadean en emergencia)
                listaEmergencia.Add(CrearLuz($"LuzEmerg_Pasillo_P{piso}", rootEmerg.transform, new Vector3(12f, yLuz, 9f), new Color(1f, 0.35f, 0.16f), 16f, 3.0f, false));
                listaEmergencia.Add(CrearLuz($"LuzEmerg_EscPrincipal_P{piso}", rootEmerg.transform, new Vector3(3f, yLuz, 13.5f), new Color(1f, 0.35f, 0.16f), 13f, 2.8f, false));
                listaEmergencia.Add(CrearLuz($"LuzEmerg_EscEmergencia_P{piso}", rootEmerg.transform, new Vector3(15f, yLuz, 4.5f), new Color(1f, 0.35f, 0.16f), 13f, 2.8f, false));
            }

            // Luz de emergencia en Vestibulo y Salida Principal
            listaEmergencia.Add(CrearLuz("LuzEmerg_SalidaPrincipal", rootEmerg.transform, new Vector3(22.5f, 2.75f, 9f), new Color(1f, 0.32f, 0.16f), 12f, 3.0f, false));
            listaEmergencia.Add(CrearLuz("LuzEmerg_SalidaEmergencia", rootEmerg.transform, new Vector3(21.5f, 2.75f, 3f), new Color(1f, 0.55f, 0.20f), 14f, 3.0f, false));

            // Luz fija identificable en PuntoEncuentro del patio (sin sombras)
            GameObject rootPatio = new GameObject("Iluminacion_Patio");
            rootPatio.transform.SetParent(edificio, false);
            Undo.RegisterCreatedObjectUndo(rootPatio, "Crear Iluminacion_Patio");
            CrearLuz("Luz_Patio_PuntoEncuentro", rootPatio.transform, new Vector3(33f, 5.5f, 6f), new Color(0.82f, 1.0f, 0.86f), 26f, 1.8f, true);

            // Conservar luces originales existentes en Emergencia/LucesAlarma
            SerializedObject soLa = new SerializedObject(lucesAlarma);
            SerializedProperty pExistentes = soLa.FindProperty("luces");
            for (int i = 0; i < pExistentes.arraySize; i++)
            {
                Light l = pExistentes.GetArrayElementAtIndex(i).objectReferenceValue as Light;
                if (l != null && !listaEmergencia.Contains(l) && l.gameObject.name.StartsWith("LuzAlarma"))
                {
                    l.enabled = false;
                    listaEmergencia.Add(l);
                }
            }

            pExistentes.arraySize = listaEmergencia.Count;
            for (int i = 0; i < listaEmergencia.Count; i++)
                pExistentes.GetArrayElementAtIndex(i).objectReferenceValue = listaEmergencia[i];

            SerializedProperty pNormales = soLa.FindProperty("lucesNormales");
            pNormales.arraySize = listaNormales.Count;
            for (int i = 0; i < listaNormales.Count; i++)
                pNormales.GetArrayElementAtIndex(i).objectReferenceValue = listaNormales[i];

            soLa.FindProperty("intensidadMinima").floatValue = 0.85f;
            soLa.FindProperty("intensidadMaxima").floatValue = 3.2f;
            soLa.FindProperty("velocidad").floatValue = 2.2f;
            soLa.ApplyModifiedProperties();
            EditorUtility.SetDirty(lucesAlarma);
        }

        private static Light CrearLuz(string nombre, Transform parent, Vector3 pos, Color color, float range, float intensity, bool encendida)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            l.enabled = encendida;
            return l;
        }

        private static void ConfigurarGestorPartidaYHud(
            Transform emergenciaRoot,
            GestorEmergencia gestorEm,
            AudioSource fuenteAlarma,
            GestorMisiones gestorMisiones,
            PropagadorFuego propagadorFuego,
            HumoAmbiente humoAmbiente,
            GameObject jugador,
            GameObject hud)
        {
            // Evitar conflicto con antiguo MensajeFinal de SaludJugador
            SaludJugador salud = jugador.GetComponent<SaludJugador>();
            if (salud != null)
            {
                SerializedObject soSalud = new SerializedObject(salud);
                soSalud.FindProperty("usarMensajeFinalInterno").boolValue = false;
                soSalud.ApplyModifiedProperties();
            }

            // 1. Panel de Estado y Cronometro arriba izquierda debajo de BarraVida
            Transform antEstado = hud.transform.Find("Panel_Estado_Partida");
            if (antEstado != null) Undo.DestroyObjectImmediate(antEstado.gameObject);
            Transform antAviso = hud.transform.Find("Aviso_Objetivos_Patio");
            if (antAviso != null) Undo.DestroyObjectImmediate(antAviso.gameObject);
            Transform antRes = hud.transform.Find("Panel_Resultados");
            if (antRes != null) Undo.DestroyObjectImmediate(antRes.gameObject);

            GameObject panelEstado = new GameObject("Panel_Estado_Partida", typeof(RectTransform), typeof(Image));
            panelEstado.transform.SetParent(hud.transform, false);
            Undo.RegisterCreatedObjectUndo(panelEstado, "Crear Panel_Estado_Partida");

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            RectTransform rtEst = panelEstado.GetComponent<RectTransform>();
            rtEst.anchorMin = new Vector2(0f, 1f);
            rtEst.anchorMax = new Vector2(0f, 1f);
            rtEst.pivot = new Vector2(0f, 1f);
            rtEst.anchoredPosition = new Vector2(28f, -78f);
            rtEst.sizeDelta = new Vector2(400f, 64f);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            panelEstado.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.09f, 0.62f);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            panelEstado.GetComponent<Image>().raycastTarget = false;

            TMP_Text txtEstadoPartida = CrearTextoUi("Texto_Estado_Partida", panelEstado.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(-20f, 24f),
                "Estado: Normal", 18f, TextAlignmentOptions.Left, Color.white);

            TMP_Text txtCronometro = CrearTextoUi("Texto_Cronometro", panelEstado.transform,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(-20f, 26f),
                "Tiempo: 00:00", 20f, TextAlignmentOptions.Left, new Color(1f, 0.92f, 0.55f));

            TMP_Text txtAvisoPatio = CrearTextoUi("Aviso_Objetivos_Patio", hud.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -148f), new Vector2(860f, 40f),
                string.Empty, 23f, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.35f));
            txtAvisoPatio.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(txtAvisoPatio.gameObject, "Crear Aviso_Objetivos_Patio");

            // 2. Pantalla final de Resultados (base oscura moderna; GestorPartida construye el layout completo en ejecucion)
            GameObject panelResultados = new GameObject("Panel_Resultados", typeof(RectTransform), typeof(Image));
            panelResultados.transform.SetParent(hud.transform, false);
            Undo.RegisterCreatedObjectUndo(panelResultados, "Crear Panel_Resultados");

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            RectTransform rtOverlay = panelResultados.GetComponent<RectTransform>();
            rtOverlay.anchorMin = Vector2.zero;
            rtOverlay.anchorMax = Vector2.one;
            rtOverlay.sizeDelta = Vector2.zero;
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            panelResultados.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.88f);

            GameObject tarjeta = new GameObject("Tarjeta_Resultados", typeof(RectTransform), typeof(Image));
            tarjeta.transform.SetParent(panelResultados.transform, false);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            RectTransform rtTar = tarjeta.GetComponent<RectTransform>();
            rtTar.anchorMin = new Vector2(0.5f, 0.5f);
            rtTar.anchorMax = new Vector2(0.5f, 0.5f);
            rtTar.pivot = new Vector2(0.5f, 0.5f);
            rtTar.anchoredPosition = Vector2.zero;
            rtTar.sizeDelta = new Vector2(1380f, 900f);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Image imgTarjeta = tarjeta.GetComponent<Image>();
            imgTarjeta.color = new Color(0.05f, 0.07f, 0.10f, 0.96f);

            TMP_Text tTitulo = CrearTextoUi("Texto_Titulo_Resultado", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(660f, 56f),
                "SIMULACRO EXITOSO", 40f, TextAlignmentOptions.Center, Color.white);

            TMP_Text tTiempo = CrearTextoUi("Texto_Tiempo_Resultado", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(640f, 36f),
                "Tiempo de evacuacion: 00:00", 26f, TextAlignmentOptions.Center, Color.white);

            TMP_Text tRescatados = CrearTextoUi("Texto_Rescatados_Resultado", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -142f), new Vector2(640f, 34f),
                "Personas rescatadas: 0/3", 24f, TextAlignmentOptions.Center, Color.white);

            TMP_Text tMisiones = CrearTextoUi("Texto_Misiones_Resultado", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -182f), new Vector2(640f, 34f),
                "Misiones cumplidas: 0/2", 24f, TextAlignmentOptions.Center, Color.white);

            TMP_Text tDetalleMisiones = CrearTextoUi("Texto_Detalle_Misiones", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -230f), new Vector2(620f, 70f),
                "- Pulsador de alarma: PENDIENTE\n- Rescatar 3 personas: PENDIENTE", 21f, TextAlignmentOptions.Center, new Color(0.95f, 0.96f, 1f));

            TMP_Text tPuntaje = CrearTextoUi("Texto_Puntaje_Resultado", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -302f), new Vector2(640f, 38f),
                "Puntaje total obtenido: 0", 27f, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.36f));

            TMP_Text tDesglose = CrearTextoUi("Texto_Desglose_Puntaje", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -350f), new Vector2(640f, 116f),
                "Decano rescatado: +0\nDocente rescatado: +0\nAuxiliar rescatado: +0\nEstudiantes desorientados: +0", 20f, TextAlignmentOptions.Center, Color.white);

            TMP_Text tAdicional = CrearTextoUi("Texto_Adicional_Resultado", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -478f), new Vector2(680f, 34f),
                "NPC evacuados autonomamente: 0  |  Vida restante: 100%", 20f, TextAlignmentOptions.Center, new Color(0.9f, 0.95f, 0.9f));

            TMP_Text tMotivo = CrearTextoUi("Texto_Motivo_Derrota", tarjeta.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -518f), new Vector2(680f, 44f),
                string.Empty, 20f, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.85f));
            tMotivo.gameObject.SetActive(false);

            // Boton Reiniciar
            GameObject btnGo = new GameObject("Boton_Reiniciar", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(tarjeta.transform, false);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            RectTransform rtBtn = btnGo.GetComponent<RectTransform>();
            rtBtn.anchorMin = new Vector2(0.5f, 0f);
            rtBtn.anchorMax = new Vector2(0.5f, 0f);
            rtBtn.pivot = new Vector2(0.5f, 0f);
            rtBtn.anchoredPosition = new Vector2(0f, 32f);
            rtBtn.sizeDelta = new Vector2(280f, 56f);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            btnGo.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.20f, 1f);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Button btnReiniciar = btnGo.GetComponent<Button>();

            CrearTextoUi("Texto_Boton_Reiniciar", btnGo.transform,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, "REINICIAR (R)", 24f, TextAlignmentOptions.Center, Color.white);

            panelResultados.SetActive(false);

            // 3. Crear y enlazar GestorPartida
            Transform gpTr = emergenciaRoot.Find("GestorPartida");
            GameObject gpGo;
            if (gpTr == null)
            {
                gpGo = new GameObject("GestorPartida");
                gpGo.transform.SetParent(emergenciaRoot, false);
                Undo.RegisterCreatedObjectUndo(gpGo, "Crear GestorPartida");
            }
            else
            {
                gpGo = gpTr.gameObject;
            }

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorPartida gp = gpGo.GetComponent<GestorPartida>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            if (gp == null) gp = Undo.AddComponent<GestorPartida>(gpGo);

            SerializedObject soGp = new SerializedObject(gp);
            soGp.FindProperty("gestorEmergencia").objectReferenceValue = gestorEm;
            soGp.FindProperty("saludJugador").objectReferenceValue = salud;
            soGp.FindProperty("gestorMisiones").objectReferenceValue = gestorMisiones;
            soGp.FindProperty("propagadorFuego").objectReferenceValue = propagadorFuego;
            soGp.FindProperty("humoAmbiente").objectReferenceValue = humoAmbiente;
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            soGp.FindProperty("controlador").objectReferenceValue = jugador.GetComponent<ControladorPrimeraPersona>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            soGp.FindProperty("sistemaInteraccion").objectReferenceValue = jugador.GetComponent<SistemaInteraccion>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            soGp.FindProperty("sistemaExtintor").objectReferenceValue = jugador.GetComponent<SistemaExtintor>();
            soGp.FindProperty("fuenteAlarma").objectReferenceValue = fuenteAlarma;
            soGp.FindProperty("panelResultados").objectReferenceValue = panelResultados;
            soGp.FindProperty("fondoTarjetaResultados").objectReferenceValue = imgTarjeta;
            soGp.FindProperty("textoTituloResultado").objectReferenceValue = tTitulo;
            soGp.FindProperty("textoTiempoResultado").objectReferenceValue = tTiempo;
            soGp.FindProperty("textoRescatadosResultado").objectReferenceValue = tRescatados;
            soGp.FindProperty("textoMisionesResultado").objectReferenceValue = tMisiones;
            soGp.FindProperty("textoDetalleMisionesResultado").objectReferenceValue = tDetalleMisiones;
            soGp.FindProperty("textoPuntajeResultado").objectReferenceValue = tPuntaje;
            soGp.FindProperty("textoDesglosePuntajeResultado").objectReferenceValue = tDesglose;
            soGp.FindProperty("textoAdicionalResultado").objectReferenceValue = tAdicional;
            soGp.FindProperty("textoMotivoDerrota").objectReferenceValue = tMotivo;
            soGp.FindProperty("botonReiniciar").objectReferenceValue = btnReiniciar;
            soGp.ApplyModifiedProperties();

            // 4. Conectar nuevas referencias en HudEmergencia
            HudEmergencia hudEm = hud.GetComponent<HudEmergencia>();
            if (hudEm != null)
            {
                SerializedObject soHud = new SerializedObject(hudEm);
                soHud.FindProperty("gestorPartida").objectReferenceValue = gp;
                soHud.FindProperty("textoEstadoPartida").objectReferenceValue = txtEstadoPartida;
                soHud.FindProperty("textoCronometro").objectReferenceValue = txtCronometro;
                soHud.FindProperty("textoAvisoObjetivosPatio").objectReferenceValue = txtAvisoPatio;
                soHud.ApplyModifiedProperties();
            }
        }

        private static TMP_Text CrearTextoUi(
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
    }
}
