// DEFENSA: Orquesta las herramientas de configuracion del proyecto en el orden correcto.
// Cada llamada prepara una fase concreta y el valor booleano informa si se pudo continuar.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evacuaciones.EditorTools
{
    /// <summary>
    /// Orquestador centralizado para reparar referencias cruzadas, configurar todas las fases
    /// en orden estricto de dependencias y ejecutar una validacion tecnica consolidada.
    /// </summary>
    public static class ConfiguradorProyectoCompletoFICCT
    {
        private const string EscenaPrincipalPath = "Assets/Scenes/Escenario.unity";

        [MenuItem("FICCT/Reparar y Configurar Proyecto Completo", priority = 1)]
        // Metodo RepararYConfigurarProyectoCompleto: agrupa las instrucciones necesarias para realizar esta tarea.
        public static void RepararYConfigurarProyectoCompleto()
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FICCT-Proyecto] Sal del Modo Play antes de ejecutar la configuracion completa.");
                return;
            }

            Scene escena = SceneManager.GetActiveScene();
            // Comprueba la condicion (!escena.IsValid() || escena.path != EscenaPrincipalPath) antes de ejecutar este bloque y evita estados no validos.
            if (!escena.IsValid() || escena.path != EscenaPrincipalPath)
            {
                // Comprueba la condicion (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) antes de ejecutar este bloque y evita estados no validos.
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }

                escena = EditorSceneManager.OpenScene(EscenaPrincipalPath, OpenSceneMode.Single);
            }

            Debug.Log("[FICCT-Proyecto] Iniciando reparacion y configuracion ordenada del proyecto completo...");

            // 1. Verificar estructura base del edificio (no reconstruir si ya esta intacto)
            if (NecesitaConstruccionBase())
            {
                Debug.Log("[FICCT-Proyecto] Faltan elementos estructurales base; ejecutando generacion de edificio (conservando PuntoEncuentro si existe)...");
                // Comprueba la condicion (!GeneradorEdificioFICCT.GenerarEdificioInterno(ejecutarValidacion: false)) antes de ejecutar este bloque y evita estados no validos.
                if (!GeneradorEdificioFICCT.GenerarEdificioInterno(ejecutarValidacion: false))
                {
                    Debug.LogError("[FICCT-Proyecto] Se detuvo el proceso: fallo la generacion base del edificio.");
                    return;
                }
            }
            else
            {
                AsegurarLimitesYPuntoEncuentro();
            }

            // 1.5 Ambientacion arquitectonica y mobiliario Modulo 236 (conserva estructura base y PuntoEncuentro)
            if (!AmbientadorModulo236FICCT.AmbientarTodoInterno(validarAlFinal: false))
            {
                Debug.LogError("[FICCT-Proyecto] Se detuvo el proceso en Ambientacion Modulo 236.");
                return;
            }

            // 2. Fase 2: NavMesh, 24 NPCs autonomos, alarma e interaccion
            if (!ConfiguradorEvacuacionFICCT.ConfigurarTodoInterno(ejecutarValidacion: false))
            {
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                Debug.LogError("[FICCT-Proyecto] Se detuvo el proceso en Fase 2 (NavMesh / NPCs / Alarma / Interaccion).");
                return;
            }

            // 3. Fase 3: Extintores, fuegos pequeno/grande, propagacion, humo y agacharse
            if (!ConfiguradorIncendioFICCT.ConfigurarTodoInterno(ejecutarValidacion: false))
            {
                Debug.LogError("[FICCT-Proyecto] Se detuvo el proceso en Fase 3 (Extintores / Incendio / Humo / Agacharse).");
                return;
            }

            // 4. Fase 4: 3 personas rescatables, GestorMisiones, HUD de misiones y BloqueoRuta
            if (!ConfiguradorMisionesBloqueoFICCT.ConfigurarTodoInterno(ejecutarValidacion: false))
            {
                Debug.LogError("[FICCT-Proyecto] Se detuvo el proceso en Fase 4 (Rescate / Misiones / Bloqueo).");
                return;
            }

            // 5. Fase 5: Shader Graph SG_SenalEmergencia, senales 4 pisos, luces, GestorPartida y resultados
            if (!ConfiguradorFinalFICCT.ConfigurarTodoInterno(ejecutarValidacion: false))
            {
                // Obtiene o configura el shader y el material que determinan la apariencia visual del objeto.
                Debug.LogError("[FICCT-Proyecto] Se detuvo el proceso en Fase 5 (Shader Graph / Senales / Luces / Resultados).");
                return;
            }

            // 5.5 Fase 6: Diversidad de 27 NPCs, actividades pre-alarma y jugador humano completo (1ra/3ra persona)
            if (!ConfiguradorPersonasMovimientoFICCT.ConfigurarTodoInterno(guardarEscena: false))
            {
                Debug.LogError("[FICCT-Proyecto] Se detuvo el proceso en Fase 6 (Personas, Actividades y Jugador).");
                return;
            }

            // 6. Pase explicito de reparacion de referencias cruzadas entre todas las fases
            RepararReferenciasCruzadas();

            AssetDatabase.SaveAssets();
            escena = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("[FICCT-Proyecto] Reparacion y configuracion integral completada. Ejecutando validacion consolidada...");
            ValidarProyectoCompleto();
        }

        [MenuItem("FICCT/Validar Proyecto Completo", priority = 2)]
        // Metodo ValidarProyectoCompleto: agrupa las instrucciones necesarias para realizar esta tarea.
        public static void ValidarProyectoCompleto()
        {
            List<string> infoBruta = new List<string>();
            List<string> erroresBrutos = new List<string>();

            GeneradorEdificioFICCT.ValidarInterno(infoBruta, erroresBrutos);
            AmbientadorModulo236FICCT.ValidarInterno(infoBruta, erroresBrutos);
            ConfiguradorEvacuacionFICCT.ValidarInterno(infoBruta, erroresBrutos);
            ConfiguradorIncendioFICCT.ValidarInterno(infoBruta, erroresBrutos);
            ConfiguradorMisionesBloqueoFICCT.ValidarInterno(infoBruta, erroresBrutos);
            ConfiguradorFinalFICCT.ValidarInterno(infoBruta, erroresBrutos);
            ConfiguradorPersonasMovimientoFICCT.ValidarInterno(infoBruta, erroresBrutos);

            // Deduplicar mensajes repetidos entre fases (por ej. Missing Scripts o NavMesh)
            List<string> info = DeduplicarPreservandoOrden(infoBruta);
            List<string> errores = DeduplicarPreservandoOrden(erroresBrutos);

            // Recorre uno por uno los elementos de la coleccion (string line in info).
            foreach (string line in info)
            {
                Debug.Log("[FICCT-Proyecto-Validacion] " + line);
            }

            // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
            Debug.LogWarning("[FICCT-Proyecto-Validacion] ADVERTENCIA: La compilacion de Play Mode (patrullaje NPC, descarga extintor, propagacion de incendio, dano por humo, agacharse, carving dinamico, parpadeo Shader Graph, apagado real de luces y victoria/derrota/reinicio) requiere ejecucion manual en Play Mode.");
            Debug.LogWarning("[FICCT-Proyecto-Validacion] ADVERTENCIA (Burst JIT 4551): Si Windows Application Control bloquea las DLLs JIT de Burst, puedes desmarcar Jobs -> Burst -> Enable Compilation en Unity Editor; ninguno de los scripts del simulador requiere Burst.");

            // Comprueba la condicion (errores.Count == 0) antes de ejecutar este bloque y evita estados no validos.
            if (errores.Count == 0)
            {
                // Usa NavMesh para ubicar al agente, calcular un camino transitable o actualizar su ruta.
                Debug.Log("[FICCT-Proyecto-Validacion] EXITO: Todos los sistemas integrados (Edificio 4 pisos, NavMesh, 27 NPCs, Extintores/Incendio/Humo, Rescate/Misiones/Bloqueo, Shader Graph, Senales, Iluminacion, GestorPartida y Resultados) fueron validados estaticamente con 0 errores.");
            }
            else
            {
                Debug.LogError($"[FICCT-Proyecto-Validacion] FALLO: Se encontraron {errores.Count} errores tecnicos:");
                // Recorre uno por uno los elementos de la coleccion (string err in errores).
                foreach (string err in errores)
                {
                    Debug.LogError("[FICCT-Proyecto-Validacion] ERROR: " + err);
                }
            }
        }

        // Metodo NecesitaConstruccionBase: agrupa las instrucciones necesarias para realizar esta tarea.
        private static bool NecesitaConstruccionBase()
        {
            GameObject edificio = GameObject.Find("Edificio");
            GameObject jugador = GameObject.Find("Jugador");
            GameObject emergencia = GameObject.Find("Emergencia");
            GameObject hud = GameObject.Find("HUD");

            // Comprueba la condicion (edificio == null || jugador == null || emergencia == null || hud == null) antes de ejecutar este bloque y evita estados no validos.
            if (edificio == null || jugador == null || emergencia == null || hud == null)
            {
                return true;
            }

            // Repite este bloque controlando el indice del ciclo (int p = 1; p <= 4; p++).
            for (int p = 1; p <= 4; p++)
            {
                // Comprueba la condicion (edificio.transform.Find("Pisos/Piso_" + p) == null) antes de ejecutar este bloque y evita estados no validos.
                if (edificio.transform.Find("Pisos/Piso_" + p) == null)
                {
                    // Devuelve el resultado al metodo que realizo la llamada y finaliza esta ejecucion.
                    return true;
                }
            }

            // Comprueba la condicion (edificio.transform.Find("Pisos/Techo") antes de ejecutar este bloque y evita estados no validos.
            if (edificio.transform.Find("Pisos/Techo") == null ||
                edificio.transform.Find("Escaleras/Escalera_Principal") == null ||
                edificio.transform.Find("Escaleras/Escalera_Emergencia") == null ||
                edificio.transform.Find("Patio_Exterior/PuntoEncuentro") == null ||
                edificio.transform.Find("Marcador_Alarma_Base") == null)
            {
                return true;
            }

            // Comprueba la condicion (emergencia.transform.Find("GestorEmergencia") antes de ejecutar este bloque y evita estados no validos.
            if (emergencia.transform.Find("GestorEmergencia") == null ||
                emergencia.transform.Find("Fuego_1") == null ||
                emergencia.transform.Find("Fuego_2") == null ||
                emergencia.transform.Find("LucesAlarma") == null ||
                emergencia.transform.Find("HumoAmbiente") == null)
            {
                return true;
            }

            // Devuelve el resultado al metodo que realizo la llamada y finaliza esta ejecucion.
            return false;
        }

        // Metodo AsegurarLimitesYPuntoEncuentro: agrupa las instrucciones necesarias para realizar esta tarea.
        private static void AsegurarLimitesYPuntoEncuentro()
        {
            GameObject edificio = GameObject.Find("Edificio");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;
            if (puntoEncuentro != null)
            {
                puntoEncuentro.position = new Vector3(33f, 0f, 6f);
            }

            GameObject jugador = GameObject.Find("Jugador");
            // Comprueba la condicion (jugador != null) antes de ejecutar este bloque y evita estados no validos.
            if (jugador != null)
            {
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
                        propBounds.boundsValue = new Bounds(
                            // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (21f, 6.5f, 9f).
                            new Vector3(21f, 6.5f, 9f),
                            // Metodo Vector3: ejecuta esta parte del sistema usando los parametros recibidos (46f, 22f, 30f).
                            new Vector3(46f, 22f, 30f));
                        so.ApplyModifiedProperties();
                    }
                }
            }
        }

        // Metodo RepararReferenciasCruzadas: agrupa las instrucciones necesarias para realizar esta tarea.
        private static void RepararReferenciasCruzadas()
        {
            GameObject edificio = GameObject.Find("Edificio");
            Transform puntoEncuentro = edificio != null ? edificio.transform.Find("Patio_Exterior/PuntoEncuentro") : null;

            // 1. Garantizar que todos los NPCs (24 autonomos + 3 rescatables) apunten al PuntoEncuentro vivo
            PersonaEvacuando[] npcs = Object.FindObjectsByType<PersonaEvacuando>();
            if (puntoEncuentro != null)
            {
                for (int i = 0; i < npcs.Length; i++)
                {
                    SerializedObject soNpc = new SerializedObject(npcs[i]);
                    SerializedProperty propPe = soNpc.FindProperty("puntoEncuentro");
                    // Comprueba la condicion (propPe != null && propPe.objectReferenceValue != puntoEncuentro) antes de ejecutar este bloque y evita estados no validos.
                    if (propPe != null && propPe.objectReferenceValue != puntoEncuentro)
                    {
                        propPe.objectReferenceValue = puntoEncuentro;
                        soNpc.ApplyModifiedProperties();
                        EditorUtility.SetDirty(npcs[i]);
                    }
                }
            }

            // 2. Garantizar que GestorEmergencia tenga la lista completa y unica de NPCs (27)
            GameObject gestorEmGo = GameObject.Find("Emergencia/GestorEmergencia");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorEmergencia gestorEm = gestorEmGo != null ? gestorEmGo.GetComponent<GestorEmergencia>() : null;
            // Comprueba la condicion (gestorEm != null) antes de ejecutar este bloque y evita estados no validos.
            if (gestorEm != null)
            {
                SerializedObject soGestor = new SerializedObject(gestorEm);
                SerializedProperty propLista = soGestor.FindProperty("personasEvacuacion");
                propLista.arraySize = npcs.Length;
                for (int i = 0; i < npcs.Length; i++)
                {
                    propLista.GetArrayElementAtIndex(i).objectReferenceValue = npcs[i];
                }
                soGestor.ApplyModifiedProperties();
                EditorUtility.SetDirty(gestorEm);
            }

            // 3. Garantizar PuntoEncuentro en BloqueoRuta y GestorMisiones
            GameObject bloqueoGo = GameObject.Find("Emergencia/Bloqueo_SalidaPrincipal");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            BloqueoRuta bloqueo = bloqueoGo != null ? bloqueoGo.GetComponent<BloqueoRuta>() : null;
            // Comprueba la condicion (bloqueo != null && puntoEncuentro != null) antes de ejecutar este bloque y evita estados no validos.
            if (bloqueo != null && puntoEncuentro != null)
            {
                SerializedObject soB = new SerializedObject(bloqueo);
                soB.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
                // Comprueba la condicion (gestorEm != null) soB.FindProperty("gestorEmergencia") antes de ejecutar este bloque y evita estados no validos.
                if (gestorEm != null) soB.FindProperty("gestorEmergencia").objectReferenceValue = gestorEm;
                soB.ApplyModifiedProperties();
                EditorUtility.SetDirty(bloqueo);
            }

            GameObject gmGo = GameObject.Find("Emergencia/GestorMisiones");
            // Obtiene o agrega un componente de Unity para acceder a su comportamiento y propiedades.
            GestorMisiones gm = gmGo != null ? gmGo.GetComponent<GestorMisiones>() : null;
            // Comprueba la condicion (gm != null && puntoEncuentro != null) antes de ejecutar este bloque y evita estados no validos.
            if (gm != null && puntoEncuentro != null)
            {
                SerializedObject soGm = new SerializedObject(gm);
                soGm.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
                // Comprueba la condicion (gestorEm != null) soGm.FindProperty("gestorEmergencia") antes de ejecutar este bloque y evita estados no validos.
                if (gestorEm != null) soGm.FindProperty("gestorEmergencia").objectReferenceValue = gestorEm;
                // Comprueba la condicion (bloqueo != null) soGm.FindProperty("bloqueoRutaPrincipal") antes de ejecutar este bloque y evita estados no validos.
                if (bloqueo != null) soGm.FindProperty("bloqueoRutaPrincipal").objectReferenceValue = bloqueo;
                GameObject jugador = GameObject.Find("Jugador");
                // Comprueba la condicion (jugador != null) soGm.FindProperty("jugador") antes de ejecutar este bloque y evita estados no validos.
                if (jugador != null) soGm.FindProperty("jugador").objectReferenceValue = jugador.transform;
                soGm.ApplyModifiedProperties();
                EditorUtility.SetDirty(gm);
            }
        }

        // Metodo DeduplicarPreservandoOrden: ejecuta esta parte del sistema usando los parametros recibidos (List<string> origen).
        private static List<string> DeduplicarPreservandoOrden(List<string> origen)
        {
            List<string> resultado = new List<string>(origen.Count);
            HashSet<string> vistos = new HashSet<string>();
            // Repite este bloque controlando el indice del ciclo (int i = 0; i < origen.Count; i++).
            for (int i = 0; i < origen.Count; i++)
            {
                string item = origen[i];
                // Comprueba la condicion (vistos.Add(item)) antes de ejecutar este bloque y evita estados no validos.
                if (vistos.Add(item))
                {
                    resultado.Add(item);
                }
            }
            // Devuelve el resultado al metodo que realizo la llamada y finaliza esta ejecucion.
            return resultado;
        }
    }
}
