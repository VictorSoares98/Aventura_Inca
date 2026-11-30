using System;
using UnityEngine;

/// <summary>
/// Static O(1) bridge that relays virtual touch controls (movement, jump, sprint,
/// inventory, respawn) to gameplay scripts without coupling prefabs across scenes.
/// </summary>
public static class InputMobileBridge
{
    private static bool puloPendente;

    public static Vector2 Movimento { get; set; }
    public static bool Correndo { get; set; }
    public static bool SimularNoEditor { get; set; }

    public static bool ModoMobileAtivo =>
        UnityEngine.Device.Application.isMobilePlatform ||
        UnityEngine.Device.SystemInfo.deviceType == DeviceType.Handheld ||
        Application.isMobilePlatform ||
        SimularNoEditor;

    public static event Action AoSolicitarInventario;
    public static event Action AoSolicitarRenascer;
    public static event Action<bool> AoAlterarModoMobile;

    public static void SolicitarPulo()
    {
        puloPendente = true;
    }

    public static bool ConsumirPulo()
    {
        if (!puloPendente)
            return false;

        puloPendente = false;
        return true;
    }

    public static void DispararInventario()
    {
        AoSolicitarInventario?.Invoke();
    }

    public static void DispararRenascer()
    {
        AoSolicitarRenascer?.Invoke();
    }

    public static void DefinirSimulacaoEditor(bool ativo)
    {
#if UNITY_EDITOR
        SimularNoEditor = ativo;
#else
        SimularNoEditor = false;
#endif
        AoAlterarModoMobile?.Invoke(ModoMobileAtivo);
    }

    public static void ResetarEstado()
    {
        Movimento = Vector2.zero;
        Correndo = false;
        puloPendente = false;
    }
}
