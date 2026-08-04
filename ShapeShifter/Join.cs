using System;
using System.IO;
using System.Text.Json;
using HarmonyLib;
using UnityEngine;

namespace ShapeShifter;

[HarmonyPatch]
public static class Join
{
    private static bool ApplyOutfitPending = false;

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    public static void OnGameJoined()
    {
        ApplyOutfitPending = true;

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                "Joined game. Waiting for LocalPlayer before applying outfit."
            );
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.Update))]
    [HarmonyPostfix]
    public static void Update()
    {
        if (!ApplyOutfitPending)
            return;

        var player = PlayerControl.LocalPlayer;

        if (player == null)
            return;

        ApplyOutfitPending = false;
        ApplyCurrentOutfit(player);
    }

    private static void ApplyCurrentOutfit(PlayerControl player)
    {
        var folder = ShapeShifterPlugin.OutfitFolderPath.Value;
        var tempPath = Path.Combine(folder, ".outfit_temp.txt");

        if (!File.Exists(tempPath))
        {
            ShapeShifterPlugin.Logger.LogWarning(
                $"Cannot apply current outfit: {tempPath} does not exist."
            );

            return;
        }

        try
        {
            var json = File.ReadAllText(tempPath);
            var root = JsonSerializer.Deserialize<Root>(json);

            if (root?.customization == null)
            {
                ShapeShifterPlugin.Logger.LogWarning(
                    "Cannot apply current outfit: .outfit_temp.txt is invalid."
                );

                return;
            }

            var outfit = root.customization;

            player.CmdCheckColor((byte)outfit.colorID);

            if (!string.IsNullOrEmpty(outfit.hat))
                player.RpcSetHat(outfit.hat);

            if (!string.IsNullOrEmpty(outfit.pet))
                player.RpcSetPet(outfit.pet);

            if (!string.IsNullOrEmpty(outfit.skin))
                player.RpcSetSkin(outfit.skin);

            if (!string.IsNullOrEmpty(outfit.visor))
                player.RpcSetVisor(outfit.visor);

            if (!string.IsNullOrEmpty(outfit.namePlate))
                player.RpcSetNamePlate(outfit.namePlate);

            if (ShapeShifterPlugin.Debug.Value)
            {
                ShapeShifterPlugin.Logger.LogInfo(
                    "Applied .outfit_temp.txt after LocalPlayer became available."
                );
            }
        }
        catch (Exception e)
        {
            ShapeShifterPlugin.Logger.LogError(
                $"Failed applying current outfit: {e}"
            );
        }
    }
}
