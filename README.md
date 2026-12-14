# FICCTEvacuacion2doParcialGrafica

## Simulador de evacuación ante incendios

**Universidad Autónoma Gabriel René Moreno — UAGRM**

**Facultad de Ingeniería en Ciencias de la Computación y Telecomunicaciones — FICCT**

**Materia:** Computación Gráfica  
**Evaluación:** Segundo parcial

## 1. Descripción del proyecto

Simulador interactivo de evacuación ante incendios desarrollado en Unity, ambientado en el Módulo 236 de la FICCT.

El escenario está inspirado en fotografías reales de la facultad e incluye cuatro pisos, aulas, laboratorios, oficina del decano, escaleras, dos salidas y un patio como punto de encuentro.

El objetivo del jugador es activar la alarma, rescatar a las personas que necesitan ayuda y llegar a la zona segura con vida.

## 2. Tecnologías utilizadas

- Unity 6000.4.9f1.
- Lenguaje C#.
- Universal Render Pipeline (URP).
- NavMesh y NavMeshAgent.
- NavMeshObstacle con Carve.
- Shader Graph.
- Particle System.
- Raycast.
- CharacterController.
- TextMeshPro.
- Git y GitHub.
- Visual Studio Code.

## 3. Controles

| Control | Acción |
|---|---|
| W, A, S, D | Desplazamiento |
| Ratón | Controlar la vista |
| Shift | Correr |
| Ctrl o C | Agacharse |
| E | Interactuar, recoger extintores y rescatar personas |
| Clic izquierdo | Utilizar el extintor |
| G | Cambiar entre primera y tercera persona |
| Rueda del ratón | Ajustar distancia de cámara en tercera persona |
| R | Reiniciar al finalizar la partida |

## 4. Personajes

El simulador cuenta con 27 personajes controlados por el sistema (NPC), distribuidos en los cuatro pisos.

| Categoría | Cantidad | Puntos individuales | Total |
|---|---:|---:|---:|
| Estudiantes autónomos | 16 | 0 | 0 |
| Decano | 1 | 500 | 500 |
| Docentes | 4 | 300 | 1200 |
| Auxiliares | 4 | 200 | 800 |
| Estudiantes desorientados | 2 | 100 | 200 |
| Total | 27 | | 2700 |

Antes de la alarma, los personajes realizan actividades universitarias, como asistir a clases, utilizar computadoras, conversar, caminar por los pasillos y trabajar en oficinas.

Al activarse la emergencia, los estudiantes autónomos evacúan y los demás esperan la asistencia del jugador.

## 5. Misiones

1. Activar el pulsador de alarma.
2. Rescatar al decano.
3. Rescatar a los cuatro docentes.
4. Rescatar a los cuatro auxiliares.
5. Guiar a los dos estudiantes desorientados.

La puntuación máxima es de 2700 puntos. Los puntos se contabilizan cuando las personas ayudadas llegan al punto de encuentro.

Para completar exitosamente el simulacro, el jugador debe cumplir las cinco misiones y llegar a la zona segura con vida.

## 6. Ubicación de las personas que necesitan ayuda

| Piso | Ubicación | Personaje |
|---|---|---|
| 1 | Aula 102 | Docente |
| 1 | Primer piso | Estudiante desorientado |
| 2 | Aula 201 | Docente |
| 2 | Laboratorio de Cómputo | Dos auxiliares |
| 2 | Segundo piso | Estudiante desorientado |
| 3 | Aula 302 | Docente |
| 3 | Aula 306 | Auxiliar |
| 4 | Aula 401 | Docente |
| 4 | Decanato, antigua Aula 404 | Decano |
| 4 | Laboratorio de Redes | Auxiliar |

## 7. Requerimientos implementados

### 7.1. Ambiente de la FICCT

- Edificio de cuatro pisos.
- Aulas y laboratorios equipados.
- Escaleras y colisiones.
- Salida principal y salida de emergencia.
- Patio y punto de encuentro.
- Oficina del decano.
- Ambientación basada en fotografías reales.

### 7.2. Personas en movimiento

- 27 NPC con NavMesh.
- Actividades autónomas antes de la alarma.
- Diferentes apariencias, velocidades y rutas.
- Animaciones de caminar, correr, sentarse y levantarse.
- Evacuación automática.
- Personajes desorientados que necesitan asistencia.

### 7.3. Misiones extra

- Rescate mediante la tecla E.
- Seguimiento simultáneo de personas.
- Activación manual del pulsador de alarma.
- Sistema de puntuación por categoría.
- Pantalla de victoria y derrota.
- Tiempo de evacuación, personas salvadas y misiones cumplidas.
- Reinicio de partida.

### 7.4. Extintor

El jugador puede recoger extintores y utilizarlos mediante Raycast y sistemas de partículas.

Los fuegos pequeños pueden apagarse, mientras que los grandes obligan al jugador a evacuar.

### 7.5. Propagación del fuego y humo

El fuego aumenta progresivamente de tamaño y aparecen nuevos focos mediante corrutinas.

El humo aumenta progresivamente y provoca pérdida de vida. El jugador recibe menos daño cuando está agachado.

### 7.6. Ruta bloqueada

La salida principal se bloquea mediante un derrumbe después de 25 segundos de iniciada la emergencia.

Se utiliza NavMeshObstacle con Carve para modificar las zonas navegables y permitir que los NPC recalculen sus rutas.

### 7.7. Señalización e iluminación

Las señales utilizan un material desarrollado mediante Shader Graph con tres estados:

- Normal.
- Emergencia.
- Salida bloqueada.

Al comenzar la emergencia se apagan las luces normales y se activan las luces de emergencia.

## 8. Ubicación de los requerimientos en el código

Los scripts de ejecución se encuentran en `Assets/Scripts/` y sus subcarpetas. Las herramientas de construcción y configuración se encuentran en `Assets/Editor/`.

| Requerimiento | Archivo responsable |
|---|---|
| Construcción del edificio | GeneradorEdificioFICCT.cs |
| Ambientación y decanato | AmbientadorModulo236FICCT.cs |
| Generación de NPC | ConfiguradorEvacuacionFICCT.cs |
| Modelos y diversidad de personajes | ConfiguradorPersonasMovimientoFICCT.cs |
| Comportamiento y navegación | PersonaEvacuando.cs |
| Activación de emergencia | GestorEmergencia.cs |
| Pulsador de alarma | PulsadorAlarma.cs |
| Movimiento y cámaras | ControladorPrimeraPersona.cs |
| Interacción mediante E | SistemaInteraccion.cs |
| Misiones y puntuación | GestorMisiones.cs |
| Configuración de rescatables | ActualizadorRescate11FICCT.cs |
| Recoger extintor | ExtintorRecogible.cs |
| Utilizar extintor | SistemaExtintor.cs |
| Crecimiento del fuego | Fuego.cs |
| Propagación del incendio | PropagadorFuego.cs |
| Humo localizado | ZonaHumo.cs |
| Humo ambiental | HumoAmbiente.cs |
| Salud del jugador | SaludJugador.cs |
| Derrumbe y bloqueo | BloqueoRuta.cs |
| Señalización | SenalEmergencia.cs |
| Material de señalización | SG_SenalEmergencia.shadergraph |
| Iluminación de emergencia | LucesAlarma.cs |
| Interfaz gráfica | HudEmergencia.cs |
| Resultados y reinicio | GestorPartida.cs |

## 9. Estructura del proyecto

- `Assets/Scenes/`: escenario principal.
- `Assets/Scripts/`: lógica del simulador.
- `Assets/Editor/`: herramientas de generación y configuración.
- `Assets/Prefabs/`: objetos reutilizables.
- `Assets/Materiales/`: materiales.
- `Assets/Texturas/`: texturas.
- `Assets/Shaders/`: Shader Graph.
- `Assets/Audio/`: recursos de sonido.
- `Packages/`: dependencias de Unity.
- `ProjectSettings/`: configuración del proyecto.

## 10. Ejecución desde Unity

1. Clonar el repositorio.
2. Abrir el proyecto con Unity 6000.4.9f1.
3. Permitir la importación de los recursos.
4. Abrir `Assets/Scenes/Escenario.unity`.
5. Presionar Play.

## 11. Ejecución sin Unity

El proyecto dispone de un build para Windows de 64 bits.

Para ejecutarlo, extraer todos los archivos del build en una carpeta y abrir `SimulacroFICCT.exe`.

No es necesario instalar Unity para jugar.

## 12. Video de demostración

## 12. Video de demostración

Video de una partida completa del simulador de evacuación ante incendios.

**Duración:** 3 minutos.

[Ver video de demostración en YouTube](https://youtu.be/k31BlSHxzLw)

## 13. Repositorio

https://github.com/Alison7y7/FICCTEvacuacion2doParcialGrafica

---

Proyecto académico desarrollado para el segundo parcial de Computación Gráfica — FICCT, UAGRM.