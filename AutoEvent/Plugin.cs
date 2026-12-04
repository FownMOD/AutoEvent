using AutoEvent.API;
using HarmonyLib;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Paths;
using LabApi.Loader.Features.Plugins;
using System;
using System.IO;

namespace AutoEvent
{
    public class AutoEvent : Plugin<Config>
    {
        public override string Name => "AutoEvent";
        public override string Author => "Created by a large community of programmers, map builders and just ordinary people, under the leadership of RisottoMan. MapEditorReborn for 14.1 port by Sakred_";
        public override Version Version => Version.Parse("9.12");
        public static string BaseConfigPath { get; set; }

        public override string Description => "AutoEvent";

        public override Version RequiredApiVersion => new Version(LabApi.Features.LabApiProperties.CompiledVersion);

        public static AutoEvent Singleton;
        public static Harmony HarmonyPatch;
        private EventHandler _eventHandler;
        public static EventManager EventManager;
        public override void Enable()
        {
            if (!Config.IsEnabled) return;

            BaseConfigPath = Path.Combine(PathManager.Configs.ToString(), "AutoEvent");

            try
            {
                Singleton = this;

                if (Config.IgnoredRoles.Contains(Config.LobbyRole))
                {
                    DebugLogger.LogDebug("The Lobby Role is also in ignored roles. This will break the game if not changed. The plugin will remove the lobby role from ignored roles.", LogLevel.Error, true);
                    Config.IgnoredRoles.Remove(Config.LobbyRole);
                }
                var debugLogger = new DebugLogger(Config.AutoLogDebug);
                DebugLogger.Debug = Config.Debug;
                if (DebugLogger.Debug)
                {
                    DebugLogger.LogDebug($"Debug Mode Enabled", LogLevel.Info, true);
                }
                FriendlyFireSystem.IsFriendlyFireEnabledByDefault = Server.FriendlyFire;
                try
                {
                    HarmonyPatch = new Harmony("autoevent");
                    HarmonyPatch.PatchAll();
                }
                catch (Exception e)
                {
                    DebugLogger.LogDebug("Could not patch harmony methods.", LogLevel.Warn, true);
                    DebugLogger.LogDebug($"{e}");
                }

                try
                {
                    DebugLogger.LogDebug($"Base Conf Path: {BaseConfigPath}");
                    DebugLogger.LogDebug($"Configs paths: \n" +
                                         $"{Config.SchematicsDirectoryPath}\n" +
                                         $"{Config.MusicDirectoryPath}\n");
                    CreateDirectoryIfNotExists(BaseConfigPath);
                    CreateDirectoryIfNotExists(Config.SchematicsDirectoryPath);
                    CreateDirectoryIfNotExists(Config.MusicDirectoryPath);

                    // temporarily
                    DeleteDirectoryAndFiles(Path.Combine(BaseConfigPath, "Configs"));
                    DeleteDirectoryAndFiles(Path.Combine(BaseConfigPath, "Events"));
                    DeleteDirectoryAndFiles(Path.Combine(Path.Combine(BaseConfigPath, "Schematics"), "All Source maps"));
                }
                catch (Exception e)
                {
                    DebugLogger.LogDebug($"An error has occured while trying to initialize directories.", LogLevel.Warn, true);
                    DebugLogger.LogDebug($"{e}");
                }
                EventManager = new EventManager();
                EventManager.RegisterInternalEvents();
                ConfigManager.LoadConfigsAndTranslations();

                DebugLogger.LogDebug($"The mini-games are loaded.", LogLevel.Info, true);
            }
            catch (Exception e)
            {
                DebugLogger.LogDebug("Caught an exception while starting plugin.", LogLevel.Warn, true);
                DebugLogger.LogDebug($"{e}");
            }
        }

        private static void CreateDirectoryIfNotExists(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
            }
            catch (Exception e)
            {
                DebugLogger.LogDebug("An error has occured while trying to create a new directory.", LogLevel.Warn, true);
                DebugLogger.LogDebug($"Path: {path}\n{e}");
            }
        }

        private static void DeleteDirectoryAndFiles(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch (Exception e)
            {
                DebugLogger.LogDebug("An error has occured while trying to delete a directory.", LogLevel.Warn, true);
                DebugLogger.LogDebug($"Path: {path}\n{e}");
            }
        }

        public override void Disable()
        {
            _eventHandler = null;

            HarmonyPatch.UnpatchAll();
            Singleton = null;
        }
    }
}
