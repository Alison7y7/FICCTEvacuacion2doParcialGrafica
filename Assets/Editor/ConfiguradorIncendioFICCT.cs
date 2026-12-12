using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Herramienta idempotente de Editor para configurar e inspeccionar:
    /// - Prefab e instancias del Extintor en los 4 pisos + modelo en primera persona
    /// - Fuegos pequenos extinguibles y grandes, mas PropagadorFuego con 10 focos potenciales
    /// - Zonas de humo localizadas vinculadas a HumoAmbiente y SaludJugador
    /// - Mecanica de agacharse (Left Ctrl / Player.Crouch) y ampliacion del HUD
    /// Conserva intactos el edificio de 4 pisos, los 24 NPCs y el NavMesh horneado.
    /// </summary>
    public static class ConfiguradorIncendioFICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";
        private const string PrefabFuegoPath = "Assets/Prefabs/Fuego.prefab";
        private const string PrefabExtintorPath = "Assets/Prefabs/Extintor.prefab";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string MatAlarmaPath = "Assets/Materiales/Mat_Alarma.mat";
        private const string MatHumoPath = "Assets/Materiales/Mat_Humo.mat";
        private const string MatExtintorOscuroPath = "Assets/Materiales/Mat_Extintor_Oscuro.mat";

        [MenuItem("FICCT/Configurar Incendio y Extintores")]
        public static void ConfigurarTodo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Incendio] Sal del Modo Play antes de ejecutar esta configuracion.");
                return;
            }

            Scene escena = SceneManager.GetActiveScene();
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;

                escena = EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            GameObject jugador = GameObject.Find("Jugador");
            GameObject emergencia = GameObject.Find("Emergencia");
            GameObject gestorGo = GameObject.Find("Emergencia/GestorEmergencia");
            GameObject humoGo = GameObject.Find("Emergencia/HumoAmbiente");
            GameObject fuego1Go = GameObject.Find("Emergencia/Fuego_1");
            GameObject fuego2Go = GameObject.Find("Emergencia/Fuego_2");
            GameObject hud = GameObject.Find("HUD");

            if (jugador == null || emergencia == null || gestorGo == null || humoGo == null ||
                fuego1Go == null || fuego2Go == null || hud == null)
            {
                Debug.LogError("[FICCT-Incendio] Faltan objetos base en Escenario.unity (Jugador, Emergencia, Fuego_1, Fuego_2, HumoAmbiente o HUD).");
                return;
            }

            GameObject fuegoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFuegoPath);
            Material matRojo = AssetDatabase.LoadAssetAtPath<Material>(MatAlarmaPath);
            Material matHumo = AssetDatabase.LoadAssetAtPath<Material>(MatHumoPath);
            if (fuegoPrefab == null || matRojo == null || matHumo == null)
            {
                Debug.LogError("[FICCT-Incendio] No se pudieron cargar Fuego.prefab, Mat_Alarma.mat o Mat_Humo.mat.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Incendio y Extintores FICCT");

            Material matOscuro = ObtenerOCrearMaterialOscuro(matRojo);
            GameObject extintorPrefab = CrearOActualizarPrefabExtintor(matRojo, matOscuro);

            // 1. Extintores recogibles distribuidos en los 4 pisos
            ColocarExtintoresEnEscenario(escena, extintorPrefab);

            // 2. Jugador: Crouch (ControladorPrimeraPersona) + Extintor en primera persona (SistemaExtintor)
            Transform mainCam = jugador.transform.Find("Main Camera");
            if (mainCam == null && Camera.main != null)
            {
                mainCam = Camera.main.transform;
            }
            ControladorPrimeraPersona controlador = ConfigurarAgacharseEnJugador(jugador);
            SistemaExtintor sistemaExtintor = ConfigurarExtintorEnJugador(jugador, mainCam, matRojo, matOscuro, matHumo);

            // 3. HumoAmbiente y Zonas de Humo + Focos de Fuego (iniciales + 10 potenciales)
            SaludJugador saludJugador = jugador.GetComponent<SaludJugador>();
            HumoAmbiente humoAmbiente = humoGo.GetComponent<HumoAmbiente>();
            ConfigurarHumoAmbiente(humoAmbiente, controlador, saludJugador);

            Fuego fuego1 = fuego1Go.GetComponent<Fuego>();
            Fuego fuego2 = fuego2Go.GetComponent<Fuego>();
            List<Fuego> focosPotenciales = CrearFocosPotenciales(emergencia.transform, fuegoPrefab);

            List<Fuego> todosLosFuegos = new List<Fuego> { fuego1, fuego2 };
            todosLosFuegos.AddRange(focosPotenciales);
            CrearZonasHumoParaFuegos(emergencia.transform, humoAmbiente, matHumo, todosLosFuegos);

            ConfigurarFuego(fuego1, EstadoFuego.Pequeno, puedeCrecer: true, tiempoCrecimiento: 45f);
            ConfigurarFuego(fuego2, EstadoFuego.Grande, puedeCrecer: false, tiempoCrecimiento: 35f);
            for (int i = 0; i < focosPotenciales.Count; i++)
            {
                ConfigurarFuego(focosPotenciales[i], EstadoFuego.Pequeno, puedeCrecer: true, tiempoCrecimiento: 35f);
            }

            // 4. Propagador centralizado conectado a GestorEmergencia y SaludJugador
            ConfigurarPropagadorFuego(emergencia.transform, gestorGo.GetComponent<GestorEmergencia>(),
                saludJugador, new[] { fuego1, fuego2 }, focosPotenciales.ToArray());

            // 5. Actualizar HUD
            ConfigurarHudEmergencia(hud, sistemaExtintor, controlador, humoAmbiente);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("[FICCT-Incendio] Configuracion de extintores, fuegos, propagacion, humo, agacharse y HUD guardada correctamente.");
            ValidarTodo();
        }

        [MenuItem("FICCT/Validar Incendio y Extintores")]
        public static void ValidarTodo()
        {
            Scene escena = SceneManager.GetActiveScene();
            List<string> errores = new List<string>();
            List<string> info = new List<string>();

            // 1. Verificar Prefab Extintor y distribucion en los 4 pisos
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabExtintorPath) == null)
            {
                errores.Add("Falta Assets/Prefabs/Extintor.prefab.");
            }

            ExtintorRecogible[] extintores = Object.FindObjectsByType<ExtintorRecogible>();
            int[] extPorPiso = new int[4];
            for (int i = 0; i < extintores.Length; i++)
            {
                int piso = Mathf.Clamp(Mathf.RoundToInt(extintores[i].transform.position.y / 3.2f), 0, 3);
                extPorPiso[piso]++;
            }
            info.Add($"Extintores en escena: {extintores.Length} -> P1:{extPorPiso[0]}, P2:{extPorPiso[1]}, P3:{extPorPiso[2]}, P4:{extPorPiso[3]}.");
            for (int p = 0; p < 4; p++)
            {
                if (extPorPiso[p] < 1)
                    errores.Add($"Falta al menos 1 extintor en Piso {p + 1}.");
            }

            // 2. Verificar Jugador (ControladorPrimeraPersona + SistemaExtintor + SaludJugador + SistemaInteraccion)
            GameObject jugador = GameObject.Find("Jugador");
            if (jugador == null)
            {
                errores.Add("No existe Jugador.");
            }
            else
            {
                ControladorPrimeraPersona ctrl = jugador.GetComponent<ControladorPrimeraPersona>();
                if (ctrl == null)
                {
                    errores.Add("Jugador no tiene ControladorPrimeraPersona.");
                }
                else
                {
                    SerializedObject soCtrl = new SerializedObject(ctrl);
                    if (soCtrl.FindProperty("accionAgacharse").objectReferenceValue == null)
                        errores.Add("ControladorPrimeraPersona no tiene accionAgacharse (Player/Crouch) asignada.");
                    info.Add("Velocidad agachado configurada: " + soCtrl.FindProperty("velocidadAgachado").floatValue + " m/s.");
                }

                SistemaExtintor sExt = jugador.GetComponent<SistemaExtintor>();
                if (sExt == null)
                {
                    errores.Add("Jugador no tiene SistemaExtintor.");
                }
                else
                {
                    SerializedObject soExt = new SerializedObject(sExt);
                    if (soExt.FindProperty("camara").objectReferenceValue == null)
                        errores.Add("SistemaExtintor no tiene camara asignada.");
                    if (soExt.FindProperty("accionDisparar").objectReferenceValue == null)
                        errores.Add("SistemaExtintor no tiene accionDisparar (Player/Attack) asignada.");
                    if (soExt.FindProperty("modeloPrimeraPersona").objectReferenceValue == null)
                        errores.Add("SistemaExtintor no tiene modeloPrimeraPersona asignado.");
                    if (soExt.FindProperty("particulasAgente").objectReferenceValue == null)
                        errores.Add("SistemaExtintor no tiene particulasAgente (ParticleSystem) asignado.");
                }

                if (jugador.GetComponent<SistemaInteraccion>() == null)
                    errores.Add("Jugador perdio SistemaInteraccion.");
                if (jugador.GetComponent<SaludJugador>() == null)
                    errores.Add("Jugador perdio SaludJugador.");
            }

            // 3. Verificar Fuego_1, Fuego_2, focos de propagacion y ZonasHumo
            Fuego[] fuegos = Object.FindObjectsByType<Fuego>();
            int fuegosConZonaHumo = 0;
            for (int i = 0; i < fuegos.Length; i++)
            {
                SerializedObject soF = new SerializedObject(fuegos[i]);
                if (soF.FindProperty("zonaHumoAsociada").objectReferenceValue != null)
                    fuegosConZonaHumo++;
            }
            info.Add($"Focos de fuego totales: {fuegos.Length} ({fuegosConZonaHumo} con ZonaHumo vinculada).");
            if (fuegos.Length < 6)
                errores.Add("Se esperan al menos 6 focos de fuego (iniciales + propagacion); encontrados: " + fuegos.Length);
            if (fuegosConZonaHumo < fuegos.Length)
                errores.Add($"Hay {fuegos.Length - fuegosConZonaHumo} focos de fuego sin ZonaHumo vinculada.");

            GameObject propGo = GameObject.Find("Emergencia/PropagadorFuego");
            PropagadorFuego prop = propGo != null ? propGo.GetComponent<PropagadorFuego>() : null;
            if (prop == null)
            {
                errores.Add("Falta Emergencia/PropagadorFuego.");
            }
            else
            {
                SerializedObject soProp = new SerializedObject(prop);
                if (soProp.FindProperty("gestorEmergencia").objectReferenceValue == null)
                    errores.Add("PropagadorFuego no tiene gestorEmergencia asignado.");
                if (soProp.FindProperty("saludJugador").objectReferenceValue == null)
                    errores.Add("PropagadorFuego no tiene saludJugador asignado.");
                if (soProp.FindProperty("focosPotenciales").arraySize < 4)
                    errores.Add("PropagadorFuego tiene pocos focos potenciales configurados.");
            }

            // 4. HumoAmbiente
            GameObject humoGo = GameObject.Find("Emergencia/HumoAmbiente");
            HumoAmbiente ha = humoGo != null ? humoGo.GetComponent<HumoAmbiente>() : null;
            if (ha == null)
            {
                errores.Add("Falta HumoAmbiente.");
            }
            else
            {
                SerializedObject soHa = new SerializedObject(ha);
                if (soHa.FindProperty("controlador").objectReferenceValue == null)
                    errores.Add("HumoAmbiente no tiene referencia a ControladorPrimeraPersona.");
                if (soHa.FindProperty("saludJugador").objectReferenceValue == null)
                    errores.Add("HumoAmbiente no tiene referencia a SaludJugador.");
                info.Add($"Dano humo configurado -> De pie: {ha.DanoDePiePorSegundo}/s | Agachado: {ha.DanoAgachadoPorSegundo}/s.");
            }

            // 5. HUD
            GameObject hud = GameObject.Find("HUD");
            HudEmergencia hudEm = hud != null ? hud.GetComponent<HudEmergencia>() : null;
            if (hudEm == null)
            {
                errores.Add("HUD no tiene componente HudEmergencia.");
            }
            else
            {
                SerializedObject soHud = new SerializedObject(hudEm);
                if (soHud.FindProperty("sistemaExtintor").objectReferenceValue == null ||
                    soHud.FindProperty("controlador").objectReferenceValue == null ||
                    soHud.FindProperty("humoAmbiente").objectReferenceValue == null)
                {
                    errores.Add("HudEmergencia tiene referencias nulas hacia sistemas del jugador/humo.");
                }
            }

            // 6. Conservacion de NPCs y NavMesh
            PersonaEvacuando[] npcs = Object.FindObjectsByType<PersonaEvacuando>();
            info.Add("NPCs conservados en escena: " + npcs.Length);
            if (npcs.Length < 24)
                errores.Add("Se perdieron NPCs (encontrados " + npcs.Length + "/24).");

            GameObject edificio = GameObject.Find("Edificio");
            var navSurface = edificio != null ? edificio.GetComponent<Unity.AI.Navigation.NavMeshSurface>() : null;
            if (navSurface == null || navSurface.navMeshData == null)
                errores.Add("Se perdio el NavMeshSurface horneado en Edificio.");

            // 7. Missing scripts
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

            foreach (string line in info)
                Debug.Log("[FICCT-Incendio-Validacion] " + line);

            if (errores.Count == 0)
                Debug.Log("[FICCT-Incendio-Validacion] EXITO: Extintores, fuegos pequeno/grande, propagacion, humo, agacharse y HUD validados correctamente.");
            else
                foreach (string err in errores)
                    Debug.LogError("[FICCT-Incendio-Validacion] ERROR: " + err);
        }

        private static Material ObtenerOCrearMaterialOscuro(Material plantillaUrp)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatExtintorOscuroPath);
            if (mat == null)
            {
                mat = new Material(plantillaUrp.shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.14f, 0.15f, 0.17f));
                else mat.color = new Color(0.14f, 0.15f, 0.17f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
                AssetDatabase.CreateAsset(mat, MatExtintorOscuroPath);
                AssetDatabase.SaveAssets();
            }
            return mat;
        }

        private static GameObject CrearOActualizarPrefabExtintor(Material matRojo, Material matOscuro)
        {
            GameObject tempRoot = ConstruirGeometriaExtintor("Extintor", matRojo, matOscuro, conCollidersParaMundo: true);

            int layerInteractuable = LayerMask.NameToLayer("Interactuable");
            tempRoot.layer = layerInteractuable >= 0 ? layerInteractuable : 0;

            BoxCollider col = tempRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.size = new Vector3(0.38f, 0.75f, 0.38f);

            tempRoot.AddComponent<ExtintorRecogible>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, PrefabExtintorPath);
            Object.DestroyImmediate(tempRoot);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        private static GameObject ConstruirGeometriaExtintor(
            string nombre,
            Material matRojo,
            Material matOscuro,
            bool conCollidersParaMundo)
        {
            GameObject root = new GameObject(nombre);

            CrearPartePrimitiva("Cilindro", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.20f, 0.28f, 0.20f), matRojo);

            CrearPartePrimitiva("Valvula", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.59f, 0f), Vector3.zero, new Vector3(0.06f, 0.05f, 0.06f), matOscuro);

            CrearPartePrimitiva("Manija", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.64f, -0.03f), Vector3.zero, new Vector3(0.04f, 0.035f, 0.16f), matOscuro);

            // Manguera saliendo hacia adelante y lateral
            CrearPartePrimitiva("Manguera_Conector", PrimitiveType.Cylinder, root.transform,
                new Vector3(0.06f, 0.57f, 0.07f), new Vector3(55f, 25f, 0f), new Vector3(0.03f, 0.10f, 0.03f), matOscuro);

            CrearPartePrimitiva("Manguera_Boquilla", PrimitiveType.Cylinder, root.transform,
                new Vector3(0.10f, 0.48f, 0.15f), new Vector3(85f, 15f, 0f), new Vector3(0.045f, 0.07f, 0.045f), matOscuro);

            return root;
        }

        private static GameObject CrearPartePrimitiva(
            string nombre,
            PrimitiveType tipo,
            Transform parent,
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

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
            }

            return go;
        }

        private static void ColocarExtintoresEnEscenario(Scene escena, GameObject extintorPrefab)
        {
            GameObject antiguo = GameObject.Find("Extintores");
            if (antiguo != null)
            {
                Undo.DestroyObjectImmediate(antiguo);
            }

            GameObject root = new GameObject("Extintores");
            SceneManager.MoveGameObjectToScene(root, escena);
            Undo.RegisterCreatedObjectUndo(root, "Crear contenedor Extintores");

            (string nombre, Vector3 pos, float rotY)[] ubicaciones =
            {
                ("Extintor_P1_PasilloOeste", new Vector3(4.2f, 0.0f, 7.2f), 25f),
                ("Extintor_P1_Vestibulo", new Vector3(22.6f, 0.0f, 4.4f), -45f),
                ("Extintor_P2_LabComputo", new Vector3(8.0f, 3.2f, 11.1f), 15f),
                ("Extintor_P3_Pasillo", new Vector3(5.5f, 6.4f, 11.1f), -20f),
                ("Extintor_P4_LabRedes", new Vector3(8.0f, 9.6f, 11.1f), 10f)
            };

            for (int i = 0; i < ubicaciones.Length; i++)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(extintorPrefab, root.transform);
                inst.name = ubicaciones[i].nombre;
                inst.transform.position = ubicaciones[i].pos;
                inst.transform.rotation = Quaternion.Euler(0f, ubicaciones[i].rotY, 0f);
                Undo.RegisterCreatedObjectUndo(inst, "Instanciar " + ubicaciones[i].nombre);
            }
        }

        private static ControladorPrimeraPersona ConfigurarAgacharseEnJugador(GameObject jugador)
        {
            ControladorPrimeraPersona ctrl = jugador.GetComponent<ControladorPrimeraPersona>();
            InputActionReference crouchRef = BuscarInputAction("Crouch");

            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("accionAgacharse").objectReferenceValue = crouchRef;
            so.FindProperty("velocidadAgachado").floatValue = 1.8f;
            so.FindProperty("alturaDePie").floatValue = 1.8f;
            so.FindProperty("alturaAgachado").floatValue = 1.0f;
            so.FindProperty("alturaCamaraDePie").floatValue = 1.6f;
            so.FindProperty("alturaCamaraAgachado").floatValue = 0.9f;
            so.ApplyModifiedProperties();

            return ctrl;
        }

        private static SistemaExtintor ConfigurarExtintorEnJugador(
            GameObject jugador,
            Transform mainCam,
            Material matRojo,
            Material matOscuro,
            Material matHumo)
        {
            if (mainCam != null)
            {
                Transform antiguoFp = mainCam.Find("Extintor_PrimeraPersona");
                if (antiguoFp != null)
                {
                    Undo.DestroyObjectImmediate(antiguoFp.gameObject);
                }
            }

            GameObject modeloFp = ConstruirGeometriaExtintor("Extintor_PrimeraPersona", matRojo, matOscuro, false);
            if (mainCam != null)
            {
                modeloFp.transform.SetParent(mainCam, false);
            }
            modeloFp.transform.localPosition = new Vector3(0.30f, -0.26f, 0.50f);
            modeloFp.transform.localRotation = Quaternion.Euler(4f, -8f, 0f);
            modeloFp.transform.localScale = Vector3.one * 0.62f;

            // Configurar ParticleSystem del agente extintor en la boquilla
            GameObject psGo = new GameObject("Particulas_AgenteExtintor");
            psGo.transform.SetParent(modeloFp.transform, false);
            psGo.transform.localPosition = new Vector3(0.10f, 0.48f, 0.24f);
            psGo.transform.localRotation = Quaternion.identity;

            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = 7.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new Color(0.90f, 0.95f, 1.0f, 0.65f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 45f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.03f;

            ParticleSystemRenderer psRend = psGo.GetComponent<ParticleSystemRenderer>();
            if (psRend != null)
            {
                psRend.sharedMaterial = matHumo;
            }

            modeloFp.SetActive(false);
            Undo.RegisterCreatedObjectUndo(modeloFp, "Crear Extintor Primera Persona");

            SistemaExtintor sistema = jugador.GetComponent<SistemaExtintor>();
            if (sistema == null)
            {
                sistema = Undo.AddComponent<SistemaExtintor>(jugador);
            }

            int layerJugador = LayerMask.NameToLayer("Jugador");
            int maskParedes = ~(1 << 2);
            if (layerJugador >= 0)
            {
                maskParedes &= ~(1 << layerJugador);
            }

            SerializedObject so = new SerializedObject(sistema);
            so.FindProperty("camara").objectReferenceValue = mainCam;
            so.FindProperty("accionDisparar").objectReferenceValue = BuscarInputAction("Attack");
            so.FindProperty("modeloPrimeraPersona").objectReferenceValue = modeloFp;
            so.FindProperty("particulasAgente").objectReferenceValue = ps;
            so.FindProperty("saludJugador").objectReferenceValue = jugador.GetComponent<SaludJugador>();
            so.FindProperty("capasParedes").intValue = maskParedes;
            so.ApplyModifiedProperties();

            return sistema;
        }

        private static void ConfigurarHumoAmbiente(
            HumoAmbiente humoAmbiente,
            ControladorPrimeraPersona controlador,
            SaludJugador saludJugador)
        {
            SerializedObject so = new SerializedObject(humoAmbiente);
            so.FindProperty("controlador").objectReferenceValue = controlador;
            so.FindProperty("saludJugador").objectReferenceValue = saludJugador;
            so.FindProperty("danoDePiePorSegundo").floatValue = 8f;
            so.FindProperty("danoAgachadoPorSegundo").floatValue = 3f;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(humoAmbiente);
        }

        private static List<Fuego> CrearFocosPotenciales(Transform emergenciaRoot, GameObject fuegoPrefab)
        {
            Transform antiguo = emergenciaRoot.Find("FocosPropagacion");
            if (antiguo != null)
            {
                Undo.DestroyObjectImmediate(antiguo.gameObject);
            }

            GameObject root = new GameObject("FocosPropagacion");
            root.transform.SetParent(emergenciaRoot, false);
            Undo.RegisterCreatedObjectUndo(root, "Crear FocosPropagacion");

            (string nombre, Vector3 pos)[] puntos =
            {
                ("Foco_P1_Aula102", new Vector3(16.8f, 0.0f, 16.5f)),
                ("Foco_P2_LabComputo", new Vector3(13.8f, 3.2f, 16.8f)),
                ("Foco_P2_PasilloEste", new Vector3(22.2f, 3.2f, 7.2f)),
                ("Foco_P3_Aula301", new Vector3(10.8f, 6.4f, 16.5f)),
                ("Foco_P3_PasilloCentro", new Vector3(12.0f, 6.4f, 10.6f)),
                ("Foco_P4_LabRedes", new Vector3(10.2f, 9.6f, 16.8f)),
                ("Foco_P4_Aula403", new Vector3(10.5f, 9.6f, 1.5f)),
                ("Foco_P3_Aula304", new Vector3(4.5f, 6.4f, 1.5f)),
                ("Foco_P2_Aula201", new Vector3(22.4f, 3.2f, 16.5f)),
                ("Foco_P4_PasilloOeste", new Vector3(4.5f, 9.6f, 7.2f))
            };

            List<Fuego> lista = new List<Fuego>(puntos.Length);
            for (int i = 0; i < puntos.Length; i++)
            {
                GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(fuegoPrefab, root.transform);
                go.name = puntos[i].nombre;
                go.transform.position = puntos[i].pos;
                go.transform.rotation = Quaternion.identity;
                Undo.RegisterCreatedObjectUndo(go, "Crear " + puntos[i].nombre);
                lista.Add(go.GetComponent<Fuego>());
            }

            return lista;
        }

        private static void CrearZonasHumoParaFuegos(
            Transform emergenciaRoot,
            HumoAmbiente humoAmbiente,
            Material matHumo,
            List<Fuego> fuegos)
        {
            Transform antiguo = emergenciaRoot.Find("ZonasHumo");
            if (antiguo != null)
            {
                Undo.DestroyObjectImmediate(antiguo.gameObject);
            }

            GameObject root = new GameObject("ZonasHumo");
            root.transform.SetParent(emergenciaRoot, false);
            Undo.RegisterCreatedObjectUndo(root, "Crear ZonasHumo");

            for (int i = 0; i < fuegos.Count; i++)
            {
                Fuego fuego = fuegos[i];
                if (fuego == null) continue;

                GameObject zonaGo = new GameObject("ZonaHumo_" + fuego.name);
                zonaGo.layer = 2; // Ignore Raycast para no interferir con Raycasts de interaccion o extintor
                zonaGo.transform.SetParent(root.transform, false);
                zonaGo.transform.position = fuego.transform.position;
                Undo.RegisterCreatedObjectUndo(zonaGo, "Crear ZonaHumo");

                BoxCollider bc = zonaGo.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(5.4f, 2.8f, 5.4f);
                bc.center = new Vector3(0f, 1.4f, 0f);

                // Particulas ligeras de humo por zona compatibles con URP y AMD Radeon Vega 8
                ParticleSystem ps = zonaGo.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = ps.main;
                main.duration = 4f;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = 3.0f;
                main.startSpeed = 0.25f;
                main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.5f);
                main.startColor = new Color(0.26f, 0.26f, 0.28f, 0.34f);
                main.maxParticles = 24;

                ParticleSystem.EmissionModule em = ps.emission;
                em.rateOverTime = 8f;

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(4.2f, 1.0f, 4.2f);
                shape.position = new Vector3(0f, 1.3f, 0f);

                ParticleSystemRenderer psRend = zonaGo.GetComponent<ParticleSystemRenderer>();
                if (psRend != null)
                {
                    psRend.sharedMaterial = matHumo;
                }

                ZonaHumo zona = zonaGo.AddComponent<ZonaHumo>();
                SerializedObject soZona = new SerializedObject(zona);
                soZona.FindProperty("humoAmbiente").objectReferenceValue = humoAmbiente;
                soZona.FindProperty("sistemaParticulas").objectReferenceValue = ps;
                soZona.ApplyModifiedProperties();

                SerializedObject soFuego = new SerializedObject(fuego);
                soFuego.FindProperty("zonaHumoAsociada").objectReferenceValue = zona;
                soFuego.ApplyModifiedProperties();
            }
        }

        private static void ConfigurarFuego(
            Fuego fuego,
            EstadoFuego tamanoAlEncender,
            bool puedeCrecer,
            float tiempoCrecimiento)
        {
            SerializedObject so = new SerializedObject(fuego);
            so.FindProperty("tamanoAlEncender").enumValueIndex = (int)tamanoAlEncender;
            so.FindProperty("resistenciaMaxima").floatValue = 100f;
            so.FindProperty("puedeCrecerAGrande").boolValue = puedeCrecer;
            so.FindProperty("tiempoParaCrecer").floatValue = tiempoCrecimiento;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(fuego);
        }

        private static void ConfigurarPropagadorFuego(
            Transform emergenciaRoot,
            GestorEmergencia gestor,
            SaludJugador saludJugador,
            Fuego[] focosIniciales,
            Fuego[] focosPotenciales)
        {
            Transform propTr = emergenciaRoot.Find("PropagadorFuego");
            GameObject propGo;
            if (propTr == null)
            {
                propGo = new GameObject("PropagadorFuego");
                propGo.transform.SetParent(emergenciaRoot, false);
                Undo.RegisterCreatedObjectUndo(propGo, "Crear PropagadorFuego");
            }
            else
            {
                propGo = propTr.gameObject;
            }

            PropagadorFuego prop = propGo.GetComponent<PropagadorFuego>();
            if (prop == null)
            {
                prop = Undo.AddComponent<PropagadorFuego>(propGo);
            }

            SerializedObject so = new SerializedObject(prop);
            so.FindProperty("gestorEmergencia").objectReferenceValue = gestor;
            so.FindProperty("saludJugador").objectReferenceValue = saludJugador;

            SerializedProperty pInit = so.FindProperty("focosIniciales");
            pInit.arraySize = focosIniciales.Length;
            for (int i = 0; i < focosIniciales.Length; i++)
                pInit.GetArrayElementAtIndex(i).objectReferenceValue = focosIniciales[i];

            SerializedProperty pPot = so.FindProperty("focosPotenciales");
            pPot.arraySize = focosPotenciales.Length;
            for (int i = 0; i < focosPotenciales.Length; i++)
                pPot.GetArrayElementAtIndex(i).objectReferenceValue = focosPotenciales[i];

            so.FindProperty("retrasoPrimeraPropagacion").floatValue = 14f;
            so.FindProperty("intervaloActivacionFoco").floatValue = 18f;
            so.FindProperty("intervaloIntensificarFoco").floatValue = 24f;
            so.FindProperty("maximoFocosActivosSimultaneos").intValue = 7;
            so.FindProperty("maximoFuegosGrandesSimultaneos").intValue = 3;
            so.ApplyModifiedProperties();
        }

        private static void ConfigurarHudEmergencia(
            GameObject hud,
            SistemaExtintor sistemaExtintor,
            ControladorPrimeraPersona controlador,
            HumoAmbiente humoAmbiente)
        {
            Transform antiguoPanel = hud.transform.Find("Panel_Estado_Emergencia");
            if (antiguoPanel != null) Undo.DestroyObjectImmediate(antiguoPanel.gameObject);

            Transform antiguoHumo = hud.transform.Find("Alerta_PeligroHumo");
            if (antiguoHumo != null) Undo.DestroyObjectImmediate(antiguoHumo.gameObject);

            Transform antiguoFuego = hud.transform.Find("Alerta_FuegoGrande");
            if (antiguoFuego != null) Undo.DestroyObjectImmediate(antiguoFuego.gameObject);

            // Panel inferior izquierdo para Extintor + Barra + Porcentaje + Postura
            GameObject panel = new GameObject("Panel_Estado_Emergencia", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(hud.transform, false);
            Undo.RegisterCreatedObjectUndo(panel, "Crear Panel_Estado_Emergencia");

            RectTransform rtPanel = panel.GetComponent<RectTransform>();
            rtPanel.anchorMin = new Vector2(0f, 0f);
            rtPanel.anchorMax = new Vector2(0f, 0f);
            rtPanel.pivot = new Vector2(0f, 0f);
            rtPanel.anchoredPosition = new Vector2(28f, 28f);
            rtPanel.sizeDelta = new Vector2(360f, 128f);

            Image bg = panel.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.09f, 0.65f);
            bg.raycastTarget = false;

            TMP_Text txtExtintor = CrearTextoHud("Texto_Extintor_Estado", panel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(-24f, 28f), "Extintor: Sin equipar", 21f, TextAlignmentOptions.Left, Color.white);

            Slider barra = CrearBarraExtintor(panel.transform);

            TMP_Text txtPorcentaje = CrearTextoHud("Texto_Extintor_Porcentaje", panel.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-14f, -46f), new Vector2(72f, 26f), "100%", 20f, TextAlignmentOptions.Right, new Color(0.85f, 0.95f, 1f));

            TMP_Text txtPostura = CrearTextoHud("Texto_Postura", panel.transform,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(-24f, 26f), "Postura: De pie [Ctrl]", 20f, TextAlignmentOptions.Left, new Color(0.85f, 0.85f, 0.85f));

            // Alertas centradas superiores
            TMP_Text txtHumo = CrearTextoHud("Alerta_PeligroHumo", hud.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -42f), new Vector2(780f, 44f),
                "¡PELIGRO POR HUMO! Agáchate [Ctrl] o sal de la zona", 26f, TextAlignmentOptions.Center, new Color(1f, 0.78f, 0.25f));
            txtHumo.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(txtHumo.gameObject, "Crear Alerta_PeligroHumo");

            TMP_Text txtFuegoGrande = CrearTextoHud("Alerta_FuegoGrande", hud.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -85f), new Vector2(760f, 42f),
                "Fuego demasiado grande para apagarlo con este extintor", 24f, TextAlignmentOptions.Center, new Color(1f, 0.35f, 0.28f));
            txtFuegoGrande.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(txtFuegoGrande.gameObject, "Crear Alerta_FuegoGrande");

            HudEmergencia hudComp = hud.GetComponent<HudEmergencia>();
            if (hudComp == null)
            {
                hudComp = Undo.AddComponent<HudEmergencia>(hud);
            }

            SerializedObject soHud = new SerializedObject(hudComp);
            soHud.FindProperty("sistemaExtintor").objectReferenceValue = sistemaExtintor;
            soHud.FindProperty("controlador").objectReferenceValue = controlador;
            soHud.FindProperty("humoAmbiente").objectReferenceValue = humoAmbiente;
            soHud.FindProperty("textoExtintorEstado").objectReferenceValue = txtExtintor;
            soHud.FindProperty("barraExtintor").objectReferenceValue = barra;
            soHud.FindProperty("textoExtintorPorcentaje").objectReferenceValue = txtPorcentaje;
            soHud.FindProperty("textoPostura").objectReferenceValue = txtPostura;
            soHud.FindProperty("textoPeligroHumo").objectReferenceValue = txtHumo;
            soHud.FindProperty("textoFuegoGrande").objectReferenceValue = txtFuegoGrande;
            soHud.ApplyModifiedProperties();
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

        private static Slider CrearBarraExtintor(Transform panelParent)
        {
            GameObject sliderGo = new GameObject("Barra_Extintor", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(panelParent, false);

            RectTransform rt = sliderGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(14f, -48f);
            rt.sizeDelta = new Vector2(-96f, 22f);

            GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(sliderGo.transform, false);
            RectTransform rtBg = bgGo.GetComponent<RectTransform>();
            rtBg.anchorMin = Vector2.zero;
            rtBg.anchorMax = Vector2.one;
            rtBg.sizeDelta = Vector2.zero;
            Image imgBg = bgGo.GetComponent<Image>();
            imgBg.color = new Color(0.2f, 0.22f, 0.25f, 0.9f);
            imgBg.raycastTarget = false;

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform rtArea = fillArea.GetComponent<RectTransform>();
            rtArea.anchorMin = Vector2.zero;
            rtArea.anchorMax = Vector2.one;
            rtArea.sizeDelta = Vector2.zero;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform rtFill = fillGo.GetComponent<RectTransform>();
            rtFill.anchorMin = Vector2.zero;
            rtFill.anchorMax = Vector2.one;
            rtFill.sizeDelta = Vector2.zero;
            Image imgFill = fillGo.GetComponent<Image>();
            imgFill.color = new Color(0.25f, 0.78f, 0.95f, 1f);
            imgFill.raycastTarget = false;

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.interactable = false;
            slider.fillRect = rtFill;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static InputActionReference BuscarInputAction(string nombreAccion)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is InputActionReference actionRef &&
                    actionRef.action != null &&
                    actionRef.action.name == nombreAccion)
                {
                    return actionRef;
                }
            }
            return null;
        }
    }
}
