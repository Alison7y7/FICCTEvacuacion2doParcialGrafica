using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gestiona el humo ambiental progresivo (niebla URP) y aplica dano continuo
/// diferenciado por postura mientras el jugador permanezca dentro de al menos
/// una zona de humo activa.
/// </summary>
public class HumoAmbiente : MonoBehaviour
{
    [Header("Niebla Ambiental")]
    [SerializeField] Color colorHumo = new Color(0.35f, 0.35f, 0.35f);
    [SerializeField] float densidadMaxima = 0.06f;
    [SerializeField] float segundosHastaMaximo = 30f;

    [Header("Dano por Inhalacion")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] SaludJugador saludJugador;
    [SerializeField] float danoDePiePorSegundo = 8f;
    [SerializeField] float danoAgachadoPorSegundo = 3f;

    readonly HashSet<ZonaHumo> zonasConJugador = new HashSet<ZonaHumo>();
    bool activo;
    bool jugadorEnHumoActivo;

    public bool JugadorEnZonaHumo => jugadorEnHumoActivo;
    public float DanoDePiePorSegundo => danoDePiePorSegundo;
    public float DanoAgachadoPorSegundo => danoAgachadoPorSegundo;

    public void Activar()
    {
        activo = true;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = colorHumo;
        RenderSettings.fogDensity = 0f;
    }

    public void RegistrarZonaJugador(ZonaHumo zona, bool dentro)
    {
        if (zona == null)
        {
            return;
        }

        if (dentro)
        {
            zonasConJugador.Add(zona);
        }
        else
        {
            zonasConJugador.Remove(zona);
        }
    }

    void Update()
    {
        if (activo)
        {
            float paso = segundosHastaMaximo > 0f ? (densidadMaxima / segundosHastaMaximo) * Time.deltaTime : densidadMaxima;
            RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, densidadMaxima, paso);
        }

        jugadorEnHumoActivo = TieneZonaActivaConJugador();
        if (!jugadorEnHumoActivo || saludJugador == null || saludJugador.EstaDerrotado)
        {
            return;
        }

        float danoPorSegundo = (controlador != null && controlador.EstaAgachado)
            ? danoAgachadoPorSegundo
            : danoDePiePorSegundo;

        saludJugador.AplicarDanoExterno(danoPorSegundo * Time.deltaTime);
    }

    bool TieneZonaActivaConJugador()
    {
        if (zonasConJugador.Count == 0)
        {
            return false;
        }

        foreach (ZonaHumo zona in zonasConJugador)
        {
            if (zona != null && zona.EstaActivaParaDano)
            {
                return true;
            }
        }
        return false;
    }
}
