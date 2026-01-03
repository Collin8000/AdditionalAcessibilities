using System.Collections.Generic;
using UnityEngine;
using WKLib.Assets;
using WKLib.Core;
using WKLib.UI;
using WKLib.UI.Components;
using WKLib.Utilities;
using AdditionalAccessibilities.Core.Managers;
using WKLib.UI.Settings;

namespace AdditionalAccessibilities.Features.Colorblind
{
    /// <summary>
    /// Colorblind accessibility module that provides filters for various types of color vision deficiency
    /// </summary>
    public class ColorblindModule : IFeatureModule
    {
        // TODO: Make a Dueternopia Filter
        public string Name => "Colorblind Filters";
        
        private const string MODE_SETTING = "accessibility.colorblind.mode";
        private const string INTENSITY_SETTING = "accessibility.colorblind.intensity";
        
        private readonly Material?[] materials = new Material?[7]; // Normal +  6 other filter types
        private bool assetsLoaded;
        
        private static readonly string[] ModeNames = {
            "Normal", "Deuteranopia", "Protanopia", "Tritanopia", 
            "Deuteranomaly", "Protanomaly", "Tritanomaly"
        };

        public void Initialize(ModContext modContext, AssetService assetService)
        {
            WKLog.Info("ColorblindModule: Initializing...");
            
            // Create UI first 
            CreateUI();
            
            // Load assets asynchronously
            LoadAssetsAsync(assetService);
            
            WKLog.Info("ColorblindModule: Initialized successfully");
        }
        
        private async void LoadAssetsAsync(AssetService assetService)
        {
            try
            {
                WKLog.Info("ColorblindModule: Starting async asset loading...");
                
                var bundle = await assetService.LoadBundleRelativeAsync("accessibility");
                if (bundle == null)
                {
                    WKLog.Warn("ColorblindModule: Could not load accessibility asset bundle");
                    return;
                }
                
                var allMaterials = bundle.LoadAllAssets<Material>();
                if (allMaterials == null || allMaterials.Length == 0)
                {
                    WKLog.Warn("ColorblindModule: No materials found in asset bundle");
                    return;
                }
                
                foreach (Material mat in allMaterials)
                {
                    if (mat == null) continue;
                    
                    var index = mat.name.ToLower() switch
                    {
                        "deuteranomalymaterial" => 4,
                        "protanomalymaterial" => 5,
                        "protanopiamaterial" => 1, // Used for both Deuteranopia (1) and Protanopia (2).
                        "tritanomalymaterial" => 6,
                        "tritanopiamaterial" => 3,
                        _ => -1
                    };
                    
                    if (index > 0)
                    {
                        materials[index] = mat;
                        // Also assign ProtanopiaMaterial to mode 2 (Protanopia)
                        if (index == 1)
                        {
                            materials[2] = mat;
                        }
                        if (SystemInfo.graphicsUVStartsAtTop) 
                            mat.SetFloat("_FlipY", 1.0f);
                        WKLog.Info($"ColorblindModule: Loaded material {mat.name}");
                    }
                }
                
                assetsLoaded = true;
                WKLog.Info("ColorblindModule: Asset loading completed successfully");
                
                // Appl the current filter if one is set
                ApplyFilter();
            }
            catch (System.Exception ex)
            {
                WKLog.Error($"ColorblindModule: Asset loading failed - {ex.Message}");
                WKLog.Warn("ColorblindModule: Continuing without assets - UI will still work but filters won't apply");
            }
        }
        
        private void CreateUI()
        {
            // Create dropdown for colorblind mode selection
            UIBuilder.CreateDropdown(UIColumn.AccessibilityVisuals, MODE_SETTING, "Colorblind Mode", new List<string>(ModeNames), 0)
                .SetListener(OnModeChanged);
            
            // Create slider for filter intensity
            UIBuilder.CreateSlider(UIColumn.AccessibilityVisuals, INTENSITY_SETTING, "Filter Intensity", 1.0f, 0f, 2f)
                .SetListener(OnIntensityChanged);
        }
        
        private void OnModeChanged(WKDropdown dropdown)
        {
            int mode = dropdown.GetValue();
            WKLog.Info($"ColorblindModule: Mode changed to {mode} ({ModeNames[mode]})");
            ApplyFilter();
        }
        
        private void OnIntensityChanged(WKSlider slider)
        {
            float intensity = slider.GetValue();
            WKLog.Info($"ColorblindModule: Intensity changed to {intensity:F2}");
            ApplyFilter();
        }
        
        private void ApplyFilter()
        {
            // Ensure FilterManager exists before using ittttt..
            EnsureFilterManager();
            if (FilterManager.Instance == null) { WKLog.Error("ColorblindModule: Failed to create FilterManager"); return; }
            
            // Get current settings from WKLib
            int mode = WKSettings.GetSetting(MODE_SETTING, 0);
            float intensity = WKSettings.GetSetting(INTENSITY_SETTING, 1.0f);
            
            // Get the appropriate material
            Material? material = (mode > 0 && assetsLoaded && mode < materials.Length) ? materials[mode] : null;
            if (mode > 0 && material == null) WKLog.Warn($"ColorblindModule: Material for mode {mode} not loaded");
            
            // Apply filter
            FilterManager.Instance.SetColorblindFilter(material, intensity);
            
            if (mode == 0)
            {
                WKLog.Info("ColorblindModule: Applied normal vision (no filter)");
            }
            else if (material != null)
            {
                WKLog.Info($"ColorblindModule: Applied {ModeNames[mode]} filter with intensity {intensity:F2}");
            }
            else if (mode > 0)
            {
                WKLog.Warn($"ColorblindModule: Cannot apply {ModeNames[mode]} filter - material not available");
            }
        }
        
        private void EnsureFilterManager()
        {
            if (FilterManager.Instance == null)
            {
                WKLog.Info("ColorblindModule: FilterManager not found, creating new instance...");
                var filterObject = new GameObject("FilterManager");
                Object.DontDestroyOnLoad(filterObject);
                filterObject.AddComponent<FilterManager>();
                WKLog.Info("ColorblindModule: Created new FilterManager instance");
            }
        }
        
        public void Unload()
        {
            // Clear any active filters
            if (FilterManager.Instance != null) { FilterManager.Instance.SetColorblindFilter(null, 0f); WKLog.Info("ColorblindModule: Cleared active filters"); }
            WKLog.Info("ColorblindModule: Unloaded");
        }
    }
} 