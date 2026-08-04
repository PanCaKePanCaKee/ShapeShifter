using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HarmonyLib;
using UnityEngine;

namespace ShapeShifter;

[HarmonyPatch]
public class Patches
{
    static List<Customization> Outfits = new();
    static int CurrentPage = 0;
    static bool Initialized = false;

    [HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Start))]
    [HarmonyPostfix]
    public static void Start()
    {
        Outfits = new();
        CurrentPage = 0;
        Initialized = false;

        var folder = ShapeShifterPlugin.OutfitFolderPath.Value;

        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        SaveTemp();
        CopyTemp();

        var outfit0Path = Path.Combine(folder, ".outfit0");

        if (File.Exists(outfit0Path))
        {
            try
            {
                var json = File.ReadAllText(outfit0Path);
                var root = JsonSerializer.Deserialize<Root>(json);

                if (root?.customization != null)
                    Outfits.Add(root.customization);
            }
            catch (Exception e)
            {
                ShapeShifterPlugin.Logger.LogError(
                    $"Failed loading .outfit0: {e}"
                );
            }
        }

        var files = Directory.GetFiles(folder, "outfit*.txt");

        Array.Sort(files, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            try
            {
                var json = File.ReadAllText(file);
                var root = JsonSerializer.Deserialize<Root>(json);

                if (root?.customization != null)
                    Outfits.Add(root.customization);
            }
            catch (Exception e)
            {
                ShapeShifterPlugin.Logger.LogError(
                    $"Failed loading outfit {file}: {e}"
                );
            }
        }

        if (Outfits.Count == 0)
        {
            ShapeShifterPlugin.Logger.LogWarning(
                "No outfit files found. ShapeShifter disabled."
            );

            return;
        }

        Initialized = true;
        CurrentPage = 0;

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                $"{Outfits.Count} outfits loaded. ShapeShifter active."
            );
        }
    }

    [HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Update))]
    [HarmonyPostfix]
    public static void Update(PlayerCustomizationMenu __instance)
    {
        if (!Initialized || Outfits.Count == 0)
            return;

        if (CheckInput(true))
        {
            CurrentPage--;

            if (CurrentPage < 0)
                CurrentPage = Outfits.Count - 1;

            Apply(__instance);

            if (ShapeShifterPlugin.Debug.Value)
            {
                ShapeShifterPlugin.Logger.LogInfo(
                    $"Opened outfit page {CurrentPage}"
                );
            }
        }
        else if (CheckInput(false))
        {
            CurrentPage++;

            if (CurrentPage >= Outfits.Count)
                CurrentPage = 0;

            Apply(__instance);

            if (ShapeShifterPlugin.Debug.Value)
            {
                ShapeShifterPlugin.Logger.LogInfo(
                    $"Opened outfit page {CurrentPage}"
                );
            }
        }
    }

    static void Apply(PlayerCustomizationMenu __instance)
    {
        if (!Initialized || Outfits.Count == 0)
            return;

        SetOutfit(Outfits[CurrentPage]);

        __instance.PreviewArea.UpdateFromLocalPlayer(
            PlayerMaterial.MaskType.None
        );
    }

    [HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
    [HarmonyPostfix]
    public static void LateUpdate(ModManager __instance)
    {
        __instance.ShowModStamp();
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    [HarmonyPrefix]
    public static bool SendChat(ChatController __instance)
    {
        if (!LobbyBehaviour.Instance)
            return true;

        string text = __instance.freeChatField.Text;

        if (!text.StartsWith("/addfit", StringComparison.OrdinalIgnoreCase))
            return true;

        var player = PlayerControl.LocalPlayer;

        if (player?.CurrentOutfit == null)
            return false;

        var folder = ShapeShifterPlugin.OutfitFolderPath.Value;

        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        var customization = new Customization
        {
            colorID = player.CurrentOutfit.ColorId,
            hat = player.CurrentOutfit.HatId,
            skin = player.CurrentOutfit.SkinId,
            visor = player.CurrentOutfit.VisorId,
            pet = player.CurrentOutfit.PetId,
            namePlate = player.CurrentOutfit.NamePlateId
        };

        var root = new Root
        {
            customization = customization
        };

        string json = JsonSerializer.Serialize(
            root,
            new JsonSerializerOptions
            {
                WriteIndented = true
            }
        );

        int i = 1;
        string dest;

        do
        {
            dest = Path.Combine(folder, $"outfit{i}.txt");
            i++;
        }
        while (File.Exists(dest));

        File.WriteAllText(dest, json);

        __instance.freeChatField.Clear();
        __instance.UpdateChatMode();

        HudManager.Instance.Chat.AddChat(
            PlayerControl.LocalPlayer,
            $"<align=left><size=3><#AAAAFF>ShapeShifter:</size></color>\n" +
            $"Saved outfit as\n<#AAFFAA>{dest}</color>"
        );

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                $"Saved current outfit as {dest}"
            );
        }

        return false;
    }

    public static void SaveTemp()
    {
        var player = PlayerControl.LocalPlayer;

        if (player?.CurrentOutfit == null)
        {
            ShapeShifterPlugin.Logger.LogWarning(
                "Could not save temporary outfit: no current outfit."
            );

            return;
        }

        var folder = ShapeShifterPlugin.OutfitFolderPath.Value;

        Directory.CreateDirectory(folder);

        var customization = new Customization
        {
            colorID = player.CurrentOutfit.ColorId,
            hat = player.CurrentOutfit.HatId,
            skin = player.CurrentOutfit.SkinId,
            visor = player.CurrentOutfit.VisorId,
            pet = player.CurrentOutfit.PetId,
            namePlate = player.CurrentOutfit.NamePlateId
        };

        var root = new Root
        {
            customization = customization
        };

        string json = JsonSerializer.Serialize(
            root,
            new JsonSerializerOptions
            {
                WriteIndented = true
            }
        );

        string path = Path.Combine(folder, ".outfit_temp.txt");

        File.WriteAllText(path, json);

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                $"Current outfit saved to {path}"
            );
        }
    }

    public static void CopyTemp()
    {
        var folder = ShapeShifterPlugin.OutfitFolderPath.Value;

        string tempPath = Path.Combine(folder, ".outfit_temp.txt");
        string outfit0Path = Path.Combine(folder, ".outfit0");

        if (!File.Exists(tempPath))
        {
            ShapeShifterPlugin.Logger.LogWarning(
                "Cannot create .outfit0: .outfit_temp.txt does not exist."
            );

            return;
        }

        try
        {
            var tempJson = File.ReadAllText(tempPath);
            var tempRoot = JsonSerializer.Deserialize<Root>(tempJson);

            if (tempRoot?.customization == null)
            {
                ShapeShifterPlugin.Logger.LogWarning(
                    "Cannot create .outfit0: temporary outfit is invalid."
                );

                return;
            }

            var files = Directory.GetFiles(folder, "*.txt");

            foreach (var file in files)
            {
                string fileName = Path.GetFileName(file);

                if (fileName.Equals(
                    ".outfit_temp.txt",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    var json = File.ReadAllText(file);
                    var root = JsonSerializer.Deserialize<Root>(json);

                    if (root?.customization == null)
                        continue;

                    if (AreCustomizationsEqual(
                        tempRoot.customization,
                        root.customization))
                    {
                        if (ShapeShifterPlugin.Debug.Value)
                        {
                            ShapeShifterPlugin.Logger.LogInfo(
                                $"Temporary outfit already matches {file}. .outfit0 was not changed."
                            );
                        }

                        return;
                    }
                }
                catch (Exception e)
                {
                    ShapeShifterPlugin.Logger.LogWarning(
                        $"Could not check outfit file {file}: {e.Message}"
                    );
                }
            }

            File.Copy(tempPath, outfit0Path, true);

            if (ShapeShifterPlugin.Debug.Value)
            {
                ShapeShifterPlugin.Logger.LogInfo(
                    $"Temporary outfit is new. Copied to {outfit0Path}."
                );
            }
        }
        catch (Exception e)
        {
            ShapeShifterPlugin.Logger.LogError(
                $"Failed processing temporary outfit: {e}"
            );
        }
    }

    static bool AreCustomizationsEqual(
        Customization a,
        Customization b)
    {
        if (a == null || b == null)
            return false;

        return
            a.colorID == b.colorID &&
            a.pet == b.pet &&
            a.hat == b.hat &&
            a.skin == b.skin &&
            a.visor == b.visor &&
            a.namePlate == b.namePlate;
    }

    public static void SetOutfit(Customization outfit)
    {
        if (!Initialized || outfit == null)
            return;

        var player = PlayerControl.LocalPlayer;

        if (player == null)
            return;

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
    }

    public static bool CheckInput(bool toLeft)
    {
        if (toLeft && Input.GetKeyDown(KeyCode.LeftArrow))
            return true;

        if (!toLeft && Input.GetKeyDown(KeyCode.RightArrow))
            return true;

        var controller = PassiveButtonManager.Instance?.controller;

        if (controller == null)
            return false;

        if (controller.AnyTouchUp && controller.Touches.Count > 0)
        {
            var touch = controller.Touches[0];
            var movement = touch.Position - touch.DownAt;

            if (movement.x < -1 && toLeft)
                return true;

            if (movement.x > 1 && !toLeft)
                return true;
        }

        return false;
    }
}

public class Customization
{
    public int colorID { get; set; }
    public string pet { get; set; }
    public string hat { get; set; }
    public string skin { get; set; }
    public string visor { get; set; }
    public string namePlate { get; set; }
}

public class Root
{
    public Customization customization { get; set; }
}

