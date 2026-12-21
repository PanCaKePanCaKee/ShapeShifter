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
    static bool ApplyingOutfit = false;
    static DateTime? ResetFitConfirmationExpiresAtUtc;

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdCheckColor))]
    [HarmonyPrefix]
    public static bool CheckColorPrefix(PlayerControl __instance)
    {
        return ShouldAllowCosmeticChange(__instance);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetHat))]
    [HarmonyPrefix]
    public static bool SetHatPrefix(PlayerControl __instance)
    {
        return ShouldAllowCosmeticChange(__instance);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetPet))]
    [HarmonyPrefix]
    public static bool SetPetPrefix(PlayerControl __instance)
    {
        return ShouldAllowCosmeticChange(__instance);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetSkin))]
    [HarmonyPrefix]
    public static bool SetSkinPrefix(PlayerControl __instance)
    {
        return ShouldAllowCosmeticChange(__instance);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetVisor))]
    [HarmonyPrefix]
    public static bool SetVisorPrefix(PlayerControl __instance)
    {
        return ShouldAllowCosmeticChange(__instance);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetNamePlate))]
    [HarmonyPrefix]
    public static bool SetNamePlatePrefix(PlayerControl __instance)
    {
        return ShouldAllowCosmeticChange(__instance);
    }

    [HarmonyPatch(typeof(HatsTab), nameof(HatsTab.SelectHat))]
    [HarmonyPrefix]
    public static bool SelectHatPrefix()
    {
        return ShouldAllowCosmeticChange(PlayerControl.LocalPlayer);
    }

    [HarmonyPatch(typeof(PetsTab), nameof(PetsTab.SelectPet))]
    [HarmonyPrefix]
    public static bool SelectPetPrefix()
    {
        return ShouldAllowCosmeticChange(PlayerControl.LocalPlayer);
    }

    [HarmonyPatch(typeof(PlayerTab), nameof(PlayerTab.SelectColor))]
    [HarmonyPrefix]
    public static bool SelectColorPrefix()
    {
        return ShouldAllowCosmeticChange(PlayerControl.LocalPlayer);
    }

    [HarmonyPatch(typeof(SkinsTab), nameof(SkinsTab.SelectSkin))]
    [HarmonyPrefix]
    public static bool SelectSkinPrefix()
    {
        return ShouldAllowCosmeticChange(PlayerControl.LocalPlayer);
    }

    [HarmonyPatch(typeof(VisorsTab), nameof(VisorsTab.SelectVisor))]
    [HarmonyPrefix]
    public static bool SelectVisorPrefix()
    {
        return ShouldAllowCosmeticChange(PlayerControl.LocalPlayer);
    }

    [HarmonyPatch(typeof(NameplatesTab), nameof(NameplatesTab.SelectNameplate))]
    [HarmonyPrefix]
    public static bool SelectNameplatePrefix()
    {
        return ShouldAllowCosmeticChange(PlayerControl.LocalPlayer);
    }

    static bool ShouldAllowCosmeticChange(PlayerControl player)
    {
        if (player == null ||
            !Initialized ||
            CurrentPage == 0 ||
            ApplyingOutfit ||
            player != PlayerControl.LocalPlayer ||
            UnityEngine.Object.FindObjectOfType<PlayerCustomizationMenu>() == null)
        {
            return true;
        }

        return false;
    }

    [HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Start))]
    [HarmonyPostfix]
    public static void Start(PlayerCustomizationMenu __instance)
    {
        Outfits = new();
        CurrentPage = 0;
        Initialized = false;

        var folder = ShapeShifterPlugin.OutfitFolderPath.Value;

        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        if (PlayerControl.LocalPlayer?.CurrentOutfit == null)
        {
            if (ShapeShifterPlugin.Debug.Value)
            {
                ShapeShifterPlugin.Logger.LogInfo(
                    "Waiting for the local player's outfit before initializing."
                );
            }

            return;
        }

        SaveTemp();
        CopyTemp();

        LoadOutfits(folder);

        if (Outfits.Count == 0)
        {
            ShapeShifterPlugin.Logger.LogWarning(
                "No outfit files found. ShapeShifter disabled."
            );

            return;
        }

        Initialized = true;
        CurrentPage = 0;


        var player = PlayerControl.LocalPlayer;
        if (player != null && player.CurrentOutfit != null)
        {
            var currentCustomization = new Customization
            {
                colorID = player.CurrentOutfit.ColorId,
                hat = player.CurrentOutfit.HatId,
                skin = player.CurrentOutfit.SkinId,
                visor = player.CurrentOutfit.VisorId,
                pet = player.CurrentOutfit.PetId,
                namePlate = player.CurrentOutfit.NamePlateId
            };

            for (int i = 0; i < Outfits.Count; i++)
            {
                if (AreCustomizationsEqual(currentCustomization, Outfits[i]))
                {
                    CurrentPage = i;
                    break;
                }
            }
        }

        UI.Initialize(__instance, Outfits.Count, CurrentPage);

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                $"{Outfits.Count} outfits loaded. ShapeShifter active on page {CurrentPage}."
            );
        }
    }

    static void LoadOutfits(string folder)
    {
        Outfits.Clear();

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
    }

    static void RefreshOpenMenu(string folder)
    {
        var menu = UnityEngine.Object.FindObjectOfType<PlayerCustomizationMenu>();

        if (menu == null || !Initialized)
            return;

        LoadOutfits(folder);

        if (Outfits.Count == 0)
        {
            Initialized = false;
            return;
        }

        var currentOutfit = PlayerControl.LocalPlayer?.CurrentOutfit;
        if (currentOutfit != null)
        {
            var currentCustomization = new Customization
            {
                colorID = currentOutfit.ColorId,
                hat = currentOutfit.HatId,
                skin = currentOutfit.SkinId,
                visor = currentOutfit.VisorId,
                pet = currentOutfit.PetId,
                namePlate = currentOutfit.NamePlateId
            };

            for (int i = 0; i < Outfits.Count; i++)
            {
                if (AreCustomizationsEqual(currentCustomization, Outfits[i]))
                {
                    CurrentPage = i;
                    break;
                }
            }
        }

        if (CurrentPage >= Outfits.Count)
            CurrentPage = Outfits.Count - 1;

        if (CurrentPage < 0)
            CurrentPage = 0;

        UI.UpdatePage(CurrentPage, Outfits.Count);
        menu.PreviewArea.UpdateFromLocalPlayer(
            PlayerMaterial.MaskType.None
        );
    }

    [HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Update))]
    [HarmonyPostfix]
    public static void Update(PlayerCustomizationMenu __instance)
    {
        if (!Initialized)
        {
            if (PlayerControl.LocalPlayer?.CurrentOutfit == null)
                return;

            Start(__instance);
        }

        if (!Initialized || Outfits.Count == 0)
            return;

        if (CheckInput(true)) 
        {
            CurrentPage--;

            if (CurrentPage < 0)
                CurrentPage = Outfits.Count - 1;

            Apply(__instance);
            

            UI.UpdatePage(CurrentPage, Outfits.Count);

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
            

            UI.UpdatePage(CurrentPage, Outfits.Count);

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

        var outfit = Outfits[CurrentPage];

        SetOutfit(outfit);

        var folder = ShapeShifterPlugin.OutfitFolderPath.Value;

        try
        {
            Directory.CreateDirectory(folder);

            var root = new Root
            {
                customization = outfit
            };

            string json = JsonSerializer.Serialize(
                root,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                }
            );

            string tempPath = Path.Combine(
                folder,
                ".outfit_temp.txt"
            );

            File.WriteAllText(tempPath, json);

            if (ShapeShifterPlugin.Debug.Value)
            {
                ShapeShifterPlugin.Logger.LogInfo(
                    $"Selected outfit saved to {tempPath}"
                );
            }
        }
        catch (Exception e)
        {
            ShapeShifterPlugin.Logger.LogError(
                $"Failed saving selected outfit to .outfit_temp.txt: {e}"
            );
        }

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

    string text = __instance.freeChatField.Text.Trim();

    if (text.Equals("/resetfit", StringComparison.OrdinalIgnoreCase))
    {
        var now = DateTime.UtcNow;

        if (!ResetFitConfirmationExpiresAtUtc.HasValue ||
            now > ResetFitConfirmationExpiresAtUtc.Value)
        {
            ResetFitConfirmationExpiresAtUtc = now.AddSeconds(60);

            HudManager.Instance.Chat.AddChat(
                PlayerControl.LocalPlayer,
                $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
                $"This will delete every file in your outfit folder. Only use this to fix bugs. " +
                $"Type /resetfit again within 60 seconds to confirm."
            );
        }
        else
        {
            ResetFitConfirmationExpiresAtUtc = null;
            var folder = ShapeShifterPlugin.OutfitFolderPath.Value;

            try
            {
                if (Directory.Exists(folder))
                {
                    foreach (var file in Directory.GetFiles(folder))
                        File.Delete(file);
                }

                Outfits.Clear();
                CurrentPage = 0;
                Initialized = true;
                UI.UpdatePage(0, 0);

                HudManager.Instance.Chat.AddChat(
                    PlayerControl.LocalPlayer,
                    $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
                    $"All files in the outfit folder have been deleted."
                );
            }
            catch (Exception e)
            {
                ShapeShifterPlugin.Logger.LogError(
                    $"Failed resetting the outfit folder: {e}"
                );

                try
                {
                    LoadOutfits(folder);
                    CurrentPage = Outfits.Count == 0
                        ? 0
                        : Math.Min(CurrentPage, Outfits.Count - 1);
                    Initialized = true;
                    UI.UpdatePage(CurrentPage, Outfits.Count);
                }
                catch (Exception refreshError)
                {
                    ShapeShifterPlugin.Logger.LogError(
                        $"Failed refreshing outfits after reset error: {refreshError}"
                    );

                    Outfits.Clear();
                    CurrentPage = 0;
                    Initialized = true;
                    UI.UpdatePage(0, 0);
                }

                HudManager.Instance.Chat.AddChat(
                    PlayerControl.LocalPlayer,
                    $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
                    $"Failed to reset the outfit folder. Check the log for details."
                );
            }
        }

        __instance.freeChatField.Clear();
        __instance.UpdateChatMode();
        return false;
    }
   
    if (text.StartsWith("/addfit", StringComparison.OrdinalIgnoreCase))
    {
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
        RefreshOpenMenu(folder);

        __instance.freeChatField.Clear();
        __instance.UpdateChatMode();

        HudManager.Instance.Chat.AddChat(
            PlayerControl.LocalPlayer,
            $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
            $"Saved outfit as:\n<size=1.5><#AAFFAA>{dest}</color>"
        );

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                $"Saved current outfit as {dest}"
            );
        }

        return false;
    }


    if (text.Equals("/hide", StringComparison.OrdinalIgnoreCase))
    {
        ShapeShifterPlugin.HideWelcomeMessage.Value = true;

        __instance.freeChatField.Clear();
        __instance.UpdateChatMode();

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                "Welcome message hidden."
            );
        }

        return false;
    }

if (text.Equals("/deletefit", StringComparison.OrdinalIgnoreCase))
{
    if (CurrentPage == 0)
    {
        HudManager.Instance.Chat.AddChat(
            PlayerControl.LocalPlayer,
            $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
            $"You cannot delete your unsaved outfit."
        );

        __instance.freeChatField.Clear();
        __instance.UpdateChatMode();

        return false;
    }

    int deleteNumber = CurrentPage;

    var folder = ShapeShifterPlugin.OutfitFolderPath.Value;
    var deletePath = Path.Combine(
        folder,
        $"outfit{deleteNumber}.txt"
    );

    if (!File.Exists(deletePath))
    {
        HudManager.Instance.Chat.AddChat(
            PlayerControl.LocalPlayer,
            $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
            $"Outfit {deleteNumber} does not exist."
        );

        __instance.freeChatField.Clear();
        __instance.UpdateChatMode();

        return false;
    }

    try
    {
        File.Delete(deletePath);

 
        int nextNumber = deleteNumber + 1;

        while (true)
        {
            string currentPath = Path.Combine(
                folder,
                $"outfit{nextNumber}.txt"
            );

            if (!File.Exists(currentPath))
                break;

            string newPath = Path.Combine(
                folder,
                $"outfit{nextNumber - 1}.txt"
            );

            File.Move(currentPath, newPath);

            nextNumber++;
        }


        LoadOutfits(folder);

        if (CurrentPage >= Outfits.Count)
            CurrentPage = Outfits.Count - 1;

        if (CurrentPage < 0)
            CurrentPage = 0;

    
        if (Outfits.Count > 0)
        {
            SetOutfit(Outfits[CurrentPage]);

            var root = new Root
            {
                customization = Outfits[CurrentPage]
            };

            string tempPath = Path.Combine(
                folder,
                ".outfit_temp.txt"
            );

            File.WriteAllText(
                tempPath,
                JsonSerializer.Serialize(
                    root,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true
                    }
                )
            );
        }

        RefreshOpenMenu(folder);

        HudManager.Instance.Chat.AddChat(
            PlayerControl.LocalPlayer,
            $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
            $"Deleted outfit {deleteNumber}."
        );

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                $"Deleted outfit {deleteNumber}: {deletePath}"
            );
        }
    }
    catch (Exception e)
    {
        ShapeShifterPlugin.Logger.LogError(
            $"Failed deleting outfit {deleteNumber}: {e}"
        );

        HudManager.Instance.Chat.AddChat(
            PlayerControl.LocalPlayer,
            $"<align=left><size=2.5><b><#777777>⇄ShapeShifter:</b></size></color>\n" +
            $"Failed to delete outfit {deleteNumber}."
        );
    }

    __instance.freeChatField.Clear();
    __instance.UpdateChatMode();

    return false;
}

    return true;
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

        string path = Path.Combine(
            folder,
            ".outfit_temp.txt"
        );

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

        string tempPath = Path.Combine(
            folder,
            ".outfit_temp.txt"
        );

        string outfit0Path = Path.Combine(
            folder,
            ".outfit0"
        );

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

            var files = Directory.GetFiles(
                folder,
                "*.txt"
            );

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

            File.Copy(
                tempPath,
                outfit0Path,
                true
            );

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

        bool wasApplyingOutfit = ApplyingOutfit;
        ApplyingOutfit = true;

        try
        {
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
        finally
        {
            ApplyingOutfit = wasApplyingOutfit;
        }
    }
    public static void ChangePageDelta(int delta, PlayerCustomizationMenu __instance)
    {
        if (!Initialized || Outfits.Count == 0)
            return;

        CurrentPage += delta;

        if (CurrentPage < 0)
            CurrentPage = Outfits.Count - 1;
        else if (CurrentPage >= Outfits.Count)
            CurrentPage = 0;

        Apply(__instance);
        UI.UpdatePage(CurrentPage, Outfits.Count);

        if (ShapeShifterPlugin.Debug.Value)
        {
            ShapeShifterPlugin.Logger.LogInfo(
                $"Opened outfit page {CurrentPage} via arrow click"
            );
        }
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
