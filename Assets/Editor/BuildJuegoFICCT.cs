// Centraliza la compilacion del proyecto para Windows de 64 bits.
// Define la escena incluida, la ruta del ejecutable y muestra el resultado devuelto por BuildPipeline.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Generador automatizado del ejecutable Windows x86_64 (Mono) con Escenario.unity como escena principal.
    /// Compatible con ejecucion desde el menu FICCT y mediante Unity Batch Mode (-executeMethod).
    /// </summary>
    public static class BuildJuegoFICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";
        private const string CarpetaSalidaRelativa = "Builds/Windows";
        private const string EjecutableRelativo = "Builds/Windows/SimulacroFICCT.exe";

        [MenuItem("FICCT/Compilar Windows x86_64", priority = 20)]
        // Metodo CompilarWindowsMenu: agrupa las instrucciones necesarias para realizar esta tarea.
        public static void CompilarWindowsMenu()
        {
            EjecutarCompilacionWindows(esBatchMode: false);
        }

        /// <summary>
        /// Punto de entrada sin parametros para invocar desde linea de comandos:
        /// Unity.exe -batchmode -nographics -quit -projectPath ... -executeMethod Evacuaciones.EditorTools.BuildJuegoFICCT.CompilarWindowsBatch
        /// </summary>
        public static void CompilarWindowsBatch()
        {
            EjecutarCompilacionWindows(esBatchMode: true);
        }

        // Metodo EjecutarCompilacionWindows: ejecuta esta parte del sistema usando los parametros recibidos (bool esBatchMode).
        private static void EjecutarCompilacionWindows(bool esBatchMode)
        {
            // Comprueba la condicion (!File.Exists(EscenaPrincipalPath)) antes de ejecutar este bloque y evita estados no validos.
            if (!File.Exists(EscenaPrincipalPath))
            {
                Debug.LogError("[FICCT-Build] No se encontro la escena principal en " + EscenaPrincipalPath);
                if (esBatchMode) EditorApplication.Exit(1);
                return;
            }

            // Si Persona.prefab o los NPCs de la escena aun no reflejan el modelo humanoide, sincronizar escena antes de compilar
            if (NecesitaSincronizarHumanoides())
            {
                Debug.Log("[FICCT-Build] Sincronizando Persona.prefab y Escenario.unity antes de compilar el ejecutable...");
                ConfiguradorProyectoCompletoFICCT.RepararYConfigurarProyectoCompleto();
            }

            // Garantizar Escenario.unity como escena principal habilitada en EditorBuildSettings
            EditorBuildSettingsScene[] escenasBuild = { new EditorBuildSettingsScene(EscenaPrincipalPath, true) };
            EditorBuildSettings.scenes = escenasBuild;

            // Configurar plataforma Windows x86_64 con Scripting Backend Mono
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            string proyectoRaiz = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string carpetaSalida = Path.Combine(proyectoRaiz, CarpetaSalidaRelativa);
            string rutaEjecutable = Path.Combine(proyectoRaiz, EjecutableRelativo);

            Directory.CreateDirectory(carpetaSalida);

            // Cambiar a StandaloneWindows64 si el editor estuviera en otro target
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }

            BuildPlayerOptions opciones = new BuildPlayerOptions
            {
                scenes = new[] { EscenaPrincipalPath },
                locationPathName = rutaEjecutable,
                targetGroup = BuildTargetGroup.Standalone,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log("[FICCT-Build] Iniciando BuildPipeline.BuildPlayer -> " + rutaEjecutable + " (Windows x86_64 / Mono)");

            BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
            BuildSummary resumen = reporte.summary;

            Debug.Log($"[FICCT-Build] Resultado: {resumen.result} | Errores: {resumen.totalErrors} | Advertencias: {resumen.totalWarnings} | Tamano: {resumen.totalSize / (1024f * 1024f):F2} MB | Tiempo: {resumen.totalTime.TotalSeconds:F1} s | Salida: {resumen.outputPath}");

            // Comprueba la condicion (resumen.result != BuildResult.Succeeded) antes de ejecutar este bloque y evita estados no validos.
            if (resumen.result != BuildResult.Succeeded)
            {
                Debug.LogError("[FICCT-Build] FALLO la compilacion del ejecutable Windows x86_64. Revisa el registro de build para mas detalles.");
                if (esBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[FICCT-Build] EXITO: Ejecutable generado correctamente en " + EjecutableRelativo);
        }

        // Metodo NecesitaSincronizarHumanoides: agrupa las instrucciones necesarias para realizar esta tarea.
        private static bool NecesitaSincronizarHumanoides()
        {
            Scene activa = SceneManager.GetActiveScene();
            // Comprueba la condicion (!activa.IsValid() || activa.path != EscenaPrincipalPath) antes de ejecutar este bloque y evita estados no validos.
            if (!activa.IsValid() || activa.path != EscenaPrincipalPath)
            {
                EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            GameObject prefabPersona = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Persona.prefab");
            // Comprueba la condicion (prefabPersona == null) antes de ejecutar este bloque y evita estados no validos.
            if (prefabPersona == null)
            {
                return true;
            }

            Transform cuerpoPrefab = prefabPersona.transform.Find("Cuerpo");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            if (cuerpoPrefab == null || cuerpoPrefab.Find("Torso") == null || cuerpoPrefab.GetComponent<MeshFilter>() != null)
            {
                return true;
            }

            GameObject edificio = GameObject.Find("Edificio");
            if (edificio == null ||
                edificio.transform.Find("Fachada_Modulo236") == null ||
                edificio.transform.Find("Ambientacion_Interior") == null)
            {
                return true;
            }

            PersonaEvacuando[] enEscena = UnityEngine.Object.FindObjectsByType<PersonaEvacuando>();
            // Comprueba la condicion (enEscena.Length < 27) antes de ejecutar este bloque y evita estados no validos.
            if (enEscena.Length < 27)
            {
                return true;
            }

            // Repite este bloque controlando el indice del ciclo (int i = 0; i < enEscena.Length; i++).
            for (int i = 0; i < enEscena.Length; i++)
            {
                Transform c = enEscena[i].transform.Find("Cuerpo");
                // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
                if (c == null || c.Find("Torso") == null || c.GetComponent<MeshFilter>() != null)
                {
                    // Devuelve el resultado al metodo que realizo la llamada y finaliza esta ejecucion.
                    return true;
                }
            }

            // Devuelve el resultado al metodo que realizo la llamada y finaliza esta ejecucion.
            return false;
        }
    }
}
