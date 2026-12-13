// DEFENSA: Construye la estructura base del edificio por pisos, aulas, pasillos, escaleras y salidas.
// Las variables de medidas mantienen proporciones consistentes y los metodos crean cada bloque por separado.
// Los colliders generados delimitan el movimiento y sirven como base para hornear el NavMesh.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Generador modular e idempotente del edificio FICCT de 4 pisos en Escenario.unity.
    /// Reutiliza los prefabs y materiales existentes, construye escaleras compatibles con
    /// CharacterController y NavMesh, configura dos salidas independientes hacia el patio
    /// exterior con PuntoEncuentro, preserva todos los sistemas de emergencia/jugador y
    /// actualiza LimiteEscenario.
    /// </summary>
    public static class GeneradorEdificioFICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";

        private const string PrefabPisoPath = "Assets/Prefabs/Piso_6x6.prefab";
        private const string PrefabParedPath = "Assets/Prefabs/Pared_6m.prefab";
        private const string PrefabParedPuertaPath = "Assets/Prefabs/Pared_Puerta_6m.prefab";
        private const string PrefabMarcadorSalidaPath = "Assets/Prefabs/Marcador_Salida.prefab";
        private const string PrefabMarcadorAlarmaPath = "Assets/Prefabs/Marcador_Alarma.prefab";

        private const string MatPisoPath = "Assets/Materiales/Mat_Piso.mat";
        private const string MatParedPath = "Assets/Materiales/Mat_Pared.mat";
        private const string MatSalidaPath = "Assets/Materiales/Mat_Salida.mat";
        private const string MatAlarmaPath = "Assets/Materiales/Mat_Alarma.mat";
        private const string MatPersonaPath = "Assets/Materiales/Mat_Persona.mat";

        private const float AlturaPiso = 3.2f;
        private const int CantidadPisos = 4;

        private static readonly float[] CentrosX = { 3f, 9f, 15f, 21f };
        private static readonly float[] CentrosZ = { 3f, 9f, 15f };

        private struct AssetsProyecto
        {
            public GameObject PisoPrefab;
            public GameObject ParedPrefab;
            public GameObject ParedPuertaPrefab;
            public GameObject MarcadorSalidaPrefab;
            public GameObject MarcadorAlarmaPrefab;

            public Material MatPiso;
            public Material MatPared;
            public Material MatSalida;
            public Material MatAlarma;
            public Material MatPersona;

            public int LayerEscenario;
        }

        [MenuItem("FICCT/Fases Individuales/Generar Edificio 4 Pisos")]
        // Metodo GenerarEdificio: agrupa las instrucciones necesarias para realizar esta tarea.
        public static void GenerarEdificio()
        {
            GenerarEdificioInterno(true);
        }

        // Metodo GenerarEdificioInterno: ejecuta esta parte del sistema usando los parametros recibidos (bool ejecutarValidacion).
        public static bool GenerarEdificioInterno(bool ejecutarValidacion)
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT] Sal del Modo Play antes de regenerar el edificio.");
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

            // Comprueba la condicion (!CargarAssets(out AssetsProyecto assets)) antes de ejecutar este bloque y evita estados no validos.
            if (!CargarAssets(out AssetsProyecto assets))
                return false;

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Generar Edificio FICCT 4 Pisos");

            GameObject raizEdificio = ObtenerORestaurarRaizEdificio(escena);
            ReubicarMarcadoresExistentes(raizEdificio, assets);

            // Conservar PuntoEncuentro existente para no romper referencias serializadas en NPCs/Misiones/Bloqueo
            Transform puntoExistente = raizEdificio.transform.Find("Patio_Exterior/PuntoEncuentro");
            // Comprueba la condicion (puntoExistente != null) antes de ejecutar este bloque y evita estados no validos.
            if (puntoExistente != null)
            {
                Undo.SetTransformParent(puntoExistente, raizEdificio.transform, "Conservar PuntoEncuentro");
            }

            LimpiarHijosExcepto(raizEdificio, new HashSet<string> { "Marcador_Alarma_Base", "PuntoEncuentro" });

            // Construir los 4 pisos transitables y techo
            GameObject pisosParent = CrearContenedor("Pisos", raizEdificio.transform, assets.LayerEscenario);
            for (int piso = 1; piso <= CantidadPisos; piso++)
            {
                ConstruirPiso(piso, pisosParent.transform, assets);
            }
            ConstruirTecho(pisosParent.transform, assets);

            // Escaleras continuas conectando los 4 pisos
            GameObject escalerasParent = CrearContenedor("Escaleras", raizEdificio.transform, assets.LayerEscenario);
            ConstruirEscaleraPrincipal(escalerasParent.transform, assets);
            ConstruirEscaleraEmergencia(escalerasParent.transform, assets);

            // Salidas independientes y marcadores
            GameObject salidasParent = CrearContenedor("Salidas", raizEdificio.transform, assets.LayerEscenario);
            CrearMarcadoresYSenalesSalidas(salidasParent.transform, assets);

            // Patio exterior + punto de encuentro + cierre perimetral
            ConstruirPatioExterior(raizEdificio.transform, assets);

            // Iluminacion interior ligera (sin sombras locales) para que los 4 pisos sean legibles
            ConstruirIluminacionEdificio(raizEdificio.transform);

            // Validar/reubicar jugador y actualizar LimiteEscenario
            ActualizarJugadorYLimites(escena);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("[FICCT] Edificio de 4 pisos generado y guardado correctamente en " + EscenaPrincipalPath);
            // Comprueba la condicion (ejecutarValidacion) antes de ejecutar este bloque y evita estados no validos.
            if (ejecutarValidacion)
            {
                ValidarEdificio();
            }
            return true;
        }

        [MenuItem("FICCT/Fases Individuales/Validar Edificio 4 Pisos")]
        // Metodo ValidarEdificio: agrupa las instrucciones necesarias para realizar esta tarea.
        public static void ValidarEdificio()
        {
            List<string> errores = new List<string>();
            List<string> info = new List<string>();
            ValidarInterno(info, errores);

            // Recorre uno por uno los elementos de la coleccion (string line in info).
            foreach (string line in info)
                Debug.Log("[FICCT-Validacion] " + line);

            // Comprueba la condicion (errores.Count == 0) antes de ejecutar este bloque y evita estados no validos.
            if (errores.Count == 0)
            {
                Debug.Log("[FICCT-Validacion] EXITO: Todos los controles del edificio de 4 pisos pasaron en " + SceneManager.GetActiveScene().name + ".");
            }
            else
            {
                // Recorre uno por uno los elementos de la coleccion (string err in errores).
                foreach (string err in errores)
                    Debug.LogError("[FICCT-Validacion] ERROR: " + err);
            }
        }

        // Metodo ValidarInterno: ejecuta esta parte del sistema usando los parametros recibidos (List<string> info, List<string> errores).
        public static void ValidarInterno(List<string> info, List<string> errores)
        {
            Scene escena = SceneManager.GetActiveScene();

            GameObject edificio = GameObject.Find("Edificio");
            if (edificio == null)
            {
                errores.Add("No existe el GameObject raiz 'Edificio'.");
            }
            else
            {
                // Repite este bloque controlando el indice del ciclo (int p = 1; p <= CantidadPisos; p++).
                for (int p = 1; p <= CantidadPisos; p++)
                {
                    Transform tPiso = edificio.transform.Find("Pisos/Piso_" + p);
                    // Comprueba la condicion (tPiso == null) antes de ejecutar este bloque y evita estados no validos.
                    if (tPiso == null)
                        errores.Add("Falta Piso_" + p);
                }

                // Comprueba la condicion (edificio.transform.Find("Pisos/Techo") == null) antes de ejecutar este bloque y evita estados no validos.
                if (edificio.transform.Find("Pisos/Techo") == null)
                    errores.Add("Falta Techo.");

                Transform tEscPrincipal = edificio.transform.Find("Escaleras/Escalera_Principal");
                Transform tEscEmergencia = edificio.transform.Find("Escaleras/Escalera_Emergencia");
                // Comprueba la condicion (tEscPrincipal == null) errores.Add("Falta Escalera_Principal.") antes de ejecutar este bloque y evita estados no validos.
                if (tEscPrincipal == null) errores.Add("Falta Escalera_Principal.");
                // Comprueba la condicion (tEscEmergencia == null) errores.Add("Falta Escalera_Emergencia.") antes de ejecutar este bloque y evita estados no validos.
                if (tEscEmergencia == null) errores.Add("Falta Escalera_Emergencia.");

                // Verificar rampas navegables
                if (tEscPrincipal != null && tEscEmergencia != null)
                {
                    int rampas = 0;
                    // Recorre uno por uno los elementos de la coleccion (BoxCollider bc in edificio.transform.Find("Escaleras").GetComponentsInChildren<BoxCollider>()).
                    foreach (BoxCollider bc in edificio.transform.Find("Escaleras").GetComponentsInChildren<BoxCollider>())
                    {
                        // Comprueba la condicion (bc.gameObject.name.StartsWith("Rampa_Tramo")) antes de ejecutar este bloque y evita estados no validos.
                        if (bc.gameObject.name.StartsWith("Rampa_Tramo"))
                            rampas++;
                    }
                    info.Add("Rampas continuas en escaleras detectadas: " + rampas + " (esperado: 12 para 2 escaleras x 3 niveles x 2 tramos).");
                    // Comprueba la condicion (rampas < 12) antes de ejecutar este bloque y evita estados no validos.
                    if (rampas < 12)
                        errores.Add("Faltan tramos de rampa en escaleras (" + rampas + "/12).");
                }

                Transform tSalPrincipal = edificio.transform.Find("Salidas/Salida_Principal_Marcador") ?? edificio.transform.Find("Senales/Senal_P1_SalidaPrincipal");
                Transform tSalEmergencia = edificio.transform.Find("Salidas/Salida_Emergencia_Marcador") ?? edificio.transform.Find("Senales/Senal_P1_SalidaEmergencia");
                // Comprueba la condicion (tSalPrincipal == null) errores.Add("Falta marcador de Salida Principal.") antes de ejecutar este bloque y evita estados no validos.
                if (tSalPrincipal == null) errores.Add("Falta marcador de Salida Principal.");
                // Comprueba la condicion (tSalEmergencia == null) errores.Add("Falta marcador de Salida de Emergencia.") antes de ejecutar este bloque y evita estados no validos.
                if (tSalEmergencia == null) errores.Add("Falta marcador de Salida de Emergencia.");

                Transform tPatio = edificio.transform.Find("Patio_Exterior");
                Transform tPunto = edificio.transform.Find("Patio_Exterior/PuntoEncuentro");
                // Comprueba la condicion (tPatio == null) errores.Add("Falta Patio_Exterior.") antes de ejecutar este bloque y evita estados no validos.
                if (tPatio == null) errores.Add("Falta Patio_Exterior.");
                // Comprueba la condicion (tPunto == null) errores.Add("Falta PuntoEncuentro en Patio_Exterior.") antes de ejecutar este bloque y evita estados no validos.
                if (tPunto == null) errores.Add("Falta PuntoEncuentro en Patio_Exterior.");

                Collider[] collidersEdificio = edificio.GetComponentsInChildren<Collider>(true);
                info.Add("Colliders totales en Edificio: " + collidersEdificio.Length);
            }

            // Verificar Jugador, LimiteEscenario y Emergencia
            GameObject jugador = GameObject.Find("Jugador");
            if (jugador == null)
            {
                errores.Add("No se encontro 'Jugador'.");
            }
            else
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                if (jugador.GetComponent<CharacterController>() == null)
                    errores.Add("Jugador no tiene CharacterController.");
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                if (jugador.GetComponent<ControladorPrimeraPersona>() == null)
                    errores.Add("Jugador no tiene ControladorPrimeraPersona.");
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                if (jugador.GetComponent<SaludJugador>() == null)
                    errores.Add("Jugador no tiene SaludJugador.");

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                LimiteEscenario limite = jugador.GetComponent<LimiteEscenario>();
                // Comprueba la condicion (limite == null) antes de ejecutar este bloque y evita estados no validos.
                if (limite == null)
                {
                    errores.Add("Jugador no tiene LimiteEscenario.");
                }
                else
                {
                    SerializedObject so = new SerializedObject(limite);
                    Bounds b = so.FindProperty("limites").boundsValue;
                    info.Add("LimiteEscenario Bounds: center=" + b.center + ", size=" + b.size);
                    // Comprueba la condicion (!b.Contains(jugador.transform.position)) antes de ejecutar este bloque y evita estados no validos.
                    if (!b.Contains(jugador.transform.position))
                        errores.Add("La posicion inicial de Jugador esta fuera de LimiteEscenario.");

                    // Comprueba la condicion (edificio != null) antes de ejecutar este bloque y evita estados no validos.
                    if (edificio != null)
                    {
                        Transform tPuntoCheck = edificio.transform.Find("Patio_Exterior/PuntoEncuentro");
                        // Comprueba la condicion (tPuntoCheck != null && !b.Contains(tPuntoCheck.position)) antes de ejecutar este bloque y evita estados no validos.
                        if (tPuntoCheck != null && !b.Contains(tPuntoCheck.position))
                            errores.Add("PuntoEncuentro esta fuera de LimiteEscenario.");
                    }
                }
            }

            int missingScripts = 0;
            // Recorre uno por uno los elementos de la coleccion (GameObject go in escena.GetRootGameObjects()).
            foreach (GameObject go in escena.GetRootGameObjects())
            {
                // Recorre uno por uno los elementos de la coleccion (Transform t in go.GetComponentsInChildren<Transform>(true)).
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            // Comprueba la condicion (missingScripts > 0) antes de ejecutar este bloque y evita estados no validos.
            if (missingScripts > 0)
                errores.Add("Se detectaron " + missingScripts + " componentes con script faltante en la escena.");

            GameObject emergencia = GameObject.Find("Emergencia");
            // Comprueba la condicion (emergencia == null) antes de ejecutar este bloque y evita estados no validos.
            if (emergencia == null)
            {
                errores.Add("No se encontro el sistema 'Emergencia'.");
            }
            else
            {
                // Comprueba la condicion (emergencia.transform.Find("GestorEmergencia") == null) errores.Add("Falta GestorEmergencia.") antes de ejecutar este bloque y evita estados no validos.
                if (emergencia.transform.Find("GestorEmergencia") == null) errores.Add("Falta GestorEmergencia.");
                // Comprueba la condicion (emergencia.transform.Find("Fuego_1") == null) errores.Add("Falta Fuego_1.") antes de ejecutar este bloque y evita estados no validos.
                if (emergencia.transform.Find("Fuego_1") == null) errores.Add("Falta Fuego_1.");
                // Comprueba la condicion (emergencia.transform.Find("Fuego_2") == null) errores.Add("Falta Fuego_2.") antes de ejecutar este bloque y evita estados no validos.
                if (emergencia.transform.Find("Fuego_2") == null) errores.Add("Falta Fuego_2.");
                // Comprueba la condicion (emergencia.transform.Find("LucesAlarma") == null) errores.Add("Falta LucesAlarma.") antes de ejecutar este bloque y evita estados no validos.
                if (emergencia.transform.Find("LucesAlarma") == null) errores.Add("Falta LucesAlarma.");
                // Comprueba la condicion (emergencia.transform.Find("HumoAmbiente") == null) errores.Add("Falta HumoAmbiente.") antes de ejecutar este bloque y evita estados no validos.
                if (emergencia.transform.Find("HumoAmbiente") == null) errores.Add("Falta HumoAmbiente.");
            }

            // Comprueba la condicion (GameObject.Find("HUD") == null) antes de ejecutar este bloque y evita estados no validos.
            if (GameObject.Find("HUD") == null)
                errores.Add("Falta Canvas 'HUD'.");
        }

        // Metodo CargarAssets: ejecuta esta parte del sistema usando los parametros recibidos (out AssetsProyecto assets).
        private static bool CargarAssets(out AssetsProyecto assets)
        {
            assets = new AssetsProyecto
            {
                PisoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPisoPath),
                ParedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabParedPath),
                ParedPuertaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabParedPuertaPath),
                MarcadorSalidaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMarcadorSalidaPath),
                MarcadorAlarmaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMarcadorAlarmaPath),
                MatPiso = AssetDatabase.LoadAssetAtPath<Material>(MatPisoPath),
                MatPared = AssetDatabase.LoadAssetAtPath<Material>(MatParedPath),
                MatSalida = AssetDatabase.LoadAssetAtPath<Material>(MatSalidaPath),
                MatAlarma = AssetDatabase.LoadAssetAtPath<Material>(MatAlarmaPath),
                MatPersona = AssetDatabase.LoadAssetAtPath<Material>(MatPersonaPath),
                LayerEscenario = LayerMask.NameToLayer("Escenario")
            };

            // Comprueba la condicion (assets.LayerEscenario < 0) antes de ejecutar este bloque y evita estados no validos.
            if (assets.LayerEscenario < 0)
                assets.LayerEscenario = 0;

            if (assets.PisoPrefab == null || assets.ParedPrefab == null || assets.ParedPuertaPrefab == null ||
                assets.MarcadorSalidaPrefab == null || assets.MarcadorAlarmaPrefab == null ||
                assets.MatPiso == null || assets.MatPared == null || assets.MatSalida == null)
            {
                Debug.LogError("[FICCT] No se pudieron cargar todos los prefabs o materiales base en Assets/Prefabs y Assets/Materiales.");
                return false;
            }

            return true;
        }

        // Metodo ObtenerORestaurarRaizEdificio: ejecuta esta parte del sistema usando los parametros recibidos (Scene escena).
        private static GameObject ObtenerORestaurarRaizEdificio(Scene escena)
        {
            GameObject edificio = GameObject.Find("Edificio");
            if (edificio == null)
            {
                // Crea un objeto de Unity que formara parte de la escena o de la interfaz.
                edificio = new GameObject("Edificio");
                SceneManager.MoveGameObjectToScene(edificio, escena);
                Undo.RegisterCreatedObjectUndo(edificio, "Crear Edificio");
            }
            edificio.transform.position = Vector3.zero;
            edificio.transform.rotation = Quaternion.identity;
            edificio.transform.localScale = Vector3.one;
            return edificio;
        }

        // Metodo ReubicarMarcadoresExistentes: ejecuta esta parte del sistema usando los parametros recibidos (GameObject raizEdificio, AssetsProyecto assets).
        private static void ReubicarMarcadoresExistentes(GameObject raizEdificio, AssetsProyecto assets)
        {
            Transform alarmaExistente = null;
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < raizEdificio.transform.childCount; i++).
            for (int i = 0; i < raizEdificio.transform.childCount; i++)
            {
                Transform child = raizEdificio.transform.GetChild(i);
                // Comprueba la condicion (child.name == "Marcador_Alarma" || child.name == "Marcador_Alarma_Base") antes de ejecutar este bloque y evita estados no validos.
                if (child.name == "Marcador_Alarma" || child.name == "Marcador_Alarma_Base")
                {
                    alarmaExistente = child;
                    break;
                }
            }

            // Comprueba la condicion (alarmaExistente == null) antes de ejecutar este bloque y evita estados no validos.
            if (alarmaExistente == null)
            {
                alarmaExistente = InstanciarPrefab(assets.MarcadorAlarmaPrefab, "Marcador_Alarma_Base",
                    // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (4.3f, 1.4f, 5.875f).
                    raizEdificio.transform, new Vector3(4.3f, 1.4f, 5.875f), Vector3.zero).transform;
            }
            else
            {
                alarmaExistente.name = "Marcador_Alarma_Base";
                // Desplazado junto a la nueva puerta norte (z=6) de Sala_Inicial para no quedar en el vano
                alarmaExistente.position = new Vector3(4.3f, 1.4f, 5.875f);
                alarmaExistente.rotation = Quaternion.identity;
            }
        }

        // Metodo LimpiarHijosExcepto: ejecuta esta parte del sistema usando los parametros recibidos (GameObject parent, HashSet<string> conservar).
        private static void LimpiarHijosExcepto(GameObject parent, HashSet<string> conservar)
        {
            // Repite este bloque controlando el indice del ciclo (int i = parent.transform.childCount - 1; i >= 0; i--).
            for (int i = parent.transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.transform.GetChild(i).gameObject;
                // Comprueba la condicion (!conservar.Contains(child.name)) antes de ejecutar este bloque y evita estados no validos.
                if (!conservar.Contains(child.name))
                {
                    Undo.DestroyObjectImmediate(child);
                }
            }
        }

        // Metodo ConstruirPiso: ejecuta esta parte del sistema usando los parametros recibidos (int piso, Transform pisosParent, AssetsProyecto assets).
        private static void ConstruirPiso(int piso, Transform pisosParent, AssetsProyecto assets)
        {
            float floorY = (piso - 1) * AlturaPiso;
            GameObject pisoObj = CrearContenedor("Piso_" + piso, pisosParent, assets.LayerEscenario);

            // 1. Losas de piso (con aperturas exactas para cajas de escaleras en pisos 2..4)
            GameObject losasParent = CrearContenedor("Losas", pisoObj.transform, assets.LayerEscenario);
            for (int col = 0; col < CentrosX.Length; col++)
            {
                for (int row = 0; row < CentrosZ.Length; row++)
                {
                    float cx = CentrosX[col];
                    float cz = CentrosZ[row];

                    bool esCajaPrincipal = (col == 0 && row == 2); // (3, 15)
                    bool esCajaEmergencia = (col == 2 && row == 0); // (15, 3)

                    // Comprueba la condicion (piso >= 2 && esCajaPrincipal) antes de ejecutar este bloque y evita estados no validos.
                    if (piso >= 2 && esCajaPrincipal)
                    {
                        // Descanso sur [12.0, 13.7] abierto hacia el pasillo y hacia la subida siguiente
                        CrearBloque("Losa_Descanso_EscPrincipal_P" + piso, losasParent.transform,
                            // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (3f, floorY - 0.1f, 12.85f).
                            new Vector3(3f, floorY - 0.1f, 12.85f), new Vector3(6.0f, 0.2f, 1.7f),
                            assets.MatPiso, assets.LayerEscenario, true);
                        continue;
                    }

                    // Comprueba la condicion (piso >= 2 && esCajaEmergencia) antes de ejecutar este bloque y evita estados no validos.
                    if (piso >= 2 && esCajaEmergencia)
                    {
                        // Descanso norte [4.3, 6.0] abierto hacia el pasillo
                        CrearBloque("Losa_Descanso_EscEmergencia_P" + piso, losasParent.transform,
                            // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (15f, floorY - 0.1f, 5.15f).
                            new Vector3(15f, floorY - 0.1f, 5.15f), new Vector3(6.0f, 0.2f, 1.7f),
                            assets.MatPiso, assets.LayerEscenario, true);
                        continue;
                    }

                    InstanciarPrefab(assets.PisoPrefab, $"Piso_6x6_C{col}_R{row}",
                        // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (cx, floorY - 0.1f, cz).
                        losasParent.transform, new Vector3(cx, floorY - 0.1f, cz), Vector3.zero);
                }
            }

            // 2. Paredes exteriores e interiores (sin duplicar muros compartidos)
            GameObject paredesParent = CrearContenedor("Paredes", pisoObj.transform, assets.LayerEscenario);
            float wallY = floorY + 1.5f;

            // Perimetro Oeste (x=0) y Este (x=24)
            for (int row = 0; row < CentrosZ.Length; row++)
            {
                float cz = CentrosZ[row];
                InstanciarPrefab(assets.ParedPrefab, $"Pared_Oeste_R{row}",
                    // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (0f, wallY, cz).
                    paredesParent.transform, new Vector3(0f, wallY, cz), new Vector3(0f, 90f, 0f));

                // Comprueba la condicion (piso == 1 && row == 1) antes de ejecutar este bloque y evita estados no validos.
                if (piso == 1 && row == 1)
                {
                    InstanciarPrefab(assets.ParedPuertaPrefab, "Salida_Principal_Puerta",
                        paredesParent.transform, new Vector3(24f, wallY, cz), new Vector3(0f, 90f, 0f));
                }
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (piso == 1 && row == 0).
                else if (piso == 1 && row == 0)
                {
                    InstanciarPrefab(assets.ParedPuertaPrefab, "Salida_Emergencia_Puerta",
                        paredesParent.transform, new Vector3(24f, wallY, cz), new Vector3(0f, 90f, 0f));
                }
                else
                {
                    InstanciarPrefab(assets.ParedPrefab, $"Pared_Este_R{row}",
                        paredesParent.transform, new Vector3(24f, wallY, cz), new Vector3(0f, 90f, 0f));
                }
            }

            // Perimetro Sur (z=0) y Norte (z=18)
            for (int col = 0; col < CentrosX.Length; col++)
            {
                float cx = CentrosX[col];
                InstanciarPrefab(assets.ParedPrefab, $"Pared_Sur_C{col}",
                    // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (cx, wallY, 0f).
                    paredesParent.transform, new Vector3(cx, wallY, 0f), Vector3.zero);
                InstanciarPrefab(assets.ParedPrefab, $"Pared_Norte_C{col}",
                    // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (cx, wallY, 18f).
                    paredesParent.transform, new Vector3(cx, wallY, 18f), Vector3.zero);
            }

            // Divisiones del pasillo Sur (z=6): puertas en cols 0, 1, 3; abierto en col 2 (Escalera Emergencia)
            for (int col = 0; col < CentrosX.Length; col++)
            {
                // Comprueba la condicion (col == 2) antes de ejecutar este bloque y evita estados no validos.
                if (col == 2) continue;
                float cx = CentrosX[col];
                InstanciarPrefab(assets.ParedPuertaPrefab, $"Pared_PasilloSur_C{col}",
                    // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (cx, wallY, 6f).
                    paredesParent.transform, new Vector3(cx, wallY, 6f), Vector3.zero);
            }

            // Divisiones del pasillo Norte (z=12): puertas en cols 1, 2, 3; abierto en col 0 (Escalera Principal)
            for (int col = 0; col < CentrosX.Length; col++)
            {
                // Comprueba la condicion (col == 0) antes de ejecutar este bloque y evita estados no validos.
                if (col == 0) continue;
                float cx = CentrosX[col];
                InstanciarPrefab(assets.ParedPuertaPrefab, $"Pared_PasilloNorte_C{col}",
                    paredesParent.transform, new Vector3(cx, wallY, 12f), Vector3.zero);
            }

            // Tabiques internos Fila Sur (cz=3)
            // x=6: puerta en P1 (mantiene conexion Sala_Inicial <-> Aula_104), pared solida en P2..P4
            if (piso == 1)
            {
                InstanciarPrefab(assets.ParedPuertaPrefab, "Pared_Div_S_X6",
                    paredesParent.transform, new Vector3(6f, wallY, 3f), new Vector3(0f, 90f, 0f));
            }
            else
            {
                InstanciarPrefab(assets.ParedPrefab, "Pared_Div_S_X6",
                    paredesParent.transform, new Vector3(6f, wallY, 3f), new Vector3(0f, 90f, 0f));
            }

            // x=12: separa aulas de Escalera_Emergencia
            InstanciarPrefab(assets.ParedPrefab, "Pared_Div_S_X12",
                paredesParent.transform, new Vector3(12f, wallY, 3f), new Vector3(0f, 90f, 0f));

            // x=18: en P1 conecta directamente el descanso de Escalera_Emergencia con Vestibulo_Emergencia
            if (piso == 1)
            {
                ConstruirParedConPuertaEnDescansoEmergencia(paredesParent.transform, floorY, assets);
            }
            else
            {
                InstanciarPrefab(assets.ParedPrefab, "Pared_Div_S_X18",
                    paredesParent.transform, new Vector3(18f, wallY, 3f), new Vector3(0f, 90f, 0f));
            }

            // Tabiques internos Fila Norte (cz=15)
            // x=6: separa Escalera_Principal de aulas/laboratorios norte
            InstanciarPrefab(assets.ParedPrefab, "Pared_Div_N_X6",
                paredesParent.transform, new Vector3(6f, wallY, 15f), new Vector3(0f, 90f, 0f));

            // x=12: abierto en P2 (Laboratorio_Computo 12x6m) y P4 (Laboratorio_Redes 12x6m)
            if (piso != 2 && piso != 4)
            {
                InstanciarPrefab(assets.ParedPrefab, "Pared_Div_N_X12",
                    paredesParent.transform, new Vector3(12f, wallY, 15f), new Vector3(0f, 90f, 0f));
            }

            // x=18: separa col 2 de col 3
            InstanciarPrefab(assets.ParedPrefab, "Pared_Div_N_X18",
                paredesParent.transform, new Vector3(18f, wallY, 15f), new Vector3(0f, 90f, 0f));

            // 3. Organizacion logica y mobiliario sencillo de Aulas, Laboratorios y Pasillo
            GameObject espaciosParent = CrearContenedor("Espacios", pisoObj.transform, assets.LayerEscenario);
            CrearMarcadorEspacio("Pasillo_P" + piso, espaciosParent.transform, new Vector3(12f, floorY, 9f), assets.LayerEscenario);

            if (piso == 1)
            {
                GameObject salaIni = CrearMarcadorEspacio("Sala_Inicial", espaciosParent.transform, new Vector3(3f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(salaIni.transform, floorY, 3f, 3f, esSalaConFuegoInicial: true, assets);

                GameObject aula104 = CrearMarcadorEspacio("Aula_104", espaciosParent.transform, new Vector3(9f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(aula104.transform, floorY, 9f, 3f, esSalaConFuegoInicial: true, assets);

                GameObject vestibulo = CrearMarcadorEspacio("Vestibulo_Emergencia", espaciosParent.transform, new Vector3(21f, floorY, 3f), assets.LayerEscenario);
                CrearMarcadorEspacio("Zona_Acceso_SalidaEmergencia", vestibulo.transform, new Vector3(22.5f, floorY, 3f), assets.LayerEscenario);

                GameObject a101 = CrearMarcadorEspacio("Aula_101", espaciosParent.transform, new Vector3(9f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a101.transform, floorY, 9f, 15f, false, assets);

                GameObject a102 = CrearMarcadorEspacio("Aula_102", espaciosParent.transform, new Vector3(15f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a102.transform, floorY, 15f, 15f, false, assets);

                GameObject a103 = CrearMarcadorEspacio("Aula_103", espaciosParent.transform, new Vector3(21f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a103.transform, floorY, 21f, 15f, false, assets);
            }
            // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (piso == 2).
            else if (piso == 2)
            {
                GameObject labComputo = CrearMarcadorEspacio("Laboratorio_Computo", espaciosParent.transform, new Vector3(12f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioLaboratorio(labComputo.transform, floorY, 12f, 15f, esRedes: false, assets);

                GameObject a201 = CrearMarcadorEspacio("Aula_201", espaciosParent.transform, new Vector3(21f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a201.transform, floorY, 21f, 15f, false, assets);

                GameObject a202 = CrearMarcadorEspacio("Aula_202", espaciosParent.transform, new Vector3(3f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a202.transform, floorY, 3f, 3f, false, assets);

                GameObject a203 = CrearMarcadorEspacio("Aula_203", espaciosParent.transform, new Vector3(9f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a203.transform, floorY, 9f, 3f, false, assets);

                GameObject a204 = CrearMarcadorEspacio("Aula_204", espaciosParent.transform, new Vector3(21f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a204.transform, floorY, 21f, 3f, false, assets);
            }
            // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (piso == 3).
            else if (piso == 3)
            {
                GameObject a301 = CrearMarcadorEspacio("Aula_301", espaciosParent.transform, new Vector3(9f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a301.transform, floorY, 9f, 15f, false, assets);

                GameObject a302 = CrearMarcadorEspacio("Aula_302", espaciosParent.transform, new Vector3(15f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a302.transform, floorY, 15f, 15f, false, assets);

                GameObject a303 = CrearMarcadorEspacio("Aula_303", espaciosParent.transform, new Vector3(21f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a303.transform, floorY, 21f, 15f, false, assets);

                GameObject a304 = CrearMarcadorEspacio("Aula_304", espaciosParent.transform, new Vector3(3f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a304.transform, floorY, 3f, 3f, false, assets);

                GameObject a305 = CrearMarcadorEspacio("Aula_305", espaciosParent.transform, new Vector3(9f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a305.transform, floorY, 9f, 3f, false, assets);

                GameObject a306 = CrearMarcadorEspacio("Aula_306", espaciosParent.transform, new Vector3(21f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a306.transform, floorY, 21f, 3f, false, assets);
            }
            // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (piso == 4).
            else if (piso == 4)
            {
                GameObject labRedes = CrearMarcadorEspacio("Laboratorio_Redes", espaciosParent.transform, new Vector3(12f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioLaboratorio(labRedes.transform, floorY, 12f, 15f, esRedes: true, assets);

                GameObject a401 = CrearMarcadorEspacio("Aula_401", espaciosParent.transform, new Vector3(21f, floorY, 15f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a401.transform, floorY, 21f, 15f, false, assets);

                GameObject a402 = CrearMarcadorEspacio("Aula_402", espaciosParent.transform, new Vector3(3f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a402.transform, floorY, 3f, 3f, false, assets);

                GameObject a403 = CrearMarcadorEspacio("Aula_403", espaciosParent.transform, new Vector3(9f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a403.transform, floorY, 9f, 3f, false, assets);

                GameObject a404 = CrearMarcadorEspacio("Aula_404", espaciosParent.transform, new Vector3(21f, floorY, 3f), assets.LayerEscenario);
                ConstruirMobiliarioAula(a404.transform, floorY, 21f, 3f, false, assets);
            }
        }

        private static void ConstruirParedConPuertaEnDescansoEmergencia(Transform parent, float floorY, AssetsProyecto assets)
        {
            // Puerta de 1.2m de ancho (Z in [4.45, 5.65], altura 2.1m) en x=18 sobre Piso 1
            GameObject puertaCustom = CrearContenedor("Pared_Puerta_EscEmergencia_Vestibulo", parent, assets.LayerEscenario);

            // Tramo Sur [0.0, 4.45]
            CrearBloque("Muro_Sur", puertaCustom.transform,
                new Vector3(18f, floorY + 1.5f, 2.225f), new Vector3(0.2f, 3.0f, 4.45f),
                assets.MatPared, assets.LayerEscenario, true);

            // Tramo Norte [5.65, 6.0]
            CrearBloque("Muro_Norte", puertaCustom.transform,
                new Vector3(18f, floorY + 1.5f, 5.825f), new Vector3(0.2f, 3.0f, 0.35f),
                assets.MatPared, assets.LayerEscenario, true);

            // Dintel [4.45, 5.65], Y in [2.1, 3.0]
            CrearBloque("Dintel", puertaCustom.transform,
                new Vector3(18f, floorY + 2.55f, 5.05f), new Vector3(0.2f, 0.9f, 1.2f),
                assets.MatPared, assets.LayerEscenario, true);
        }

        private static void ConstruirTecho(Transform pisosParent, AssetsProyecto assets)
        {
            float techoY = CantidadPisos * AlturaPiso; // 12.8f
            GameObject techo = CrearContenedor("Techo", pisosParent, assets.LayerEscenario);

            for (int col = 0; col < CentrosX.Length; col++)
            {
                for (int row = 0; row < CentrosZ.Length; row++)
                {
                    InstanciarPrefab(assets.PisoPrefab, $"Techo_6x6_C{col}_R{row}",
                        techo.transform, new Vector3(CentrosX[col], techoY - 0.1f, CentrosZ[row]), Vector3.zero);
                }
            }
        }

        private static void ConstruirEscaleraPrincipal(Transform escalerasParent, AssetsProyecto assets)
        {
            // Caja en (3, 15): X in [0, 6], Z in [12, 18]. Abierta hacia el sur (Z=12) al Pasillo.
            GameObject escPrincipal = CrearContenedor("Escalera_Principal", escalerasParent, assets.LayerEscenario);

            for (int piso = 1; piso < CantidadPisos; piso++)
            {
                float yBase = (piso - 1) * AlturaPiso;
                float yMid = yBase + AlturaPiso * 0.5f;
                float yTop = yBase + AlturaPiso;
                GameObject nivel = CrearContenedor($"Tramo_P{piso}_a_P{piso + 1}", escPrincipal.transform, assets.LayerEscenario);

                // Tramo 1 (Oeste): sube hacia el Norte (+Z) desde Z=13.7 hasta Z=16.5
                ConstruirTramoEscalera("Tramo1_Subida", nivel.transform,
                    new Vector3(1.55f, yBase, 13.7f), new Vector3(1.55f, yMid, 16.5f),
                    ancho: 2.5f, escalones: 8, assets);

                // Descanso intermedio Norte: Z in [16.5, 17.9], X in [0.15, 5.85]
                CrearBloque("Descanso_Intermedio", nivel.transform,
                    new Vector3(3.0f, yMid - 0.1f, 17.2f), new Vector3(5.7f, 0.2f, 1.4f),
                    assets.MatPiso, assets.LayerEscenario, true);

                // Tramo 2 (Este): sube hacia el Sur (-Z) desde Z=16.5 hasta Z=13.7 (desemboca en losa superior)
                ConstruirTramoEscalera("Tramo2_Subida", nivel.transform,
                    new Vector3(4.45f, yMid, 16.5f), new Vector3(4.45f, yTop, 13.7f),
                    ancho: 2.5f, escalones: 8, assets);

                // Barandal central entre Tramo 1 y Tramo 2 en X=3.0 (Z in [13.7, 16.5])
                CrearBarandal("Barandal_Central_Mid", nivel.transform,
                    new Vector3(3.0f, yBase + 0.5f, 15.1f), new Vector3(0.12f, 1.0f, 2.8f), assets);

                // En Piso 1, cerrar paso bajo la losa del descanso Este para evitar meterse debajo de la escalera
                if (piso == 1)
                {
                    CrearBarandal("Barandal_BajoTramo2_P1", nivel.transform,
                        new Vector3(4.45f, yBase + 0.5f, 13.7f), new Vector3(2.8f, 1.0f, 0.12f), assets);
                }

                // En el descanso superior (piso + 1), barandal divisorio entre llegada y subida siguiente
                if (piso + 1 < CantidadPisos)
                {
                    CrearBarandal($"Barandal_Divisor_P{piso + 1}", nivel.transform,
                        new Vector3(3.0f, yTop + 0.5f, 13.55f), new Vector3(0.12f, 1.0f, 0.5f), assets);
                }
                else
                {
                    // En Piso 4 no hay tramo hacia arriba, proteger todo el borde Oeste del hueco
                    CrearBarandal("Barandal_Seguridad_P4", nivel.transform,
                        new Vector3(1.6f, yTop + 0.5f, 13.7f), new Vector3(3.0f, 1.0f, 0.12f), assets);
                }
            }
        }

        private static void ConstruirEscaleraEmergencia(Transform escalerasParent, AssetsProyecto assets)
        {
            // Caja en (15, 3): X in [12, 18], Z in [0, 6]. Abierta hacia el Norte (Z=6) al Pasillo.
            GameObject escEmergencia = CrearContenedor("Escalera_Emergencia", escalerasParent, assets.LayerEscenario);

            for (int piso = 1; piso < CantidadPisos; piso++)
            {
                float yBase = (piso - 1) * AlturaPiso;
                float yMid = yBase + AlturaPiso * 0.5f;
                float yTop = yBase + AlturaPiso;
                GameObject nivel = CrearContenedor($"Tramo_P{piso}_a_P{piso + 1}", escEmergencia.transform, assets.LayerEscenario);

                // Tramo 1 (Oeste): sube hacia el Sur (-Z) desde Z=4.3 hasta Z=1.5
                ConstruirTramoEscalera("Tramo1_Subida", nivel.transform,
                    new Vector3(13.55f, yBase, 4.3f), new Vector3(13.55f, yMid, 1.5f),
                    ancho: 2.5f, escalones: 8, assets);

                // Descanso intermedio Sur: Z in [0.1, 1.5], X in [12.15, 17.85]
                CrearBloque("Descanso_Intermedio", nivel.transform,
                    new Vector3(15.0f, yMid - 0.1f, 0.8f), new Vector3(5.7f, 0.2f, 1.4f),
                    assets.MatPiso, assets.LayerEscenario, true);

                // Tramo 2 (Este): sube hacia el Norte (+Z) desde Z=1.5 hasta Z=4.3 (desemboca en descanso superior)
                ConstruirTramoEscalera("Tramo2_Subida", nivel.transform,
                    new Vector3(16.45f, yMid, 1.5f), new Vector3(16.45f, yTop, 4.3f),
                    ancho: 2.5f, escalones: 8, assets);

                // Barandal central entre Tramo 1 y Tramo 2
                CrearBarandal("Barandal_Central_Mid", nivel.transform,
                    new Vector3(15.0f, yBase + 0.5f, 2.9f), new Vector3(0.12f, 1.0f, 2.8f), assets);

                if (piso == 1)
                {
                    // Evitar que se metan debajo del Tramo 2 en planta baja (mantiene libre X in [15.1,17.9] al norte de Z=4.3 hacia la puerta de emergencia)
                    CrearBarandal("Barandal_BajoTramo2_P1", nivel.transform,
                        new Vector3(16.45f, yBase + 0.5f, 4.3f), new Vector3(2.8f, 1.0f, 0.12f), assets);
                }

                if (piso + 1 < CantidadPisos)
                {
                    CrearBarandal($"Barandal_Divisor_P{piso + 1}", nivel.transform,
                        new Vector3(15.0f, yTop + 0.5f, 4.45f), new Vector3(0.12f, 1.0f, 0.5f), assets);
                }
                else
                {
                    // Proteger borde del hueco en Piso 4 donde terminan las escaleras
                    CrearBarandal("Barandal_Seguridad_P4", nivel.transform,
                        new Vector3(13.6f, yTop + 0.5f, 4.3f), new Vector3(3.0f, 1.0f, 0.12f), assets);
                }
            }
        }

        private static void ConstruirTramoEscalera(
            string nombre,
            Transform parent,
            Vector3 inicio,
            Vector3 fin,
            float ancho,
            int escalones,
            AssetsProyecto assets)
        {
            GameObject tramo = CrearContenedor(nombre, parent, assets.LayerEscenario);

            Vector3 delta = fin - inicio;
            Vector3 horizontal = new Vector3(delta.x, 0f, delta.z);
            float runTotal = horizontal.magnitude;
            float riseTotal = delta.y;
            float stepRun = runTotal / escalones;
            float stepRise = riseTotal / escalones;

            Vector3 forwardHoriz = horizontal.normalized;
            Quaternion rotHoriz = Quaternion.LookRotation(forwardHoriz, Vector3.up);

            // Peldaños visuales (sin collider individual para no atascar CharacterController)
            for (int i = 0; i < escalones; i++)
            {
                float topRelY = (i + 1) * stepRise;
                float botRelY = i * stepRise - 0.12f;
                float alturaVisual = topRelY - botRelY;
                float centroHoriz = (i + 0.5f) * stepRun;

                Vector3 pos = inicio + forwardHoriz * centroHoriz + Vector3.up * (botRelY + alturaVisual * 0.5f);
                GameObject peldano = GameObject.CreatePrimitive(PrimitiveType.Cube);
                peldano.name = "Peldano_" + (i + 1);
                peldano.transform.SetParent(tramo.transform, false);
                peldano.transform.position = pos;
                peldano.transform.rotation = rotHoriz;
                peldano.transform.localScale = new Vector3(ancho, alturaVisual, stepRun + 0.02f);
                peldano.layer = assets.LayerEscenario;

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Collider c = peldano.GetComponent<Collider>();
                if (c != null)
                    Object.DestroyImmediate(c);

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Renderer r = peldano.GetComponent<Renderer>();
                // Comprueba la condicion (r != null) antes de ejecutar este bloque y evita estados no validos.
                if (r != null)
                    r.sharedMaterial = assets.MatPiso;

                Undo.RegisterCreatedObjectUndo(peldano, "Crear peldano");
            }

            // Rampa invisible continua alineada exactamente al borde superior de los peldaños (~29.74 grados <= 45 grados)
            // Compatible tanto con CharacterController como con NavMeshSurface.
            GameObject rampa = new GameObject("Rampa_Tramo_" + nombre);
            rampa.layer = assets.LayerEscenario;
            rampa.transform.SetParent(tramo.transform, false);
            rampa.transform.position = (inicio + fin) * 0.5f;
            rampa.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            BoxCollider bc = rampa.AddComponent<BoxCollider>();
            float grosor = 0.16f;
            bc.size = new Vector3(ancho, grosor, delta.magnitude);
            bc.center = new Vector3(0f, -grosor * 0.5f, 0f);

            Undo.RegisterCreatedObjectUndo(rampa, "Crear rampa escalera");
        }

        private static void ConstruirMobiliarioAula(
            Transform parent,
            float floorY,
            float cx,
            float cz,
            bool esSalaConFuegoInicial,
            AssetsProyecto assets)
        {
            // Mantener los centros y rutas de puerta totalmente libres (>= 1.5m de despeje)
            if (esSalaConFuegoInicial)
            {
                // Sala_Inicial (Fuego_1 en (4.5,0,1)) y Aula_104 (Fuego_2 en (9,0,5)):
                // solo mobiliario discreto pegado a esquinas seguras sin estorbar al jugador ni al fuego
                CrearBloque("Mesa_Docente", parent,
                    new Vector3(cx - 1.8f, floorY + 0.375f, cz - 1.8f), new Vector3(1.2f, 0.75f, 0.7f),
                    assets.MatPared, assets.LayerEscenario, true);
                return;
            }

            // Pizarra en pared lejana o lateral (no obstruye puertas norte/sur)
            CrearBloque("Pizarra", parent,
                new Vector3(cx + 2.86f, floorY + 1.55f, cz), new Vector3(0.06f, 1.1f, 2.6f),
                assets.MatSalida, assets.LayerEscenario, false);

            // Dos columnas compactas de pupitres dejando un pasillo central amplio en X/Z
            float[] offsetsZ = { -1.4f, 0.2f };
            float[] offsetsX = { -1.6f, 0.8f };
            int idx = 1;
            // Recorre uno por uno los elementos de la coleccion (float ox in offsetsX).
            foreach (float ox in offsetsX)
            {
                // Recorre uno por uno los elementos de la coleccion (float oz in offsetsZ).
                foreach (float oz in offsetsZ)
                {
                    CrearBloque("Pupitre_" + idx++, parent,
                        new Vector3(cx + ox, floorY + 0.36f, cz + oz), new Vector3(0.9f, 0.72f, 0.65f),
                        assets.MatPared, assets.LayerEscenario, true);
                }
            }
        }

        private static void ConstruirMobiliarioLaboratorio(
            Transform parent,
            float floorY,
            float cx,
            float cz,
            bool esRedes,
            AssetsProyecto assets)
        {
            // Laboratorio doble de 12x6m: X in [6, 18], Z in [12, 18]. Puertas en x=9 y x=15 (z=12).
            // Pizarra grande al fondo Norte
            CrearBloque("Pizarra_Laboratorio", parent,
                new Vector3(cx, floorY + 1.55f, cz + 2.86f), new Vector3(3.8f, 1.2f, 0.06f),
                assets.MatSalida, assets.LayerEscenario, false);

            // Dos mesones largos laterales / islas con amplio pasillo entre x=9 y x=15 y alrededor
            float[] islasX = { cx - 3.6f, cx + 0.2f, cx + 3.6f };
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < islasX.Length; i++).
            for (int i = 0; i < islasX.Length; i++)
            {
                float ix = islasX[i];
                CrearBloque("Meson_Lab_" + (i + 1), parent,
                    new Vector3(ix, floorY + 0.38f, cz + 0.4f), new Vector3(1.1f, 0.76f, 2.4f),
                    assets.MatPared, assets.LayerEscenario, true);

                // Monitores o racks simples encima
                Vector3 equipoScale = esRedes ? new Vector3(0.45f, 0.9f, 0.6f) : new Vector3(0.25f, 0.38f, 0.5f);
                float equipoY = floorY + 0.76f + equipoScale.y * 0.5f;
                CrearBloque(esRedes ? "Rack_Red_" + (i + 1) : "Monitor_Lab_" + (i + 1), parent,
                    new Vector3(ix, equipoY, cz + 0.4f), equipoScale,
                    assets.MatPiso, assets.LayerEscenario, false);
            }
        }

        private static void CrearMarcadoresYSenalesSalidas(Transform salidasParent, AssetsProyecto assets)
        {
            // 1. Salida Principal al final Este del Pasillo P1: (24, 9)
            InstanciarPrefab(assets.MarcadorSalidaPrefab, "Salida_Principal_Marcador",
                salidasParent, new Vector3(23.875f, 2.4f, 9f), new Vector3(0f, 90f, 0f));

            // 2. Salida de Emergencia al Este del Vestibulo de Emergencia: (24, 3)
            InstanciarPrefab(assets.MarcadorSalidaPrefab, "Salida_Emergencia_Marcador",
                salidasParent, new Vector3(23.875f, 2.4f, 3f), new Vector3(0f, 90f, 0f));

            // 3. Marcador de guia adicional en la salida del descanso de Escalera_Emergencia (x=18, z=5.05)
            InstanciarPrefab(assets.MarcadorSalidaPrefab, "Guia_Ruta_Emergencia",
                salidasParent, new Vector3(17.875f, 2.4f, 5.05f), new Vector3(0f, 90f, 0f));

            // 4. Senal sobre la puerta del pasillo hacia Vestibulo_Emergencia (x=21, z=6)
            InstanciarPrefab(assets.MarcadorSalidaPrefab, "Guia_Vestibulo_Emergencia",
                salidasParent, new Vector3(21f, 2.4f, 6.125f), Vector3.zero);
        }

        private static void ConstruirPatioExterior(Transform raizEdificio, AssetsProyecto assets)
        {
            GameObject patio = CrearContenedor("Patio_Exterior", raizEdificio, assets.LayerEscenario);

            // Superficie del patio: X in [24, 42] (cols 27, 33, 39), Z in [-3, 21] (rows 0, 6, 12, 18)
            GameObject pisoPatio = CrearContenedor("Suelo_Patio", patio.transform, assets.LayerEscenario);
            float[] patioX = { 27f, 33f, 39f };
            float[] patioZ = { 0f, 6f, 12f, 18f };
            for (int c = 0; c < patioX.Length; c++)
            {
                // Repite este bloque controlando el indice del ciclo (int r = 0; r < patioZ.Length; r++).
                for (int r = 0; r < patioZ.Length; r++)
                {
                    InstanciarPrefab(assets.PisoPrefab, $"Patio_6x6_C{c}_R{r}",
                        pisoPatio.transform, new Vector3(patioX[c], -0.1f, patioZ[r]), Vector3.zero);
                }
            }

            // Cierre perimetral del patio (muros de 2.0m de altura para impedir salir del escenario sin tapar el sol)
            GameObject cerco = CrearContenedor("Cerco_Perimetral", patio.transform, assets.LayerEscenario);
            float muroAltura = 2.0f;
            float muroY = muroAltura * 0.5f;

            // Borde Este (x=42, Z in [-3, 21])
            for (int r = 0; r < patioZ.Length; r++)
            {
                CrearBloque("Muro_Patio_Este_" + r, cerco.transform,
                    new Vector3(42f, muroY, patioZ[r]), new Vector3(0.2f, muroAltura, 6.0f),
                    assets.MatPared, assets.LayerEscenario, true);
            }

            // Borde Norte (z=21) y Borde Sur (z=-3) sobre X in [24, 42]
            for (int c = 0; c < patioX.Length; c++)
            {
                CrearBloque("Muro_Patio_Norte_" + c, cerco.transform,
                    new Vector3(patioX[c], muroY, 21f), new Vector3(6.0f, muroAltura, 0.2f),
                    assets.MatPared, assets.LayerEscenario, true);

                CrearBloque("Muro_Patio_Sur_" + c, cerco.transform,
                    new Vector3(patioX[c], muroY, -3f), new Vector3(6.0f, muroAltura, 0.2f),
                    assets.MatPared, assets.LayerEscenario, true);
            }

            // Empalmes Oeste del patio hacia las esquinas del edificio (x=24, Z in [-3,0] y [18,21])
            CrearBloque("Muro_Patio_Empalme_Sur", cerco.transform,
                new Vector3(24f, muroY, -1.5f), new Vector3(0.2f, muroAltura, 3.0f),
                assets.MatPared, assets.LayerEscenario, true);

            CrearBloque("Muro_Patio_Empalme_Norte", cerco.transform,
                new Vector3(24f, muroY, 19.5f), new Vector3(0.2f, muroAltura, 3.0f),
                assets.MatPared, assets.LayerEscenario, true);

            // Punto de encuentro en el centro del patio (reutiliza instancia existente para conservar referencias)
            Transform puntoTr = raizEdificio.Find("PuntoEncuentro");
            GameObject puntoEncuentro;
            // Comprueba la condicion (puntoTr != null) antes de ejecutar este bloque y evita estados no validos.
            if (puntoTr != null)
            {
                puntoEncuentro = puntoTr.gameObject;
                Undo.SetTransformParent(puntoEncuentro.transform, patio.transform, "Reubicar PuntoEncuentro");
                // Repite este bloque controlando el indice del ciclo (int i = puntoEncuentro.transform.childCount - 1; i >= 0; i--).
                for (int i = puntoEncuentro.transform.childCount - 1; i >= 0; i--)
                {
                    Undo.DestroyObjectImmediate(puntoEncuentro.transform.GetChild(i).gameObject);
                }
            }
            else
            {
                puntoEncuentro = new GameObject("PuntoEncuentro");
                puntoEncuentro.transform.SetParent(patio.transform, false);
                Undo.RegisterCreatedObjectUndo(puntoEncuentro, "Crear PuntoEncuentro");
            }
            puntoEncuentro.layer = assets.LayerEscenario;
            puntoEncuentro.transform.position = new Vector3(33f, 0f, 6f);
            puntoEncuentro.transform.rotation = Quaternion.identity;

            // Marca visual verde en el suelo (sin collider para pisado plano)
            CrearBloque("Zona_Segura_Marca", puntoEncuentro.transform,
                new Vector3(33f, 0.01f, 6f), new Vector3(4.5f, 0.02f, 4.5f),
                assets.MatSalida, assets.LayerEscenario, false);

            // Poste con letrero de punto de encuentro
            CrearBloque("Poste_PuntoEncuentro", puntoEncuentro.transform,
                new Vector3(33f, 1.25f, 8.1f), new Vector3(0.15f, 2.5f, 0.15f),
                assets.MatPiso, assets.LayerEscenario, true);

            InstanciarPrefab(assets.MarcadorSalidaPrefab, "Cartel_PuntoEncuentro",
                puntoEncuentro.transform, new Vector3(33f, 2.3f, 8.0f), Vector3.zero);
        }

        private static void ConstruirIluminacionEdificio(Transform raizEdificio)
        {
            GameObject ilum = CrearContenedor("Iluminacion_Edificio", raizEdificio, 0);

            for (int piso = 1; piso <= CantidadPisos; piso++)
            {
                float yLuz = (piso - 1) * AlturaPiso + 2.75f;
                CrearLuzInterior($"Luz_Pasillo_Oeste_P{piso}", ilum.transform, new Vector3(6f, yLuz, 9f), 15f, 2.6f);
                CrearLuzInterior($"Luz_Pasillo_Este_P{piso}", ilum.transform, new Vector3(18f, yLuz, 9f), 15f, 2.6f);
                CrearLuzInterior($"Luz_Escalera_Principal_P{piso}", ilum.transform, new Vector3(3f, yLuz, 15f), 12f, 2.4f);
                CrearLuzInterior($"Luz_Escalera_Emergencia_P{piso}", ilum.transform, new Vector3(15f, yLuz, 3f), 12f, 2.4f);
                CrearLuzInterior($"Luz_AlaNorte_P{piso}", ilum.transform, new Vector3(13f, yLuz, 15f), 14f, 2.2f);
            }
        }

        private static void CrearLuzInterior(string nombre, Transform parent, Vector3 pos, float range, float intensity)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.96f, 0.88f);
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;

            Undo.RegisterCreatedObjectUndo(go, "Crear luz interior");
        }

        private static void ActualizarJugadorYLimites(Scene escena)
        {
            GameObject jugador = GameObject.Find("Jugador");
            if (jugador == null)
            {
                Debug.LogWarning("[FICCT] No se encontro 'Jugador' en la escena.");
                return;
            }

            Undo.RecordObject(jugador.transform, "Posicionar Jugador");
            jugador.transform.position = new Vector3(3.0f, 0.05f, 3.0f);
            jugador.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            LimiteEscenario limite = jugador.GetComponent<LimiteEscenario>();
            // Comprueba la condicion (limite != null) antes de ejecutar este bloque y evita estados no validos.
            if (limite != null)
            {
                SerializedObject so = new SerializedObject(limite);
                SerializedProperty propBounds = so.FindProperty("limites");
                // Comprueba la condicion (propBounds != null) antes de ejecutar este bloque y evita estados no validos.
                if (propBounds != null)
                {
                    // Cubre X in [-2, 44], Y in [-4.5, 17.5], Z in [-6, 24]
                    propBounds.boundsValue = new Bounds(
                        new Vector3(21f, 6.5f, 9f),
                        new Vector3(46f, 22f, 30f));
                    so.ApplyModifiedProperties();
                }
            }
        }

        private static GameObject InstanciarPrefab(
            GameObject prefab,
            string nombre,
            Transform parent,
            Vector3 pos,
            Vector3 eulerAngles)
        {
            GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instancia.name = nombre;
            instancia.transform.position = pos;
            instancia.transform.rotation = Quaternion.Euler(eulerAngles);
            Undo.RegisterCreatedObjectUndo(instancia, "Instanciar " + nombre);
            return instancia;
        }

        private static GameObject CrearContenedor(string nombre, Transform parent, int layer)
        {
            GameObject go = new GameObject(nombre);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
            return go;
        }

        private static GameObject CrearMarcadorEspacio(string nombre, Transform parent, Vector3 pos, int layer)
        {
            GameObject go = new GameObject(nombre);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Undo.RegisterCreatedObjectUndo(go, "Crear espacio " + nombre);
            return go;
        }

        private static GameObject CrearBloque(
            string nombre,
            Transform parent,
            Vector3 pos,
            Vector3 scale,
            Material mat,
            int layer,
            bool conCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            // Comprueba la condicion (!conCollider) antes de ejecutar este bloque y evita estados no validos.
            if (!conCollider)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Collider c = go.GetComponent<Collider>();
                if (c != null)
                    Object.DestroyImmediate(c);
            }

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Renderer r = go.GetComponent<Renderer>();
            // Comprueba la condicion (r != null && mat != null) antes de ejecutar este bloque y evita estados no validos.
            if (r != null && mat != null)
                r.sharedMaterial = mat;

            Undo.RegisterCreatedObjectUndo(go, "Crear bloque " + nombre);
            return go;
        }

        private static void CrearBarandal(
            string nombre,
            Transform parent,
            Vector3 pos,
            Vector3 scale,
            AssetsProyecto assets)
        {
            CrearBloque(nombre, parent, pos, scale, assets.MatPared, assets.LayerEscenario, true);
        }
    }
}
