using BepInEx;
using BepInEx.Logging;
using System.Collections.Generic;
using WKLib.Core;
using WKLib.Utilities;
using WKLib.Assets;
using AdditionalAccessibilities.Features;
using AdditionalAccessibilities.Features.GrabAssist;
using AdditionalAccessibilities.Features.ToggleGrab;
using AdditionalAccessibilities.Features.RenderScale;
using AdditionalAccessibilities.Features.Colorblind;

namespace AdditionalAccessibilities
{
 
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    [BepInDependency("WKLib")] // Ensure WKLib loads first
    public class Plugin : BaseUnityPlugin
    {
        private readonly List<IFeatureModule> features = new List<IFeatureModule>();
        private ModContext? modContext;
        private AssetService? assetService;

        private void Awake()
        {
            WKLog.Info($"Plugin {PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION} is loading!");
            modContext = ModRegistry.Register(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_VERSION);
            assetService = new AssetService(modContext);
            features.Add(new ToggleGrabModule());
            features.Add(new GrabAssistModule());
            features.Add(new RenderScaleModule());
            features.Add(new ColorblindModule());
            
            foreach (var feature in features)
            {
                try
                {
                    feature.Initialize(modContext, assetService);
                    WKLog.Info($"Feature '{feature.Name}' loaded successfully.");
                }
                catch (System.Exception ex)
                {
                    WKLog.Error($"Failed to load feature '{feature.Name}': {ex.Message}");
                }
            }

            WKLog.Info($"Plugin {PluginInfo.PLUGIN_NAME} loaded successfully with {features.Count} feature(s)!");
        }

        private void OnDestroy()
        {
            foreach (var feature in features)
            {
                try
                {
                    feature.Unload();
                }
                catch (System.Exception ex)
                {
                    WKLog.Error($"Error unloading feature '{feature.Name}': {ex.Message}");
                }
            }
        }
    }

    public static class PluginInfo
    {
        public const string PLUGIN_GUID = "Collin800.additionalAccessibilities";
        public const string PLUGIN_NAME = "Additional Accessibilities";
        public const string PLUGIN_VERSION = "1.0.0";
    }
} 