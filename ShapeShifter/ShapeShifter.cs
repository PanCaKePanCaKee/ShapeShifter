using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace ShapeShifter;

[BepInAutoPlugin]
[BepInProcess("Among Us.exe")]
public partial class ShapeShifterPlugin : BasePlugin
{
    public Harmony Harmony { get; } = new Harmony("pancake.shapeshifter");

    public static string BasePath =>
        OperatingSystem.IsAndroid()
            ? Environment.GetEnvironmentVariable("STAR_DATA_PATH")!
            : Paths.GameRootPath;

    public static ConfigEntry<string> OutfitFolderPath { get; private set; }
    public static ConfigEntry<bool> Debug { get; private set; }
    public static ConfigEntry<bool> HideWelcomeMessage { get; private set; }
    public static ManualLogSource Logger { get; set; }

    public override void Load()
    {
        Logger = Log;

        Debug = Config.Bind(
            "General",
            "Debug",
            false,
            "Enable debug logging."
        );

        OutfitFolderPath = Config.Bind(
            "General",
            "OutfitFolder",
            Path.Combine(BasePath, "Outfits"),
            "The folder where outfits are saved and loaded from."
        );

        HideWelcomeMessage = Config.Bind(
            "General",
            "HideWelcomeMessage",
            false,
            "Whether to hide the welcome message."
        );

        if (!Directory.Exists(OutfitFolderPath.Value))
            Directory.CreateDirectory(OutfitFolderPath.Value);

        if (Debug.Value)
        {
            Logger.LogInfo(
                $"Base path: {BasePath}"
            );

            Logger.LogInfo(
                $"Outfit folder: {OutfitFolderPath.Value}"
            );
        }

        Harmony.PatchAll();
    }
}using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace ShapeShifter;

[BepInAutoPlugin]
[BepInProcess("Among Us.exe")]
public partial class ShapeShifterPlugin : BasePlugin
{
    public Harmony Harmony { get; } = new Harmony("pancake.shapeshifter");

    public static string BasePath =>
        OperatingSystem.IsAndroid()
            ? Environment.GetEnvironmentVariable("STAR_DATA_PATH")!
            : Paths.GameRootPath;

    public static ConfigEntry<string> OutfitFolderPath { get; private set; }
    public static ConfigEntry<bool> Debug { get; private set; }
    public static ConfigEntry<bool> HideWelcomeMessage { get; private set; }
    public static ManualLogSource Logger { get; set; }

    public override void Load()
    {
        Logger = Log;

        Debug = Config.Bind(
            "General",
            "Debug",
            false,
            "Enable debug logging."
        );

        OutfitFolderPath = Config.Bind(
            "General",
            "OutfitFolder",
            Path.Combine(BasePath, "Outfits"),
            "The folder where outfits are saved and loaded from."
        );

        HideWelcomeMessage = Config.Bind(
            "General",
            "HideWelcomeMessage",
            false,
            "Whether to hide the welcome message."
        );

        if (!Directory.Exists(OutfitFolderPath.Value))
            Directory.CreateDirectory(OutfitFolderPath.Value);

        if (Debug.Value)
        {
            Logger.LogInfo(
                $"Base path: {BasePath}"
            );

            Logger.LogInfo(
                $"Outfit folder: {OutfitFolderPath.Value}"
            );
        }

        Harmony.PatchAll();
    }
}
