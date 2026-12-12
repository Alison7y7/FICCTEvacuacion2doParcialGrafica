using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// La vida del jugador. Si toca el fuego se prende: pierde vida poco a poco,
// la pantalla se pone roja y ve llamas. Si la vida llega a 0, pierde.
// Tambien recibe dano continuo externo (como inhalacion de humo).
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;   // sigue ardiendo un rato después de salir del fuego

    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;

    float vida;
    float tiempoEnLlamas;   // segundos que le quedan ardiendo
    bool derrotado;

    public bool EstaDerrotado => derrotado;
    public float VidaActual => vida;
    public float VidaMaxima => vidaMaxima;

    void Start()
    {
        vida = vidaMaxima;
        if (barraVida != null)
        {
            barraVida.maxValue = vidaMaxima;
            barraVida.value = vida;
        }
        if (mensajeFinal != null)
        {
            mensajeFinal.SetActive(false);
        }
    }

    // La llama el fuego en cada cuadro mientras el jugador lo toca.
    public void Prender()
    {
        if (derrotado)
        {
            return;
        }
        tiempoEnLlamas = segundosEnLlamas;
    }

    // Dano continuo externo (p. ej. zonas de humo segun postura del jugador).
    public void AplicarDanoExterno(float cantidad)
    {
        if (derrotado || cantidad <= 0f)
        {
            return;
        }

        vida = Mathf.Max(0f, vida - cantidad);
        if (barraVida != null)
        {
            barraVida.value = vida;
        }

        if (vida <= 0f)
        {
            Perder();
        }
    }

    void Update()
    {
        if (derrotado)
        {
            // Con R se vuelve a cargar la escena desde el principio.
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }

        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            tiempoEnLlamas -= Time.deltaTime;
            // Time.deltaTime son los segundos desde el cuadro anterior:
            // multiplicar por él hace que se pierda danoPorSegundo en cada segundo.
            vida = Mathf.Max(0f, vida - danoPorSegundo * Time.deltaTime);
            if (barraVida != null)
            {
                barraVida.value = vida;
            }
            if (vida <= 0f)
            {
                Perder();
                return;
            }
        }

        MostrarQuemadura(ardiendo);
    }

    void MostrarQuemadura(bool ardiendo)
    {
        if (pantallaRoja != null)
        {
            // Cuanta menos vida, más roja la pantalla. Mientras arde, además titila.
            float alfa = (1f - vida / vidaMaxima) * 0.5f;
            if (ardiendo)
            {
                alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
            }
            Color color = pantallaRoja.color;
            color.a = alfa;
            pantallaRoja.color = color;
        }

        // Enciende o apaga las llamas y el sonido solo cuando cambia el estado.
        if (llamasEnVista != null)
        {
            if (ardiendo && !llamasEnVista.isPlaying)
            {
                llamasEnVista.Play();
                if (sonidoQuemadura != null) sonidoQuemadura.Play();
            }
            else if (!ardiendo && llamasEnVista.isPlaying)
            {
                llamasEnVista.Stop();
                if (sonidoQuemadura != null) sonidoQuemadura.Stop();
            }
        }
    }

    void Perder()
    {
        derrotado = true;
        vida = 0f;
        if (barraVida != null)
        {
            barraVida.value = 0f;
        }
        if (controlador != null)
        {
            controlador.enabled = false;   // ya no se mueve, y su OnDisable libera el ratón
        }
        if (llamasEnVista != null) llamasEnVista.Stop();
        if (sonidoQuemadura != null) sonidoQuemadura.Stop();
        if (mensajeFinal != null) mensajeFinal.SetActive(true);
        Debug.Log("El jugador perdio durante la emergencia.");
    }
}
