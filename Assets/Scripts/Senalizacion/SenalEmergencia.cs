// DEFENSA: Controla una senal de evacuacion y su texto segun el estado de la emergencia.
// Recibe eventos de alarma o bloqueo para indicar la salida segura sin consultar continuamente la escena.
using TMPro;
using UnityEngine;

public enum EstadoSenal
{
    Normal = 0,
    Emergencia = 1,
    RutaBloqueada = 2
}

/// <summary>
/// Controla una senal de evacuacion que usa el Shader Graph SG_SenalEmergencia.
/// Cambia por instancia via MaterialPropertyBlock para no alterar el material compartido.
/// </summary>
public class SenalEmergencia : MonoBehaviour
{
    // Configura el shader o material que define la apariencia visual de este elemento.
    static readonly int PropEstadoId = Shader.PropertyToID("_Estado");

    [Header("Referencias")]
    // Variable visible en el Inspector que guarda renderizadores para configurar el sistema.
    [SerializeField] Renderer[] renderizadores;
    // Variable visible en el Inspector que guarda texto senal para configurar el sistema.
    [SerializeField] TMP_Text textoSenal;
    // Variable visible en el Inspector que guarda gestor emergencia para configurar el sistema.
    [SerializeField] GestorEmergencia gestorEmergencia;
    // Variable visible en el Inspector que guarda bloqueo vinculado para configurar el sistema.
    [SerializeField] BloqueoRuta bloqueoVinculado;

    [Header("Textos por Estado")]
    // Variable visible en el Inspector que guarda texto normal para configurar el sistema.
    [SerializeField] string textoNormal = "SALIDA";
    // Variable visible en el Inspector que guarda texto emergencia para configurar el sistema.
    [SerializeField] string textoEmergencia = "SALIDA";
    // Variable visible en el Inspector que guarda texto bloqueado para configurar el sistema.
    [SerializeField] string textoBloqueado = "X BLOQUEADA";

    [Header("Estado Inicial")]
    // Variable visible en el Inspector que guarda estado actual para configurar el sistema.
    [SerializeField] EstadoSenal estadoActual = EstadoSenal.Normal;

    MaterialPropertyBlock propiedadBloque;

    public EstadoSenal EstadoActual => estadoActual;

    // Unity ejecuta Awake al crear el objeto; aqui se preparan referencias antes de iniciar.
    void Awake()
    {
        propiedadBloque = new MaterialPropertyBlock();
        AplicarEstado(estadoActual);
    }

    // Unity ejecuta OnEnable al activar el componente; aqui se conectan los eventos.
    void OnEnable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia += AlIniciarEmergencia;
            // Comprueba (gestorEmergencia.EmergenciaIniciada) para ejecutar el bloque solo cuando el estado sea valido.
            if (gestorEmergencia.EmergenciaIniciada)
            {
                AlIniciarEmergencia();
            }
        }

        if (bloqueoVinculado != null)
        {
            bloqueoVinculado.AlBloquearRuta += AlBloquearRuta;
            // Comprueba (bloqueoVinculado.RutaBloqueada) para ejecutar el bloque solo cuando el estado sea valido.
            if (bloqueoVinculado.RutaBloqueada)
            {
                AplicarEstado(EstadoSenal.RutaBloqueada);
            }
        }
    }

    // Unity ejecuta OnDisable al desactivar el componente; aqui se desconectan los eventos.
    void OnDisable()
    {
        if (gestorEmergencia != null)
        {
            gestorEmergencia.AlIniciarEmergencia -= AlIniciarEmergencia;
        }
        if (bloqueoVinculado != null)
        {
            bloqueoVinculado.AlBloquearRuta -= AlBloquearRuta;
        }
    }

    // Metodo AlIniciarEmergencia: agrupa las instrucciones necesarias para esta tarea.
    void AlIniciarEmergencia()
    {
        // Comprueba (estadoActual == EstadoSenal.RutaBloqueada) para ejecutar el bloque solo cuando el estado sea valido.
        if (estadoActual == EstadoSenal.RutaBloqueada)
        {
            // Devuelve este resultado al metodo que hizo la llamada y finaliza la ejecucion actual.
            return;
        }
        AplicarEstado(EstadoSenal.Emergencia);
    }

    // Metodo AlBloquearRuta: realiza esta tarea usando los parametros (BloqueoRuta bloqueo).
    void AlBloquearRuta(BloqueoRuta bloqueo)
    {
        AplicarEstado(EstadoSenal.RutaBloqueada);
    }

    // Metodo AplicarEstado: realiza esta tarea usando los parametros (EstadoSenal nuevoEstado).
    public void AplicarEstado(EstadoSenal nuevoEstado)
    {
        estadoActual = nuevoEstado;

        // Comprueba (propiedadBloque == null) para ejecutar el bloque solo cuando el estado sea valido.
        if (propiedadBloque == null)
        {
            propiedadBloque = new MaterialPropertyBlock();
        }

        // Comprueba (renderizadores != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (renderizadores != null)
        {
            // Repite el bloque controlando el indice (int i = 0; i < renderizadores.Length; i++).
            for (int i = 0; i < renderizadores.Length; i++)
            {
                Renderer r = renderizadores[i];
                // Comprueba (r == null) para ejecutar el bloque solo cuando el estado sea valido.
                if (r == null) continue;

                r.GetPropertyBlock(propiedadBloque);
                propiedadBloque.SetFloat(PropEstadoId, (float)(int)estadoActual);
                r.SetPropertyBlock(propiedadBloque);
            }
        }

        // Comprueba (textoSenal != null) para ejecutar el bloque solo cuando el estado sea valido.
        if (textoSenal != null)
        {
            // Selecciona una rama de comportamiento segun estadoActual.
            switch (estadoActual)
            {
                case EstadoSenal.Normal:
                    textoSenal.text = textoNormal;
                    textoSenal.color = new Color(0.85f, 1f, 0.85f);
                    break;
                case EstadoSenal.Emergencia:
                    textoSenal.text = textoEmergencia;
                    textoSenal.color = Color.white;
                    break;
                case EstadoSenal.RutaBloqueada:
                    textoSenal.text = textoBloqueado;
                    textoSenal.color = new Color(1f, 0.88f, 0.88f);
                    break;
            }
        }
    }
}
