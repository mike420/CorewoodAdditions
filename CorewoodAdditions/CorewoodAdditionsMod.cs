using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CorewoodAdditions
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency("com.jotunn.jotunn", BepInDependency.DependencyFlags.HardDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Major)]
    internal class CorewoodAdditionsMod : BaseUnityPlugin
    {
        internal const string PluginName = "CorewoodAdditions";
        internal const string PluginVersion = "1.1.7";
        internal const string PluginAuthor = "MagicMike";
        internal const string PluginGUID = "MagicMike.CorewoodAdditions";
        internal const string PluginLink = "https://discord.gg/mnr36G6J4x";

        public static CorewoodAdditionsMod plugininstance;
        private readonly Harmony harmony = new Harmony(PluginGUID);

        public static AssetBundle cwadditions;
        public static string additionsBundle = "corewood_additions";

        internal static ConfigFile ConfigFile;
        internal static ConfigFileWatcher ConfigFileWatcher;

        public void Awake()
        {
            plugininstance = this;
            ConfigFile = base.Config;
            ConfigFileWatcher = new ConfigFileWatcher(base.Config, 1000L);
            base.Config.SaveOnConfigSet = false;
            MainConfig.InitConfigs(base.Config);
            MagicMike.ModSettings.ModSettings.Init(this);
            UpdatePlugin();

            if (MainConfig.modEnabled.Value)
            {
                Translations.Load(this);

                LoadAssetBundles();
                //AddFXAssets();

                PrefabManager.OnVanillaPrefabsAvailable += LoadCoreWoodAdditions;
                harmony.PatchAll(Assembly.GetExecutingAssembly());

                ConfigFileWatcher.OnConfigFileReloaded += delegate
                {
                    UpdatePlugin(saveConfig: false);
                };
                SynchronizationManager.OnConfigurationWindowClosed += delegate
                {
                    UpdatePlugin();
                };
                SynchronizationManager.OnConfigurationSynchronized += delegate
                {
                    UpdatePlugin();
                };

                Game.isModded = true;
            }
        }

        public void Update()
        {
            Translations.Tick();
            PortalNameLabel.CheckToggleKey();
        }

        public void OnDestroy()
        {
            Translations.Unload();
        }

        public static void LoadAssetBundles()
        {
            // From memory, not Jotunn's LoadAssetBundleFromResources: that loads from a stream it closes straight
            // away, and Unity reads a compressed bundle's assets from it later ("ManagedStream object must be
            // readable", "file is corrupted").
            byte[] bytes = ReadResource(additionsBundle);
            cwadditions = bytes != null ? AssetBundle.LoadFromMemory(bytes) : null;
            if (cwadditions == null)
            {
                Jotunn.Logger.LogError("Failed to load asset bundle with name: " + additionsBundle);
            }
        }

        // The bytes of the embedded resource whose name ends with nameEnd, or null if there is none
        private static byte[] ReadResource(string nameEnd)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            foreach (string name in assembly.GetManifestResourceNames())
            {
                if (!name.EndsWith(nameEnd, StringComparison.Ordinal))
                {
                    continue;
                }
                using (Stream stream = assembly.GetManifestResourceStream(name))
                {
                    if (stream == null)
                    {
                        return null;
                    }
                    using (MemoryStream memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        return memory.ToArray();
                    }
                }
            }
            return null;
        }

        private void LoadCoreWoodAdditions()
        {
            try
            {
                AddPrefabs.LoadPieces();
            }
            catch (Exception ex)
            {
                Jotunn.Logger.LogError("Exception caught while loading CoreWood Additions: " + ex.Message);
            }
            finally
            {
                PrefabManager.OnVanillaPrefabsAvailable -= LoadCoreWoodAdditions;
            }
        }


        private void UpdatePlugin(bool saveConfig = true)
        {
            if (saveConfig)
            {
                base.Config.Save();
            }
        }

        internal static void TryAddPiece(Action addPiece)
        {
            try
            {
                addPiece();
            }
            catch (Exception ex)
            {
                Jotunn.Logger.LogError("Exception caught while adding " + addPiece.Method.Name + ": " + ex);
            }
        }
    }
}
