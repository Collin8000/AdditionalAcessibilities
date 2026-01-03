using WKLib.Core;
using WKLib.UI;
using WKLib.UI.Components;
using WKLib.UI.Settings;
using WKLib.Utilities;
using AdditionalAccessibilities.Core.Managers;

namespace AdditionalAccessibilities.Features.RenderScale
{
	public class RenderScaleModule : IFeatureModule
	{
		public string Name => "Render Scale";

		private const string RENDER_SCALE_SETTING = "video.renderScale";

		public void Initialize(ModContext modContext, WKLib.Assets.AssetService assetService)
		{
			// UI: Slider in Video -> Graphics
			UIBuilder.CreateSlider(
				UIColumn.VideoGraphics,
				RENDER_SCALE_SETTING,
				"Render Scale",
				1.0f, 0.0f, 1.0f
			).SetListener(OnScaleChanged);

			// Ensure manager exists and apply current value
			RenderScaleManager.EnsureExists();
			RenderScaleManager.Instance?.ApplyScaleFromSettings(RENDER_SCALE_SETTING);
		}

		private void OnScaleChanged(WKSlider slider)
		{
			RenderScaleManager.Instance?.ApplyScaleFromSettings(RENDER_SCALE_SETTING);
			WKLog.Info($"RenderScale: Changed to {slider.GetValue():F2}");
		}

		public void Unload()
		{
			RenderScaleManager.Instance?.DisableAndRelease();
		}
	}
}


