using UnityEngine;

/// <summary>
/// Contrato comun para cualquier objeto del escenario con el que el jugador
/// pueda interactuar mediante raycast y la tecla E (alarma, personas, extintores, etc.).
/// </summary>
public interface IInteractuable
{
    bool PuedeInteractuar();
    string ObtenerTextoInteraccion();
    void Interactuar(GameObject interactor);
}
