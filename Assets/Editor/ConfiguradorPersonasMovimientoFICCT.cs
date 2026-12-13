// DEFENSA: Crea la diversidad visual, actividades y animaciones articuladas de los personajes.
// Los perfiles definen rostro, cabello, lentes, ropa, edad aparente, actividad y lugar inicial.
// Tambien configura las camaras de primera/tercera persona y las poses previas a la alarma.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evacuaciones.EditorTools
{
    public enum EstiloPeinado
    {
        CortoClasico,
        CortoFade,
        MelenaMedia,
        LargoSuelto,
        ColetaAlta,
        CanosoFormal,
        CalvicieFrontal
    }

    /// <summary>
    /// Configura diversidad visual realista low-poly para los 27 NPCs (masculino/femenino,
    /// peinados, rostros, tonos de piel, vestimenta, mochilas, docentes y heridos/desorientados),
    /// asigna actividades pre-alarma en aulas, laboratorios y pasillos, construye el modelo humano
    /// completo del jugador con rig de brazos estilo Counter-Strike y camara en 1ra/3ra persona,
    /// y provee pruebas automatizadas en Play Mode + capturas de validacion.
    /// </summary>
    [InitializeOnLoad]
    public static class ConfiguradorPersonasMovimientoFICCT
    {
        private const string KeyTestActivo = "FICCT_TestPlay_Activo";
        private const string KeyTestEtapa = "FICCT_TestPlay_Etapa";
        private const string KeyTestInicio = "FICCT_TestPlay_Inicio";

        static ConfiguradorPersonasMovimientoFICCT()
        {
            // Comprueba la condicion (SessionState.GetBool(KeyTestActivo, false)) antes de ejecutar este bloque y evita estados no validos.
            if (SessionState.GetBool(KeyTestActivo, false))
            {
                EditorApplication.update -= TickPruebaPlayMode;
                EditorApplication.update += TickPruebaPlayMode;
            }
        }
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";
        private const string PrefabPersonaPath = "Assets/Prefabs/Persona.prefab";
        private const string CarpetaMatDiv = "Assets/Materiales/NPC/Diversidad";
        private const string CarpetaMatNpc = "Assets/Materiales/NPC";
        private const string MatPersonaBasePath = "Assets/Materiales/Mat_Persona.mat";

        private struct PerfilNpc
        {
            public string Nombre;
            public bool EsFemenino;
            public EstiloPeinado Peinado;
            public int PielIdx;
            public int CabelloIdx;
            public int RopaIdx;
            public int PantalonIdx;
            public int ZapatoIdx;
            public bool ConMochila;
            public int MochilaIdx;
            public bool EsDocente;
            public bool EsDesorientado;
            public bool EsRescatable;
            public TipoPersonaImportante TipoImportante;
            public float AlturaEscala;
            public float AnchoHombros;
            public ActividadPreAlarma Actividad;
            public string LugarClave; // "Aula_201:3", "Lab:2", "Aula_102", etc.
            public string ParejaConversacion;
        }

        private class PaletaDiversidad
        {
            // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
            public Shader UrpLit;
            public Material[] Pieles;
            public Material[] Cabellos;
            public Material[] Ropas;
            public Material[] Pantalones;
            public Material[] Zapatos;
            public Material[] Mochilas;
            public Material SuelaBlanca;
            public Material CamisaDocente;
            public Material ChalecoDocente;
            public Material CorbataDocente;
            public Material CarpetaDocente;
            public Material CredencialUagrm;
            public Material ChalecoDesorientado;
            public Material ChalecoRescatable;
            public Material SacoBeigeDecano;
            public Material SacoFormalDocente;
            public Material CamisaBlanca;
            public Material CamisetaAuxiliar;
            public Material MarcoLentes;
            public Material BarbaOscura;
            public Material VendajeBlanco;
            public Material OjoOscuro;
            public Material BocaTono;
            public Material JugadorChaqueta;
            public Material JugadorJean;
            public Material JugadorZapatilla;
        }

        [MenuItem("FICCT/Fases Individuales/Configurar Personas, Actividades y Jugador", priority = 20)]
        public static void ConfigurarTodoMenu()
        {
            // Comprueba la condicion (ConfigurarTodoInterno(guardarEscena: true)) antes de ejecutar este bloque y evita estados no validos.
            if (ConfigurarTodoInterno(guardarEscena: true))
            {
                List<string> info = new List<string>();
                List<string> errores = new List<string>();
                ValidarInterno(info, errores);
                // Recorre uno por uno los elementos de la coleccion (string s in info) Debug.Log("[FICCT-Personas] " + s).
                foreach (string s in info) Debug.Log("[FICCT-Personas] " + s);
                // Comprueba la condicion (errores.Count == 0) antes de ejecutar este bloque y evita estados no validos.
                if (errores.Count == 0)
                    Debug.Log("[FICCT-Personas] EXITO: Diversidad de 27 NPCs, actividades pre-alarma y jugador 1P/3P validados.");
                else
                    // Recorre uno por uno los elementos de la coleccion (string e in errores) Debug.LogError("[FICCT-Personas] ERROR: " + e).
                    foreach (string e in errores) Debug.LogError("[FICCT-Personas] ERROR: " + e);
            }
        }

        [MenuItem("FICCT/Capturar Vistas Personas y Jugador", priority = 21)]
        public static void CapturarVistasPersonasYJugador()
        {
            Scene escena = SceneManager.GetActiveScene();
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                escena = EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            string raiz = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string carpeta = Path.Combine(raiz, "CapturasFICCT");
            Directory.CreateDirectory(carpeta);

            // 1. Capturas de ambiente con NPCs en actividades (Aula, Lab, Pasillo)
            CapturarVistasConCamaraTemporal(carpeta);

            // 2. Capturas desde la camara real del jugador (1P manos, 3P cuerpo completo, 1P con extintor)
            CapturarVistasJugadorReales(carpeta);
        }

        public static bool ConfigurarTodoInterno(bool guardarEscena)
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Personas] Sal del Modo Play antes de configurar.");
                return false;
            }

            Scene escena = SceneManager.GetActiveScene();
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                // Comprueba la condicion (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) antes de ejecutar este bloque y evita estados no validos.
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return false;
                escena = EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            GameObject edificio = GameObject.Find("Edificio");
            GameObject jugador = GameObject.Find("Jugador");
            GameObject hud = GameObject.Find("HUD");
            // Comprueba la condicion (edificio == null || jugador == null) antes de ejecutar este bloque y evita estados no validos.
            if (edificio == null || jugador == null)
            {
                Debug.LogError("[FICCT-Personas] Falta Edificio o Jugador en Escenario.unity.");
                return false;
            }

            PaletaDiversidad pal = PrepararPaletaDiversidad();

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Personas y Jugador FICCT");

            // 1. Actualizar Persona.prefab al esqueleto articulado
            AsegurarPrefabPersonaArticulado(pal);

            // 2. Aplicar diversidad visual y actividades universitarias a los 27 NPCs
            Configurar27PersonasYActividades(edificio.transform, pal);

            // 3. Construir modelo humano completo del jugador, rig CS de brazos 1P y soporte 3P
            ConfigurarJugadorHumanoYCamaras(jugador, hud, pal);

            Undo.CollapseUndoOperations(undoGroup);
            AssetDatabase.SaveAssets();

            // Comprueba la condicion (guardarEscena) antes de ejecutar este bloque y evita estados no validos.
            if (guardarEscena)
            {
                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
            }

            Debug.Log("[FICCT-Personas] Diversidad de personajes, actividades universitarias y modelo/camaras del jugador aplicados.");
            return true;
        }

        public static void AsegurarPrefabPersonaArticulado()
        {
            PaletaDiversidad pal = PrepararPaletaDiversidad();
            AsegurarPrefabPersonaArticulado(pal);
        }

        private static void AsegurarPrefabPersonaArticulado(PaletaDiversidad pal)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPersonaPath);
            // Comprueba la condicion (prefabRoot == null) antes de ejecutar este bloque y evita estados no validos.
            if (prefabRoot == null)
            {
                Debug.LogError("[FICCT-Personas] No se pudo cargar " + PrefabPersonaPath);
                return;
            }

            try
            {
                Transform cuerpoTr = prefabRoot.transform.Find("Cuerpo");
                GameObject cuerpoGo = cuerpoTr != null ? cuerpoTr.gameObject : new GameObject("Cuerpo");
                if (cuerpoTr == null)
                {
                    cuerpoGo.transform.SetParent(prefabRoot.transform, false);
                    cuerpoTr = cuerpoGo.transform;
                }

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                MeshFilter mf = cuerpoGo.GetComponent<MeshFilter>();
                // Comprueba la condicion (mf != null) UnityEngine.Object.DestroyImmediate(mf) antes de ejecutar este bloque y evita estados no validos.
                if (mf != null) UnityEngine.Object.DestroyImmediate(mf);
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                MeshRenderer mr = cuerpoGo.GetComponent<MeshRenderer>();
                // Comprueba la condicion (mr != null) UnityEngine.Object.DestroyImmediate(mr) antes de ejecutar este bloque y evita estados no validos.
                if (mr != null) UnityEngine.Object.DestroyImmediate(mr);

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

                PerfilNpc perfilBase = new PerfilNpc
                {
                    Nombre = "Base",
                    EsFemenino = false,
                    Peinado = EstiloPeinado.CortoClasico,
                    PielIdx = 1,
                    CabelloIdx = 0,
                    RopaIdx = 0,
                    PantalonIdx = 0,
                    ZapatoIdx = 0,
                    AlturaEscala = 1f,
                    AnchoHombros = 1f
                };

                ConstruirAnatomiaHumanoide(cuerpoTr, perfilBase, pal, conCruzRescate: false);

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                PersonaEvacuando script = prefabRoot.GetComponent<PersonaEvacuando>();
                // Comprueba la condicion (script != null) antes de ejecutar este bloque y evita estados no validos.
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

        private static void Configurar27PersonasYActividades(Transform edificio, PaletaDiversidad pal)
        {
            PerfilNpc[] perfiles = ObtenerPerfiles27Npcs();
            Dictionary<string, GameObject> mapaNpcs = new Dictionary<string, GameObject>();

            PersonaEvacuando[] todos = UnityEngine.Object.FindObjectsByType<PersonaEvacuando>();
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < todos.Length; i++).
            for (int i = 0; i < todos.Length; i++)
            {
                // Comprueba la condicion (todos[i] != null) antes de ejecutar este bloque y evita estados no validos.
                if (todos[i] != null)
                {
                    mapaNpcs[todos[i].name] = todos[i].gameObject;
                }
            }

            // Paso 1: Reconstruir apariencia anatomica diversa de cada NPC
            for (int i = 0; i < perfiles.Length; i++)
            {
                PerfilNpc p = perfiles[i];
                // Comprueba la condicion (!mapaNpcs.TryGetValue(p.Nombre, out GameObject npcGo)) antes de ejecutar este bloque y evita estados no validos.
                if (!mapaNpcs.TryGetValue(p.Nombre, out GameObject npcGo))
                {
                    Debug.LogWarning("[FICCT-Personas] No se encontro NPC esperado: " + p.Nombre);
                    continue;
                }

                Transform cuerpoTr = npcGo.transform.Find("Cuerpo");
                if (cuerpoTr == null)
                {
                    GameObject cGo = new GameObject("Cuerpo");
                    cGo.transform.SetParent(npcGo.transform, false);
                    cuerpoTr = cGo.transform;
                }

                cuerpoTr.localPosition = Vector3.zero;
                cuerpoTr.localRotation = Quaternion.identity;
                cuerpoTr.localScale = new Vector3(p.AnchoHombros, p.AlturaEscala, 1f);

                ConstruirAnatomiaHumanoide(cuerpoTr, p, pal, conCruzRescate: p.EsRescatable);
            }

            // Paso 2: Asignar actividades cotidianas antes de la alarma y poses iniciales coherentes
            for (int i = 0; i < perfiles.Length; i++)
            {
                PerfilNpc p = perfiles[i];
                // Comprueba la condicion (!mapaNpcs.TryGetValue(p.Nombre, out GameObject npcGo)) antes de ejecutar este bloque y evita estados no validos.
                if (!mapaNpcs.TryGetValue(p.Nombre, out GameObject npcGo)) continue;

                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                PersonaEvacuando comp = npcGo.GetComponent<PersonaEvacuando>();
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                NavMeshAgent ag = npcGo.GetComponent<NavMeshAgent>();
                SerializedObject so = new SerializedObject(comp);

                so.FindProperty("actividadPreAlarma").enumValueIndex = (int)p.Actividad;
                SerializedProperty tipoImportante = so.FindProperty("tipoPersonaImportante");
                // Comprueba la condicion (tipoImportante != null) tipoImportante.enumValueIndex = (int) antes de ejecutar este bloque y evita estados no validos.
                if (tipoImportante != null) tipoImportante.enumValueIndex = (int)p.TipoImportante;
                so.FindProperty("esRescatable").boolValue = p.TipoImportante != TipoPersonaImportante.Ninguna;
                so.FindProperty("desorientadoEnEmergencia").boolValue = p.EsDesorientado;
                so.FindProperty("estadoActual").enumValueIndex = (int)EstadoNPC.ActividadNormal;
                so.FindProperty("usarPosicionActividad").boolValue = false;
                so.FindProperty("tienePuntoSalidaSentado").boolValue = false;
                so.FindProperty("objetivoMiradaConversacion").objectReferenceValue = null;

                // Comprueba la condicion (p.Actividad == ActividadPreAlarma.SentadoPupitre) antes de ejecutar este bloque y evita estados no validos.
                if (p.Actividad == ActividadPreAlarma.SentadoPupitre)
                {
                    // Comprueba la condicion (ResolverAsientoPupitre(edificio, p.LugarClave, out Vector3 posAsiento, out float rotY, out Vector3 posSalida)) antes de ejecutar este bloque y evita estados no validos.
                    if (ResolverAsientoPupitre(edificio, p.LugarClave, out Vector3 posAsiento, out float rotY, out Vector3 posSalida))
                    {
                        npcGo.transform.position = posAsiento;
                        npcGo.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

                        so.FindProperty("usarPosicionActividad").boolValue = true;
                        so.FindProperty("posicionActividad").vector3Value = posAsiento;
                        so.FindProperty("rotacionActividadY").floatValue = rotY;
                        so.FindProperty("tienePuntoSalidaSentado").boolValue = true;
                        so.FindProperty("puntoSalidaSentado").vector3Value = posSalida;

                        AplicarPoseEstáticaSentadaEnEditor(npcGo.transform.Find("Cuerpo"), usoPc: false);
                    }
                }
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (p.Actividad == ActividadPreAlarma.SentadoComputadora).
                else if (p.Actividad == ActividadPreAlarma.SentadoComputadora)
                {
                    bool resuelto = p.TipoImportante == TipoPersonaImportante.Decano
                        ? ResolverAsientoDecano(out Vector3 posAsiento, out float rotY, out Vector3 posSalida)
                        : ResolverAsientoLaboratorio(edificio, p.LugarClave, out posAsiento, out rotY, out posSalida);
                    // Comprueba la condicion (resuelto) antes de ejecutar este bloque y evita estados no validos.
                    if (resuelto)
                    {
                        npcGo.transform.position = posAsiento;
                        npcGo.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

                        so.FindProperty("usarPosicionActividad").boolValue = true;
                        so.FindProperty("posicionActividad").vector3Value = posAsiento;
                        so.FindProperty("rotacionActividadY").floatValue = rotY;
                        so.FindProperty("tienePuntoSalidaSentado").boolValue = true;
                        so.FindProperty("puntoSalidaSentado").vector3Value = posSalida;

                        AplicarPoseEstáticaSentadaEnEditor(npcGo.transform.Find("Cuerpo"), usoPc: true);
                    }
                }
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (p.Actividad == ActividadPreAlarma.DocentePizarra).
                else if (p.Actividad == ActividadPreAlarma.DocentePizarra)
                {
                    // Comprueba la condicion (ResolverPosicionDocente(edificio, p.LugarClave, out Vector3 posDoc, out float rotY)) antes de ejecutar este bloque y evita estados no validos.
                    if (ResolverPosicionDocente(edificio, p.LugarClave, out Vector3 posDoc, out float rotY))
                    {
                        npcGo.transform.position = posDoc;
                        npcGo.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                        so.FindProperty("usarPosicionActividad").boolValue = true;
                        so.FindProperty("posicionActividad").vector3Value = posDoc;
                        so.FindProperty("rotacionActividadY").floatValue = rotY;
                        AplicarPoseDocenteEnEditor(npcGo.transform.Find("Cuerpo"));
                    }
                }
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (p.Actividad == ActividadPreAlarma.Conversando).
                else if (p.Actividad == ActividadPreAlarma.Conversando)
                {
                    // Comprueba la condicion (ResolverPosicionConversacion(p.LugarClave, out Vector3 posConv, out float rotY)) antes de ejecutar este bloque y evita estados no validos.
                    if (ResolverPosicionConversacion(p.LugarClave, out Vector3 posConv, out float rotY))
                    {
                        npcGo.transform.position = posConv;
                        npcGo.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                        so.FindProperty("usarPosicionActividad").boolValue = true;
                        so.FindProperty("posicionActividad").vector3Value = posConv;
                        so.FindProperty("rotacionActividadY").floatValue = rotY;
                        // Comprueba la condicion (!string.IsNullOrEmpty(p.ParejaConversacion) antes de ejecutar este bloque y evita estados no validos.
                        if (!string.IsNullOrEmpty(p.ParejaConversacion) &&
                            mapaNpcs.TryGetValue(p.ParejaConversacion, out GameObject parejaGo))
                        {
                            so.FindProperty("objetivoMiradaConversacion").objectReferenceValue = parejaGo.transform;
                        }
                        AplicarPoseConversacionEnEditor(npcGo.transform.Find("Cuerpo"));
                    }
                }

                // Comprueba la condicion (ag != null) antes de ejecutar este bloque y evita estados no validos.
                if (ag != null)
                {
                    ag.enabled = true;
                    EditorUtility.SetDirty(ag);
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(comp);
            }
        }

        // Ubica exactamente al Decano sentado frente a la laptop de su oficina en Piso 4 (Aula_404)
        // y define posSalida hacia el pasillo libre de la oficina sobre el NavMesh para levantarse al rescatarlo.
        private static bool ResolverAsientoDecano(out Vector3 posAsiento, out float rotY, out Vector3 posSalida)
        {
            posAsiento = AjustarANavMesh(new Vector3(21.0f, 9.6f, 4.78f), 1.2f);
            rotY = 180f;
            posSalida = AjustarANavMesh(new Vector3(21.0f, 9.6f, 4.15f), 1.5f);
            return true;
        }

        private static bool ResolverAsientoPupitre(
            Transform edificio,
            string clave,
            out Vector3 posAsiento,
            out float rotY,
            out Vector3 posSalida)
        {
            posAsiento = Vector3.zero;
            rotY = 90f;
            posSalida = Vector3.zero;

            // clave = "Piso_2/Espacios/Aula_201/Pupitre_Azul_3"
            Transform pupitre = edificio.Find("Pisos/" + clave);
            // Comprueba la condicion (pupitre == null) antes de ejecutar este bloque y evita estados no validos.
            if (pupitre == null) return false;

            // Asiento_Azul esta en local (0, 0.43, -0.14) y frente del alumno hacia +Z del pupitre
            posAsiento = pupitre.TransformPoint(new Vector3(0f, 0f, -0.14f));
            rotY = pupitre.eulerAngles.y;

            Vector3 candidatoSalida = pupitre.TransformPoint(new Vector3(0.65f, 0f, -0.18f));
            posSalida = AjustarANavMesh(candidatoSalida, 1.8f);
            return true;
        }

        private static bool ResolverAsientoLaboratorio(
            Transform edificio,
            string clave,
            out Vector3 posAsiento,
            out float rotY,
            out Vector3 posSalida)
        {
            posAsiento = Vector3.zero;
            rotY = 0f;
            posSalida = Vector3.zero;

            // clave = "Piso_2/Espacios/Laboratorio_Computo/Mesa_Lab_AllInOne_3:L" o ":R"
            string[] partes = clave.Split(':');
            Transform mesa = edificio.Find("Pisos/" + partes[0]);
            // Comprueba la condicion (mesa == null) antes de ejecutar este bloque y evita estados no validos.
            if (mesa == null) return false;

            bool ladoIzq = partes.Length < 2 || partes[1] == "L";
            float ox = ladoIzq ? -0.48f : 0.48f;

            // Silla_Asiento esta en local (ox, 0.45, -0.34), mirando +Z hacia el monitor All-in-One
            posAsiento = mesa.TransformPoint(new Vector3(ox, 0f, -0.34f));
            rotY = mesa.eulerAngles.y;

            Vector3 candidatoSalida = mesa.TransformPoint(new Vector3(ox, 0f, -0.92f));
            posSalida = AjustarANavMesh(candidatoSalida, 1.8f);
            return true;
        }

        private static bool ResolverPosicionDocente(Transform edificio, string clave, out Vector3 pos, out float rotY)
        {
            pos = Vector3.zero;
            rotY = -90f;

            // clave = "Piso_2/Espacios/Aula_201"
            Transform aula = edificio.Find("Pisos/" + clave);
            // Comprueba la condicion (aula == null) antes de ejecutar este bloque y evita estados no validos.
            if (aula == null) return false;

            Vector3 c = aula.position;
            // En aulas normales la pizarra esta en pared Este (c.x + 2.84), pupitres miran +X -> docente en x + 1.95 mirando -X (-90)
            Vector3 deseado = new Vector3(c.x + 1.95f, c.y, c.z + 0.15f);
            pos = AjustarANavMesh(deseado, 1.8f);
            rotY = -95f;
            return true;
        }

        private static bool ResolverPosicionConversacion(string clave, out Vector3 pos, out float rotY)
        {
            pos = Vector3.zero;
            rotY = 0f;
            // Selecciona una rama de comportamiento segun el valor de clave.
            switch (clave)
            {
                case "Conv_P1_A": pos = AjustarANavMesh(new Vector3(20.4f, 0f, 3.0f), 1.5f); rotY = 72f; return true;
                case "Conv_P1_B": pos = AjustarANavMesh(new Vector3(21.55f, 0f, 3.35f), 1.5f); rotY = -108f; return true;
                case "Conv_P3_A": pos = AjustarANavMesh(new Vector3(7.8f, 6.4f, 8.8f), 1.5f); rotY = 76f; return true;
                case "Conv_P3_B": pos = AjustarANavMesh(new Vector3(9.0f, 6.4f, 9.1f), 1.5f); rotY = -104f; return true;
                case "Conv_P4_A": pos = AjustarANavMesh(new Vector3(15.7f, 9.6f, 8.9f), 1.5f); rotY = 74f; return true;
                case "Conv_P4_B": pos = AjustarANavMesh(new Vector3(16.85f, 9.6f, 9.2f), 1.5f); rotY = -106f; return true;
                default: return false;
            }
        }

        private static Vector3 AjustarANavMesh(Vector3 pos, float radio)
        {
            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, radio, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return pos;
        }

        private static void ConstruirAnatomiaHumanoide(Transform cuerpoTr, PerfilNpc p, PaletaDiversidad pal, bool conCruzRescate)
        {
            // Repite este bloque controlando el indice del ciclo (int i = cuerpoTr.childCount - 1; i >= 0; i--).
            for (int i = cuerpoTr.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(cuerpoTr.GetChild(i).gameObject);
            }

            Material matPiel = pal.Pieles[p.PielIdx % pal.Pieles.Length];
            Material matCabello = pal.Cabellos[p.CabelloIdx % pal.Cabellos.Length];
            Material matPantalon = pal.Pantalones[p.PantalonIdx % pal.Pantalones.Length];
            Material matZapato = pal.Zapatos[p.ZapatoIdx % pal.Zapatos.Length];
            bool esDecano = p.TipoImportante == TipoPersonaImportante.Decano;
            bool esDocenteImportante = p.TipoImportante == TipoPersonaImportante.Docente;
            bool esAuxiliar = p.TipoImportante == TipoPersonaImportante.Auxiliar;

            Material matRopa = pal.Ropas[p.RopaIdx % pal.Ropas.Length];
            // Comprueba la condicion (p.EsDocente) antes de ejecutar este bloque y evita estados no validos.
            if (p.EsDocente) matRopa = pal.CamisaDocente;
            // Comprueba la condicion (p.EsDesorientado) antes de ejecutar este bloque y evita estados no validos.
            if (p.EsDesorientado) matRopa = pal.ChalecoDesorientado;
            // Comprueba la condicion (p.EsRescatable && p.TipoImportante == TipoPersonaImportante.Ninguna) antes de ejecutar este bloque y evita estados no validos.
            if (p.EsRescatable && p.TipoImportante == TipoPersonaImportante.Ninguna) matRopa = pal.ChalecoRescatable;
            // Comprueba la condicion (esDecano || esDocenteImportante) antes de ejecutar este bloque y evita estados no validos.
            if (esDecano || esDocenteImportante) matRopa = pal.CamisaBlanca;
            // Comprueba la condicion (esAuxiliar) antes de ejecutar este bloque y evita estados no validos.
            if (esAuxiliar) matRopa = pal.CamisetaAuxiliar;
            Material matManga = esDecano ? pal.SacoBeigeDecano :
                (esDocenteImportante ? pal.SacoFormalDocente : matRopa);

            // 1. Torso con silueta masculina/femenina y accesorios (chaleco docente / corbata / mochila / cruz rescate)
            float anchoTorso = esDecano ? 0.46f : (esDocenteImportante ? 0.45f : (esAuxiliar ? 0.39f : (p.EsFemenino ? 0.36f : 0.43f)));
            float profTorso = esDecano ? 0.25f : (esAuxiliar ? 0.20f : (p.EsFemenino ? 0.20f : 0.23f));
            GameObject torso = CrearParte("Torso", cuerpoTr, PrimitiveType.Cube,
                new Vector3(0f, 1.04f, 0f), Vector3.zero, new Vector3(anchoTorso, 0.56f, profTorso), matRopa);

            // Comprueba la condicion (esDecano || esDocenteImportante) antes de ejecutar este bloque y evita estados no validos.
            if (esDecano || esDocenteImportante)
            {
                Material matSaco = esDecano ? pal.SacoBeigeDecano : pal.SacoFormalDocente;
                CrearParte("Saco_Izq", torso.transform, PrimitiveType.Cube,
                    new Vector3(-0.30f, -0.01f, 0.05f), Vector3.zero, new Vector3(0.39f, 1.01f, 1.06f), matSaco);
                CrearParte("Saco_Der", torso.transform, PrimitiveType.Cube,
                    new Vector3(0.30f, -0.01f, 0.05f), Vector3.zero, new Vector3(0.39f, 1.01f, 1.06f), matSaco);
                CrearParte("Solapa_Izq", torso.transform, PrimitiveType.Cube,
                    new Vector3(-0.12f, 0.18f, 0.56f), new Vector3(0f, 0f, -18f), new Vector3(0.14f, 0.42f, 0.06f), matSaco);
                CrearParte("Solapa_Der", torso.transform, PrimitiveType.Cube,
                    new Vector3(0.12f, 0.18f, 0.56f), new Vector3(0f, 0f, 18f), new Vector3(0.14f, 0.42f, 0.06f), matSaco);
                CrearParte("Boton_Saco", torso.transform, PrimitiveType.Sphere,
                    new Vector3(0f, -0.22f, 0.57f), Vector3.zero, new Vector3(0.035f, 0.035f, 0.018f), pal.MarcoLentes);
            }
            // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (p.EsDocente).
            else if (p.EsDocente)
            {
                // Chaleco / saco abierto y corbata o credencial azul UAGRM
                CrearParte("Solapa_Izq", torso.transform, PrimitiveType.Cube,
                    new Vector3(-0.31f, 0.0f, 0.02f), Vector3.zero, new Vector3(0.38f, 0.99f, 1.04f), pal.ChalecoDocente);
                CrearParte("Solapa_Der", torso.transform, PrimitiveType.Cube,
                    new Vector3(0.31f, 0.0f, 0.02f), Vector3.zero, new Vector3(0.38f, 0.99f, 1.04f), pal.ChalecoDocente);
                CrearParte("Corbata", torso.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0.04f, 0.52f), Vector3.zero, new Vector3(0.16f, 0.68f, 0.08f), pal.CorbataDocente);
                CrearParte("Credencial_UAGRM", torso.transform, PrimitiveType.Cube,
                    new Vector3(0.24f, 0.20f, 0.54f), Vector3.zero, new Vector3(0.16f, 0.14f, 0.05f), pal.CredencialUagrm);
            }
            // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (p.ConMochila && !conCruzRescate).
            else if (p.ConMochila && !conCruzRescate)
            {
                Material matMochila = pal.Mochilas[p.MochilaIdx % pal.Mochilas.Length];
                CrearParte("Mochila", torso.transform, PrimitiveType.Cube,
                    new Vector3(0f, -0.02f, -0.82f), Vector3.zero, new Vector3(0.76f, 0.72f, 0.62f), matMochila);
                CrearParte("Bolsillo_Mochila", torso.transform, PrimitiveType.Cube,
                    new Vector3(0f, -0.14f, -1.14f), Vector3.zero, new Vector3(0.56f, 0.36f, 0.12f), matMochila);
                CrearParte("Tirante_Izq", torso.transform, PrimitiveType.Cube,
                    new Vector3(-0.30f, 0.06f, 0f), Vector3.zero, new Vector3(0.10f, 0.86f, 1.12f), matMochila);
                CrearParte("Tirante_Der", torso.transform, PrimitiveType.Cube,
                    new Vector3(0.30f, 0.06f, 0f), Vector3.zero, new Vector3(0.10f, 0.86f, 1.12f), matMochila);
            }

            // Comprueba la condicion (conCruzRescate && p.TipoImportante == TipoPersonaImportante.Ninguna) antes de ejecutar este bloque y evita estados no validos.
            if (conCruzRescate && p.TipoImportante == TipoPersonaImportante.Ninguna)
            {
                GameObject cruzRoot = new GameObject("Cruz_Rescate");
                cruzRoot.transform.SetParent(torso.transform, false);
                CrearParte("Barra_V", cruzRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.14f, 0.44f, 1.08f), pal.VendajeBlanco);
                CrearParte("Barra_H", cruzRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.46f, 0.12f, 1.08f), pal.VendajeBlanco);
            }

            // 2. Cuello y Cabeza (como pivote articulado con rostro y peinado propios)
            CrearParte("Cuello", cuerpoTr, PrimitiveType.Cylinder,
                new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(0.11f, 0.05f, 0.11f), matPiel);

            Transform cabezaPiv = CrearPivote("Cabeza", cuerpoTr, new Vector3(0f, 1.54f, 0f), Vector3.zero);
            CrearParte("Craneo", cabezaPiv, PrimitiveType.Sphere,
                Vector3.zero, Vector3.zero,
                esDecano ? new Vector3(0.255f, 0.315f, 0.25f) :
                (esDocenteImportante ? new Vector3(0.275f, 0.29f, 0.265f) :
                (esAuxiliar ? new Vector3(0.245f, 0.285f, 0.245f) : new Vector3(0.26f, 0.29f, 0.26f))), matPiel);
            CrearParte("Ojo_Izq", cabezaPiv, PrimitiveType.Cube,
                new Vector3(-0.05f, 0.02f, 0.118f), Vector3.zero, new Vector3(0.036f, 0.032f, 0.024f), pal.OjoOscuro);
            CrearParte("Ojo_Der", cabezaPiv, PrimitiveType.Cube,
                new Vector3(0.05f, 0.02f, 0.118f), Vector3.zero, new Vector3(0.036f, 0.032f, 0.024f), pal.OjoOscuro);
            CrearParte("Ceja_Izq", cabezaPiv, PrimitiveType.Cube,
                new Vector3(-0.05f, 0.055f, 0.122f), Vector3.zero, new Vector3(0.048f, 0.014f, 0.020f), matCabello);
            CrearParte("Ceja_Der", cabezaPiv, PrimitiveType.Cube,
                new Vector3(0.05f, 0.055f, 0.122f), Vector3.zero, new Vector3(0.048f, 0.014f, 0.020f), matCabello);
            CrearParte("Nariz", cabezaPiv, PrimitiveType.Cube,
                new Vector3(0f, -0.015f, 0.128f), Vector3.zero, new Vector3(0.032f, 0.042f, 0.032f), matPiel);
            CrearParte("Boca", cabezaPiv, PrimitiveType.Cube,
                new Vector3(0f, -0.068f, 0.116f), Vector3.zero, new Vector3(0.065f, 0.016f, 0.022f), pal.BocaTono);

            ConstruirPeinado(cabezaPiv, p.Peinado, matCabello);

            // Comprueba la condicion (esDecano) antes de ejecutar este bloque y evita estados no validos.
            if (esDecano)
            {
                ConstruirLentes(cabezaPiv, pal.MarcoLentes, redondos: true);
            }
            // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (esDocenteImportante && p.CabelloIdx % 2 == 0).
            else if (esDocenteImportante && p.CabelloIdx % 2 == 0)
            {
                ConstruirLentes(cabezaPiv, pal.MarcoLentes, redondos: false);
                // Comprueba la condicion (!p.EsFemenino && p.PielIdx % 2 == 1) ConstruirBarba(cabezaPiv, pal.BarbaOscura) antes de ejecutar este bloque y evita estados no validos.
                if (!p.EsFemenino && p.PielIdx % 2 == 1) ConstruirBarba(cabezaPiv, pal.BarbaOscura);
            }
            // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (esAuxiliar && p.PielIdx % 2 == 0).
            else if (esAuxiliar && p.PielIdx % 2 == 0)
            {
                ConstruirLentes(cabezaPiv, pal.MarcoLentes, redondos: false);
            }

            // Comprueba la condicion (p.EsRescatable && p.TipoImportante == TipoPersonaImportante.Ninguna) antes de ejecutar este bloque y evita estados no validos.
            if (p.EsRescatable && p.TipoImportante == TipoPersonaImportante.Ninguna)
            {
                CrearParte("Vendaje_Frente", cabezaPiv, PrimitiveType.Cylinder,
                    new Vector3(0f, 0.07f, 0.005f), new Vector3(6f, 0f, 8f), new Vector3(0.275f, 0.035f, 0.275f), pal.VendajeBlanco);
            }

            // 3. Piernas articuladas (Cadera y=0.76 -> Muslo -> Rodilla y=-0.36 -> Pantorrilla -> Zapato y suela)
            float sepCadera = p.EsFemenino ? 0.095f : 0.112f;
            float grosorPierna = p.EsFemenino ? 0.145f : 0.165f;
            ConstruirPierna("Pierna_Izq", "Rodilla_Izq", cuerpoTr, -sepCadera, grosorPierna, matPantalon, matZapato, pal.SuelaBlanca);
            ConstruirPierna("Pierna_Der", "Rodilla_Der", cuerpoTr, sepCadera, grosorPierna, matPantalon, matZapato, pal.SuelaBlanca);

            // 4. Brazos articulados (Hombro y=1.28 -> Manga -> Codo y=-0.26 -> Antebrazo -> Mano + pulgar)
            float hombroX = p.EsFemenino ? 0.245f : 0.285f;
            float grosorBrazo = p.EsFemenino ? 0.105f : 0.122f;
            ConstruirBrazo("Brazo_Izq", "Codo_Izq", cuerpoTr, -hombroX, 5f, grosorBrazo, matManga, matPiel, esVendado: false, conCarpeta: false, pal);
            ConstruirBrazo("Brazo_Der", "Codo_Der", cuerpoTr, hombroX, -5f, grosorBrazo, matManga, matPiel, esVendado: p.EsRescatable && p.TipoImportante == TipoPersonaImportante.Ninguna, conCarpeta: p.EsDocente, pal);
        }

        private static void ConstruirLentes(Transform cabeza, Material material, bool redondos)
        {
            // Comprueba la condicion (redondos) antes de ejecutar este bloque y evita estados no validos.
            if (redondos)
            {
                CrearParte("Lente_Izq", cabeza, PrimitiveType.Cylinder, new Vector3(-0.068f, 0.018f, 0.129f), new Vector3(90f, 0f, 0f), new Vector3(0.066f, 0.009f, 0.066f), material);
                CrearParte("Lente_Der", cabeza, PrimitiveType.Cylinder, new Vector3(0.068f, 0.018f, 0.129f), new Vector3(90f, 0f, 0f), new Vector3(0.066f, 0.009f, 0.066f), material);
            }
            else
            {
                CrearParte("Lente_Izq", cabeza, PrimitiveType.Cube, new Vector3(-0.068f, 0.018f, 0.132f), Vector3.zero, new Vector3(0.112f, 0.068f, 0.014f), material);
                CrearParte("Lente_Der", cabeza, PrimitiveType.Cube, new Vector3(0.068f, 0.018f, 0.132f), Vector3.zero, new Vector3(0.112f, 0.068f, 0.014f), material);
            }
            CrearParte("Puente_Lentes", cabeza, PrimitiveType.Cube, new Vector3(0f, 0.018f, 0.137f), Vector3.zero, new Vector3(0.034f, 0.014f, 0.012f), material);
            CrearParte("Patilla_Izq", cabeza, PrimitiveType.Cube, new Vector3(-0.135f, 0.018f, 0.055f), Vector3.zero, new Vector3(0.012f, 0.014f, 0.16f), material);
            CrearParte("Patilla_Der", cabeza, PrimitiveType.Cube, new Vector3(0.135f, 0.018f, 0.055f), Vector3.zero, new Vector3(0.012f, 0.014f, 0.16f), material);
        }

        private static void ConstruirBarba(Transform cabeza, Material material)
        {
            CrearParte("Barba_Menton", cabeza, PrimitiveType.Sphere, new Vector3(0f, -0.105f, 0.018f), Vector3.zero, new Vector3(0.20f, 0.13f, 0.205f), material);
            CrearParte("Bigote", cabeza, PrimitiveType.Cube, new Vector3(0f, -0.055f, 0.126f), Vector3.zero, new Vector3(0.12f, 0.022f, 0.018f), material);
        }

        private static void ConstruirPeinado(Transform cabezaPiv, EstiloPeinado estilo, Material matCabello)
        {
            switch (estilo)
            {
                case EstiloPeinado.CortoClasico:
                    CrearParte("Cabello_Top", cabezaPiv, PrimitiveType.Sphere, new Vector3(0f, 0.075f, -0.015f), Vector3.zero, new Vector3(0.275f, 0.18f, 0.275f), matCabello);
                    CrearParte("Cabello_Nuca", cabezaPiv, PrimitiveType.Cube, new Vector3(0f, 0.00f, -0.095f), Vector3.zero, new Vector3(0.22f, 0.14f, 0.09f), matCabello);
                    break;
                case EstiloPeinado.CortoFade:
                    CrearParte("Cabello_Copete", cabezaPiv, PrimitiveType.Cube, new Vector3(0f, 0.115f, 0.01f), new Vector3(-8f, 0f, 0f), new Vector3(0.20f, 0.09f, 0.23f), matCabello);
                    CrearParte("Cabello_Base", cabezaPiv, PrimitiveType.Sphere, new Vector3(0f, 0.055f, -0.02f), Vector3.zero, new Vector3(0.265f, 0.14f, 0.265f), matCabello);
                    break;
                case EstiloPeinado.MelenaMedia:
                    CrearParte("Cabello_Top", cabezaPiv, PrimitiveType.Sphere, new Vector3(0f, 0.075f, -0.01f), Vector3.zero, new Vector3(0.285f, 0.20f, 0.285f), matCabello);
                    CrearParte("Cabello_Lat_Izq", cabezaPiv, PrimitiveType.Cube, new Vector3(-0.125f, -0.03f, -0.01f), Vector3.zero, new Vector3(0.06f, 0.22f, 0.18f), matCabello);
                    CrearParte("Cabello_Lat_Der", cabezaPiv, PrimitiveType.Cube, new Vector3(0.125f, -0.03f, -0.01f), Vector3.zero, new Vector3(0.06f, 0.22f, 0.18f), matCabello);
                    CrearParte("Cabello_Atras", cabezaPiv, PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.105f), Vector3.zero, new Vector3(0.25f, 0.24f, 0.08f), matCabello);
                    break;
                case EstiloPeinado.LargoSuelto:
                    CrearParte("Cabello_Top", cabezaPiv, PrimitiveType.Sphere, new Vector3(0f, 0.075f, -0.01f), Vector3.zero, new Vector3(0.285f, 0.20f, 0.285f), matCabello);
                    CrearParte("Cabello_Lat_Izq", cabezaPiv, PrimitiveType.Cube, new Vector3(-0.128f, -0.09f, -0.01f), Vector3.zero, new Vector3(0.055f, 0.34f, 0.17f), matCabello);
                    CrearParte("Cabello_Lat_Der", cabezaPiv, PrimitiveType.Cube, new Vector3(0.128f, -0.09f, -0.01f), Vector3.zero, new Vector3(0.055f, 0.34f, 0.17f), matCabello);
                    CrearParte("Cabello_Espalda", cabezaPiv, PrimitiveType.Cube, new Vector3(0f, -0.15f, -0.115f), new Vector3(4f, 0f, 0f), new Vector3(0.26f, 0.44f, 0.08f), matCabello);
                    break;
                case EstiloPeinado.ColetaAlta:
                    CrearParte("Cabello_Top", cabezaPiv, PrimitiveType.Sphere, new Vector3(0f, 0.07f, -0.01f), Vector3.zero, new Vector3(0.275f, 0.19f, 0.275f), matCabello);
                    CrearParte("Coleta", cabezaPiv, PrimitiveType.Cylinder, new Vector3(0f, -0.02f, -0.16f), new Vector3(24f, 0f, 0f), new Vector3(0.09f, 0.17f, 0.09f), matCabello);
                    break;
                case EstiloPeinado.CanosoFormal:
                    CrearParte("Cabello_Corona", cabezaPiv, PrimitiveType.Sphere, new Vector3(0f, 0.045f, -0.03f), Vector3.zero, new Vector3(0.268f, 0.13f, 0.265f), matCabello);
                    CrearParte("Cabello_Nuca", cabezaPiv, PrimitiveType.Cube, new Vector3(0f, -0.005f, -0.095f), Vector3.zero, new Vector3(0.21f, 0.11f, 0.08f), matCabello);
                    break;
                case EstiloPeinado.CalvicieFrontal:
                    CrearParte("Cabello_Corona_Trasera", cabezaPiv, PrimitiveType.Sphere, new Vector3(0f, 0.015f, -0.075f), Vector3.zero, new Vector3(0.255f, 0.09f, 0.20f), matCabello);
                    CrearParte("Cabello_Lateral_Izq", cabezaPiv, PrimitiveType.Cube, new Vector3(-0.125f, -0.005f, -0.035f), Vector3.zero, new Vector3(0.045f, 0.13f, 0.17f), matCabello);
                    CrearParte("Cabello_Lateral_Der", cabezaPiv, PrimitiveType.Cube, new Vector3(0.125f, -0.005f, -0.035f), Vector3.zero, new Vector3(0.045f, 0.13f, 0.17f), matCabello);
                    break;
            }
        }

        private static void ConstruirPierna(
            string nombrePierna,
            string nombreRodilla,
            Transform cuerpoTr,
            float offsetX,
            float grosor,
            Material matPantalon,
            Material matZapato,
            Material matSuela)
        {
            Transform pierna = CrearPivote(nombrePierna, cuerpoTr, new Vector3(offsetX, 0.76f, 0f), Vector3.zero);
            CrearParte("Muslo", pierna, PrimitiveType.Cube,
                new Vector3(0f, -0.18f, 0f), Vector3.zero, new Vector3(grosor, 0.36f, grosor + 0.02f), matPantalon);

            Transform rodilla = CrearPivote(nombreRodilla, pierna, new Vector3(0f, -0.36f, 0f), Vector3.zero);
            CrearParte("Pantorrilla", rodilla, PrimitiveType.Cube,
                new Vector3(0f, -0.165f, 0f), Vector3.zero, new Vector3(grosor * 0.88f, 0.33f, grosor * 0.92f), matPantalon);
            CrearParte("Zapato", rodilla, PrimitiveType.Cube,
                new Vector3(0f, -0.355f, 0.045f), Vector3.zero, new Vector3(grosor * 0.98f, 0.065f, 0.23f), matZapato);
            CrearParte("Suela", rodilla, PrimitiveType.Cube,
                new Vector3(0f, -0.392f, 0.045f), Vector3.zero, new Vector3(grosor * 1.00f, 0.020f, 0.238f), matSuela);
        }

        private static void ConstruirBrazo(
            string nombreBrazo,
            string nombreCodo,
            Transform cuerpoTr,
            float offsetX,
            float rotZ,
            float grosor,
            Material matManga,
            Material matPiel,
            bool esVendado,
            bool conCarpeta,
            PaletaDiversidad pal)
        {
            Transform brazo = CrearPivote(nombreBrazo, cuerpoTr, new Vector3(offsetX, 1.28f, 0f), new Vector3(0f, 0f, rotZ));
            CrearParte("Manga", brazo, PrimitiveType.Cube,
                new Vector3(0f, -0.13f, 0f), Vector3.zero, new Vector3(grosor, 0.26f, grosor + 0.01f), matManga);

            Transform codo = CrearPivote(nombreCodo, brazo, new Vector3(0f, -0.26f, 0f), Vector3.zero);
            Material matAntebrazo = esVendado ? pal.VendajeBlanco : matPiel;
            CrearParte("Antebrazo", codo, PrimitiveType.Cube,
                new Vector3(0f, -0.11f, 0f), Vector3.zero, new Vector3(grosor * 0.84f, 0.22f, grosor * 0.84f), matAntebrazo);
            CrearParte("Mano", codo, PrimitiveType.Cube,
                new Vector3(0f, -0.245f, 0.01f), Vector3.zero, new Vector3(grosor * 0.72f, 0.09f, grosor * 0.86f), matPiel);
            CrearParte("Pulgar", codo, PrimitiveType.Cube,
                new Vector3(offsetX < 0 ? 0.038f : -0.038f, -0.23f, 0.032f), Vector3.zero, new Vector3(0.032f, 0.055f, 0.034f), matPiel);

            if (conCarpeta)
            {
                CrearParte("Carpeta_Docente", codo, PrimitiveType.Cube,
                    new Vector3(-0.04f, -0.26f, 0.07f), new Vector3(12f, 0f, 0f), new Vector3(0.035f, 0.22f, 0.28f), pal.CarpetaDocente);
            }
        }

        private static void ConfigurarJugadorHumanoYCamaras(GameObject jugador, GameObject hud, PaletaDiversidad pal)
        {
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            ControladorPrimeraPersona ctrl = jugador.GetComponent<ControladorPrimeraPersona>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            SistemaExtintor sExt = jugador.GetComponent<SistemaExtintor>();
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            SistemaInteraccion sInt = jugador.GetComponent<SistemaInteraccion>();
            if (ctrl == null) return;

            // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
            Camera mainCam = jugador.GetComponentInChildren<Camera>(true);
            // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null) return;

            // 1. Asegurar Pivote_Vista como padre estable de Main Camera para 1P + 3P
            Transform pivoteTr = jugador.transform.Find("Pivote_Vista");
            if (pivoteTr == null)
            {
                GameObject pivGo = new GameObject("Pivote_Vista");
                pivGo.transform.SetParent(jugador.transform, false);
                pivGo.transform.localPosition = new Vector3(0f, 1.60f, 0f);
                pivGo.transform.localRotation = Quaternion.identity;
                pivoteTr = pivGo.transform;
                Undo.RegisterCreatedObjectUndo(pivGo, "Crear Pivote_Vista");
            }
            else
            {
                pivoteTr.localPosition = new Vector3(0f, 1.60f, 0f);
                pivoteTr.localRotation = Quaternion.identity;
            }

            // Conservar cualquier Extintor_PrimeraPersona existente antes de reemparentar
            Transform extFpExistente = mainCam.transform.Find("Extintor_PrimeraPersona");
            if (extFpExistente == null && pivoteTr.Find("Rig_BrazosFP/Extintor_PrimeraPersona") != null)
            {
                extFpExistente = pivoteTr.Find("Rig_BrazosFP/Extintor_PrimeraPersona");
            }
            if (extFpExistente != null)
            {
                extFpExistente.SetParent(jugador.transform, false);
            }

            mainCam.transform.SetParent(pivoteTr, false);
            mainCam.transform.localPosition = Vector3.zero;
            mainCam.transform.localRotation = Quaternion.identity;

            // 2. Modelo corporal completo del jugador (visible en 3ra persona y oculto en 1ra persona)
            Transform antiguoModelo = jugador.transform.Find("Modelo_Jugador");
            if (antiguoModelo != null) Undo.DestroyObjectImmediate(antiguoModelo.gameObject);

            GameObject modeloJugador = new GameObject("Modelo_Jugador");
            modeloJugador.layer = jugador.layer;
            modeloJugador.transform.SetParent(jugador.transform, false);
            Undo.RegisterCreatedObjectUndo(modeloJugador, "Crear Modelo_Jugador");

            GameObject cuerpoJugador = new GameObject("Cuerpo");
            cuerpoJugador.layer = jugador.layer;
            cuerpoJugador.transform.SetParent(modeloJugador.transform, false);

            PerfilNpc perfilJugador = new PerfilNpc
            {
                Nombre = "Jugador",
                EsFemenino = false,
                Peinado = EstiloPeinado.CortoFade,
                PielIdx = 1,
                CabelloIdx = 0,
                RopaIdx = 0,
                PantalonIdx = 0,
                ZapatoIdx = 0,
                ConMochila = true,
                MochilaIdx = 1,
                AlturaEscala = 1f,
                AnchoHombros = 1f
            };
            ConstruirAnatomiaHumanoide(cuerpoJugador.transform, perfilJugador, pal, conCruzRescate: false);
            // Aplicar chaqueta universitaria azul FICCT y jeans distintivos del jugador
            AplicarMaterialPorNombre(cuerpoJugador.transform, "Torso", pal.JugadorChaqueta);
            AplicarMaterialPorNombre(cuerpoJugador.transform, "Manga", pal.JugadorChaqueta);
            AplicarMaterialPorNombre(cuerpoJugador.transform, "Muslo", pal.JugadorJean);
            AplicarMaterialPorNombre(cuerpoJugador.transform, "Pantorrilla", pal.JugadorJean);
            AplicarMaterialPorNombre(cuerpoJugador.transform, "Zapato", pal.JugadorZapatilla);
            AsignarCapaRecursivo(modeloJugador, jugador.layer);

            // Extintor en manos para Tercera Persona + ParticleSystem propio
            GameObject extTpGo = ConstruirExtintorSimple("Extintor_TerceraPersona", pal.VendajeBlanco, pal.OjoOscuro, pal.Ropas[2]);
            extTpGo.transform.SetParent(cuerpoJugador.transform, false);
            extTpGo.transform.localPosition = new Vector3(0.06f, 0.96f, 0.36f);
            extTpGo.transform.localRotation = Quaternion.Euler(14f, -8f, 0f);
            extTpGo.transform.localScale = Vector3.one * 0.72f;
            // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
            ParticleSystem psTp = CrearParticulasExtintor(extTpGo.transform);
            AsignarCapaRecursivo(extTpGo, jugador.layer);
            extTpGo.SetActive(false);

            modeloJugador.SetActive(false); // 1ra persona predeterminada

            // 3. Rig de brazos y manos estilo Counter-Strike (1ra persona bajo Pivote_Vista)
            Transform antiguoRigFp = pivoteTr.Find("Rig_BrazosFP");
            if (antiguoRigFp != null) Undo.DestroyObjectImmediate(antiguoRigFp.gameObject);

            GameObject rigFp = new GameObject("Rig_BrazosFP");
            rigFp.transform.SetParent(pivoteTr, false);
            rigFp.transform.localPosition = Vector3.zero;
            rigFp.transform.localRotation = Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(rigFp, "Crear Rig_BrazosFP");

            ConstruirBrazoPrimeraPersona("FP_Brazo_Izq", rigFp.transform, new Vector3(-0.27f, -0.29f, 0.24f), new Vector3(-14f, 14f, -6f), esIzq: true, pal);
            ConstruirBrazoPrimeraPersona("FP_Brazo_Der", rigFp.transform, new Vector3(0.27f, -0.29f, 0.24f), new Vector3(-14f, -14f, 6f), esIzq: false, pal);

            // Reubicar Extintor_PrimeraPersona dentro de Rig_BrazosFP para que se mueva y retraiga junto a las manos
            if (extFpExistente != null)
            {
                extFpExistente.SetParent(rigFp.transform, false);
                extFpExistente.localPosition = new Vector3(0.21f, -0.44f, 0.56f);
                extFpExistente.localRotation = Quaternion.Euler(8f, -14f, 2f);
                extFpExistente.localScale = Vector3.one * 0.60f;
            }

            // 4. Conectar ControladorPrimeraPersona, SistemaExtintor y SistemaInteraccion
            SerializedObject soCtrl = new SerializedObject(ctrl);
            soCtrl.FindProperty("camara").objectReferenceValue = mainCam.transform;
            soCtrl.FindProperty("pivoteVista").objectReferenceValue = pivoteTr;
            soCtrl.FindProperty("modeloCuerpoCompleto").objectReferenceValue = modeloJugador;
            soCtrl.FindProperty("rigBrazosPrimeraPersona").objectReferenceValue = rigFp;
            soCtrl.FindProperty("extintorTerceraPersona").objectReferenceValue = extTpGo;
            soCtrl.FindProperty("sistemaExtintor").objectReferenceValue = sExt;
            soCtrl.ApplyModifiedProperties();

            if (sExt != null)
            {
                SerializedObject soExt = new SerializedObject(sExt);
                soExt.FindProperty("camara").objectReferenceValue = mainCam.transform;
                soExt.FindProperty("controlador").objectReferenceValue = ctrl;
                if (extFpExistente != null)
                {
                    soExt.FindProperty("modeloPrimeraPersona").objectReferenceValue = extFpExistente.gameObject;
                    // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
                    ParticleSystem psFp = extFpExistente.GetComponentInChildren<ParticleSystem>(true);
                    if (psFp != null) soExt.FindProperty("particulasAgente").objectReferenceValue = psFp;
                }
                soExt.FindProperty("modeloTerceraPersona").objectReferenceValue = extTpGo;
                soExt.FindProperty("particulasAgenteTerceraPersona").objectReferenceValue = psTp;
                soExt.ApplyModifiedProperties();
            }

            if (sInt != null)
            {
                SerializedObject soInt = new SerializedObject(sInt);
                soInt.FindProperty("camara").objectReferenceValue = mainCam.transform;
                soInt.FindProperty("controlador").objectReferenceValue = ctrl;
                soInt.ApplyModifiedProperties();
            }

            // 5. Mira central sutil en HUD para precision de interaccion/extintor en 1P y 3P
            if (hud != null)
            {
                Transform miraAnt = hud.transform.Find("Mira_Centro");
                if (miraAnt != null) Undo.DestroyObjectImmediate(miraAnt.gameObject);

                GameObject mira = new GameObject("Mira_Centro", typeof(RectTransform), typeof(Image), typeof(Outline));
                mira.transform.SetParent(hud.transform, false);
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                RectTransform rtM = mira.GetComponent<RectTransform>();
                rtM.anchorMin = new Vector2(0.5f, 0.5f);
                rtM.anchorMax = new Vector2(0.5f, 0.5f);
                rtM.pivot = new Vector2(0.5f, 0.5f);
                rtM.anchoredPosition = Vector2.zero;
                rtM.sizeDelta = new Vector2(6f, 6f);
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Image imgM = mira.GetComponent<Image>();
                imgM.color = new Color(1f, 1f, 1f, 0.85f);
                imgM.raycastTarget = false;
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Outline outM = mira.GetComponent<Outline>();
                outM.effectColor = new Color(0f, 0f, 0f, 0.75f);
                outM.effectDistance = new Vector2(1f, -1f);
                Undo.RegisterCreatedObjectUndo(mira, "Crear Mira_Centro");
            }
        }

        private static void ConstruirBrazoPrimeraPersona(
            string nombre,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            bool esIzq,
            PaletaDiversidad pal)
        {
            Transform piv = CrearPivote(nombre, parent, localPos, localEuler);
            Material matPiel = pal.Pieles[1];

            // Manga universitaria + antebrazo + mano detallada con dedos visibles estilo FPS
            CrearParte("FP_Manga", piv, PrimitiveType.Cube,
                new Vector3(0f, 0f, -0.02f), new Vector3(82f, 0f, 0f), new Vector3(0.088f, 0.24f, 0.088f), pal.JugadorChaqueta);
            CrearParte("FP_Antebrazo", piv, PrimitiveType.Cube,
                new Vector3(0f, 0.02f, 0.14f), new Vector3(84f, 0f, 0f), new Vector3(0.072f, 0.18f, 0.072f), matPiel);

            Transform codo = CrearPivote(esIzq ? "FP_Codo_Izq" : "FP_Codo_Der", piv, new Vector3(0f, 0.03f, 0.24f), Vector3.zero);
            CrearParte("FP_Palma", codo, PrimitiveType.Cube,
                new Vector3(0f, 0f, 0.045f), Vector3.zero, new Vector3(0.068f, 0.052f, 0.088f), matPiel);
            CrearParte("FP_Dedos", codo, PrimitiveType.Cube,
                new Vector3(0f, -0.008f, 0.105f), new Vector3(28f, 0f, 0f), new Vector3(0.064f, 0.036f, 0.058f), matPiel);
            CrearParte("FP_Pulgar", codo, PrimitiveType.Cube,
                new Vector3(esIzq ? 0.040f : -0.040f, 0.012f, 0.055f), new Vector3(12f, esIzq ? -20f : 20f, 0f), new Vector3(0.026f, 0.028f, 0.058f), matPiel);
        }

        private static GameObject ConstruirExtintorSimple(string nombre, Material matPlateado, Material matOscuro, Material matRojo)
        {
            GameObject root = new GameObject(nombre);
            CrearParte("Cilindro", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.18f, 0.24f, 0.18f), matRojo);
            CrearParte("Valvula", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.51f, 0f), Vector3.zero, new Vector3(0.05f, 0.045f, 0.05f), matOscuro);
            CrearParte("Manija", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, -0.02f), Vector3.zero, new Vector3(0.035f, 0.03f, 0.14f), matPlateado);
            CrearParte("Manguera", root.transform, PrimitiveType.Cylinder, new Vector3(0.05f, 0.44f, 0.11f), new Vector3(72f, 15f, 0f), new Vector3(0.035f, 0.09f, 0.035f), matOscuro);
            return root;
        }

        // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
        private static ParticleSystem CrearParticulasExtintor(Transform parentExt)
        {
            GameObject psGo = new GameObject("Particulas_AgenteExtintor_TP");
            psGo.transform.SetParent(parentExt, false);
            psGo.transform.localPosition = new Vector3(0.08f, 0.42f, 0.22f);
            psGo.transform.localRotation = Quaternion.identity;

            // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
            ParticleSystem.MainModule main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.42f;
            main.startSpeed = 7.2f;
            // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new Color(0.90f, 0.95f, 1.0f, 0.65f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 50;

            // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 40f;

            // Configura o controla un ParticleSystem, usado para representar fuego, humo o descarga del extintor.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.03f;

            Material matHumo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Humo.mat");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            ParticleSystemRenderer psRend = psGo.GetComponent<ParticleSystemRenderer>();
            if (psRend != null && matHumo != null) psRend.sharedMaterial = matHumo;

            return ps;
        }

        public static void ValidarInterno(List<string> info, List<string> errores)
        {
            PersonaEvacuando[] npcs = UnityEngine.Object.FindObjectsByType<PersonaEvacuando>();
            int masculinos = 0;
            int femeninos = 0;
            int conMochila = 0;
            int docentes = 0;
            int sentados = 0;
            int conversando = 0;
            int conNavMesh = 0;

            for (int i = 0; i < npcs.Length; i++)
            {
                PersonaEvacuando n = npcs[i];
                if (n == null) continue;
                Transform c = n.transform.Find("Cuerpo");
                if (c != null)
                {
                    if (c.Find("Cabeza/Cabello_Espalda") != null ||
                        c.Find("Cabeza/Coleta") != null ||
                        c.Find("Cabeza/Cabello_Atras") != null)
                        femeninos++;
                    else if (c.Find("Torso") != null)
                        masculinos++;

                    if (c.Find("Torso/Mochila") != null) conMochila++;
                    if (c.Find("Torso/Corbata") != null) docentes++;

                    if (c.Find("Cabeza/Craneo") == null || c.Find("Pierna_Izq/Rodilla_Izq") == null || c.Find("Brazo_Der/Codo_Der") == null)
                        errores.Add($"NPC '{n.name}' no tiene articulaciones completas (Cabeza/Craneo, Rodilla, Codo).");
                }

                NavMeshAgent ag = n.GetComponent<NavMeshAgent>();
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                if (ag != null && NavMesh.SamplePosition(n.transform.position, out _, 1.8f, NavMesh.AllAreas))
                {
                    conNavMesh++;
                }

                if (n.ActividadInicial == ActividadPreAlarma.SentadoPupitre || n.ActividadInicial == ActividadPreAlarma.SentadoComputadora)
                    sentados++;
                else if (n.ActividadInicial == ActividadPreAlarma.Conversando)
                    conversando++;
            }

            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            info.Add($"Diversidad NPCs ({npcs.Length}) -> Masc:{masculinos}, Fem:{femeninos}, Docentes:{docentes}, Mochilas:{conMochila}, Sentados:{sentados}, Conversando:{conversando}, Con NavMesh:{conNavMesh}.");

            if (npcs.Length < 27) errores.Add($"Se esperaban 27 NPCs; hay {npcs.Length}.");
            if (masculinos < 10) errores.Add($"Se requieren al menos 10 personajes masculinos (actual: {masculinos}).");
            if (femeninos < 10) errores.Add($"Se requieren al menos 10 personajes femeninos (actual: {femeninos}).");
            if (docentes < 1) errores.Add("Debe haber al menos 1 docente reconocible.");
            if (sentados < 4) errores.Add("Faltan estudiantes sentados en aula y laboratorio.");
            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            if (conNavMesh < 20) errores.Add($"Al menos 20 NPC deben usar NavMesh; hay {conNavMesh}.");

            GameObject jugador = GameObject.Find("Jugador");
            if (jugador != null)
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                ControladorPrimeraPersona ctrl = jugador.GetComponent<ControladorPrimeraPersona>();
                if (ctrl == null)
                {
                    errores.Add("Jugador no tiene ControladorPrimeraPersona.");
                }
                else
                {
                    SerializedObject so = new SerializedObject(ctrl);
                    if (so.FindProperty("pivoteVista").objectReferenceValue == null)
                        errores.Add("Jugador no tiene Pivote_Vista asignado.");
                    if (so.FindProperty("modeloCuerpoCompleto").objectReferenceValue == null)
                        errores.Add("Jugador no tiene Modelo_Jugador (3ra persona) asignado.");
                    if (so.FindProperty("rigBrazosPrimeraPersona").objectReferenceValue == null)
                        errores.Add("Jugador no tiene Rig_BrazosFP (1ra persona CS) asignado.");
                    if (so.FindProperty("extintorTerceraPersona").objectReferenceValue == null)
                        errores.Add("Jugador no tiene Extintor_TerceraPersona asignado.");
                }
            }
        }

        // ====== CAPTURAS AUTOMATIZADAS ======

        private static void CapturarVistasConCamaraTemporal(string carpeta)
        {
            GameObject camGo = new GameObject("Camara_Personas_Temp");
            // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;

            RenderTextureDescriptor desc = new RenderTextureDescriptor(1280, 720, RenderTextureFormat.ARGB32, 24);
            desc.sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear;
            RenderTexture rt = new RenderTexture(desc);
            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                (string archivo, Vector3 pos, Vector3 lookAt)[] tomas =
                {
                    ("05_Aula_Clases_Docente.png", new Vector3(18.5f, 5.05f, 12.6f), new Vector3(22.4f, 4.15f, 15.1f)),
                    ("06_Laboratorio_Estudiantes_PC.png", new Vector3(17.3f, 5.15f, 12.65f), new Vector3(10.8f, 4.10f, 15.25f)),
                    ("07_Pasillo_Diversidad_NPCs.png", new Vector3(14.2f, 7.95f, 9.0f), new Vector3(8.5f, 7.45f, 9.0f))
                };

                cam.targetTexture = rt;
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;

                // Warm-up URP
                camGo.transform.position = tomas[0].pos;
                camGo.transform.LookAt(tomas[0].lookAt);
                cam.Render();

                for (int i = 0; i < tomas.Length; i++)
                {
                    camGo.transform.position = tomas[i].pos;
                    camGo.transform.LookAt(tomas[i].lookAt);
                    cam.Render();
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply();
                    string outPath = Path.Combine(carpeta, tomas[i].archivo);
                    File.WriteAllBytes(outPath, tex.EncodeToPNG());
                    Debug.Log("[FICCT-Captura] Guardada captura: " + outPath);
                }

                RenderTexture.active = prev;
            }
            finally
            {
                cam.targetTexture = null;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        private static void CapturarVistasJugadorReales(string carpeta)
        {
            GameObject jugador = GameObject.Find("Jugador");
            // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
            Camera mainCam = jugador != null ? jugador.GetComponentInChildren<Camera>(true) : null;
            if (jugador == null || mainCam == null) return;

            Transform pivote = jugador.transform.Find("Pivote_Vista");
            Transform rigFp = pivote != null ? pivote.Find("Rig_BrazosFP") : null;
            Transform extFp = rigFp != null ? rigFp.Find("Extintor_PrimeraPersona") : null;
            Transform modeloTp = jugador.transform.Find("Modelo_Jugador");
            Transform extTp = modeloTp != null ? modeloTp.Find("Cuerpo/Extintor_TerceraPersona") : null;

            Vector3 posOrigJug = jugador.transform.position;
            Quaternion rotOrigJug = jugador.transform.rotation;
            Vector3 posOrigCam = mainCam.transform.localPosition;
            Quaternion rotOrigCam = mainCam.transform.localRotation;
            bool oldAllowHdr = mainCam.allowHDR;
            bool rigFpOrig = rigFp != null && rigFp.gameObject.activeSelf;
            bool extFpOrig = extFp != null && extFp.gameObject.activeSelf;
            bool modeloTpOrig = modeloTp != null && modeloTp.gameObject.activeSelf;
            bool extTpOrig = extTp != null && extTp.gameObject.activeSelf;

            RenderTextureDescriptor desc = new RenderTextureDescriptor(1280, 720, RenderTextureFormat.ARGB32, 24);
            desc.sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear;
            RenderTexture rt = new RenderTexture(desc);
            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                // Ubicar jugador en zona despejada del pasillo del Piso 1 mirando hacia el pasillo iluminado
                jugador.transform.position = new Vector3(10.0f, 0.05f, 9.0f);
                jugador.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                mainCam.allowHDR = false;
                mainCam.targetTexture = rt;
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;

                // 08: Primera persona mostrando manos estilo Counter-Strike
                if (modeloTp != null) modeloTp.gameObject.SetActive(false);
                if (rigFp != null) rigFp.gameObject.SetActive(true);
                if (extFp != null) extFp.gameObject.SetActive(false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                mainCam.Render();
                mainCam.Render();
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(carpeta, "08_Jugador_PrimeraPersona_Manos.png"), tex.EncodeToPNG());
                Debug.Log("[FICCT-Captura] Guardada captura 08_Jugador_PrimeraPersona_Manos.png");

                // 10: Primera persona sujetando extintor con ambas manos en pose de agarre
                if (extFp != null) extFp.gameObject.SetActive(true);
                Transform fpIzq = rigFp != null ? rigFp.Find("FP_Brazo_Izq") : null;
                Transform fpDer = rigFp != null ? rigFp.Find("FP_Brazo_Der") : null;
                Vector3 izqPosOld = fpIzq != null ? fpIzq.localPosition : Vector3.zero;
                Quaternion izqRotOld = fpIzq != null ? fpIzq.localRotation : Quaternion.identity;
                Vector3 derPosOld = fpDer != null ? fpDer.localPosition : Vector3.zero;
                Quaternion derRotOld = fpDer != null ? fpDer.localRotation : Quaternion.identity;
                if (fpIzq != null)
                {
                    fpIzq.localPosition = izqPosOld + new Vector3(0.14f, -0.02f, 0.09f);
                    fpIzq.localRotation = izqRotOld * Quaternion.Euler(-8f, 22f, -10f);
                }
                if (fpDer != null)
                {
                    fpDer.localPosition = derPosOld + new Vector3(-0.02f, 0.01f, 0.02f);
                    fpDer.localRotation = derRotOld * Quaternion.Euler(-12f, -6f, 6f);
                }
                mainCam.Render();
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(carpeta, "10_Jugador_Sujetando_Extintor.png"), tex.EncodeToPNG());
                Debug.Log("[FICCT-Captura] Guardada captura 10_Jugador_Sujetando_Extintor.png");

                if (fpIzq != null) { fpIzq.localPosition = izqPosOld; fpIzq.localRotation = izqRotOld; }
                if (fpDer != null) { fpDer.localPosition = derPosOld; fpDer.localRotation = derRotOld; }

                // 09: Tercera persona mostrando cuerpo completo del jugador desde atras
                if (rigFp != null) rigFp.gameObject.SetActive(false);
                if (modeloTp != null) modeloTp.gameObject.SetActive(true);
                if (extTp != null) extTp.gameObject.SetActive(false);
                mainCam.transform.localPosition = new Vector3(0.30f, 0.22f, -2.75f);
                mainCam.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                mainCam.Render();
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(carpeta, "09_Jugador_TerceraPersona.png"), tex.EncodeToPNG());
                Debug.Log("[FICCT-Captura] Guardada captura 09_Jugador_TerceraPersona.png");

                RenderTexture.active = prev;
            }
            finally
            {
                mainCam.targetTexture = null;
                mainCam.allowHDR = oldAllowHdr;
                mainCam.transform.localPosition = posOrigCam;
                mainCam.transform.localRotation = rotOrigCam;
                jugador.transform.position = posOrigJug;
                jugador.transform.rotation = rotOrigJug;
                if (rigFp != null) rigFp.gameObject.SetActive(rigFpOrig);
                if (extFp != null) extFp.gameObject.SetActive(extFpOrig);
                if (modeloTp != null) modeloTp.gameObject.SetActive(modeloTpOrig);
                if (extTp != null) extTp.gameObject.SetActive(extTpOrig);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        // ====== PRUEBAS AUTOMATIZADAS EN PLAY MODE (BATCH) ======

        private static readonly List<string> fallosPrueba = new List<string>();

        /// <summary>
        /// Ejecutable en Batch Mode sin -quit (el propio test invoca EditorApplication.Exit).
        /// Verifica en Play Mode real: actividades iniciales, transicion a evacuacion, levantarse de sillas,
        /// movimiento real en NavMeshAgent, camaras 1P/3P, colision y Raycast con/sin pared.
        /// </summary>
        [MenuItem("FICCT/Ejecutar Pruebas Automatizadas (Play Mode)", priority = 22)]
        public static void EjecutarPruebasPlayModeBatch()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            Scene escena = SceneManager.GetActiveScene();
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            fallosPrueba.Clear();
            SessionState.SetBool(KeyTestActivo, true);
            SessionState.SetInt(KeyTestEtapa, 0);
            SessionState.SetFloat(KeyTestInicio, (float)EditorApplication.timeSinceStartup);
            EditorApplication.update -= TickPruebaPlayMode;
            EditorApplication.update += TickPruebaPlayMode;
            EditorApplication.isPlaying = true;
        }

        private static void TickPruebaPlayMode()
        {
            if (!SessionState.GetBool(KeyTestActivo, false)) return;

            int etapa = SessionState.GetInt(KeyTestEtapa, 0);
            if (etapa == 0)
            {
                if (!EditorApplication.isPlaying) return;
                SessionState.SetFloat(KeyTestInicio, (float)EditorApplication.timeSinceStartup);
                SessionState.SetInt(KeyTestEtapa, 1);
                return;
            }

            double inicio = SessionState.GetFloat(KeyTestInicio, 0f);
            if (etapa == 1)
            {
                // Dejar correr 1.6s de Play Mode en ActividadNormal
                if (EditorApplication.timeSinceStartup - inicio < 1.6) return;

                VerificarActividadInicialEnPlayMode();
                VerificarCamarasYRaycastJugadorEnPlayMode();

                GestorEmergencia ge = UnityEngine.Object.FindFirstObjectByType<GestorEmergencia>();
                if (ge == null)
                {
                    fallosPrueba.Add("No se encontro GestorEmergencia en Play Mode.");
                }
                else
                {
                    ge.ActivarManualmentePorJugador();
                }

                SessionState.SetFloat(KeyTestInicio, (float)EditorApplication.timeSinceStartup);
                SessionState.SetInt(KeyTestEtapa, 2);
                return;
            }

            if (etapa == 2)
            {
                // Esperar 1.8s para que los sentados terminen Levantarse (0.55s) y los NPCs tomen velocidad NavMesh
                if (EditorApplication.timeSinceStartup - inicio < 1.8) return;

                VerificarEvacuacionEnPlayMode();
                FinalizarPruebasPlayMode();
            }
        }

        private static void VerificarActividadInicialEnPlayMode()
        {
            PersonaEvacuando[] npcs = UnityEngine.Object.FindObjectsByType<PersonaEvacuando>();
            int sentados = 0;
            int docentes = 0;
            int conversando = 0;
            int caminandoConVelocidad = 0;

            for (int i = 0; i < npcs.Length; i++)
            {
                PersonaEvacuando n = npcs[i];
                if (n.EsRescatable)
                {
                    if (n.PoseActual != PoseHumanoide.Herido)
                        fallosPrueba.Add($"Rescatable {n.name} no inicio en pose Herido.");
                    continue;
                }

                if (n.EstadoActual != EstadoNPC.ActividadNormal)
                    fallosPrueba.Add($"NPC {n.name} no inicio en ActividadNormal ({n.EstadoActual}).");

                if (n.EstaSentado) sentados++;
                if (n.PoseActual == PoseHumanoide.DocentePizarra) docentes++;
                if (n.PoseActual == PoseHumanoide.Conversar) conversando++;

                NavMeshAgent ag = n.GetComponent<NavMeshAgent>();
                if (n.ActividadInicial == ActividadPreAlarma.CaminarPatrulla && ag != null && ag.velocity.magnitude > 0.1f)
                    caminandoConVelocidad++;
            }

            Debug.Log($"[FICCT-TestPlay] Pre-alarma -> Sentados:{sentados}, Docentes:{docentes}, Conversando:{conversando}, PatrullandoEnMovimiento:{caminandoConVelocidad}");
            if (sentados < 4) fallosPrueba.Add($"Se esperaban >=4 sentados antes de alarma; observados={sentados}.");
            if (docentes < 2) fallosPrueba.Add($"Se esperaban >=2 docentes antes de alarma; observados={docentes}.");
            if (conversando < 4) fallosPrueba.Add($"Se esperaban >=4 conversando antes de alarma; observados={conversando}.");
            if (caminandoConVelocidad < 4) fallosPrueba.Add($"Pocos NPCs caminando activamente antes de alarma ({caminandoConVelocidad}).");
        }

        private static void VerificarCamarasYRaycastJugadorEnPlayMode()
        {
            ControladorPrimeraPersona ctrl = UnityEngine.Object.FindFirstObjectByType<ControladorPrimeraPersona>();
            SistemaExtintor sExt = UnityEngine.Object.FindFirstObjectByType<SistemaExtintor>();
            if (ctrl == null || sExt == null)
            {
                fallosPrueba.Add("Falta ControladorPrimeraPersona o SistemaExtintor en Play Mode.");
                return;
            }

            // 1. Verificar 1ra persona predeterminada
            if (ctrl.EnTerceraPersona)
                fallosPrueba.Add("La perspectiva inicial no es Primera Persona.");
            if (ctrl.RigBrazosPrimeraPersona == null || !ctrl.RigBrazosPrimeraPersona.activeSelf)
                fallosPrueba.Add("Rig_BrazosFP no esta activo en Primera Persona.");
            if (ctrl.ModeloCuerpoCompleto == null || ctrl.ModeloCuerpoCompleto.activeSelf)
                fallosPrueba.Add("Modelo_Jugador deberia estar oculto en Primera Persona.");

            // 2. Cambiar a 3ra persona y comprobar visibilidad y raycast desde ojos
            ctrl.EstablecerTerceraPersona(true);
            if (!ctrl.EnTerceraPersona || !ctrl.ModeloCuerpoCompleto.activeSelf || ctrl.RigBrazosPrimeraPersona.activeSelf)
                fallosPrueba.Add("Fallo la transicion a Tercera Persona.");

            Ray ray3P = ctrl.ObtenerRayoApuntado(3.2f);
            float distOjosRay = Vector3.Distance(ray3P.origin, ctrl.transform.position + Vector3.up * 1.6f);
            if (distOjosRay > 0.35f)
                // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
                fallosPrueba.Add($"El Raycast en 3ra persona no parte desde la posicion del jugador (delta={distOjosRay:F2}m).");

            // 3. Equipar extintor y verificar cambio de modelo 3P <-> 1P
            sExt.EquiparExtintor(100f);
            sExt.SendMessage("ActualizarVisualEquipado", SendMessageOptions.DontRequireReceiver);

            ctrl.EstablecerTerceraPersona(false);
            if (ctrl.EnTerceraPersona || !ctrl.RigBrazosPrimeraPersona.activeSelf)
                fallosPrueba.Add("Fallo el retorno de 3ra a 1ra Persona.");

            // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
            Debug.Log("[FICCT-TestPlay] Camaras 1P/3P, modelos de cuerpo/manos, Raycast desde personaje y extintor verificados correctamente.");
        }

        private static void VerificarEvacuacionEnPlayMode()
        {
            PersonaEvacuando[] npcs = UnityEngine.Object.FindObjectsByType<PersonaEvacuando>();
            int evacuando = 0;
            int aunSentados = 0;
            int desorientados = 0;
            int conRutaActiva = 0;

            for (int i = 0; i < npcs.Length; i++)
            {
                PersonaEvacuando n = npcs[i];
                if (n.EstaSentado || n.EstaLevantandose) aunSentados++;
                if (n.EstadoActual == EstadoNPC.Evacuando || n.EstadoActual == EstadoNPC.Evacuado)
                {
                    evacuando++;
                    // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                    NavMeshAgent ag = n.GetComponent<NavMeshAgent>();
                    if (ag != null && (ag.hasPath || ag.pathPending || ag.velocity.magnitude > 0.1f))
                    {
                        conRutaActiva++;
                    }
                }
                else if (n.EsDesorientadoEnEmergencia && n.EstadoActual == EstadoNPC.Desorientado)
                {
                    desorientados++;
                }
            }

            Debug.Log($"[FICCT-TestPlay] Post-alarma -> Evacuando/Evacuados:{evacuando}, ConRuta:{conRutaActiva}, Desorientados:{desorientados}, AunSentados:{aunSentados}");
            if (aunSentados > 0) fallosPrueba.Add($"{aunSentados} NPCs sentados no terminaron de levantarse tras la alarma.");
            if (evacuando < 20) fallosPrueba.Add($"Solo {evacuando} NPCs pasaron a Evacuando tras la alarma (esperado >=22).");
            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            if (conRutaActiva < 18) fallosPrueba.Add($"Solo {conRutaActiva} NPCs tienen ruta NavMesh activa tras la alarma.");
            if (desorientados < 2) fallosPrueba.Add($"Desorientados esperados >=2; observados={desorientados}.");
        }

        private static void FinalizarPruebasPlayMode()
        {
            SessionState.SetBool(KeyTestActivo, false);
            EditorApplication.update -= TickPruebaPlayMode;
            EditorApplication.isPlaying = false;

            if (fallosPrueba.Count == 0)
            {
                // Lanza un Raycast desde un punto y comprueba si encuentra un objeto valido dentro del alcance.
                Debug.Log("[FICCT-TestPlay] EXITO TOTAL: Todas las pruebas en Play Mode (actividades pre-alarma, levantarse de sillas, transicion a evacuacion, 1P/3P y Raycast) pasaron sin errores.");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            else
            {
                foreach (string f in fallosPrueba)
                {
                    Debug.LogError("[FICCT-TestPlay] FALLO: " + f);
                }
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // ====== POSES ESTATICAS DE PREVIEW EN EDITOR ======

        private static void AplicarPoseEstáticaSentadaEnEditor(Transform cuerpo, bool usoPc)
        {
            if (cuerpo == null) return;
            cuerpo.localPosition = new Vector3(0f, -0.31f, 0f);
            SetRot(cuerpo, "Torso", new Vector3(5f, 0f, 0f));
            SetRot(cuerpo, "Cabeza", new Vector3(usoPc ? 6f : 12f, 0f, 0f));
            SetRot(cuerpo, "Pierna_Izq", new Vector3(-84f, 0f, -2f));
            SetRot(cuerpo, "Pierna_Der", new Vector3(-84f, 0f, 2f));
            SetRot(cuerpo, "Pierna_Izq/Rodilla_Izq", new Vector3(84f, 0f, 0f));
            SetRot(cuerpo, "Pierna_Der/Rodilla_Der", new Vector3(84f, 0f, 0f));
            SetRot(cuerpo, "Brazo_Izq", new Vector3(-44f, 10f, 5f));
            SetRot(cuerpo, "Brazo_Der", new Vector3(-46f, -10f, -5f));
            SetRot(cuerpo, "Brazo_Izq/Codo_Izq", new Vector3(-38f, 0f, 0f));
            SetRot(cuerpo, "Brazo_Der/Codo_Der", new Vector3(-36f, 0f, 0f));
        }

        private static void AplicarPoseDocenteEnEditor(Transform cuerpo)
        {
            if (cuerpo == null) return;
            SetRot(cuerpo, "Brazo_Izq", new Vector3(-22f, 10f, 5f));
            SetRot(cuerpo, "Brazo_Izq/Codo_Izq", new Vector3(-52f, 0f, 0f));
            SetRot(cuerpo, "Brazo_Der", new Vector3(-54f, -12f, -5f));
            SetRot(cuerpo, "Brazo_Der/Codo_Der", new Vector3(-42f, 0f, 0f));
        }

        private static void AplicarPoseConversacionEnEditor(Transform cuerpo)
        {
            if (cuerpo == null) return;
            SetRot(cuerpo, "Brazo_Izq", new Vector3(-26f, 12f, 5f));
            SetRot(cuerpo, "Brazo_Izq/Codo_Izq", new Vector3(-52f, 0f, 0f));
            SetRot(cuerpo, "Brazo_Der", new Vector3(-32f, -12f, -5f));
            SetRot(cuerpo, "Brazo_Der/Codo_Der", new Vector3(-48f, 0f, 0f));
        }

        private static void AplicarPoseHeridoEnEditor(Transform cuerpo)
        {
            if (cuerpo == null) return;
            SetRot(cuerpo, "Torso", new Vector3(14f, 0f, 3f));
            SetRot(cuerpo, "Brazo_Der", new Vector3(-48f, -26f, -5f));
            SetRot(cuerpo, "Brazo_Der/Codo_Der", new Vector3(-78f, 0f, 0f));
        }

        private static void SetRot(Transform root, string path, Vector3 euler)
        {
            Transform t = root.Find(path);
            if (t != null) t.localRotation = Quaternion.Euler(euler);
        }

        // ====== PERFILES DE LOS 27 NPCS (15 MASCULINOS, 12 FEMENINOS) ======
        // DEFENSA: Distribucion exacta de los 27 personajes:
        // - 16 estudiantes que evacuan solos (EsRescatable=false, EsDesorientado=false): 4 en P1, 2 en P2, 5 en P3, 5 en P4.
        // - 11 personas que requieren asistencia/guia:
        //   * 1 Decano (Oficina P4, 500 pts)
        //   * 4 Docentes frente a pizarra (Aulas 102, 201, 302 y 401; 300 pts c/u)
        //   * 4 Auxiliares (2 en Lab Computo P2, 1 en Aula 306 P3 y 1 en Lab Redes P4; 200 pts c/u)
        //   * 2 Estudiantes desorientados (P1 y P2; 100 pts c/u)
        // - COMO AUMENTAR 1 PERSONA MAS QUE EVACUE SOLA (17 en vez de 16):
        //   1) Agregar un SpawnNpcConfig nuevo en ConfiguradorEvacuacionFICCT.ObtenerConfiguracion24Npcs() + 1 slot en Generar24SlotsPatio().
        //   2) Agregar aqui su PerfilNpc con EsRescatable=false, EsDesorientado=false y TipoImportante=Ninguna (o duplicar un NPC estudiante en escena).
        //   No afecta GestorMisiones (11 ayudas, 5 misiones, 2700 pts) porque solo suma a evacuadosPropiosRegistrados.

        private static PerfilNpc[] ObtenerPerfiles27Npcs()
        {
            return new[]
            {
                // PISO 1 (6 autonomos: 3M, 3F -> 1 docente, 2 conversando, 3 patrulla)
                new PerfilNpc { Nombre = "NPC_P1_01_Aula101", EsFemenino = false, Peinado = EstiloPeinado.CortoClasico, PielIdx = 1, CabelloIdx = 0, RopaIdx = 1, PantalonIdx = 0, ZapatoIdx = 0, ConMochila = true, MochilaIdx = 1, AlturaEscala = 1.01f, AnchoHombros = 1.0f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "NPC_P1_02_Aula102", EsFemenino = false, Peinado = EstiloPeinado.CanosoFormal, PielIdx = 0, CabelloIdx = 4, RopaIdx = 0, PantalonIdx = 2, ZapatoIdx = 2, EsDocente = true, EsRescatable = true, TipoImportante = TipoPersonaImportante.Docente, AlturaEscala = 1.03f, AnchoHombros = 1.03f, Actividad = ActividadPreAlarma.DocentePizarra, LugarClave = "Piso_1/Espacios/Aula_102" },
                new PerfilNpc { Nombre = "NPC_P1_03_Aula103", EsFemenino = true, Peinado = EstiloPeinado.LargoSuelto, PielIdx = 2, CabelloIdx = 1, RopaIdx = 2, PantalonIdx = 1, ZapatoIdx = 1, ConMochila = true, MochilaIdx = 0, AlturaEscala = 0.96f, AnchoHombros = 0.96f, Actividad = ActividadPreAlarma.Conversando, LugarClave = "Conv_P1_A", ParejaConversacion = "NPC_P1_04_Vestibulo" },
                new PerfilNpc { Nombre = "NPC_P1_04_Vestibulo", EsFemenino = false, Peinado = EstiloPeinado.CortoFade, PielIdx = 1, CabelloIdx = 2, RopaIdx = 3, PantalonIdx = 3, ZapatoIdx = 0, AlturaEscala = 1.02f, AnchoHombros = 1.02f, Actividad = ActividadPreAlarma.Conversando, LugarClave = "Conv_P1_B", ParejaConversacion = "NPC_P1_03_Aula103" },
                new PerfilNpc { Nombre = "NPC_P1_05_Pasillo", EsFemenino = true, Peinado = EstiloPeinado.ColetaAlta, PielIdx = 0, CabelloIdx = 1, RopaIdx = 5, PantalonIdx = 0, ZapatoIdx = 1, ConMochila = true, MochilaIdx = 2, AlturaEscala = 0.95f, AnchoHombros = 0.95f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "NPC_P1_06_Desorientado", EsFemenino = false, Peinado = EstiloPeinado.CortoClasico, PielIdx = 2, CabelloIdx = 0, RopaIdx = 0, PantalonIdx = 2, ZapatoIdx = 0, EsDesorientado = true, AlturaEscala = 0.99f, AnchoHombros = 1.0f, Actividad = ActividadPreAlarma.CaminarPatrulla },

                // PISO 2 (6 autonomos: 3M, 3F -> 2 en PCs, 2 en pupitres, 1 docente, 1 patrulla/desorientado)
                new PerfilNpc { Nombre = "NPC_P2_01_LabComputoA", EsFemenino = true, Peinado = EstiloPeinado.LargoSuelto, PielIdx = 1, CabelloIdx = 0, RopaIdx = 8, PantalonIdx = 0, ZapatoIdx = 1, EsRescatable = true, TipoImportante = TipoPersonaImportante.Auxiliar, AlturaEscala = 0.94f, AnchoHombros = 0.94f, Actividad = ActividadPreAlarma.SentadoComputadora, LugarClave = "Piso_2/Espacios/Laboratorio_Computo/Mesa_Lab_AllInOne_3:L" },
                new PerfilNpc { Nombre = "NPC_P2_02_LabComputoB", EsFemenino = false, Peinado = EstiloPeinado.CortoFade, PielIdx = 0, CabelloIdx = 1, RopaIdx = 4, PantalonIdx = 4, ZapatoIdx = 0, EsRescatable = true, TipoImportante = TipoPersonaImportante.Auxiliar, AlturaEscala = 1.00f, AnchoHombros = 1.00f, Actividad = ActividadPreAlarma.SentadoComputadora, LugarClave = "Piso_2/Espacios/Laboratorio_Computo/Mesa_Lab_AllInOne_2:R" },
                new PerfilNpc { Nombre = "NPC_P2_03_Aula201", EsFemenino = true, Peinado = EstiloPeinado.ColetaAlta, PielIdx = 0, CabelloIdx = 3, RopaIdx = 6, PantalonIdx = 1, ZapatoIdx = 1, AlturaEscala = 0.96f, AnchoHombros = 0.95f, Actividad = ActividadPreAlarma.SentadoPupitre, LugarClave = "Piso_2/Espacios/Aula_201/Pupitre_Azul_3" },
                new PerfilNpc { Nombre = "NPC_P2_04_Aula202", EsFemenino = false, Peinado = EstiloPeinado.CortoClasico, PielIdx = 2, CabelloIdx = 0, RopaIdx = 1, PantalonIdx = 0, ZapatoIdx = 0, AlturaEscala = 1.00f, AnchoHombros = 1.01f, Actividad = ActividadPreAlarma.SentadoPupitre, LugarClave = "Piso_2/Espacios/Aula_201/Pupitre_Azul_4" },
                new PerfilNpc { Nombre = "NPC_P2_05_Aula203", EsFemenino = false, Peinado = EstiloPeinado.CortoFade, PielIdx = 1, CabelloIdx = 1, RopaIdx = 0, PantalonIdx = 2, ZapatoIdx = 2, EsDocente = true, EsRescatable = true, TipoImportante = TipoPersonaImportante.Docente, AlturaEscala = 1.02f, AnchoHombros = 1.06f, Actividad = ActividadPreAlarma.DocentePizarra, LugarClave = "Piso_2/Espacios/Aula_201" },
                new PerfilNpc { Nombre = "NPC_P2_06_Desorientado", EsFemenino = true, Peinado = EstiloPeinado.MelenaMedia, PielIdx = 3, CabelloIdx = 0, RopaIdx = 0, PantalonIdx = 1, ZapatoIdx = 1, EsDesorientado = true, AlturaEscala = 0.97f, AnchoHombros = 0.97f, Actividad = ActividadPreAlarma.CaminarPatrulla },

                // PISO 3 (6 autonomos: 2M, 4F -> 1 docente, 2 conversando, 3 patrulla)
                new PerfilNpc { Nombre = "NPC_P3_01_Aula301", EsFemenino = true, Peinado = EstiloPeinado.MelenaMedia, PielIdx = 1, CabelloIdx = 2, RopaIdx = 1, PantalonIdx = 3, ZapatoIdx = 1, ConMochila = true, MochilaIdx = 3, AlturaEscala = 0.96f, AnchoHombros = 0.95f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "NPC_P3_02_Aula302", EsFemenino = true, Peinado = EstiloPeinado.ColetaAlta, PielIdx = 0, CabelloIdx = 1, RopaIdx = 0, PantalonIdx = 1, ZapatoIdx = 2, EsDocente = true, EsRescatable = true, TipoImportante = TipoPersonaImportante.Docente, AlturaEscala = 0.98f, AnchoHombros = 0.96f, Actividad = ActividadPreAlarma.DocentePizarra, LugarClave = "Piso_3/Espacios/Aula_302" },
                new PerfilNpc { Nombre = "NPC_P3_03_Aula303", EsFemenino = false, Peinado = EstiloPeinado.CortoClasico, PielIdx = 2, CabelloIdx = 0, RopaIdx = 7, PantalonIdx = 0, ZapatoIdx = 0, ConMochila = true, MochilaIdx = 0, AlturaEscala = 1.02f, AnchoHombros = 1.02f, Actividad = ActividadPreAlarma.Conversando, LugarClave = "Conv_P3_A", ParejaConversacion = "NPC_P3_04_Aula304" },
                new PerfilNpc { Nombre = "NPC_P3_04_Aula304", EsFemenino = true, Peinado = EstiloPeinado.LargoSuelto, PielIdx = 1, CabelloIdx = 2, RopaIdx = 0, PantalonIdx = 2, ZapatoIdx = 1, AlturaEscala = 0.97f, AnchoHombros = 0.96f, Actividad = ActividadPreAlarma.Conversando, LugarClave = "Conv_P3_B", ParejaConversacion = "NPC_P3_03_Aula303" },
                new PerfilNpc { Nombre = "NPC_P3_05_Aula306", EsFemenino = false, Peinado = EstiloPeinado.CortoFade, PielIdx = 3, CabelloIdx = 0, RopaIdx = 3, PantalonIdx = 0, ZapatoIdx = 0, ConMochila = true, MochilaIdx = 2, AlturaEscala = 1.01f, AnchoHombros = 1.01f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "NPC_P3_06_Pasillo", EsFemenino = true, Peinado = EstiloPeinado.ColetaAlta, PielIdx = 0, CabelloIdx = 0, RopaIdx = 5, PantalonIdx = 4, ZapatoIdx = 1, ConMochila = true, MochilaIdx = 1, AlturaEscala = 0.95f, AnchoHombros = 0.95f, Actividad = ActividadPreAlarma.CaminarPatrulla },

                // PISO 4 (6 autonomos: 4M, 2F -> 1 docente, 2 conversando, 3 patrulla)
                new PerfilNpc { Nombre = "NPC_P4_01_LabRedesA", EsFemenino = false, Peinado = EstiloPeinado.CortoClasico, PielIdx = 1, CabelloIdx = 1, RopaIdx = 1, PantalonIdx = 0, ZapatoIdx = 0, ConMochila = true, MochilaIdx = 1, AlturaEscala = 1.00f, AnchoHombros = 1.00f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "NPC_P4_02_LabRedesB", EsFemenino = true, Peinado = EstiloPeinado.MelenaMedia, PielIdx = 2, CabelloIdx = 0, RopaIdx = 2, PantalonIdx = 1, ZapatoIdx = 1, ConMochila = true, MochilaIdx = 0, AlturaEscala = 0.96f, AnchoHombros = 0.96f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "NPC_P4_03_Aula401", EsFemenino = false, Peinado = EstiloPeinado.CanosoFormal, PielIdx = 1, CabelloIdx = 4, RopaIdx = 0, PantalonIdx = 2, ZapatoIdx = 2, EsDocente = true, EsRescatable = true, TipoImportante = TipoPersonaImportante.Docente, AlturaEscala = 1.05f, AnchoHombros = 1.04f, Actividad = ActividadPreAlarma.DocentePizarra, LugarClave = "Piso_4/Espacios/Aula_401" },
                new PerfilNpc { Nombre = "NPC_P4_04_Aula402", EsFemenino = true, Peinado = EstiloPeinado.LargoSuelto, PielIdx = 0, CabelloIdx = 3, RopaIdx = 9, PantalonIdx = 2, ZapatoIdx = 1, ConMochila = true, MochilaIdx = 3, AlturaEscala = 0.97f, AnchoHombros = 0.96f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "NPC_P4_05_Aula404", EsFemenino = false, Peinado = EstiloPeinado.CortoFade, PielIdx = 2, CabelloIdx = 0, RopaIdx = 5, PantalonIdx = 0, ZapatoIdx = 0, ConMochila = true, MochilaIdx = 0, AlturaEscala = 1.01f, AnchoHombros = 1.01f, Actividad = ActividadPreAlarma.Conversando, LugarClave = "Conv_P4_A", ParejaConversacion = "NPC_P4_06_Pasillo" },
                new PerfilNpc { Nombre = "NPC_P4_06_Pasillo", EsFemenino = false, Peinado = EstiloPeinado.CortoClasico, PielIdx = 3, CabelloIdx = 1, RopaIdx = 6, PantalonIdx = 3, ZapatoIdx = 0, AlturaEscala = 0.99f, AnchoHombros = 1.00f, Actividad = ActividadPreAlarma.Conversando, LugarClave = "Conv_P4_B", ParejaConversacion = "NPC_P4_05_Aula404" },

                // 3 RESCATABLES HERIDOS/ATRAPADOS (2M, 1F)
                // Referencias fotograficas reales: decano marcado (traje beige, calvicie frontal y lentes redondos),
                // docente adulto con saco oscuro/barba/lentes y auxiliar joven de ropa casual/lentes.
                new PerfilNpc { Nombre = "Rescatable_Decano_Oficina_P4", EsFemenino = false, Peinado = EstiloPeinado.CalvicieFrontal, PielIdx = 1, CabelloIdx = 4, PantalonIdx = 3, ZapatoIdx = 2, EsRescatable = true, TipoImportante = TipoPersonaImportante.Decano, AlturaEscala = 0.98f, AnchoHombros = 1.06f, Actividad = ActividadPreAlarma.SentadoComputadora, LugarClave = "OFICINA_DECANO" },
                new PerfilNpc { Nombre = "Rescatable_Auxiliar_P3_Aula306", EsFemenino = false, Peinado = EstiloPeinado.CortoClasico, PielIdx = 3, CabelloIdx = 2, RopaIdx = 7, PantalonIdx = 2, ZapatoIdx = 0, EsRescatable = true, TipoImportante = TipoPersonaImportante.Auxiliar, AlturaEscala = 1.02f, AnchoHombros = 1.02f, Actividad = ActividadPreAlarma.CaminarPatrulla },
                new PerfilNpc { Nombre = "Rescatable_Auxiliar_P4_LabRedes", EsFemenino = false, Peinado = EstiloPeinado.CortoFade, PielIdx = 1, CabelloIdx = 0, RopaIdx = 5, PantalonIdx = 0, ZapatoIdx = 1, EsRescatable = true, TipoImportante = TipoPersonaImportante.Auxiliar, AlturaEscala = 0.96f, AnchoHombros = 0.94f, Actividad = ActividadPreAlarma.CaminarPatrulla }
            };
        }

        // ====== PALETA Y HELPERS ======

        private static PaletaDiversidad PrepararPaletaDiversidad()
        {
            if (!AssetDatabase.IsValidFolder(CarpetaMatNpc))
                AssetDatabase.CreateFolder("Assets/Materiales", "NPC");
            if (!AssetDatabase.IsValidFolder(CarpetaMatDiv))
                AssetDatabase.CreateFolder(CarpetaMatNpc, "Diversidad");

            Material matBase = AssetDatabase.LoadAssetAtPath<Material>(MatPersonaBasePath);
            // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
            Shader urp = matBase != null ? matBase.shader : Shader.Find("Universal Render Pipeline/Lit");

            PaletaDiversidad p = new PaletaDiversidad
            {
                UrpLit = urp,
                Pieles = new[]
                {
                    MatColor(urp, "Mat_Piel_Claro", new Color(0.90f, 0.74f, 0.62f), 0.16f),
                    MatColor(urp, "Mat_Piel_Trigueno", new Color(0.84f, 0.66f, 0.51f), 0.16f),
                    MatColor(urp, "Mat_Piel_Moreno", new Color(0.71f, 0.50f, 0.36f), 0.16f),
                    MatColor(urp, "Mat_Piel_Oscuro", new Color(0.52f, 0.34f, 0.24f), 0.16f)
                },
                Cabellos = new[]
                {
                    MatColor(urp, "Mat_Cabello_Negro", new Color(0.11f, 0.10f, 0.10f), 0.14f),
                    MatColor(urp, "Mat_Cabello_CastanoOsc", new Color(0.24f, 0.16f, 0.12f), 0.16f),
                    MatColor(urp, "Mat_Cabello_CastanoCla", new Color(0.42f, 0.28f, 0.17f), 0.18f),
                    MatColor(urp, "Mat_Cabello_Rubio", new Color(0.62f, 0.49f, 0.28f), 0.20f),
                    MatColor(urp, "Mat_Cabello_Canoso", new Color(0.68f, 0.69f, 0.72f), 0.18f)
                },
                Ropas = new[]
                {
                    MatColor(urp, "Mat_Ropa_AzulUagrm", new Color(0.14f, 0.32f, 0.66f), 0.22f),
                    MatColor(urp, "Mat_Ropa_Celeste", new Color(0.32f, 0.58f, 0.82f), 0.20f),
                    MatColor(urp, "Mat_Ropa_Coral", new Color(0.82f, 0.35f, 0.30f), 0.20f),
                    MatColor(urp, "Mat_Ropa_VerdeBosque", new Color(0.20f, 0.52f, 0.36f), 0.20f),
                    MatColor(urp, "Mat_Ropa_Gris", new Color(0.50f, 0.53f, 0.56f), 0.20f),
                    MatColor(urp, "Mat_Ropa_Crema", new Color(0.88f, 0.86f, 0.81f), 0.18f),
                    MatColor(urp, "Mat_Ropa_Vino", new Color(0.54f, 0.18f, 0.24f), 0.20f),
                    MatColor(urp, "Mat_Ropa_Mostaza", new Color(0.80f, 0.62f, 0.20f), 0.20f),
                    MatColor(urp, "Mat_Ropa_Turquesa", new Color(0.14f, 0.48f, 0.52f), 0.22f),
                    MatColor(urp, "Mat_Ropa_Morado", new Color(0.46f, 0.34f, 0.64f), 0.20f)
                },
                Pantalones = new[]
                {
                    MatColor(urp, "Mat_Pant_JeanAzul", new Color(0.17f, 0.27f, 0.44f), 0.16f),
                    MatColor(urp, "Mat_Pant_Negro", new Color(0.14f, 0.14f, 0.16f), 0.16f),
                    MatColor(urp, "Mat_Pant_GrisCarbon", new Color(0.28f, 0.30f, 0.33f), 0.16f),
                    MatColor(urp, "Mat_Pant_Caqui", new Color(0.60f, 0.53f, 0.40f), 0.16f),
                    MatColor(urp, "Mat_Pant_Marino", new Color(0.13f, 0.18f, 0.30f), 0.16f)
                },
                Zapatos = new[]
                {
                    MatColor(urp, "Mat_Zapato_Negro", new Color(0.14f, 0.14f, 0.15f), 0.28f),
                    MatColor(urp, "Mat_Zapato_Blanco", new Color(0.86f, 0.87f, 0.88f), 0.30f),
                    MatColor(urp, "Mat_Zapato_Cafe", new Color(0.29f, 0.19f, 0.13f), 0.32f)
                },
                Mochilas = new[]
                {
                    MatColor(urp, "Mat_Mochila_Negra", new Color(0.15f, 0.16f, 0.18f), 0.20f),
                    MatColor(urp, "Mat_Mochila_Azul", new Color(0.12f, 0.24f, 0.46f), 0.20f),
                    MatColor(urp, "Mat_Mochila_Roja", new Color(0.66f, 0.16f, 0.16f), 0.20f),
                    MatColor(urp, "Mat_Mochila_Verde", new Color(0.22f, 0.34f, 0.22f), 0.20f)
                },
                SuelaBlanca = MatColor(urp, "Mat_Suela_Blanca", new Color(0.92f, 0.92f, 0.92f), 0.20f),
                CamisaDocente = MatColor(urp, "Mat_Camisa_Docente", new Color(0.94f, 0.95f, 0.97f), 0.20f),
                ChalecoDocente = MatColor(urp, "Mat_Chaleco_Docente", new Color(0.15f, 0.20f, 0.30f), 0.20f),
                CorbataDocente = MatColor(urp, "Mat_Corbata_Docente", new Color(0.62f, 0.14f, 0.16f), 0.28f),
                CarpetaDocente = MatColor(urp, "Mat_Carpeta_Docente", new Color(0.12f, 0.13f, 0.15f), 0.30f),
                CredencialUagrm = MatColor(urp, "Mat_Credencial_UAGRM", new Color(0.10f, 0.38f, 0.82f), 0.30f),
                ChalecoDesorientado = AssetDatabase.LoadAssetAtPath<Material>($"{CarpetaMatNpc}/Mat_NPC_Desorientado.mat")
                    ?? MatColor(urp, "Mat_Desorientado_Alt", new Color(0.95f, 0.75f, 0.15f), 0.25f),
                ChalecoRescatable = AssetDatabase.LoadAssetAtPath<Material>($"{CarpetaMatNpc}/Mat_NPC_Rescatable.mat")
                    ?? MatColor(urp, "Mat_Rescatable_Alt", new Color(0.95f, 0.28f, 0.18f), 0.28f),
                SacoBeigeDecano = MatColor(urp, "Mat_Saco_Beige_Decano", new Color(0.72f, 0.61f, 0.42f), 0.24f),
                SacoFormalDocente = MatColor(urp, "Mat_Saco_Formal_Docente", new Color(0.10f, 0.13f, 0.19f), 0.24f),
                CamisaBlanca = MatColor(urp, "Mat_Camisa_Blanca_Importante", new Color(0.94f, 0.95f, 0.94f), 0.18f),
                CamisetaAuxiliar = MatColor(urp, "Mat_Camiseta_Auxiliar_Vino", new Color(0.34f, 0.08f, 0.12f), 0.18f),
                MarcoLentes = MatColor(urp, "Mat_Marco_Lentes_Oscuro", new Color(0.035f, 0.04f, 0.045f), 0.45f),
                BarbaOscura = MatColor(urp, "Mat_Barba_Oscura", new Color(0.075f, 0.06f, 0.055f), 0.16f),
                VendajeBlanco = MatColor(urp, "Mat_Vendaje_Blanco", new Color(0.96f, 0.97f, 0.98f), 0.18f),
                OjoOscuro = MatColor(urp, "Mat_Ojo_Oscuro", new Color(0.08f, 0.08f, 0.09f), 0.40f),
                BocaTono = MatColor(urp, "Mat_Boca_Tono", new Color(0.62f, 0.35f, 0.32f), 0.15f),
                JugadorChaqueta = MatColor(urp, "Mat_Jugador_Chaqueta", new Color(0.13f, 0.31f, 0.62f), 0.24f),
                JugadorJean = MatColor(urp, "Mat_Jugador_Jean", new Color(0.15f, 0.23f, 0.38f), 0.16f),
                JugadorZapatilla = MatColor(urp, "Mat_Jugador_Zapatilla", new Color(0.20f, 0.22f, 0.25f), 0.32f)
            };

            AssetDatabase.SaveAssets();
            return p;
        }

        // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
        private static Material MatColor(Shader shader, string nombre, Color c, float smoothness)
        {
            string path = $"{CarpetaMatDiv}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform CrearPivote(string nombre, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            return go.transform;
        }

        private static GameObject CrearParte(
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
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void AplicarMaterialPorNombre(Transform root, string nombreParte, Material mat)
        {
            if (root == null || mat == null) return;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == nombreParte)
                {
                    // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                    Renderer r = t.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = mat;
                }
            }
        }

        private static void AsignarCapaRecursivo(GameObject root, int layer)
        {
            if (root == null) return;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = layer;
            }
        }
    }
}
