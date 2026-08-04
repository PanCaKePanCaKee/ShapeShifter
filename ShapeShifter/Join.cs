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
    private static bool WelcomeMessagePending = false;

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    public static void OnGameJoined()
    {
        ApplyOutfitPending = true;
        WelcomeMessagePending = true;

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                "Joined game. Waiting for LocalPlayer before applying outfit and showing welcome message."
            );
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.Update))]
    [HarmonyPostfix]
    public static void Update()
    {
        var player = PlayerControl.LocalPlayer;

        if (player == null)
            return;

        if (ApplyOutfitPending)
        {
            ApplyOutfitPending = false;
            ApplyCurrentOutfit(player);
        }

        if (WelcomeMessagePending)
        {
            if (!ShapeShifterPlugin.HideWelcomeMessage.Value)
            {
                if (HudManager.Instance != null &&
                    HudManager.Instance.Chat != null)
                {
                    WelcomeMessagePending = false;

                    HudManager.Instance.Chat.AddChat(
                        player,
                        $"<align=left><size=2.5><b><#777777>⇄ShapeShifter⇄</b></size></color>\n" +
                        $"Do <#AAFFAA>/addfit</color> to save your current outfit.\n" +
                        $"Use the < > keys or swipe to cycle through outfits.\n" +
                        $"Do <#AAFFAA>/deletefit</color> to delete your current outfit.\n" +
                        $"Do <#AAFFAA>/hide</color> to hide this message in the future."
                    );

                    if (ShapeShifterPlugin.Debug.Value)
                    {
                        ShapeShifterPlugin.Logger.LogInfo(
                            "Displayed ShapeShifter welcome message."
                        );
                    }
                }
            }
            else
            {
                // Don't keep waiting forever if the user has hidden it.
                WelcomeMessagePending = false;
            }
        }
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
