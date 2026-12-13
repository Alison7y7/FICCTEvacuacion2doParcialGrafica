//  Genera la ambientacion interior y exterior del modulo 236.
// Crea mobiliario, carteles y detalles visuales mediante objetos simples y materiales reutilizables.
// Sus metodos reciben el piso, la posicion y la paleta para construir cada ambiente sin afectar la jugabilidad.
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Ambientacion arquitectonica y mobiliario modular inspirado directamente en las
    /// fotografias reales de la FICCT (UAGRM - Modulo 236):
    /// - Exterior abierto con columnas altas gris oscuro, concreto blanco/gris, rampa verde y pavimento rojizo
    /// - Pasillos blancos amplios con ceramica gris de juntas visibles, vigas, columnas, ventanas altas,
    ///   luminarias lineales alargadas y nicho de ascensores
    /// - Escaleras con peldanos grises, paredes blancas, pasamanos laterales y reja metalica
    /// - Laboratorios con All-in-One blancos, teclados/ratones blancos, mesas claras con borde azul,
    ///   sillas azules, cortinas azul oscuro y luminarias empotradas
    /// </summary>
    public static class AmbientadorModulo236FICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";
        private const string CarpetaTexturasFicct = "Assets/Texturas/FICCT";
        private const string CarpetaMaterialesFicct = "Assets/Materiales/FICCT";
        private const string CarpetaPrefabsFicct = "Assets/Prefabs/FICCT";

        private const string MatPisoPath = "Assets/Materiales/Mat_Piso.mat";
        private const string MatParedPath = "Assets/Materiales/Mat_Pared.mat";

        private const float AlturaPiso = 3.2f;
        private const int CantidadPisos = 4;

        private struct PaletaFicct
        {
            public Material ConcretoBlanco;
            public Material ColumnaGrisOscuro;
            public Material MolduraGris;
            public Material AzulInstitucional;
            public Material AzulSilla;
            public Material CortinaAzulOscuro;
            public Material RojoUagrm;
            public Material RojoSilla;
            public Material VidrioVentana;
            public Material MaderaClara;
            public Material MesaClara;
            public Material BlancoEquipo;
            public Material PantallaPc;
            public Material MetalOscuro;
            public Material AluminioClaro;
            public Material AireExterior;
            public Material PizarraBlanca;
            public Material LuminariaLed;
            public Material Cesped;
            public Material Follaje;
            public Material Tronco;
            public Material PavimentoRojizo;
            public Material RampaVerde;
            public Material PeldanoGris;
            public Material PasamanosCafe;
            public Material AscensorCrema;
            public Material CeramicPiso;
            public Material ParedBlanca;
        }

        private struct PrefabsFicct
        {
            public GameObject VentanaSimple;
            public GameObject VentanaCortina;
            public GameObject VentanaAltaCorredor;
            public GameObject AireAcondicionado;
            public GameObject PupitreAzul;
            public GameObject EscritorioDocente;
            public GameObject PizarraAcrilica;
            public GameObject EstacionComputo;
            public GameObject EstacionDobleLab;
            public GameObject LuminariaLineal;
            public GameObject LuminariaEmpotrada;
            public GameObject MarcoPuerta;
            public GameObject BancaPatio;
            public GameObject JardineraArbol;
            public GameObject BasureroFicct;
        }

        [MenuItem("FICCT/Ambientar Modulo 236 (Exterior e Interior)", priority = 10)]
        public static void AmbientarModulo236Menu()
        {
            // Comprueba la condicion (AmbientarTodoInterno(validarAlFinal: true)) antes de ejecutar este bloque y evita estados no validos.
            if (AmbientarTodoInterno(validarAlFinal: true))
            {
                GameObject edificio = GameObject.Find("Edificio");
                NavMeshSurface surface = edificio != null ? edificio.GetComponent<NavMeshSurface>() : null;
                if (surface != null)
                {
                    surface.BuildNavMesh();
                    EditorUtility.SetDirty(surface);
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                }
            }
        }

        [MenuItem("FICCT/Validar Ambiente Modulo 236", priority = 11)]
        public static void ValidarModulo236Menu()
        {
            List<string> info = new List<string>();
            List<string> errores = new List<string>();
            ValidarInterno(info, errores);

            // Recorre uno por uno los elementos de la coleccion (string line in info).
            foreach (string line in info)
                Debug.Log("[FICCT-Modulo236-Validacion] " + line);

            // Comprueba la condicion (errores.Count == 0) antes de ejecutar este bloque y evita estados no validos.
            if (errores.Count == 0)
                Debug.Log("[FICCT-Modulo236-Validacion] EXITO: Ambientacion exterior e interior del Modulo 236 validada sin errores.");
            else
                // Recorre uno por uno los elementos de la coleccion (string err in errores).
                foreach (string err in errores)
                    Debug.LogError("[FICCT-Modulo236-Validacion] ERROR: " + err);
        }

        /// <summary>
        /// Ejecucion Batch Mode desde VS Code / CLI:
        /// Unity.exe -batchmode -nographics -quit -projectPath ... -executeMethod Evacuaciones.EditorTools.AmbientadorModulo236FICCT.AmbientarModulo236Batch
        /// </summary>
        public static void AmbientarModulo236Batch()
        {
            bool ok = AmbientarTodoInterno(validarAlFinal: false);
            // Comprueba la condicion (ok) antes de ejecutar este bloque y evita estados no validos.
            if (ok)
            {
                GameObject edificio = GameObject.Find("Edificio");
                NavMeshSurface surface = edificio != null ? edificio.GetComponent<NavMeshSurface>() : null;
                if (surface != null)
                {
                    surface.BuildNavMesh();
                    EditorUtility.SetDirty(surface);
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                }

                ConfiguradorProyectoCompletoFICCT.ValidarProyectoCompleto();
            }
            else
            {
                Debug.LogError("[FICCT-Modulo236] Fallo la ambientacion en Batch Mode.");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Genera 4 capturas de referencia del escenario actual (requiere entorno con GPU activa, sin -nographics).
        /// </summary>
        [MenuItem("FICCT/Capturar Vistas Escenario", priority = 12)]
        public static void CapturarVistasBatch()
        {
            Scene escena = SceneManager.GetActiveScene();
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                escena = EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            string raiz = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string carpeta = Path.Combine(raiz, "CapturasFICCT");
            Directory.CreateDirectory(carpeta);

            GameObject camGo = new GameObject("Camara_Captura_Temp");
            // Obtiene o ajusta la camara usada para la vista del jugador y los elementos que deben mirarla.
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;

            RenderTextureDescriptor rtDesc = new RenderTextureDescriptor(1280, 720, RenderTextureFormat.ARGB32, 24);
            rtDesc.sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear;
            RenderTexture rt = new RenderTexture(rtDesc);
            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                (string archivo, Vector3 pos, Vector3 lookAt)[] tomas =
                {
                    ("02_Pasillo_P2.png", new Vector3(22.2f, 4.85f, 9.0f), new Vector3(2.0f, 4.65f, 9.0f)),
                    ("03_Escalera_Principal.png", new Vector3(5.3f, 1.85f, 10.6f), new Vector3(2.6f, 2.2f, 15.8f)),
                    ("04_Laboratorio_Computo.png", new Vector3(16.2f, 5.05f, 12.5f), new Vector3(8.5f, 4.30f, 16.5f)),
                    ("01_Exterior_Entrada.png", new Vector3(39.0f, 3.6f, 13.8f), new Vector3(24.0f, 4.8f, 8.6f))
                };

                cam.targetTexture = rt;
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;

                // Warm-up render para estabilizar URP/shader cache en primera toma batch
                camGo.transform.position = tomas[3].pos;
                camGo.transform.LookAt(tomas[3].lookAt);
                cam.Render();

                // Repite este bloque controlando el indice del ciclo (int i = 0; i < tomas.Length; i++).
                for (int i = 0; i < tomas.Length; i++)
                {
                    camGo.transform.position = tomas[i].pos;
                    camGo.transform.LookAt(tomas[i].lookAt);
                    cam.Render();
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(carpeta, tomas[i].archivo), tex.EncodeToPNG());
                    Debug.Log("[FICCT-Captura] Guardada captura: " + Path.Combine(carpeta, tomas[i].archivo));
                }

                RenderTexture.active = prev;
            }
            finally
            {
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(camGo);
            }
        }

        public static bool AmbientarTodoInterno(bool validarAlFinal)
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Modulo236] Sal del Modo Play antes de ejecutar esta configuracion.");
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
            Transform patio = edificio != null ? edificio.transform.Find("Patio_Exterior") : null;
            Transform puntoEncuentro = patio != null ? patio.Find("PuntoEncuentro") : null;
            Transform pisosParent = edificio != null ? edificio.transform.Find("Pisos") : null;

            // Comprueba la condicion (edificio == null || patio == null || puntoEncuentro == null || pisosParent == null) antes de ejecutar este bloque y evita estados no validos.
            if (edificio == null || patio == null || puntoEncuentro == null || pisosParent == null)
            {
                Debug.LogError("[FICCT-Modulo236] Faltan objetos base en Escenario.unity (Edificio, Pisos, Patio_Exterior o PuntoEncuentro).");
                return false;
            }

            int layerEscenario = LayerMask.NameToLayer("Escenario");
            // Comprueba la condicion (layerEscenario < 0) antes de ejecutar este bloque y evita estados no validos.
            if (layerEscenario < 0) layerEscenario = 0;

            PaletaFicct paleta = PrepararMaterialesFicct();
            PrefabsFicct prefabs = PrepararPrefabsFicct(paleta, layerEscenario);

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Ambientar Modulo 236 FICCT");

            // 1. Exterior y entrada abierta con columnas altas gris oscuro, concreto blanco/gris y letreros
            ConstruirFachadaModulo236(edificio.transform, paleta, prefabs, layerEscenario);

            // 2. Patio exterior con pavimento rojizo, rampa verde de entrada, baranda tubular, arboles y bancas
            ConstruirPatioUniversitario(patio, puntoEncuentro, paleta, prefabs, layerEscenario);

            // 3. Pasillos, escaleras y laboratorios inspirados en fotografias reales
            ConstruirAmbientacionInteriores(edificio.transform, pisosParent, paleta, prefabs, layerEscenario);

            // 4. Orientar Directional Light desde Sureste (+X/-Z) para iluminar la fachada de entrada y el patio rojizo
            OrientarSolHaciaFachadaYPatio();

            Undo.CollapseUndoOperations(undoGroup);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("[FICCT-Modulo236] Ambientacion exterior e interior basada en fotografias del Modulo 236 aplicada y guardada.");
            // Comprueba la condicion (validarAlFinal) antes de ejecutar este bloque y evita estados no validos.
            if (validarAlFinal)
            {
                ValidarModulo236Menu();
            }

            return true;
        }

        public static void ValidarInterno(List<string> info, List<string> errores)
        {
            GameObject edificio = GameObject.Find("Edificio");
            // Comprueba la condicion (edificio == null) antes de ejecutar este bloque y evita estados no validos.
            if (edificio == null)
            {
                errores.Add("No existe Edificio para validar Modulo 236.");
                return;
            }

            Transform fachada = edificio.transform.Find("Fachada_Modulo236");
            // Comprueba la condicion (fachada == null) antes de ejecutar este bloque y evita estados no validos.
            if (fachada == null)
            {
                errores.Add("Falta Edificio/Fachada_Modulo236.");
            }
            else
            {
                // Comprueba la condicion (fachada.Find("Letrero_FICCT_UAGRM") == null) antes de ejecutar este bloque y evita estados no validos.
                if (fachada.Find("Letrero_FICCT_UAGRM") == null)
                    errores.Add("Falta letrero visible FICCT - UAGRM en la fachada.");
                // Comprueba la condicion (fachada.Find("Numero_236_Fachada") == null) antes de ejecutar este bloque y evita estados no validos.
                if (fachada.Find("Numero_236_Fachada") == null)
                    errores.Add("Falta el numero 236 visible en la fachada.");
                // Comprueba la condicion (fachada.Find("Portico_Entrada_Principal") == null) antes de ejecutar este bloque y evita estados no validos.
                if (fachada.Find("Portico_Entrada_Principal") == null)
                    errores.Add("Falta portico abierto de Entrada Principal con columnas altas.");

                int ventanas = ContarHijosConPrefijo(fachada, "Ventana_");
                int aires = ContarHijosConPrefijo(fachada, "AireAcondicionado_");
                info.Add($"Fachada Modulo 236 -> Ventanas exteriores:{ventanas}, Aires acondicionados:{aires}.");
                // Comprueba la condicion (ventanas < 16) errores.Add("Cantidad insuficiente de ventanas en fachada (" + ventanas + ").") antes de ejecutar este bloque y evita estados no validos.
                if (ventanas < 16) errores.Add("Cantidad insuficiente de ventanas en fachada (" + ventanas + ").");
                // Comprueba la condicion (aires < 6) errores.Add("Cantidad insuficiente de aires acondicionados exteriores (" + aires + ").") antes de ejecutar este bloque y evita estados no validos.
                if (aires < 6) errores.Add("Cantidad insuficiente de aires acondicionados exteriores (" + aires + ").");
            }

            Transform patio = edificio.transform.Find("Patio_Exterior");
            Transform puntoEncuentro = patio != null ? patio.Find("PuntoEncuentro") : null;
            // Comprueba la condicion (puntoEncuentro == null) antes de ejecutar este bloque y evita estados no validos.
            if (puntoEncuentro == null)
            {
                errores.Add("Se perdio Patio_Exterior/PuntoEncuentro.");
            }

            Transform mobPatio = patio != null ? patio.Find("Mobiliario_Patio") : null;
            // Comprueba la condicion (mobPatio == null) antes de ejecutar este bloque y evita estados no validos.
            if (mobPatio == null)
            {
                errores.Add("Falta Patio_Exterior/Mobiliario_Patio.");
            }
            else
            {
                // Comprueba la condicion (mobPatio.Find("Rampa_Verde_Entrada") == null) antes de ejecutar este bloque y evita estados no validos.
                if (mobPatio.Find("Rampa_Verde_Entrada") == null)
                    errores.Add("Falta rampa verde de entrada en Patio_Exterior/Mobiliario_Patio.");

                int arboles = ContarHijosConPrefijo(mobPatio, "Jardinera_Arbol_");
                int bancas = ContarHijosConPrefijo(mobPatio, "Banca_Patio_");
                info.Add($"Patio Modulo 236 -> Jardineras/Arboles:{arboles}, Bancas:{bancas}, Rampa verde + Pavimento rojizo activos.");
                // Comprueba la condicion (arboles < 4) errores.Add("Faltan jardineras/arboles en el patio (" + arboles + ").") antes de ejecutar este bloque y evita estados no validos.
                if (arboles < 4) errores.Add("Faltan jardineras/arboles en el patio (" + arboles + ").");
                // Comprueba la condicion (bancas < 4) errores.Add("Faltan bancas en el patio (" + bancas + ").") antes de ejecutar este bloque y evita estados no validos.
                if (bancas < 4) errores.Add("Faltan bancas en el patio (" + bancas + ").");
            }

            Transform ambInt = edificio.transform.Find("Ambientacion_Interior");
            // Comprueba la condicion (ambInt == null) antes de ejecutar este bloque y evita estados no validos.
            if (ambInt == null)
            {
                errores.Add("Falta Edificio/Ambientacion_Interior.");
            }
            else
            {
                int luminarias = ContarHijosConPrefijo(ambInt, "Luminaria_");
                int marcos = ContarHijosConPrefijo(ambInt, "Marco_Puerta_");
                int carteles = ContarHijosConPrefijo(ambInt, "Cartel_");
                int ventanasAltas = ContarHijosConPrefijo(ambInt, "VentanaAlta_");
                int pasamanos = ContarHijosConPrefijo(ambInt, "Pasamanos_Lateral_");
                info.Add($"Interior Modulo 236 -> Luminarias:{luminarias}, Ventanas altas:{ventanasAltas}, Marcos:{marcos}, Pasamanos:{pasamanos}, Carteles:{carteles}.");
                // Comprueba la condicion (luminarias < 12) errores.Add("Faltan luminarias de techo en interiores (" + luminarias + ").") antes de ejecutar este bloque y evita estados no validos.
                if (luminarias < 12) errores.Add("Faltan luminarias de techo en interiores (" + luminarias + ").");
                // Comprueba la condicion (marcos < 12) errores.Add("Faltan marcos de puerta en interiores (" + marcos + ").") antes de ejecutar este bloque y evita estados no validos.
                if (marcos < 12) errores.Add("Faltan marcos de puerta en interiores (" + marcos + ").");
                // Comprueba la condicion (carteles < 8) errores.Add("Faltan carteles identificadores de pisos/aulas/labs (" + carteles + ").") antes de ejecutar este bloque y evita estados no validos.
                if (carteles < 8) errores.Add("Faltan carteles identificadores de pisos/aulas/labs (" + carteles + ").");
                // Comprueba la condicion (pasamanos < 6) errores.Add("Faltan pasamanos laterales en escaleras (" + pasamanos + ").") antes de ejecutar este bloque y evita estados no validos.
                if (pasamanos < 6) errores.Add("Faltan pasamanos laterales en escaleras (" + pasamanos + ").");

                Transform oficina = edificio.transform.Find("Pisos/Piso_1/Espacios/Aula_103/Oficina_Decano");
                // Comprueba la condicion (oficina == null) antes de ejecutar este bloque y evita estados no validos.
                if (oficina == null)
                    errores.Add("Falta la Oficina_Decano en planta baja (sector noreste).");
                else
                    info.Add("Oficina del Decano activa en Piso 1 / sector noreste, con escritorio, sillas, laptop, estanteria y archivador.");
            }

            string[] prefabsRequeridos =
            {
                "Ventana_FICCT.prefab",
                "Ventana_Cortinas_Azules.prefab",
                "VentanaAlta_Corredor_FICCT.prefab",
                "AireAcondicionado_FICCT.prefab",
                "Pupitre_Azul_FICCT.prefab",
                "Escritorio_Docente_FICCT.prefab",
                "Pizarra_Acrilica_FICCT.prefab",
                "Estacion_Computo_FICCT.prefab",
                "Estacion_Doble_Lab_FICCT.prefab",
                "Luminaria_Lineal_FICCT.prefab",
                "Luminaria_Empotrada_FICCT.prefab",
                "Marco_Puerta_FICCT.prefab",
                "Banca_Patio_FICCT.prefab",
                "Jardinera_Arbol_FICCT.prefab",
                "Basurero_FICCT.prefab"
            };
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < prefabsRequeridos.Length; i++).
            for (int i = 0; i < prefabsRequeridos.Length; i++)
            {
                // Comprueba la condicion (AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaPrefabsFicct}/{prefabsRequeridos[i]}") == null) antes de ejecutar este bloque y evita estados no validos.
                if (AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaPrefabsFicct}/{prefabsRequeridos[i]}") == null)
                    errores.Add("Falta prefab reutilizable " + prefabsRequeridos[i]);
            }
        }

        private static PaletaFicct PrepararMaterialesFicct()
        {
            // Comprueba la condicion (!AssetDatabase.IsValidFolder("Assets/Texturas")) antes de ejecutar este bloque y evita estados no validos.
            if (!AssetDatabase.IsValidFolder("Assets/Texturas"))
            {
                AssetDatabase.CreateFolder("Assets", "Texturas");
            }
            // Comprueba la condicion (!AssetDatabase.IsValidFolder(CarpetaTexturasFicct)) antes de ejecutar este bloque y evita estados no validos.
            if (!AssetDatabase.IsValidFolder(CarpetaTexturasFicct))
            {
                AssetDatabase.CreateFolder("Assets/Texturas", "FICCT");
            }
            // Comprueba la condicion (!AssetDatabase.IsValidFolder(CarpetaMaterialesFicct)) antes de ejecutar este bloque y evita estados no validos.
            if (!AssetDatabase.IsValidFolder(CarpetaMaterialesFicct))
            {
                AssetDatabase.CreateFolder("Assets/Materiales", "FICCT");
            }

            Texture2D texCeramica = CrearTexturaCeramicaGris($"{CarpetaTexturasFicct}/Tex_CeramicaGris.png");
            Texture2D texPavimento = CrearTexturaPavimentoRojizo($"{CarpetaTexturasFicct}/Tex_PavimentoRojizo.png");

            Material matPiso = AssetDatabase.LoadAssetAtPath<Material>(MatPisoPath);
            Material matPared = AssetDatabase.LoadAssetAtPath<Material>(MatParedPath);
            // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
            Shader urpLit = matPared != null ? matPared.shader : Shader.Find("Universal Render Pipeline/Lit");

            // Ceramica gris con juntas visibles y brillo moderado en pasillos/aulas
            if (matPiso != null)
            {
                AjustarMaterialUrp(matPiso, Color.white, 0.44f, 0f);
                AplicarTexturaUrp(matPiso, texCeramica, new Vector2(5f, 5f));
                EditorUtility.SetDirty(matPiso);
            }

            // Paredes blancas limpias como en las referencias interiores
            if (matPared != null)
            {
                AjustarMaterialUrp(matPared, new Color(0.95f, 0.95f, 0.95f), 0.16f, 0f);
                AplicarTexturaUrp(matPared, null, Vector2.one);
                EditorUtility.SetDirty(matPared);
            }

            Material matPavimento = ObtenerOCrearMat(urpLit, "Mat_FICCT_PavimentoRojizo", Color.white, 0.22f, 0f);
            AplicarTexturaUrp(matPavimento, texPavimento, new Vector2(4f, 4f));

            PaletaFicct p = new PaletaFicct
            {
                CeramicPiso = matPiso,
                ParedBlanca = matPared,
                PavimentoRojizo = matPavimento,
                ConcretoBlanco = ObtenerOCrearMat(urpLit, "Mat_FICCT_ConcretoClaro", new Color(0.92f, 0.92f, 0.91f), 0.18f, 0f),
                ColumnaGrisOscuro = ObtenerOCrearMat(urpLit, "Mat_FICCT_ColumnaGrisOscuro", new Color(0.25f, 0.27f, 0.30f), 0.24f, 0f),
                MolduraGris = ObtenerOCrearMat(urpLit, "Mat_FICCT_MolduraGris", new Color(0.56f, 0.58f, 0.61f), 0.26f, 0f),
                AzulInstitucional = ObtenerOCrearMat(urpLit, "Mat_FICCT_AzulInstitucional", new Color(0.10f, 0.28f, 0.66f), 0.32f, 0f),
                AzulSilla = ObtenerOCrearMat(urpLit, "Mat_FICCT_AzulSilla", new Color(0.11f, 0.30f, 0.72f), 0.38f, 0f),
                CortinaAzulOscuro = ObtenerOCrearMat(urpLit, "Mat_FICCT_CortinaAzul", new Color(0.08f, 0.16f, 0.36f), 0.12f, 0f),
                RojoUagrm = ObtenerOCrearMat(urpLit, "Mat_FICCT_RojoUAGRM", new Color(0.68f, 0.14f, 0.16f), 0.32f, 0f),
                RojoSilla = ObtenerOCrearMat(urpLit, "Mat_FICCT_RojoSilla", new Color(0.76f, 0.16f, 0.16f), 0.38f, 0f),
                MaderaClara = ObtenerOCrearMat(urpLit, "Mat_FICCT_MaderaClara", new Color(0.76f, 0.60f, 0.42f), 0.35f, 0f),
                MesaClara = ObtenerOCrearMat(urpLit, "Mat_FICCT_MesaClara", new Color(0.89f, 0.90f, 0.89f), 0.34f, 0f),
                BlancoEquipo = ObtenerOCrearMat(urpLit, "Mat_FICCT_BlancoEquipo", new Color(0.95f, 0.96f, 0.97f), 0.42f, 0.05f),
                MetalOscuro = ObtenerOCrearMat(urpLit, "Mat_FICCT_MetalOscuro", new Color(0.18f, 0.20f, 0.22f), 0.45f, 0.45f),
                AluminioClaro = ObtenerOCrearMat(urpLit, "Mat_FICCT_AluminioClaro", new Color(0.74f, 0.76f, 0.78f), 0.50f, 0.55f),
                AireExterior = ObtenerOCrearMat(urpLit, "Mat_FICCT_AireExterior", new Color(0.89f, 0.90f, 0.91f), 0.35f, 0.05f),
                PizarraBlanca = ObtenerOCrearMat(urpLit, "Mat_FICCT_PizarraBlanca", new Color(0.96f, 0.97f, 0.98f), 0.55f, 0f),
                Cesped = ObtenerOCrearMat(urpLit, "Mat_FICCT_Cesped", new Color(0.24f, 0.54f, 0.22f), 0.12f, 0f),
                Follaje = ObtenerOCrearMat(urpLit, "Mat_FICCT_Follaje", new Color(0.18f, 0.46f, 0.18f), 0.15f, 0f),
                Tronco = ObtenerOCrearMat(urpLit, "Mat_FICCT_Tronco", new Color(0.42f, 0.28f, 0.17f), 0.15f, 0f),
                RampaVerde = ObtenerOCrearMat(urpLit, "Mat_FICCT_RampaVerde", new Color(0.20f, 0.42f, 0.28f), 0.22f, 0f),
                PeldanoGris = ObtenerOCrearMat(urpLit, "Mat_FICCT_PeldanoGris", new Color(0.36f, 0.37f, 0.39f), 0.30f, 0f),
                PasamanosCafe = ObtenerOCrearMat(urpLit, "Mat_FICCT_PasamanosCafe", new Color(0.34f, 0.23f, 0.19f), 0.35f, 0.15f),
                AscensorCrema = ObtenerOCrearMat(urpLit, "Mat_FICCT_AscensorCrema", new Color(0.84f, 0.82f, 0.75f), 0.36f, 0.15f),
                VidrioVentana = ObtenerOCrearVidrioUrp(urpLit, "Mat_FICCT_VidrioVentana"),
                PantallaPc = ObtenerOCrearEmisivoUrp(urpLit, "Mat_FICCT_PantallaPC", new Color(0.90f, 0.93f, 0.96f), new Color(0.45f, 0.52f, 0.60f), 0.70f),
                LuminariaLed = ObtenerOCrearEmisivoUrp(urpLit, "Mat_FICCT_LuminariaLED", new Color(0.98f, 0.99f, 1.0f), new Color(0.92f, 0.95f, 1.0f), 0.90f)
            };

            AssetDatabase.SaveAssets();
            return p;
        }

        private static Texture2D CrearTexturaCeramicaGris(string path)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color32 tileA = new Color32(194, 197, 200, 255);
            Color32 tileB = new Color32(189, 192, 196, 255);
            Color32 grout = new Color32(118, 122, 127, 255);

            Color32[] pixels = new Color32[size * size];
            int half = size / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool esJunta = (x % half < 3) || (y % half < 3);
                    if (esJunta)
                    {
                        pixels[y * size + x] = grout;
                    }
                    else
                    {
                        bool alt = ((x / half) + (y / half)) % 2 == 0;
                        pixels[y * size + x] = alt ? tileA : tileB;
                    }
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D CrearTexturaPavimentoRojizo(string path)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color32 mortar = new Color32(95, 62, 54, 255);
            Color32[] bricks =
            {
                new Color32(168, 82, 64, 255),
                new Color32(154, 73, 57, 255),
                new Color32(178, 92, 72, 255),
                new Color32(142, 68, 53, 255)
            };

            int rows = 8;
            int cols = 4;
            int rowH = size / rows;
            int colW = size / cols;

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                int r = y / rowH;
                int offset = (r % 2 == 1) ? (colW / 2) : 0;
                for (int x = 0; x < size; x++)
                {
                    int sx = (x + offset) % size;
                    bool esJunta = (y % rowH < 3) || (sx % colW < 3);
                    if (esJunta)
                    {
                        pixels[y * size + x] = mortar;
                    }
                    else
                    {
                        int c = sx / colW;
                        pixels[y * size + x] = bricks[(r * 3 + c * 5) % bricks.Length];
                    }
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
        private static Material ObtenerOCrearMat(Shader shader, string nombre, Color color, float smoothness, float metallic)
        {
            string path = $"{CarpetaMaterialesFicct}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            AjustarMaterialUrp(mat, color, smoothness, metallic);
            return mat;
        }

        private static void AplicarTexturaUrp(Material mat, Texture2D tex, Vector2 tiling)
        {
            // Comprueba la condicion (mat == null) antes de ejecutar este bloque y evita estados no validos.
            if (mat == null) return;
            // Comprueba la condicion (mat.HasProperty("_BaseMap")) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            // Comprueba la condicion (mat.HasProperty("_MainTex")) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetTextureScale("_MainTex", tiling);
            }
            EditorUtility.SetDirty(mat);
        }

        // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
        private static Material ObtenerOCrearVidrioUrp(Shader shader, string nombre)
        {
            string path = $"{CarpetaMaterialesFicct}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            Color c = new Color(0.58f, 0.78f, 0.90f, 0.34f);
            // Comprueba la condicion (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            // Ejecuta esta alternativa cuando la condicion anterior no se cumplio.
            else mat.color = c;
            // Comprueba la condicion (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f);
            // Comprueba la condicion (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.1f) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.1f);
            // Comprueba la condicion (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            // Comprueba la condicion (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            // Comprueba la condicion (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            // Comprueba la condicion (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            // Comprueba la condicion (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
        private static Material ObtenerOCrearEmisivoUrp(Shader shader, string nombre, Color baseColor, Color emissionColor, float smoothness)
        {
            Material mat = ObtenerOCrearMat(shader, nombre, baseColor, smoothness, 0f);
            mat.EnableKeyword("_EMISSION");
            // Comprueba la condicion (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void AjustarMaterialUrp(Material mat, Color color, float smoothness, float metallic)
        {
            // Comprueba la condicion (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            // Ejecuta esta alternativa cuando la condicion anterior no se cumplio.
            else mat.color = color;
            // Comprueba la condicion (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            // Comprueba la condicion (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic) antes de ejecutar este bloque y evita estados no validos.
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
        }

        private static PrefabsFicct PrepararPrefabsFicct(PaletaFicct p, int layerEscenario)
        {
            // Comprueba la condicion (!AssetDatabase.IsValidFolder(CarpetaPrefabsFicct)) antes de ejecutar este bloque y evita estados no validos.
            if (!AssetDatabase.IsValidFolder(CarpetaPrefabsFicct))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs", "FICCT");
            }

            PrefabsFicct prefabs = new PrefabsFicct
            {
                VentanaSimple = CrearPrefabVentana("Ventana_FICCT", conCortinas: false, p, layerEscenario),
                VentanaCortina = CrearPrefabVentana("Ventana_Cortinas_Azules", conCortinas: true, p, layerEscenario),
                VentanaAltaCorredor = CrearPrefabVentanaAltaCorredor(p, layerEscenario),
                AireAcondicionado = CrearPrefabAireAcondicionado(p, layerEscenario),
                PupitreAzul = CrearPrefabPupitreAzul(p, layerEscenario),
                EscritorioDocente = CrearPrefabEscritorioDocente(p, layerEscenario),
                PizarraAcrilica = CrearPrefabPizarraAcrilica(p, layerEscenario),
                EstacionComputo = CrearPrefabEstacionComputo(p, layerEscenario),
                EstacionDobleLab = CrearPrefabEstacionDobleLab(p, layerEscenario),
                LuminariaLineal = CrearPrefabLuminariaLineal(p, layerEscenario),
                LuminariaEmpotrada = CrearPrefabLuminariaEmpotrada(p, layerEscenario),
                MarcoPuerta = CrearPrefabMarcoPuerta(p, layerEscenario),
                BancaPatio = CrearPrefabBancaPatio(p, layerEscenario),
                JardineraArbol = CrearPrefabJardineraArbol(p, layerEscenario),
                BasureroFicct = CrearPrefabBasurero(p, layerEscenario)
            };

            AssetDatabase.SaveAssets();
            return prefabs;
        }

        private static GameObject CrearPrefabVentana(string nombre, bool conCortinas, PaletaFicct p, int layer)
        {
            GameObject root = new GameObject(nombre);
            root.layer = layer;

            CrearPrimitiva("Marco_Sup", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.675f, 0f), new Vector3(2.64f, 0.07f, 0.25f), p.MolduraGris, layer, false);
            CrearPrimitiva("Marco_Inf", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.675f, 0f), new Vector3(2.68f, 0.08f, 0.28f), p.MolduraGris, layer, false);
            CrearPrimitiva("Marco_Izq", PrimitiveType.Cube, root.transform, new Vector3(-1.28f, 0f, 0f), new Vector3(0.07f, 1.35f, 0.25f), p.MolduraGris, layer, false);
            CrearPrimitiva("Marco_Der", PrimitiveType.Cube, root.transform, new Vector3(1.28f, 0f, 0f), new Vector3(0.07f, 1.35f, 0.25f), p.MolduraGris, layer, false);
            CrearPrimitiva("Parteluz_Centro", PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0f), new Vector3(0.05f, 1.28f, 0.23f), p.MolduraGris, layer, false);
            CrearPrimitiva("Vidrio", PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0f), new Vector3(2.48f, 1.24f, 0.22f), p.VidrioVentana, layer, false);

            // Comprueba la condicion (conCortinas) antes de ejecutar este bloque y evita estados no validos.
            if (conCortinas)
            {
                // Cortinas azul oscuro plisadas hacia la cara interior (-Z) como en la fotografia del laboratorio
                CrearPrimitiva("Riel_Cortina", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.74f, -0.17f), new Vector3(2.74f, 0.04f, 0.04f), p.MetalOscuro, layer, false);
                CrearPrimitiva("Cortina_Izq", PrimitiveType.Cube, root.transform, new Vector3(-1.04f, -0.02f, -0.17f), new Vector3(0.46f, 1.48f, 0.06f), p.CortinaAzulOscuro, layer, false);
                CrearPrimitiva("Cortina_Der", PrimitiveType.Cube, root.transform, new Vector3(1.04f, -0.02f, -0.17f), new Vector3(0.46f, 1.48f, 0.06f), p.CortinaAzulOscuro, layer, false);
            }

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/{nombre}.prefab", root);
        }

        private static GameObject CrearPrefabVentanaAltaCorredor(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("VentanaAlta_Corredor_FICCT");
            root.layer = layer;

            // Ventana alta horizontal (2.1m x 0.56m) dividida en 3 panos como en los pasillos reales
            CrearPrimitiva("Marco_Sup", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.27f, 0f), new Vector3(2.14f, 0.05f, 0.24f), p.MolduraGris, layer, false);
            CrearPrimitiva("Marco_Inf", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.27f, 0f), new Vector3(2.14f, 0.05f, 0.24f), p.MolduraGris, layer, false);
            CrearPrimitiva("Marco_Izq", PrimitiveType.Cube, root.transform, new Vector3(-1.04f, 0f, 0f), new Vector3(0.05f, 0.54f, 0.24f), p.MolduraGris, layer, false);
            CrearPrimitiva("Marco_Der", PrimitiveType.Cube, root.transform, new Vector3(1.04f, 0f, 0f), new Vector3(0.05f, 0.54f, 0.24f), p.MolduraGris, layer, false);
            CrearPrimitiva("Divisor_1", PrimitiveType.Cube, root.transform, new Vector3(-0.34f, 0f, 0f), new Vector3(0.04f, 0.50f, 0.23f), p.MolduraGris, layer, false);
            CrearPrimitiva("Divisor_2", PrimitiveType.Cube, root.transform, new Vector3(0.34f, 0f, 0f), new Vector3(0.04f, 0.50f, 0.23f), p.MolduraGris, layer, false);
            CrearPrimitiva("Vidrio", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(2.04f, 0.48f, 0.22f), p.VidrioVentana, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/VentanaAlta_Corredor_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabAireAcondicionado(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("AireAcondicionado_FICCT");
            root.layer = layer;

            CrearPrimitiva("Carcasa", PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0.20f), new Vector3(0.82f, 0.56f, 0.30f), p.AireExterior, layer, false);
            CrearPrimitiva("Rejilla_Ventilador", PrimitiveType.Cylinder, root.transform, new Vector3(-0.14f, 0f, 0.355f), new Vector3(0.40f, 0.02f, 0.40f), p.MetalOscuro, layer, false, new Vector3(90f, 0f, 0f));
            CrearPrimitiva("Panel_Lateral", PrimitiveType.Cube, root.transform, new Vector3(0.24f, 0f, 0.352f), new Vector3(0.22f, 0.42f, 0.02f), p.MolduraGris, layer, false);
            CrearPrimitiva("Soporte_Izq", PrimitiveType.Cube, root.transform, new Vector3(-0.28f, -0.31f, 0.16f), new Vector3(0.05f, 0.06f, 0.32f), p.MetalOscuro, layer, false);
            CrearPrimitiva("Soporte_Der", PrimitiveType.Cube, root.transform, new Vector3(0.28f, -0.31f, 0.16f), new Vector3(0.05f, 0.06f, 0.32f), p.MetalOscuro, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/AireAcondicionado_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabPupitreAzul(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Pupitre_Azul_FICCT");
            root.layer = layer;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.40f, 0.06f);
            col.size = new Vector3(0.68f, 0.80f, 0.78f);

            CrearPrimitiva("Asiento_Azul", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.43f, -0.14f), new Vector3(0.42f, 0.05f, 0.40f), p.AzulSilla, layer, false);
            CrearPrimitiva("Respaldo_Azul", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.68f, -0.33f), new Vector3(0.42f, 0.34f, 0.05f), p.AzulSilla, layer, false, new Vector3(-8f, 0f, 0f));
            CrearPrimitiva("Pata_S_TI", PrimitiveType.Cylinder, root.transform, new Vector3(-0.18f, 0.21f, -0.31f), new Vector3(0.03f, 0.21f, 0.03f), p.MetalOscuro, layer, false);
            CrearPrimitiva("Pata_S_TD", PrimitiveType.Cylinder, root.transform, new Vector3(0.18f, 0.21f, -0.31f), new Vector3(0.03f, 0.21f, 0.03f), p.MetalOscuro, layer, false);
            CrearPrimitiva("Pata_S_DI", PrimitiveType.Cylinder, root.transform, new Vector3(-0.18f, 0.21f, 0.03f), new Vector3(0.03f, 0.21f, 0.03f), p.MetalOscuro, layer, false);
            CrearPrimitiva("Pata_S_DD", PrimitiveType.Cylinder, root.transform, new Vector3(0.18f, 0.21f, 0.03f), new Vector3(0.03f, 0.21f, 0.03f), p.MetalOscuro, layer, false);

            CrearPrimitiva("Tablero_Pupitre", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.73f, 0.24f), new Vector3(0.64f, 0.04f, 0.42f), p.MesaClara, layer, false);
            CrearPrimitiva("Borde_Azul_Pupitre", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.73f, 0.03f), new Vector3(0.64f, 0.042f, 0.025f), p.AzulSilla, layer, false);
            CrearPrimitiva("Pata_M_Izq", PrimitiveType.Cylinder, root.transform, new Vector3(-0.27f, 0.36f, 0.24f), new Vector3(0.035f, 0.36f, 0.035f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Pata_M_Der", PrimitiveType.Cylinder, root.transform, new Vector3(0.27f, 0.36f, 0.24f), new Vector3(0.035f, 0.36f, 0.035f), p.AluminioClaro, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Pupitre_Azul_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabEscritorioDocente(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Escritorio_Docente_FICCT");
            root.layer = layer;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.42f, -0.05f);
            col.size = new Vector3(1.36f, 0.84f, 1.00f);

            CrearPrimitiva("Tablero_Mesa", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.75f, 0.14f), new Vector3(1.34f, 0.05f, 0.66f), p.MesaClara, layer, false);
            CrearPrimitiva("Borde_Azul", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.75f, -0.18f), new Vector3(1.34f, 0.052f, 0.03f), p.AzulSilla, layer, false);
            CrearPrimitiva("Faldilla", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.50f, 0.42f), new Vector3(1.24f, 0.45f, 0.04f), p.MolduraGris, layer, false);
            CrearPrimitiva("Lateral_Izq", PrimitiveType.Cube, root.transform, new Vector3(-0.62f, 0.37f, 0.14f), new Vector3(0.05f, 0.74f, 0.60f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Lateral_Der", PrimitiveType.Cube, root.transform, new Vector3(0.62f, 0.37f, 0.14f), new Vector3(0.05f, 0.74f, 0.60f), p.AluminioClaro, layer, false);

            CrearPrimitiva("Silla_Asiento", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.45f, -0.34f), new Vector3(0.46f, 0.06f, 0.44f), p.AzulSilla, layer, false);
            CrearPrimitiva("Silla_Respaldo", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.76f, -0.54f), new Vector3(0.46f, 0.42f, 0.06f), p.AzulSilla, layer, false);
            CrearPrimitiva("Silla_Base", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.22f, -0.34f), new Vector3(0.07f, 0.22f, 0.07f), p.MetalOscuro, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Escritorio_Docente_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabPizarraAcrilica(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Pizarra_Acrilica_FICCT");
            root.layer = layer;

            CrearPrimitiva("Superficie_Blanca", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(2.90f, 1.22f, 0.04f), p.PizarraBlanca, layer, false);
            CrearPrimitiva("Marco_Sup", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.63f, 0f), new Vector3(3.00f, 0.05f, 0.07f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Marco_Inf_Bandeja", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.63f, -0.02f), new Vector3(3.00f, 0.05f, 0.12f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Marco_Izq", PrimitiveType.Cube, root.transform, new Vector3(-1.47f, 0f, 0f), new Vector3(0.05f, 1.26f, 0.07f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Marco_Der", PrimitiveType.Cube, root.transform, new Vector3(1.47f, 0f, 0f), new Vector3(0.05f, 1.26f, 0.07f), p.AluminioClaro, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Pizarra_Acrilica_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabEstacionComputo(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Estacion_Computo_FICCT");
            root.layer = layer;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, -0.06f);
            col.size = new Vector3(1.00f, 0.96f, 0.92f);

            ConstruirPuestoAllInOne(root.transform, 0f, p, layer);
            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Estacion_Computo_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabEstacionDobleLab(PaletaFicct p, int layer)
        {
            // Mesa larga clara con borde azul, patas grises, 2 All-in-One blancos, teclados/ratones blancos y 2 sillas azules (ref. foto laboratorio)
            GameObject root = new GameObject("Estacion_Doble_Lab_FICCT");
            root.layer = layer;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, -0.06f);
            col.size = new Vector3(2.00f, 0.96f, 0.92f);

            CrearPrimitiva("Tablero_Claro", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.75f, 0.12f), new Vector3(1.98f, 0.05f, 0.64f), p.MesaClara, layer, false);
            CrearPrimitiva("Borde_Azul_Mesa", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.75f, -0.205f), new Vector3(1.98f, 0.052f, 0.025f), p.AzulSilla, layer, false);
            CrearPrimitiva("Pata_Izq_1", PrimitiveType.Cube, root.transform, new Vector3(-0.92f, 0.37f, 0.38f), new Vector3(0.06f, 0.74f, 0.06f), p.MolduraGris, layer, false);
            CrearPrimitiva("Pata_Izq_2", PrimitiveType.Cube, root.transform, new Vector3(-0.92f, 0.37f, -0.14f), new Vector3(0.06f, 0.74f, 0.06f), p.MolduraGris, layer, false);
            CrearPrimitiva("Pata_Der_1", PrimitiveType.Cube, root.transform, new Vector3(0.92f, 0.37f, 0.38f), new Vector3(0.06f, 0.74f, 0.06f), p.MolduraGris, layer, false);
            CrearPrimitiva("Pata_Der_2", PrimitiveType.Cube, root.transform, new Vector3(0.92f, 0.37f, -0.14f), new Vector3(0.06f, 0.74f, 0.06f), p.MolduraGris, layer, false);

            ConstruirEquipoAllInOneYSilla(root.transform, -0.48f, p, layer);
            ConstruirEquipoAllInOneYSilla(root.transform, 0.48f, p, layer);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Estacion_Doble_Lab_FICCT.prefab", root);
        }

        private static void ConstruirPuestoAllInOne(Transform root, float offsetX, PaletaFicct p, int layer)
        {
            CrearPrimitiva("Tablero_Claro", PrimitiveType.Cube, root, new Vector3(offsetX, 0.75f, 0.12f), new Vector3(0.98f, 0.05f, 0.64f), p.MesaClara, layer, false);
            CrearPrimitiva("Borde_Azul_Mesa", PrimitiveType.Cube, root, new Vector3(offsetX, 0.75f, -0.205f), new Vector3(0.98f, 0.052f, 0.025f), p.AzulSilla, layer, false);
            CrearPrimitiva("Pata_Izq", PrimitiveType.Cube, root, new Vector3(offsetX - 0.44f, 0.37f, 0.12f), new Vector3(0.05f, 0.74f, 0.56f), p.MolduraGris, layer, false);
            CrearPrimitiva("Pata_Der", PrimitiveType.Cube, root, new Vector3(offsetX + 0.44f, 0.37f, 0.12f), new Vector3(0.05f, 0.74f, 0.56f), p.MolduraGris, layer, false);
            ConstruirEquipoAllInOneYSilla(root, offsetX, p, layer);
        }

        private static void ConstruirEquipoAllInOneYSilla(Transform parent, float ox, PaletaFicct p, int layer)
        {
            // All-in-One blanco (estilo iMac de la fotografia: soporte aluminio, respaldo blanco limpio, bisel frontal fino)
            CrearPrimitiva("AIO_Base", PrimitiveType.Cube, parent, new Vector3(ox, 0.785f, 0.25f), new Vector3(0.18f, 0.015f, 0.15f), p.AluminioClaro, layer, false);
            CrearPrimitiva("AIO_Soporte", PrimitiveType.Cube, parent, new Vector3(ox, 0.88f, 0.29f), new Vector3(0.07f, 0.18f, 0.025f), p.AluminioClaro, layer, false, new Vector3(-12f, 0f, 0f));
            CrearPrimitiva("AIO_CuerpoBlanco", PrimitiveType.Cube, parent, new Vector3(ox, 1.05f, 0.25f), new Vector3(0.56f, 0.36f, 0.025f), p.BlancoEquipo, layer, false);
            CrearPrimitiva("AIO_Pantalla", PrimitiveType.Cube, parent, new Vector3(ox, 1.06f, 0.234f), new Vector3(0.52f, 0.31f, 0.008f), p.PantallaPc, layer, false);

            // Teclado y raton blancos sobre mesa clara
            CrearPrimitiva("Teclado_Blanco", PrimitiveType.Cube, parent, new Vector3(ox - 0.05f, 0.784f, -0.02f), new Vector3(0.32f, 0.016f, 0.12f), p.BlancoEquipo, layer, false);
            CrearPrimitiva("Raton_Blanco", PrimitiveType.Cube, parent, new Vector3(ox + 0.18f, 0.784f, -0.02f), new Vector3(0.06f, 0.02f, 0.10f), p.BlancoEquipo, layer, false);

            // Silla azul ergonomica
            CrearPrimitiva("Silla_Asiento", PrimitiveType.Cube, parent, new Vector3(ox, 0.45f, -0.34f), new Vector3(0.42f, 0.05f, 0.40f), p.AzulSilla, layer, false);
            CrearPrimitiva("Silla_Respaldo", PrimitiveType.Cube, parent, new Vector3(ox, 0.73f, -0.52f), new Vector3(0.42f, 0.34f, 0.05f), p.AzulSilla, layer, false, new Vector3(-8f, 0f, 0f));
            CrearPrimitiva("Silla_Columna", PrimitiveType.Cylinder, parent, new Vector3(ox, 0.22f, -0.34f), new Vector3(0.05f, 0.22f, 0.05f), p.MetalOscuro, layer, false);
        }

        private static GameObject CrearPrefabLuminariaLineal(PaletaFicct p, int layer)
        {
            // Luminaria blanca alargada longitudinal de pasillo (2.20m) como en la fotografia
            GameObject root = new GameObject("Luminaria_Lineal_FICCT");
            root.layer = layer;

            CrearPrimitiva("Base_Luminaria", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(2.24f, 0.035f, 0.20f), p.BlancoEquipo, layer, false);
            CrearPrimitiva("Tubo_LED", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.024f, 0f), new Vector3(2.14f, 0.018f, 0.14f), p.LuminariaLed, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Luminaria_Lineal_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabLuminariaEmpotrada(PaletaFicct p, int layer)
        {
            // Luminaria empotrada cuadrada/circular como en el techo del laboratorio
            GameObject root = new GameObject("Luminaria_Empotrada_FICCT");
            root.layer = layer;

            CrearPrimitiva("Marco_Empotrado", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.48f, 0.025f, 0.48f), p.BlancoEquipo, layer, false);
            CrearPrimitiva("Difusor_LED", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.016f, 0f), new Vector3(0.40f, 0.012f, 0.40f), p.LuminariaLed, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Luminaria_Empotrada_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabMarcoPuerta(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Marco_Puerta_FICCT");
            root.layer = layer;

            CrearPrimitiva("Jamba_Izq", PrimitiveType.Cube, root.transform, new Vector3(-0.65f, 1.07f, 0f), new Vector3(0.09f, 2.14f, 0.26f), p.MolduraGris, layer, false);
            CrearPrimitiva("Jamba_Der", PrimitiveType.Cube, root.transform, new Vector3(0.65f, 1.07f, 0f), new Vector3(0.09f, 2.14f, 0.26f), p.MolduraGris, layer, false);
            CrearPrimitiva("Dintel_Marco", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.15f, 0f), new Vector3(1.40f, 0.09f, 0.26f), p.MolduraGris, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Marco_Puerta_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabBancaPatio(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Banca_Patio_FICCT");
            root.layer = layer;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.42f, 0f);
            col.size = new Vector3(1.85f, 0.84f, 0.62f);

            CrearPrimitiva("Asiento_Madera", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.44f, 0.04f), new Vector3(1.80f, 0.07f, 0.44f), p.MaderaClara, layer, false);
            CrearPrimitiva("Respaldo_Madera", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.72f, -0.18f), new Vector3(1.80f, 0.28f, 0.06f), p.MaderaClara, layer, false, new Vector3(-10f, 0f, 0f));
            CrearPrimitiva("Pata_Izq", PrimitiveType.Cube, root.transform, new Vector3(-0.76f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.44f), p.MetalOscuro, layer, false);
            CrearPrimitiva("Pata_Der", PrimitiveType.Cube, root.transform, new Vector3(0.76f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.44f), p.MetalOscuro, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Banca_Patio_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabJardineraArbol(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Jardinera_Arbol_FICCT");
            root.layer = layer;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.35f, 0f);
            col.size = new Vector3(2.20f, 0.70f, 2.20f);

            CrearPrimitiva("Base_Jardinera", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(2.20f, 0.44f, 2.20f), p.ConcretoBlanco, layer, false);
            CrearPrimitiva("Cesped_Jardinera", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.96f, 0.04f, 1.96f), p.Cesped, layer, false);
            CrearPrimitiva("Tronco", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.65f, 0f), new Vector3(0.32f, 1.25f, 0.32f), p.Tronco, layer, false);
            CrearPrimitiva("Copa_Principal", PrimitiveType.Sphere, root.transform, new Vector3(0f, 3.25f, 0f), new Vector3(2.60f, 1.90f, 2.60f), p.Follaje, layer, false);
            CrearPrimitiva("Copa_Secundaria", PrimitiveType.Sphere, root.transform, new Vector3(0.65f, 2.85f, 0.40f), new Vector3(1.65f, 1.35f, 1.65f), p.Follaje, layer, false);
            CrearPrimitiva("Copa_Terciaria", PrimitiveType.Sphere, root.transform, new Vector3(-0.60f, 2.95f, -0.35f), new Vector3(1.55f, 1.30f, 1.55f), p.Follaje, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Jardinera_Arbol_FICCT.prefab", root);
        }

        private static GameObject CrearPrefabBasurero(PaletaFicct p, int layer)
        {
            GameObject root = new GameObject("Basurero_FICCT");
            root.layer = layer;

            CrearPrimitiva("Cuerpo_Basurero", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.32f, 0.32f, 0.32f), p.AzulInstitucional, layer, false);
            CrearPrimitiva("Borde_Superior", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.64f, 0f), new Vector3(0.34f, 0.02f, 0.34f), p.MetalOscuro, layer, false);

            return GuardarPrefabYLimpiar($"{CarpetaPrefabsFicct}/Basurero_FICCT.prefab", root);
        }

        private static GameObject GuardarPrefabYLimpiar(string assetPath, GameObject root)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void ConstruirFachadaModulo236(Transform edificio, PaletaFicct p, PrefabsFicct prefabs, int layer)
        {
            Transform antiguo = edificio.Find("Fachada_Modulo236");
            if (antiguo != null) Undo.DestroyObjectImmediate(antiguo.gameObject);

            GameObject root = new GameObject("Fachada_Modulo236");
            root.layer = layer;
            root.transform.SetParent(edificio, false);
            Undo.RegisterCreatedObjectUndo(root, "Crear Fachada_Modulo236");

            // 1. Cornisas de concreto blanco/gris diferenciando claramente los 4 pisos
            for (int piso = 1; piso <= CantidadPisos; piso++)
            {
                float yBanda = piso * AlturaPiso - 0.04f;
                Material matBanda = (piso == CantidadPisos) ? p.MolduraGris : p.ConcretoBlanco;
                float altoBanda = (piso == CantidadPisos) ? 0.34f : 0.22f;

                CrearBloque($"Cornisa_Este_P{piso}", root.transform, new Vector3(24.08f, yBanda, 9f), new Vector3(0.24f, altoBanda, 18.4f), matBanda, layer, false);
                CrearBloque($"Cornisa_Oeste_P{piso}", root.transform, new Vector3(-0.08f, yBanda, 9f), new Vector3(0.24f, altoBanda, 18.4f), matBanda, layer, false);
                CrearBloque($"Cornisa_Sur_P{piso}", root.transform, new Vector3(12f, yBanda, -0.08f), new Vector3(24.4f, altoBanda, 0.24f), matBanda, layer, false);
                CrearBloque($"Cornisa_Norte_P{piso}", root.transform, new Vector3(12f, yBanda, 18.08f), new Vector3(24.4f, altoBanda, 0.24f), matBanda, layer, false);
            }

            // Zocalo exterior gris
            CrearBloque("Zocalo_Oeste", root.transform, new Vector3(-0.05f, 0.20f, 9f), new Vector3(0.14f, 0.40f, 18.2f), p.MolduraGris, layer, false);
            CrearBloque("Zocalo_Sur", root.transform, new Vector3(12f, 0.20f, -0.05f), new Vector3(24.2f, 0.40f, 0.14f), p.MolduraGris, layer, false);
            CrearBloque("Zocalo_Norte", root.transform, new Vector3(12f, 0.20f, 18.05f), new Vector3(24.2f, 0.40f, 0.14f), p.MolduraGris, layer, false);

            // 2. Columnas estructurales de concreto blanco en el perimetro
            float altoTotal = CantidadPisos * AlturaPiso + 0.1f;
            float[] xs = { 0f, 6f, 12f, 18f, 24f };
            float[] zs = { 0f, 6f, 12f, 18f };
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < xs.Length; i++).
            for (int i = 0; i < xs.Length; i++)
            {
                CrearBloque($"Columna_Sur_{i}", root.transform, new Vector3(xs[i], altoTotal * 0.5f, -0.10f), new Vector3(0.38f, altoTotal, 0.26f), p.ConcretoBlanco, layer, false);
                CrearBloque($"Columna_Norte_{i}", root.transform, new Vector3(xs[i], altoTotal * 0.5f, 18.10f), new Vector3(0.38f, altoTotal, 0.26f), p.ConcretoBlanco, layer, false);
            }
            // Repite este bloque controlando el indice del ciclo (int j = 0; j < zs.Length; j++).
            for (int j = 0; j < zs.Length; j++)
            {
                CrearBloque($"Columna_Oeste_{j}", root.transform, new Vector3(-0.10f, altoTotal * 0.5f, zs[j]), new Vector3(0.26f, altoTotal, 0.38f), p.ConcretoBlanco, layer, false);
                CrearBloque($"Columna_Este_{j}", root.transform, new Vector3(24.10f, altoTotal * 0.5f, zs[j]), new Vector3(0.26f, altoTotal, 0.38f), p.ConcretoBlanco, layer, false);
            }

            // 3. Portico abierto y galeria cubierta de entrada inspirados en la fotografia exterior (columnas altas gris oscuro + balcon P2 con barandal horizontal)
            GameObject portico = new GameObject("Portico_Entrada_Principal");
            portico.layer = layer;
            portico.transform.SetParent(root.transform, false);

            // Dos columnas altas gris oscuro flanqueando la entrada principal (z=7.25 y z=10.75, dejando libre todo el paso y la rampa verde)
            CrearBloque("Columna_Alta_Entrada_Sur", portico.transform, new Vector3(26.15f, 3.22f, 7.25f), new Vector3(0.58f, 6.44f, 0.58f), p.ColumnaGrisOscuro, layer, true);
            CrearBloque("Columna_Alta_Entrada_Norte", portico.transform, new Vector3(26.15f, 3.22f, 10.75f), new Vector3(0.58f, 6.44f, 0.58f), p.ColumnaGrisOscuro, layer, true);

            // Losa de cubierta / galeria del portico y pasarela abierta de 2do piso (x in [24.0, 26.45], z in [1.2, 16.8])
            CrearBloque("Losa_Galeria_P2", portico.transform, new Vector3(25.22f, 3.16f, 9.0f), new Vector3(2.45f, 0.22f, 15.8f), p.ConcretoBlanco, layer, false);
            CrearBloque("Techo_Portico_Alto", portico.transform, new Vector3(25.25f, 6.42f, 9.0f), new Vector3(2.55f, 0.28f, 15.9f), p.ConcretoBlanco, layer, false);

            // Columnas blancas de la galeria lateral izquierda/derecha (z=1.5 y z=16.5; sin obstaculizar salida emergencia en z=3 ni principal en z=9)
            CrearBloque("Columna_Galeria_Sur_Ext", portico.transform, new Vector3(26.15f, 3.22f, 1.45f), new Vector3(0.46f, 6.44f, 0.46f), p.ConcretoBlanco, layer, true);
            CrearBloque("Columna_Galeria_Norte_Mid", portico.transform, new Vector3(26.15f, 3.22f, 13.6f), new Vector3(0.46f, 6.44f, 0.46f), p.ConcretoBlanco, layer, true);
            CrearBloque("Columna_Galeria_Norte_Ext", portico.transform, new Vector3(26.15f, 3.22f, 16.55f), new Vector3(0.46f, 6.44f, 0.46f), p.ConcretoBlanco, layer, true);

            // Barandal horizontal oscuro en el nivel 2 abierto de la galeria (como en la foto de entrada)
            CrearBloque("Barandal_Balcon_P2_Sup", portico.transform, new Vector3(26.28f, 4.18f, 9.0f), new Vector3(0.06f, 0.06f, 15.2f), p.PasamanosCafe, layer, false);
            CrearBloque("Barandal_Balcon_P2_Med", portico.transform, new Vector3(26.28f, 3.82f, 9.0f), new Vector3(0.05f, 0.05f, 15.2f), p.MetalOscuro, layer, false);
            CrearBloque("Barandal_Balcon_P2_Inf", portico.transform, new Vector3(26.28f, 3.48f, 9.0f), new Vector3(0.05f, 0.05f, 15.2f), p.MetalOscuro, layer, false);

            // Bancas corridas laterales bajo la galeria cubierta (zona norte z=14.6 contra pared solidificada, sin tapar salidas)
            InstanciarElemento(prefabs.BancaPatio, "Banca_Galeria_Norte", portico.transform, new Vector3(24.48f, 0f, 14.8f), new Vector3(0f, 90f, 0f));

            // 4. Ventanas rectangulares con vidrio, marcos, cortinas y aires acondicionados en los 4 pisos
            int winIdx = 1;
            int acIdx = 1;
            for (int piso = 1; piso <= CantidadPisos; piso++)
            {
                float yWin = (piso - 1) * AlturaPiso + 1.65f;
                float yAc = (piso - 1) * AlturaPiso + 2.35f;

                // Comprueba la condicion (piso >= 2) antes de ejecutar este bloque y evita estados no validos.
                if (piso >= 2)
                {
                    InstanciarElemento(prefabs.VentanaCortina, $"Ventana_Este_P{piso}_S_{winIdx++}", root.transform, new Vector3(24f, yWin, 3.0f), new Vector3(0f, 90f, 0f));
                    InstanciarElemento(prefabs.VentanaSimple, $"Ventana_Este_P{piso}_C_{winIdx++}", root.transform, new Vector3(24f, yWin, 9.0f), new Vector3(0f, 90f, 0f));
                }
                InstanciarElemento(prefabs.VentanaCortina, $"Ventana_Este_P{piso}_N_{winIdx++}", root.transform, new Vector3(24f, yWin, 15.0f), new Vector3(0f, 90f, 0f));
                InstanciarElemento(prefabs.AireAcondicionado, $"AireAcondicionado_Este_P{piso}_{acIdx++}", root.transform, new Vector3(24.08f, yAc, 16.9f), new Vector3(0f, 90f, 0f));

                float[] centros = { 3f, 9f, 15f, 21f };
                // Repite este bloque controlando el indice del ciclo (int c = 0; c < centros.Length; c++).
                for (int c = 0; c < centros.Length; c++)
                {
                    GameObject prefSur = (c == 2) ? prefabs.VentanaSimple : prefabs.VentanaCortina;
                    InstanciarElemento(prefSur, $"Ventana_Sur_P{piso}_{winIdx++}", root.transform, new Vector3(centros[c], yWin, 0f), new Vector3(0f, 180f, 0f));

                    GameObject prefNorte = (c == 0) ? prefabs.VentanaSimple : prefabs.VentanaCortina;
                    // En P2 y P4 los laboratorios (c==1,2) llevan pared blanca limpia detras de la pizarra (como foto 3)
                    bool esParedPizarraLab = (piso == 2 || piso == 4) && (c == 1 || c == 2);
                    // Comprueba la condicion (!esParedPizarraLab) antes de ejecutar este bloque y evita estados no validos.
                    if (!esParedPizarraLab)
                    {
                        InstanciarElemento(prefNorte, $"Ventana_Norte_P{piso}_{winIdx++}", root.transform, new Vector3(centros[c], yWin, 18f), Vector3.zero);
                    }

                    // Comprueba la condicion (c == 1 || c == 3) antes de ejecutar este bloque y evita estados no validos.
                    if (c == 1 || c == 3)
                    {
                        InstanciarElemento(prefabs.AireAcondicionado, $"AireAcondicionado_Norte_P{piso}_{acIdx++}", root.transform, new Vector3(centros[c] + 1.85f, yAc, 18.08f), Vector3.zero);
                    }
                }

                InstanciarElemento(prefabs.VentanaCortina, $"Ventana_Oeste_P{piso}_S_{winIdx++}", root.transform, new Vector3(0f, yWin, 3.0f), new Vector3(0f, -90f, 0f));
                InstanciarElemento(prefabs.VentanaSimple, $"Ventana_Oeste_P{piso}_C_{winIdx++}", root.transform, new Vector3(0f, yWin, 9.0f), new Vector3(0f, -90f, 0f));
                InstanciarElemento(prefabs.AireAcondicionado, $"AireAcondicionado_Oeste_P{piso}_{acIdx++}", root.transform, new Vector3(-0.08f, yAc, 4.9f), new Vector3(0f, -90f, 0f));
            }

            // 5. Letrero institucional FICCT - UAGRM y Numero 236 en fachada superior
            CrearBloque("Letrero_FICCT_UAGRM", root.transform, new Vector3(24.22f, 12.25f, 9.0f), new Vector3(0.12f, 1.10f, 10.4f), p.AzulInstitucional, layer, false);
            CrearLetrero3D("Texto_FICCT_UAGRM", root.transform, new Vector3(24.30f, 12.42f, 9.0f), new Vector3(0f, -90f, 0f),
                "FICCT - UAGRM", 9.6f, 0.62f, Color.white, 4.4f);
            CrearLetrero3D("Subtitulo_FICCT", root.transform, new Vector3(24.30f, 11.88f, 9.0f), new Vector3(0f, -90f, 0f),
                "FACULTAD DE INGENIERIA EN CIENCIAS DE LA COMPUTACION Y TELECOMUNICACIONES", 9.8f, 0.35f, Color.white, 1.65f);

            CrearBloque("Numero_236_Fachada", root.transform, new Vector3(24.26f, 10.75f, 9.0f), new Vector3(0.14f, 1.35f, 2.9f), p.ColumnaGrisOscuro, layer, false);
            CrearLetrero3D("Texto_236_Principal", root.transform, new Vector3(24.35f, 10.75f, 9.0f), new Vector3(0f, -90f, 0f),
                "236", 2.7f, 1.15f, Color.white, 7.6f);

            CrearBloque("Placa_Sur_FICCT", root.transform, new Vector3(12f, 12.25f, -0.22f), new Vector3(8.2f, 1.0f, 0.12f), p.AzulInstitucional, layer, false);
            CrearLetrero3D("Texto_Sur_FICCT", root.transform, new Vector3(12f, 12.25f, -0.30f), Vector3.zero,
                "FICCT - UAGRM  |  MODULO 236", 7.8f, 0.72f, Color.white, 3.2f);
        }

        private static void ConstruirPatioUniversitario(
            Transform patio,
            Transform puntoEncuentro,
            PaletaFicct p,
            PrefabsFicct prefabs,
            int layer)
        {
            // Aplicar pavimento rojizo exterior a todas las losas del patio conservando colliders y NavMesh
            Transform sueloPatio = patio.Find("Suelo_Patio");
            // Comprueba la condicion (sueloPatio != null) antes de ejecutar este bloque y evita estados no validos.
            if (sueloPatio != null)
            {
                // Recorre uno por uno los elementos de la coleccion (Renderer r in sueloPatio.GetComponentsInChildren<Renderer>(true)).
                foreach (Renderer r in sueloPatio.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = p.PavimentoRojizo;
                }
            }

            Transform antiguo = patio.Find("Mobiliario_Patio");
            if (antiguo != null) Undo.DestroyObjectImmediate(antiguo.gameObject);

            GameObject root = new GameObject("Mobiliario_Patio");
            root.layer = layer;
            root.transform.SetParent(patio, false);
            Undo.RegisterCreatedObjectUndo(root, "Crear Mobiliario_Patio");

            // Rampa/alfombra verde antideslizante en la entrada principal entre las 2 columnas gris oscuro (foto real)
            CrearBloque("Rampa_Verde_Entrada", root.transform, new Vector3(25.35f, 0.008f, 9.0f), new Vector3(2.85f, 0.016f, 2.95f), p.RampaVerde, layer, false);

            // Bordillo y baranda metalica tubular gris exterior en zona libre (norte del acceso principal, como en la foto 2)
            CrearBloque("Bordillo_Baranda", root.transform, new Vector3(29.0f, 0.06f, 15.0f), new Vector3(4.2f, 0.12f, 0.24f), p.ConcretoBlanco, layer, false);
            CrearBloque("Baranda_Patio_Tubular_Sup", root.transform, new Vector3(29.0f, 0.85f, 15.0f), new Vector3(4.1f, 0.045f, 0.045f), p.AluminioClaro, layer, true);
            CrearBloque("Baranda_Patio_Tubular_Med", root.transform, new Vector3(29.0f, 0.50f, 15.0f), new Vector3(4.1f, 0.035f, 0.035f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Poste_Baranda_1", PrimitiveType.Cylinder, root.transform, new Vector3(27.0f, 0.45f, 15.0f), new Vector3(0.05f, 0.45f, 0.05f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Poste_Baranda_2", PrimitiveType.Cylinder, root.transform, new Vector3(29.0f, 0.45f, 15.0f), new Vector3(0.05f, 0.45f, 0.05f), p.AluminioClaro, layer, false);
            CrearPrimitiva("Poste_Baranda_3", PrimitiveType.Cylinder, root.transform, new Vector3(31.0f, 0.45f, 15.0f), new Vector3(0.05f, 0.45f, 0.05f), p.AluminioClaro, layer, false);

            // Poste metalico de iluminacion exterior junto al borde del patio
            CrearPrimitiva("Poste_Luz_Patio", PrimitiveType.Cylinder, root.transform, new Vector3(27.8f, 3.2f, 15.4f), new Vector3(0.09f, 3.2f, 0.09f), p.AluminioClaro, layer, false);

            // Franjas de cesped perimetrales y arboles
            CrearBloque("Cesped_Norte", root.transform, new Vector3(33.5f, 0.010f, 18.9f), new Vector3(15.8f, 0.02f, 3.6f), p.Cesped, layer, false);
            CrearBloque("Cesped_Sur", root.transform, new Vector3(33.5f, 0.010f, -2.05f), new Vector3(15.8f, 0.02f, 1.5f), p.Cesped, layer, false);

            Vector3[] posArboles =
            {
                new Vector3(27.2f, 0f, 19.0f),
                new Vector3(33.5f, 0f, 19.0f),
                new Vector3(40.1f, 0f, 19.0f),
                new Vector3(40.1f, 0f, 11.5f),
                new Vector3(40.1f, 0f, 1.5f),
                new Vector3(27.5f, 0f, -1.6f)
            };
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < posArboles.Length; i++).
            for (int i = 0; i < posArboles.Length; i++)
            {
                InstanciarElemento(prefabs.JardineraArbol, $"Jardinera_Arbol_{i + 1}", root.transform, posArboles[i], new Vector3(0f, i * 47f, 0f));
            }

            (Vector3 pos, float rotY)[] posBancas =
            {
                (new Vector3(33.5f, 0f, 16.5f), 0f),
                (new Vector3(37.5f, 0f, 16.5f), 0f),
                (new Vector3(40.7f, 0f, 8.0f), 90f),
                (new Vector3(40.7f, 0f, 4.5f), 90f)
            };
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < posBancas.Length; i++).
            for (int i = 0; i < posBancas.Length; i++)
            {
                InstanciarElemento(prefabs.BancaPatio, $"Banca_Patio_{i + 1}", root.transform, posBancas[i].pos, new Vector3(0f, posBancas[i].rotY, 0f));
            }

            // Contorno visual en PuntoEncuentro sin destruir el objeto
            Transform bordeExistente = puntoEncuentro.Find("Contorno_PuntoEncuentro");
            // Comprueba la condicion (bordeExistente != null) Undo.DestroyObjectImmediate(bordeExistente.gameObject) antes de ejecutar este bloque y evita estados no validos.
            if (bordeExistente != null) Undo.DestroyObjectImmediate(bordeExistente.gameObject);
            GameObject contorno = new GameObject("Contorno_PuntoEncuentro");
            contorno.layer = layer;
            contorno.transform.SetParent(puntoEncuentro, false);
            CrearBloque("Borde_N", contorno.transform, new Vector3(33f, 0.016f, 8.3f), new Vector3(4.7f, 0.016f, 0.14f), p.AzulInstitucional, layer, false);
            CrearBloque("Borde_S", contorno.transform, new Vector3(33f, 0.016f, 3.7f), new Vector3(4.7f, 0.016f, 0.14f), p.AzulInstitucional, layer, false);
            CrearBloque("Borde_E", contorno.transform, new Vector3(35.3f, 0.016f, 6.0f), new Vector3(0.14f, 0.016f, 4.7f), p.AzulInstitucional, layer, false);
            CrearBloque("Borde_O", contorno.transform, new Vector3(30.7f, 0.016f, 6.0f), new Vector3(0.14f, 0.016f, 4.7f), p.AzulInstitucional, layer, false);
        }

        private static void ConstruirAmbientacionInteriores(
            Transform edificio,
            Transform pisosParent,
            PaletaFicct p,
            PrefabsFicct prefabs,
            int layer)
        {
            Transform antiguo = edificio.Find("Ambientacion_Interior");
            if (antiguo != null) Undo.DestroyObjectImmediate(antiguo.gameObject);

            GameObject root = new GameObject("Ambientacion_Interior");
            root.layer = layer;
            root.transform.SetParent(edificio, false);
            Undo.RegisterCreatedObjectUndo(root, "Crear Ambientacion_Interior");

            int lumIdx = 1;
            int marcoIdx = 1;
            int cartelIdx = 1;
            int winAltaIdx = 1;

            for (int piso = 1; piso <= CantidadPisos; piso++)
            {
                float floorY = (piso - 1) * AlturaPiso;
                float yTecho = floorY + 2.97f;
                float yCieloRaso = floorY + 2.985f;
                float yViga = floorY + 2.86f;
                float yWinAlta = floorY + 2.48f;
                float yCartelPiso = floorY + 2.25f;

                // Cielo raso blanco liso bajo losas reales (evita ver las juntas de ceramica en el techo, sin tapar huecos de escalera)
                float[] xsLosa = { 3f, 9f, 15f, 21f };
                float[] zsLosa = { 3f, 9f, 15f };
                // Repite este bloque controlando el indice del ciclo (int col = 0; col < xsLosa.Length; col++).
                for (int col = 0; col < xsLosa.Length; col++)
                {
                    // Repite este bloque controlando el indice del ciclo (int row = 0; row < zsLosa.Length; row++).
                    for (int row = 0; row < zsLosa.Length; row++)
                    {
                        bool esHuecoPrincipal = (col == 0 && row == 2 && piso < CantidadPisos);
                        bool esHuecoEmergencia = (col == 2 && row == 0 && piso < CantidadPisos);
                        // Comprueba la condicion (esHuecoPrincipal || esHuecoEmergencia) antes de ejecutar este bloque y evita estados no validos.
                        if (esHuecoPrincipal || esHuecoEmergencia) continue;

                        CrearBloque($"CieloRaso_P{piso}_C{col}_R{row}", root.transform,
                            new Vector3(xsLosa[col], yCieloRaso, zsLosa[row]), new Vector3(5.96f, 0.015f, 5.96f),
                            p.ParedBlanca, layer, false);
                    }
                }

                // Vigas longitudinales superiores en bordes del pasillo y pilares rectangulares (como en fotos 4, 5, 6)
                CrearBloque($"Viga_Pasillo_Sur_P{piso}", root.transform, new Vector3(12f, yViga, 6.18f), new Vector3(23.8f, 0.24f, 0.20f), p.ParedBlanca, layer, false);
                CrearBloque($"Viga_Pasillo_Norte_P{piso}", root.transform, new Vector3(12f, yViga, 11.82f), new Vector3(23.8f, 0.24f, 0.20f), p.ParedBlanca, layer, false);

                float[] xPilastras = { 0.14f, 6.0f, 12.0f, 18.0f, 23.86f };
                // Repite este bloque controlando el indice del ciclo (int k = 0; k < xPilastras.Length; k++).
                for (int k = 0; k < xPilastras.Length; k++)
                {
                    CrearBloque($"Columna_Pasillo_S_P{piso}_{k}", root.transform, new Vector3(xPilastras[k], floorY + 1.45f, 6.11f), new Vector3(0.30f, 2.90f, 0.08f), p.ParedBlanca, layer, false);
                    CrearBloque($"Columna_Pasillo_N_P{piso}_{k}", root.transform, new Vector3(xPilastras[k], floorY + 1.45f, 11.89f), new Vector3(0.30f, 2.90f, 0.08f), p.ParedBlanca, layer, false);
                }

                // Nicho oscuro con dos puertas de ascensor en el extremo Oeste del pasillo (x=0.14, z=9.0 - ref. foto 6)
                CrearBloque($"Nicho_Ascensor_Fondo_P{piso}", root.transform, new Vector3(0.14f, floorY + 1.38f, 9.0f), new Vector3(0.06f, 2.76f, 4.2f), p.ColumnaGrisOscuro, layer, false);
                CrearBloque($"Ascensor_Puerta1_P{piso}", root.transform, new Vector3(0.18f, floorY + 1.10f, 7.95f), new Vector3(0.04f, 2.20f, 1.15f), p.AscensorCrema, layer, false);
                CrearBloque($"Ascensor_Puerta2_P{piso}", root.transform, new Vector3(0.18f, floorY + 1.10f, 10.05f), new Vector3(0.04f, 2.20f, 1.15f), p.AscensorCrema, layer, false);
                CrearPlacaPuerta($"Cartel_Ascensor_P{piso}_{cartelIdx++}", root.transform, new Vector3(0.19f, floorY + 1.65f, 9.0f), new Vector3(0f, -90f, 0f), $"ASCENSORES P{piso}", p.AzulInstitucional);

                // Basurero en esquina del pasillo junto a pilastra x=5.65, z=11.55 (fuera del centro de circulacion)
                InstanciarElemento(prefabs.BasureroFicct, $"Basurero_Pasillo_P{piso}", root.transform, new Vector3(5.65f, floorY, 11.55f), Vector3.zero);

                // Luminarias blancas alargadas alineadas por el centro del pasillo (foto 7) + empotradas en aulas/labs (foto 3)
                float[] xLums = { 3f, 9f, 15f, 21f };
                for (int c = 0; c < xLums.Length; c++)
                {
                    InstanciarElemento(prefabs.LuminariaLineal, $"Luminaria_Pasillo_P{piso}_{lumIdx++}", root.transform, new Vector3(xLums[c], yTecho, 9f), Vector3.zero);
                    // Comprueba la condicion (!(c == 0 && piso < CantidadPisos)) antes de ejecutar este bloque y evita estados no validos.
                    if (!(c == 0 && piso < CantidadPisos))
                    {
                        InstanciarElemento(prefabs.LuminariaEmpotrada, $"Luminaria_Norte_P{piso}_{lumIdx++}", root.transform, new Vector3(xLums[c], yTecho, 15f), Vector3.zero);
                    }
                    // Comprueba la condicion (!(c == 2 && piso < CantidadPisos)) antes de ejecutar este bloque y evita estados no validos.
                    if (!(c == 2 && piso < CantidadPisos))
                    {
                        InstanciarElemento(prefabs.LuminariaEmpotrada, $"Luminaria_Sur_P{piso}_{lumIdx++}", root.transform, new Vector3(xLums[c], yTecho, 3f), Vector3.zero);
                    }
                }

                // Marcos de puerta, ventanas altas de corredor y placas azules junto a puertas
                string[] etiquetasSur = ObtenerEtiquetasFilaSur(piso);
                for (int c = 0; c < xLums.Length; c++)
                {
                    // Comprueba la condicion (c == 2) antes de ejecutar este bloque y evita estados no validos.
                    if (c == 2) continue; // Caja Escalera Emergencia abierta
                    InstanciarElemento(prefabs.MarcoPuerta, $"Marco_Puerta_Sur_P{piso}_{marcoIdx++}", root.transform, new Vector3(xLums[c], floorY, 6f), Vector3.zero);
                    InstanciarElemento(prefabs.VentanaAltaCorredor, $"VentanaAlta_Sur_P{piso}_{winAltaIdx++}", root.transform, new Vector3(xLums[c] - 1.75f, yWinAlta, 6f), Vector3.zero);
                    // Comprueba la condicion (!string.IsNullOrEmpty(etiquetasSur[c])) antes de ejecutar este bloque y evita estados no validos.
                    if (!string.IsNullOrEmpty(etiquetasSur[c]))
                    {
                        CrearPlacaPuerta($"Cartel_Aula_Sur_P{piso}_{cartelIdx++}", root.transform, new Vector3(xLums[c] + 1.15f, floorY + 1.65f, 6.13f), new Vector3(0f, 180f, 0f), etiquetasSur[c], p.AzulInstitucional);
                    }
                }

                string[] etiquetasNorte = ObtenerEtiquetasFilaNorte(piso);
                for (int c = 0; c < xLums.Length; c++)
                {
                    // Comprueba la condicion (c == 0) antes de ejecutar este bloque y evita estados no validos.
                    if (c == 0) continue; // Caja Escalera Principal abierta
                    InstanciarElemento(prefabs.MarcoPuerta, $"Marco_Puerta_Norte_P{piso}_{marcoIdx++}", root.transform, new Vector3(xLums[c], floorY, 12f), Vector3.zero);
                    InstanciarElemento(prefabs.VentanaAltaCorredor, $"VentanaAlta_Norte_P{piso}_{winAltaIdx++}", root.transform, new Vector3(xLums[c] - 1.75f, yWinAlta, 12f), Vector3.zero);
                    // Comprueba la condicion (!string.IsNullOrEmpty(etiquetasNorte[c])) antes de ejecutar este bloque y evita estados no validos.
                    if (!string.IsNullOrEmpty(etiquetasNorte[c]))
                    {
                        CrearPlacaPuerta($"Cartel_Aula_Norte_P{piso}_{cartelIdx++}", root.transform, new Vector3(xLums[c] + 1.15f, floorY + 1.65f, 11.87f), Vector3.zero, etiquetasNorte[c], p.AzulInstitucional);
                    }
                }

                // Marcos en salidas P1 y reja metalica decorativa estilo foto 8 sobre tramo cerrado de Escalera Principal P1
                if (piso == 1)
                {
                    InstanciarElemento(prefabs.MarcoPuerta, $"Marco_Puerta_SalPrincipal_{marcoIdx++}", root.transform, new Vector3(24f, floorY, 9f), new Vector3(0f, 90f, 0f));
                    InstanciarElemento(prefabs.MarcoPuerta, $"Marco_Puerta_SalEmergencia_{marcoIdx++}", root.transform, new Vector3(24f, floorY, 3f), new Vector3(0f, 90f, 0f));
                    InstanciarElemento(prefabs.MarcoPuerta, $"Marco_Puerta_SalaIni_104_{marcoIdx++}", root.transform, new Vector3(6f, floorY, 3f), new Vector3(0f, 90f, 0f));

                    // Dintel metalico enrollable + bastidor y reja horizontal en mitad bloqueada (x in [3.1, 5.7]) dejando libre Tramo1 (x in [0.2, 3.0])
                    CrearBloque("Reja_Escalera_Dintel_P1", root.transform, new Vector3(3.0f, 2.58f, 12.06f), new Vector3(5.6f, 0.36f, 0.20f), p.AluminioClaro, layer, false);
                    CrearBloque("Reja_Escalera_Poste_Izq", root.transform, new Vector3(3.08f, 1.24f, 12.10f), new Vector3(0.06f, 2.48f, 0.06f), p.AluminioClaro, layer, false);
                    CrearBloque("Reja_Escalera_Poste_Cen", root.transform, new Vector3(4.42f, 1.24f, 12.10f), new Vector3(0.05f, 2.48f, 0.05f), p.AluminioClaro, layer, false);
                    CrearBloque("Reja_Escalera_Poste_Der", root.transform, new Vector3(5.76f, 1.24f, 12.10f), new Vector3(0.06f, 2.48f, 0.06f), p.AluminioClaro, layer, false);
                    // Repite este bloque controlando el indice del ciclo (int bar = 0; bar < 12; bar++).
                    for (int bar = 0; bar < 12; bar++)
                    {
                        CrearBloque($"Reja_Escalera_Barra_{bar}", root.transform, new Vector3(4.42f, 0.22f + bar * 0.19f, 12.10f), new Vector3(2.64f, 0.020f, 0.03f), p.MetalOscuro, layer, false);
                    }

                    // 3 sillas rojas de espera en el acceso amplio izquierdo sin estorbar la escalera (foto 4)
                    for (int s = 0; s < 3; s++)
                    {
                        CrearSillaEsperaRoja(root.transform, $"Silla_Espera_Roja_{s + 1}", new Vector3(0.45f, 0f, 12.45f + s * 0.48f), 90f, p, layer);
                    }
                }

                // Carteles de piso junto a Escalera Principal y Escalera de Emergencia
                CrearPlacaPuerta($"Cartel_Piso_{piso}_EscPrincipal_{cartelIdx++}", root.transform, new Vector3(5.86f, yCartelPiso, 12.6f), new Vector3(0f, 90f, 0f), $"PISO {piso} - FICCT", p.AzulInstitucional);
                CrearPlacaPuerta($"Cartel_Piso_{piso}_EscEmergencia_{cartelIdx++}", root.transform, new Vector3(12.14f, yCartelPiso, 5.4f), new Vector3(0f, -90f, 0f), $"PISO {piso} - EMERG.", p.RojoUagrm);

                // Pasamanos laterales diagonales montados sobre pared blanca en cada tramo de escalera (fotos 4 y 5)
                if (piso < CantidadPisos)
                {
                    CrearPasamanosDiagonal($"Pasamanos_Lateral_Principal_P{piso}_1", root.transform,
                        new Vector3(0.20f, floorY + 0.90f, 13.7f), new Vector3(0.20f, floorY + AlturaPiso * 0.5f + 0.90f, 16.5f), p.PasamanosCafe, layer);
                    CrearPasamanosDiagonal($"Pasamanos_Lateral_Principal_P{piso}_2", root.transform,
                        new Vector3(5.80f, floorY + AlturaPiso * 0.5f + 0.90f, 16.5f), new Vector3(5.80f, floorY + AlturaPiso + 0.90f, 13.7f), p.PasamanosCafe, layer);

                    CrearPasamanosDiagonal($"Pasamanos_Lateral_Emerg_P{piso}_1", root.transform,
                        new Vector3(12.20f, floorY + 0.90f, 4.3f), new Vector3(12.20f, floorY + AlturaPiso * 0.5f + 0.90f, 1.5f), p.PasamanosCafe, layer);
                    CrearPasamanosDiagonal($"Pasamanos_Lateral_Emerg_P{piso}_2", root.transform,
                        new Vector3(17.80f, floorY + AlturaPiso * 0.5f + 0.90f, 1.5f), new Vector3(17.80f, floorY + AlturaPiso + 0.90f, 4.3f), p.PasamanosCafe, layer);
                }

                // Reemplazar cubos simples de aulas y laboratorios dentro de Piso_X/Espacios
                Transform espacios = pisosParent.Find($"Piso_{piso}/Espacios");
                // Comprueba la condicion (espacios != null) antes de ejecutar este bloque y evita estados no validos.
                if (espacios != null)
                {
                    ActualizarMobiliarioEspaciosPiso(piso, floorY, espacios, p, prefabs, layer);
                }
            }

            // Escaleras con peldanos y descansos grises + pasamanos oscuros (fotos 4 y 5)
            Transform escaleras = edificio.Find("Escaleras");
            // Comprueba la condicion (escaleras != null) antes de ejecutar este bloque y evita estados no validos.
            if (escaleras != null)
            {
                AplicarMaterialEscaleras(escaleras.Find("Escalera_Principal"), p.PeldanoGris, p.PasamanosCafe);
                AplicarMaterialEscaleras(escaleras.Find("Escalera_Emergencia"), p.PeldanoGris, p.RojoUagrm);
            }
        }

        private static void CrearPasamanosDiagonal(string nombre, Transform parent, Vector3 inicio, Vector3 fin, Material mat, int layer)
        {
            Vector3 delta = fin - inicio;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = (inicio + fin) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            go.transform.localScale = new Vector3(0.06f, 0.07f, delta.magnitude + 0.25f);
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            Collider c = go.GetComponent<Collider>();
            // Comprueba la condicion (c != null) Object.DestroyImmediate(c) antes de ejecutar este bloque y evita estados no validos.
            if (c != null) Object.DestroyImmediate(c);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static void CrearSillaEsperaRoja(Transform parent, string nombre, Vector3 pos, float rotY, PaletaFicct p, int layer)
        {
            GameObject go = new GameObject(nombre);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            CrearPrimitiva("Asiento", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.38f, 0.05f, 0.36f), p.RojoSilla, layer, false);
            CrearPrimitiva("Respaldo", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.66f, -0.16f), new Vector3(0.38f, 0.34f, 0.05f), p.RojoSilla, layer, false);
            CrearPrimitiva("Pata", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.05f, 0.21f, 0.05f), p.MetalOscuro, layer, false);
        }

        private static void AplicarMaterialEscaleras(Transform escRoot, Material matPeldanos, Material matBarandal)
        {
            // Comprueba la condicion (escRoot == null) antes de ejecutar este bloque y evita estados no validos.
            if (escRoot == null) return;
            // Recorre uno por uno los elementos de la coleccion (Transform t in escRoot.GetComponentsInChildren<Transform>(true)).
            foreach (Transform t in escRoot.GetComponentsInChildren<Transform>(true))
            {
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                Renderer r = t.GetComponent<Renderer>();
                // Comprueba la condicion (r == null) antes de ejecutar este bloque y evita estados no validos.
                if (r == null) continue;

                // Comprueba la condicion (t.name.StartsWith("Peldano_") || t.name == "Descanso_Intermedio") antes de ejecutar este bloque y evita estados no validos.
                if (t.name.StartsWith("Peldano_") || t.name == "Descanso_Intermedio")
                {
                    if (matPeldanos != null) r.sharedMaterial = matPeldanos;
                }
                else if (t.name.StartsWith("Barandal_"))
                {
                    if (matBarandal != null) r.sharedMaterial = matBarandal;
                }
            }
        }

        private static string[] ObtenerEtiquetasFilaSur(int piso)
        {
            switch (piso)
            {
                case 1: return new[] { "AULA 105", "AULA 104", "", "VESTIBULO" };
                case 2: return new[] { "AULA 202", "AULA 203", "", "AULA 204" };
                case 3: return new[] { "AULA 304", "AULA 305", "", "AULA 306" };
                default: return new[] { "AULA 402", "AULA 403", "", "DECANATO" };
            }
        }

        private static string[] ObtenerEtiquetasFilaNorte(int piso)
        {
            switch (piso)
            {
                case 1: return new[] { "", "AULA 101", "AULA 102", "AULA 103" };
                case 2: return new[] { "", "LAB. COMPUTO", "LAB. COMPUTO", "AULA 201" };
                case 3: return new[] { "", "AULA 301", "AULA 302", "AULA 303" };
                default: return new[] { "", "LAB. REDES (L41)", "LAB. REDES (L41)", "AULA 401" };
            }
        }

        private static void ActualizarMobiliarioEspaciosPiso(
            int piso,
            float floorY,
            Transform espacios,
            PaletaFicct p,
            PrefabsFicct prefabs,
            int layer)
        {
            for (int i = 0; i < espacios.childCount; i++)
            {
                Transform espacio = espacios.GetChild(i);
                string nombre = espacio.name;
                if (nombre.StartsWith("Pasillo_") || nombre.StartsWith("Vestibulo_")) continue;

                for (int c = espacio.childCount - 1; c >= 0; c--)
                {
                    Transform hijo = espacio.GetChild(c);
                    if (!hijo.name.StartsWith("Zona_"))
                    {
                        Undo.DestroyObjectImmediate(hijo.gameObject);
                    }
                }

                Vector3 center = espacio.position;
                // DEFENSA: La Oficina del Decano (Decanato) se construye procedimentalmente en Aula_404 (Piso 4)
                // en lugar de pupitres de aula, manteniendo el pasillo central libre en el NavMesh para el rescate.
                if (piso == 4 && nombre == "Aula_404")
                {
                    ConstruirOficinaDecano(espacio, center, floorY, p, layer);
                }
                else if (nombre.StartsWith("Laboratorio_"))
                {
                    // Reproduccion fiel de la fotografia real del laboratorio (12x6m: X in [6,18], Z in [12,18]):
                    // - Pizarra blanca al fondo Norte + proyector superior y parlante negro lateral izquierdo
                    // - Cortina azul oscuro de piso a techo sobre pared izquierda (x=6.16)
                    // - Ventanas altas con marco gris sobre pared derecha (x=17.92)
                    // - 2 columnas x 2 filas de mesas dobles con All-in-One blancos, teclados/ratones blancos y sillas azules
                    //   manteniendo libres puertas (z=12), waypoints (z=13.1), focos (10.2/13.8, 16.8) y rescatables (7.4/16.8, 16.6)
                    InstanciarElemento(prefabs.PizarraAcrilica, "Pizarra_Laboratorio", espacio, new Vector3(center.x, floorY + 1.55f, center.z + 2.84f), Vector3.zero);
                    InstanciarElemento(prefabs.EscritorioDocente, "Escritorio_Docente", espacio, new Vector3(center.x, floorY, center.z + 1.92f), new Vector3(0f, 180f, 0f));

                    // Parlante negro y proyector en la zona frontal como en foto 3
                    CrearBloque("Parlante_Lab", espacio, new Vector3(center.x - 5.55f, floorY + 2.35f, center.z + 2.65f), new Vector3(0.32f, 0.50f, 0.28f), p.MetalOscuro, layer, false);
                    CrearBloque("Proyector_Techo", espacio, new Vector3(center.x - 2.4f, floorY + 2.68f, center.z + 1.7f), new Vector3(0.34f, 0.14f, 0.30f), p.BlancoEquipo, layer, false);

                    // Cortinas azul oscuro con pliegues verticales en pared izquierda del laboratorio (x=6.14)
                    for (int pl = 0; pl < 10; pl++)
                    {
                        float pz = (center.z - 2.25f) + pl * 0.50f;
                        float offsetX = (pl % 2 == 0) ? 0.02f : -0.01f;
                        CrearBloque($"Cortina_Lab_Pliegue_{pl + 1}", espacio, new Vector3(center.x - 5.84f + offsetX, floorY + 1.46f, pz), new Vector3(0.06f, 2.84f, 0.44f), p.CortinaAzulOscuro, layer, false);
                    }

                    // Ventanas altas en pared derecha del laboratorio (x=17.94)
                    InstanciarElemento(prefabs.VentanaAltaCorredor, "VentanaAlta_Lab_Der_1", espacio, new Vector3(center.x + 5.92f, floorY + 2.48f, center.z - 1.2f), new Vector3(0f, 90f, 0f));
                    InstanciarElemento(prefabs.VentanaAltaCorredor, "VentanaAlta_Lab_Der_2", espacio, new Vector3(center.x + 5.92f, floorY + 2.48f, center.z + 1.2f), new Vector3(0f, 90f, 0f));

                    // 2 columnas x 2 filas de mesas dobles = 8 puestos All-in-One blancos
                    float[] colX = { center.x - 2.55f, center.x + 2.55f }; // x=9.45 y x=14.55 -> pasillo central 3.0m, laterales 2.4m
                    float[] rowZ = { center.z - 0.65f, center.z + 0.55f }; // z=14.35 y z=15.55 -> libre puerta/NPCs y focos/rescatables
                    int mesaIdx = 1;
                    for (int r = 0; r < rowZ.Length; r++)
                    {
                        for (int c = 0; c < colX.Length; c++)
                        {
                            InstanciarElemento(prefabs.EstacionDobleLab, $"Mesa_Lab_AllInOne_{mesaIdx++}", espacio, new Vector3(colX[c], floorY, rowZ[r]), Vector3.zero);
                        }
                    }
                }
                else if (nombre == "Sala_Inicial" || nombre == "Aula_104")
                {
                    InstanciarElemento(prefabs.PizarraAcrilica, "Pizarra_Aula", espacio, new Vector3(center.x + 2.84f, floorY + 1.55f, center.z), new Vector3(0f, 90f, 0f));
                    InstanciarElemento(prefabs.EscritorioDocente, "Escritorio_Docente", espacio, new Vector3(center.x - 1.8f, floorY, center.z - 1.75f), new Vector3(0f, 90f, 0f));
                }
                else
                {
                    bool esFilaSur = center.z < 6f;
                    InstanciarElemento(prefabs.PizarraAcrilica, "Pizarra_Aula", espacio, new Vector3(center.x + 2.84f, floorY + 1.55f, center.z), new Vector3(0f, 90f, 0f));
                    InstanciarElemento(prefabs.EscritorioDocente, "Escritorio_Docente", espacio,
                        new Vector3(center.x - 1.8f, floorY, esFilaSur ? center.z - 1.75f : center.z + 1.75f),
                        new Vector3(0f, 90f, 0f));

                    float[] px = { center.x - 1.75f, center.x - 0.55f };
                    float[] pz = esFilaSur
                        ? new[] { center.z - 0.55f, center.z + 0.65f }
                        : new[] { center.z - 0.65f, center.z + 0.55f };

                    int idx = 1;
                    for (int r = 0; r < px.Length; r++)
                    {
                        for (int q = 0; q < pz.Length; q++)
                        {
                            InstanciarElemento(prefabs.PupitreAzul, $"Pupitre_Azul_{idx++}", espacio, new Vector3(px[r], floorY, pz[q]), new Vector3(0f, 90f, 0f));
                        }
                    }
                }
            }
        }

        // DEFENSA: Implementacion de la Oficina del Decano (escritorio ejecutivo, silla principal y visitas,
        // laptop, estanteria con libros, archivador, alfombra azul y placa "DECANATO FICCT" sobre la pared).
        private static void ConstruirOficinaDecano(Transform espacio, Vector3 center, float floorY, PaletaFicct p, int layer)
        {
            GameObject oficina = new GameObject("Oficina_Decano");
            oficina.layer = layer;
            oficina.transform.SetParent(espacio, false);
            Undo.RegisterCreatedObjectUndo(oficina, "Crear Oficina del Decano");

            // Escritorio ejecutivo al fondo. La circulacion central desde la puerta queda libre y
            // los unicos colliders grandes se incorporan al horneado del NavMesh.
            CrearBloque("Escritorio_Principal", oficina.transform,
                new Vector3(center.x, floorY + 0.73f, center.z + 1.05f), new Vector3(2.25f, 0.10f, 0.82f),
                p.MaderaClara, layer, true);
            CrearBloque("Frente_Escritorio", oficina.transform,
                new Vector3(center.x, floorY + 0.38f, center.z + 1.38f), new Vector3(2.08f, 0.66f, 0.08f),
                p.MaderaClara, layer, false);
            CrearBloque("Pedestal_Escritorio_Izq", oficina.transform,
                new Vector3(center.x - 0.88f, floorY + 0.36f, center.z + 1.05f), new Vector3(0.38f, 0.70f, 0.68f),
                p.MaderaClara, layer, false);
            CrearBloque("Pedestal_Escritorio_Der", oficina.transform,
                new Vector3(center.x + 0.88f, floorY + 0.36f, center.z + 1.05f), new Vector3(0.38f, 0.70f, 0.68f),
                p.MaderaClara, layer, false);

            // Silla principal y dos sillas de visita low-poly, sin obstaculos redundantes.
            CrearSillaOficina(oficina.transform, "Silla_Principal", new Vector3(center.x, floorY, center.z + 1.95f), 180f, p.AzulInstitucional, p.MetalOscuro, layer);
            CrearSillaOficina(oficina.transform, "Silla_Visita_Izq", new Vector3(center.x - 0.68f, floorY, center.z - 0.05f), 0f, p.AzulSilla, p.MetalOscuro, layer);
            CrearSillaOficina(oficina.transform, "Silla_Visita_Der", new Vector3(center.x + 0.68f, floorY, center.z - 0.05f), 0f, p.AzulSilla, p.MetalOscuro, layer);

            // Laptop sencilla sobre escritorio.
            CrearBloque("Laptop_Base", oficina.transform,
                new Vector3(center.x - 0.32f, floorY + 0.81f, center.z + 0.93f), new Vector3(0.62f, 0.035f, 0.42f),
                p.MetalOscuro, layer, false);
            CrearBloque("Laptop_Pantalla", oficina.transform,
                new Vector3(center.x - 0.32f, floorY + 1.04f, center.z + 1.10f), new Vector3(0.62f, 0.42f, 0.035f),
                p.PantallaPc, layer, false, new Vector3(-12f, 0f, 0f));
            CrearBloque("Portadocumentos", oficina.transform,
                new Vector3(center.x + 0.62f, floorY + 0.84f, center.z + 1.02f), new Vector3(0.38f, 0.10f, 0.28f),
                p.AzulInstitucional, layer, false);

            // Estanteria y archivador contra muros laterales para no estrechar la salida.
            CrearBloque("Estanteria_Cuerpo", oficina.transform,
                new Vector3(center.x + 2.48f, floorY + 1.02f, center.z + 1.62f), new Vector3(0.42f, 2.02f, 1.72f),
                p.MaderaClara, layer, true);
            for (int balda = 0; balda < 4; balda++)
            {
                CrearBloque($"Estanteria_Balda_{balda + 1}", oficina.transform,
                    new Vector3(center.x + 2.25f, floorY + 0.25f + balda * 0.48f, center.z + 1.62f), new Vector3(0.48f, 0.05f, 1.62f),
                    p.MaderaClara, layer, false);
            }
            for (int libro = 0; libro < 8; libro++)
            {
                Material matLibro = libro % 2 == 0 ? p.AzulInstitucional : p.RojoUagrm;
                CrearBloque($"Libro_{libro + 1}", oficina.transform,
                    new Vector3(center.x + 2.20f, floorY + 0.43f + (libro / 4) * 0.48f, center.z + 1.05f + (libro % 4) * 0.34f),
                    new Vector3(0.18f, 0.30f, 0.08f), matLibro, layer, false);
            }
            CrearBloque("Archivador", oficina.transform,
                new Vector3(center.x - 2.42f, floorY + 0.64f, center.z + 1.72f), new Vector3(0.74f, 1.26f, 0.86f),
                p.MolduraGris, layer, true);
            for (int cajon = 0; cajon < 3; cajon++)
            {
                CrearBloque($"Archivador_Cajon_{cajon + 1}", oficina.transform,
                    new Vector3(center.x - 2.02f, floorY + 0.28f + cajon * 0.38f, center.z + 1.72f), new Vector3(0.03f, 0.30f, 0.72f),
                    p.AluminioClaro, layer, false);
            }

            CrearBloque("Alfombra_Oficina", oficina.transform,
                new Vector3(center.x, floorY + 0.012f, center.z + 0.42f), new Vector3(3.9f, 0.02f, 2.15f),
                p.AzulInstitucional, layer, false);
            CrearPlacaPuerta("Placa_Interior_Decanato", oficina.transform,
                new Vector3(center.x + 2.82f, floorY + 1.72f, center.z + 0.10f), new Vector3(0f, -90f, 0f),
                "DECANATO FICCT", p.AzulInstitucional);
        }

        private static void CrearSillaOficina(Transform parent, string nombre, Vector3 pos, float rotY, Material tapiz, Material metal, int layer)
        {
            GameObject silla = new GameObject(nombre);
            silla.layer = layer;
            silla.transform.SetParent(parent, false);
            silla.transform.position = pos;
            silla.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            CrearPrimitiva("Asiento", PrimitiveType.Cube, silla.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.50f, 0.08f, 0.48f), tapiz, layer, false);
            CrearPrimitiva("Respaldo", PrimitiveType.Cube, silla.transform, new Vector3(0f, 0.83f, -0.21f), new Vector3(0.52f, 0.62f, 0.08f), tapiz, layer, false, new Vector3(-6f, 0f, 0f));
            CrearPrimitiva("Columna", PrimitiveType.Cylinder, silla.transform, new Vector3(0f, 0.23f, 0f), new Vector3(0.055f, 0.23f, 0.055f), metal, layer, false);
            for (int pata = 0; pata < 4; pata++)
            {
                float ang = pata * 90f * Mathf.Deg2Rad;
                CrearPrimitiva($"Pata_{pata + 1}", PrimitiveType.Cube, silla.transform,
                    new Vector3(Mathf.Cos(ang) * 0.15f, 0.04f, Mathf.Sin(ang) * 0.15f),
                    new Vector3(0.30f, 0.035f, 0.045f), metal, layer, false, new Vector3(0f, -pata * 90f, 0f));
            }
        }

        private static void CrearPlacaPuerta(string nombre, Transform parent, Vector3 pos, Vector3 euler, string texto, Material fondoMat)
        {
            GameObject placa = CrearBloque(nombre, parent, pos, new Vector3(0.88f, 0.22f, 0.02f), fondoMat, 0, false, euler);
            CrearLetrero3D("Texto", placa.transform, new Vector3(0f, 0f, -0.62f), Vector3.zero, texto, 0.82f, 0.18f, Color.white, 1.05f, usarEscalaLocalNeutra: true);
        }

        private static void OrientarSolHaciaFachadaYPatio()
        {
            Light[] luces = Object.FindObjectsByType<Light>();
            for (int i = 0; i < luces.Length; i++)
            {
                if (luces[i] != null && luces[i].type == LightType.Directional)
                {
                    Undo.RecordObject(luces[i].transform, "Orientar Directional Light FICCT");
                    Undo.RecordObject(luces[i], "Ajustar Directional Light FICCT");
                    luces[i].transform.rotation = Quaternion.Euler(46f, -128f, 0f);
                    luces[i].color = new Color(1.0f, 0.98f, 0.94f);
                    luces[i].intensity = 1.30f;
                    EditorUtility.SetDirty(luces[i]);
                    break;
                }
            }
        }

        private static void CrearLetrero3D(
            string nombre,
            Transform parent,
            Vector3 pos,
            Vector3 euler,
            string texto,
            float ancho,
            float alto,
            Color color,
            float fontSize,
            bool usarEscalaLocalNeutra = false)
        {
            GameObject go = new GameObject(nombre, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            if (usarEscalaLocalNeutra)
            {
                go.transform.localPosition = pos;
                go.transform.localRotation = Quaternion.Euler(euler);
                Vector3 ps = parent.lossyScale;
                go.transform.localScale = new Vector3(
                    ps.x > 0.001f ? 1f / ps.x : 1f,
                    ps.y > 0.001f ? 1f / ps.y : 1f,
                    ps.z > 0.001f ? 1f / ps.z : 1f);
            }
            else
            {
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(euler);
            }

            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            TextMeshPro tmp = go.GetComponent<TextMeshPro>();
            tmp.text = texto;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = new Vector2(ancho, alto);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.5f;
            tmp.fontSizeMax = fontSize;
        }

        private static GameObject InstanciarElemento(GameObject prefab, string nombre, Transform parent, Vector3 pos, Vector3 euler)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = nombre;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(euler);
            Undo.RegisterCreatedObjectUndo(inst, "Instanciar " + nombre);
            return inst;
        }

        private static GameObject CrearBloque(
            string nombre,
            Transform parent,
            Vector3 pos,
            Vector3 scale,
            Material mat,
            int layer,
            bool conCollider,
            Vector3 euler = default)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;

            if (!conCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;

            Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
            return go;
        }

        private static void CrearPrimitiva(
            string nombre,
            PrimitiveType tipo,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            int layer,
            bool conCollider,
            Vector3 localEuler = default)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            if (!conCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static int ContarHijosConPrefijo(Transform root, string prefijo)
        {
            int count = 0;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(prefijo)) count++;
            }
            return count;
        }
    }
}
