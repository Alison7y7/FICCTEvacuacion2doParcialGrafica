// Mantiene la vida, aplica dano por fuego o humo y comunica la derrota al GestorPartida.
// El dano continuo actualiza la barra de vida; los efectos rojos y llamas muestran visualmente el peligro.
// Al finalizar la partida se bloquea nuevo dano y se limpian los efectos de pantalla.
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// La vida del jugador. Si toca el fuego se prende: pierde vida poco a poco,
// la pantalla se pone roja y ve llamas. Si la vida llega a 0, pierde.
// Tambien recibe dano continuo externo (como inhalacion de humo) e integra derrota con GestorPartida.
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    // Variable visible en el Inspector que guarda vida maxima para configurar el sistema.
    [SerializeField] float vidaMaxima = 100f;
    // Variable visible en el Inspector que guarda dano por segundo para configurar el sistema.
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;   // sigue ardiendo un rato después de salir del fuego

    [Header("Referencias")]
    // Variable visible en el Inspector que guarda controlador para configurar el sistema.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Variable visible en el Inspector que guarda barra vida para configurar el sistema.
    [SerializeField] Slider barraVida;
    // Variable visible en el Inspector que guarda pantalla roja para configurar el sistema.
    [SerializeField] Image pantallaRoja;
    // Controla un ParticleSystem que representa visualmente fuego, humo o descarga del extintor.
    [SerializeField] ParticleSystem llamasEnVista;
    // Variable visible en el Inspector que guarda sonido quemadura para configurar el sistema.
    [SerializeField] AudioSource sonidoQuemadura;
    // Variable visible en el Inspector que guarda mensaje final para configurar el sistema.
    [SerializeField] GameObject mensajeFinal;
    // Variable visible en el Inspector que guarda usar mensaje final interno para configurar el sistema.
    [SerializeField] bool usarMensajeFinalInterno = true;

    float vida;
    float tiempoEnLlamas;   // segundos que le quedan ardiendo
    bool derrotado;
    bool danoBloqueadoPorFinPartida;

    public bool EstaDerrotado => derrotado;
    public float VidaActual => vida;
    public float VidaMaxima => vidaMaxima;

    public event Action AlDerrotar;

    // Unity ejecuta Start una sola vez antes del primer frame para fijar el estado inicial.
    void Start()
    {
        vida = vidaMaxima;
        if (barraVida != null)
        {
            barraVida.maxValue = vidaMaxima;
            barraVida.value = vida;
        }
        if (pantallaRoja != null)
        {
            Color color = pantallaRoja.color;
            color.a = 0f;
            pantallaRoja.color = color;
            pantallaRoja.enabled = true;
            pantallaRoja.gameObject.SetActive(true);
        }
        // Comprueba (mensajeFinal != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (mensajeFinal != null)
        {
            mensajeFinal.SetActive(false);
        }
    }

    // Metodo DetenerDanoPorFinPartida: agrupa las instrucciones necesarias para esta tarea.
    public void DetenerDanoPorFinPartida()
    {
        danoBloqueadoPorFinPartida = true;
        LimpiarEfectosVisualesDano();
    }

    /// <summary>
    /// Elimina de inmediato la pantalla roja de dano, particulas de fuego y audio de quemadura.
    /// </summary>
    void LimpiarEfectosVisualesDano()
    {
        tiempoEnLlamas = 0f;
        // Comprueba (llamasEnVista != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (llamasEnVista != null)
        {
            llamasEnVista.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        // Comprueba (sonidoQuemadura != null && sonidoQuemadura.isPlaying) sonidoQuemadura.Stop() para ejecutar el bloque solo cuando el estado sea valido.
        if (sonidoQuemadura != null && sonidoQuemadura.isPlaying)
        {
            sonidoQuemadura.Stop();
        }
        if (pantallaRoja != null)
        {
            Color color = pantallaRoja.color;
            color.a = 0f;
            pantallaRoja.color = color;
            pantallaRoja.enabled = false;
            pantallaRoja.gameObject.SetActive(false);
        }
    }

    // La llama el fuego en cada cuadro mientras el jugador lo toca.
    public void Prender()
    {
        // Comprueba (derrotado || danoBloqueadoPorFinPartida) para ejecutar el bloque solo cuando el estado sea valido.
        if (derrotado || danoBloqueadoPorFinPartida)
        {
            return;
        }
        tiempoEnLlamas = segundosEnLlamas;
    }

    // Dano continuo externo (p. ej. zonas de humo segun postura del jugador).
    public void AplicarDanoExterno(float cantidad)
    {
        // Comprueba (derrotado || danoBloqueadoPorFinPartida || cantidad <= 0f) para ejecutar el bloque solo cuando el estado sea valido.
        if (derrotado || danoBloqueadoPorFinPartida || cantidad <= 0f)
        {
            return;
        }

        // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
        vida = Mathf.Max(0f, vida - cantidad);
        if (barraVida != null)
        {
            barraVida.value = vida;
        }

        // Comprueba (vida <= 0f) para ejecutar el bloque solo cuando el estado sea valido.
        if (vida <= 0f)
        {
            Perder();
        }
    }

    // Unity ejecuta Update en cada frame para actualizar el comportamiento durante la partida.
    void Update()
    {
        if (derrotado)
        {
            // Comprueba (usarMensajeFinalInterno && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) para ejecutar el bloque solo cuando el estado sea valido.
            if (usarMensajeFinalInterno && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }

        // Comprueba (danoBloqueadoPorFinPartida) para ejecutar el bloque solo cuando el estado sea valido.
        if (danoBloqueadoPorFinPartida)
        {
            return;
        }

        bool ardiendo = tiempoEnLlamas > 0f;
        // Comprueba (ardiendo) para ejecutar el bloque solo cuando el estado sea valido.
        if (ardiendo)
        {
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            tiempoEnLlamas -= Time.deltaTime;
            // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
            vida = Mathf.Max(0f, vida - danoPorSegundo * Time.deltaTime);
            // Comprueba (barraVida != null) para ejecutar el bloque solo cuando el estado sea valido.
            if (barraVida != null)
            {
                barraVida.value = vida;
            }
            // Comprueba (vida <= 0f) para ejecutar el bloque solo cuando el estado sea valido.
            if (vida <= 0f)
            {
                Perder();
                // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
                return;
            }
        }

        MostrarQuemadura(ardiendo);
    }

    // Metodo MostrarQuemadura: realiza esta tarea usando los parametros (bool ardiendo).
    void MostrarQuemadura(bool ardiendo)
    {
        if (pantallaRoja != null)
        {
            float alfa = (1f - vida / vidaMaxima) * 0.5f;
            // Comprueba (ardiendo) para ejecutar el bloque solo cuando el estado sea valido.
            if (ardiendo)
            {
                // Realiza un calculo temporal o matematico y mantiene el valor dentro de limites seguros.
                alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
            }
            Color color = pantallaRoja.color;
            color.a = alfa;
            pantallaRoja.color = color;
        }

        // Comprueba (llamasEnVista != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (llamasEnVista != null)
        {
            // Comprueba (ardiendo && !llamasEnVista.isPlaying) para ejecutar el bloque solo cuando el estado sea valido.
            if (ardiendo && !llamasEnVista.isPlaying)
            {
                llamasEnVista.Play();
                // Comprueba (sonidoQuemadura != null) sonidoQuemadura.Play() para ejecutar el bloque solo cuando el estado sea valido.
                if (sonidoQuemadura != null) sonidoQuemadura.Play();
            }
            // Metodo if: realiza esta tarea usando los parametros (!ardiendo && llamasEnVista.isPlaying).
            else if (!ardiendo && llamasEnVista.isPlaying)
            {
                llamasEnVista.Stop();
                // Comprueba (sonidoQuemadura != null) sonidoQuemadura.Stop() para ejecutar el bloque solo cuando el estado sea valido.
                if (sonidoQuemadura != null) sonidoQuemadura.Stop();
            }
        }
    }

    // Metodo Perder: agrupa las instrucciones necesarias para esta tarea.
    void Perder()
    {
        if (derrotado)
        {
            return;
        }

        derrotado = true;
        vida = 0f;
        if (barraVida != null)
        {
            barraVida.value = 0f;
        }
        // Comprueba (controlador != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (controlador != null)
        {
            controlador.enabled = false;
        }
        LimpiarEfectosVisualesDano();

        // Comprueba (usarMensajeFinalInterno && mensajeFinal != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (usarMensajeFinalInterno && mensajeFinal != null)
        {
            mensajeFinal.SetActive(true);
        }

        Debug.Log("El jugador perdio durante la emergencia.");
        // Usa una corrutina o temporizador para repartir la accion en el tiempo sin detener el juego.
        AlDerrotar?.Invoke();
    }
}
