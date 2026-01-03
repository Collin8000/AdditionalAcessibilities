using WKLib.Assets;
using WKLib.Core;

namespace AdditionalAccessibilities.Features
{
    /// <summary>
    /// Interface that all feature modules must implement
    /// </summary>
    public interface IFeatureModule
    {
        /// <summary>
        /// Name of this feature module
        /// </summary>
        string Name { get; }
        
        /// <summary>
        /// Initialize the module with WKLib tools
        /// </summary>
        /// <param name="modContext">Mod context from WKLib</param>
        /// <param name="assetService">Asset service for loading resources</param>
        void Initialize(ModContext modContext, AssetService assetService);
        
        /// <summary>
        /// Clean up when unloading
        /// </summary>
        void Unload();
    }
} 