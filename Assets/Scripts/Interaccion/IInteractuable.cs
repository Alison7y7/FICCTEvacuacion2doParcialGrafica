// DEFENSA: Contrato comun para pulsadores, extintores y personas con las que se puede interactuar.
// PuedeInteractuar valida el estado, ObtenerTextoInteraccion genera la etiqueta e Interactuar ejecuta la accion.
using UnityEngine;

/// <summary>
/// Contrato comun para cualquier objeto del escenario con el que el jugador
/// pueda interactuar mediante raycast y la tecla E (alarma, personas, extintores, etc.).
/// </summary>
public interface IInteractuable
{
    // Metodo PuedeInteractuar: agrupa las instrucciones necesarias para realizar esta tarea.
    bool PuedeInteractuar();
    // Metodo ObtenerTextoInteraccion: agrupa las instrucciones necesarias para realizar esta tarea.
    string ObtenerTextoInteraccion();
    // Metodo Interactuar: ejecuta esta parte del sistema usando los parametros recibidos (GameObject interactor).
    void Interactuar(GameObject interactor);
}
