// Herramienta de editor que consolida la configuracion final de los 27 NPCs y 11 rescates:
// reubica Oficina_Decano al Piso 4 (Aula_404), actualiza los carteles "DECANATO" / "AULA 103",
// y sincroniza la pantalla de resultados (0/11 personas ayudadas, 0/5 misiones, 0/2700 puntos).
// Aplica en el editor la configuracion final de las once personas que requieren ayuda.
// Reubica el Decanato, actualiza sus etiquetas y deja enlazados el HUD y la pantalla de resultados.
// Este script es una herramienta de preparacion de escena; no se ejecuta durante la partida.
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evacuaciones.EditorTools
{
    public static class ActualizadorRescate11FICCT
    {
        private const string EscenaPath = "Assets/Scenes/Escenario.unity";

        [MenuItem("FICCT/Actualizar Rescate 11 Personas", priority = 5)]
        // Metodo Aplicar: agrupa las instrucciones necesarias para realizar esta tarea.
        public static void Aplicar()
        {
            // Comprueba la condicion (EditorApplication.isPlayingOrWillChangePlaymode) antes de ejecutar este bloque y evita estados no validos.
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene escena = EditorSceneManager.OpenScene(EscenaPath, OpenSceneMode.Single);
            // Comprueba la condicion (!ConfiguradorMisionesBloqueoFICCT.ConfigurarTodoInterno(false)) antes de ejecutar este bloque y evita estados no validos.
            if (!ConfiguradorMisionesBloqueoFICCT.ConfigurarTodoInterno(false)) return;
            // Comprueba la condicion (!ConfiguradorPersonasMovimientoFICCT.ConfigurarTodoInterno(false)) antes de ejecutar este bloque y evita estados no validos.
            if (!ConfiguradorPersonasMovimientoFICCT.ConfigurarTodoInterno(false)) return;

            MoverOficinaAlCuartoPiso();
            ActualizarCartelesDecanato();
            ActualizarResultadosIniciales();

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Debug.Log("[FICCT-Rescate11] Escena actualizada: 27 NPC, 11 ayudas, oficina P4, HUD y resultados.");
        }

        // Metodo MoverOficinaAlCuartoPiso: agrupa las instrucciones necesarias para realizar esta tarea.
        private static void MoverOficinaAlCuartoPiso()
        {
            GameObject edificio = GameObject.Find("Edificio");
            // Comprueba la condicion (edificio == null) antes de ejecutar este bloque y evita estados no validos.
            if (edificio == null) return;
            Transform aula103 = edificio.transform.Find("Pisos/Piso_1/Espacios/Aula_103");
            Transform aula404 = edificio.transform.Find("Pisos/Piso_4/Espacios/Aula_404");
            // Comprueba la condicion (aula103 == null || aula404 == null) antes de ejecutar este bloque y evita estados no validos.
            if (aula103 == null || aula404 == null) return;

            Transform oficina = aula103.Find("Oficina_Decano");
            // Comprueba la condicion (oficina == null) oficina = aula404.Find("Oficina_Decano") antes de ejecutar este bloque y evita estados no validos.
            if (oficina == null) oficina = aula404.Find("Oficina_Decano");
            // Comprueba la condicion (oficina == null) antes de ejecutar este bloque y evita estados no validos.
            if (oficina == null) return;

            // Intercambia solo el mobiliario de ambas salas, conservando geometria, puertas y NavMesh.
            for (int i = aula404.childCount - 1; i >= 0; i--)
            {
                Transform hijo = aula404.GetChild(i);
                // Comprueba la condicion (hijo.name.StartsWith("Zona_") || hijo == oficina) antes de ejecutar este bloque y evita estados no validos.
                if (hijo.name.StartsWith("Zona_") || hijo == oficina) continue;
                hijo.SetParent(aula103, false);
            }
            oficina.SetParent(aula404, false);
            oficina.localPosition = Vector3.zero;
            oficina.localRotation = Quaternion.identity;
        }

        // Metodo ActualizarCartelesDecanato: agrupa las instrucciones necesarias para realizar esta tarea.
        private static void ActualizarCartelesDecanato()
        {
            TMP_Text[] textos = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (TMP_Text texto in textos)
            {
                // Comprueba la condicion (texto == null) antes de ejecutar este bloque y evita estados no validos.
                if (texto == null) continue;
                // Comprueba la condicion (texto.text == "DECANATO" && texto.transform.position.y < 3f) antes de ejecutar este bloque y evita estados no validos.
                if (texto.text == "DECANATO" && texto.transform.position.y < 3f) texto.text = "AULA 103";
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (texto.text == "AULA 404" && texto.transform.position.y > 8f).
                else if (texto.text == "AULA 404" && texto.transform.position.y > 8f) texto.text = "DECANATO";
            }
        }

        // Metodo ActualizarResultadosIniciales: agrupa las instrucciones necesarias para realizar esta tarea.
        private static void ActualizarResultadosIniciales()
        {
            GameObject panel = GameObject.Find("HUD/Panel_Resultados");
            // Comprueba la condicion (panel == null) antes de ejecutar este bloque y evita estados no validos.
            if (panel == null) return;
            TMP_Text[] textos = panel.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text texto in textos)
            {
                // Comprueba la condicion (texto.name == "Texto_Rescatados_Resultado") antes de ejecutar este bloque y evita estados no validos.
                if (texto.name == "Texto_Rescatados_Resultado") texto.text = "Personas ayudadas: 0/11";
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (texto.name == "Texto_Misiones_Resultado").
                else if (texto.name == "Texto_Misiones_Resultado") texto.text = "Misiones cumplidas: 0/5";
                // Metodo if: ejecuta esta parte del sistema usando los parametros recibidos (texto.name == "Texto_Puntaje_Resultado").
                else if (texto.name == "Texto_Puntaje_Resultado") texto.text = "Puntaje final: 0/2700";
            }
        }
    }
}
