using UnityEngine;
using WKLib.Utilities;

namespace AdditionalAccessibilities.Core.Managers
{
	[RequireComponent(typeof(Camera))]
	[DefaultExecutionOrder(10000)]
	public class RenderScaleHook : MonoBehaviour
	{
	public Camera? TargetCamera { get; private set; }
	private RenderTexture? _scaledTexture;
	private float _renderScale = 1f;

		public void Initialize(Camera camera)
		{
			TargetCamera = camera;
			UpdateEnablement();
		}

		public void SetScale(float scale)
		{
			scale = Mathf.Clamp(scale, 0.25f, 2.0f);
			if (Mathf.Approximately(_renderScale, scale)) return;
			_renderScale = scale;
			UpdateEnablement();
		}

		private void Awake()
		{
			if (TargetCamera == null)
			{
				TargetCamera = GetComponent<Camera>();
			}
		}

		private void OnDisable()
		{
			if (TargetCamera != null) TargetCamera.targetTexture = null;
			ReleaseRT();
		}

		private void OnDestroy()
		{
			if (TargetCamera != null) TargetCamera.targetTexture = null;
			ReleaseRT();
		}

		private void UpdateEnablement()
		{
			enabled = TargetCamera != null && _renderScale < 0.999f;
			if (!enabled)
			{
				if (TargetCamera != null) TargetCamera.targetTexture = null;
				ReleaseRT();
			}
		}

		private void EnsureRT()
		{
			if (TargetCamera == null) return;

			int width = Mathf.Max(1, Mathf.RoundToInt(Screen.width * _renderScale));
			int height = Mathf.Max(1, Mathf.RoundToInt(Screen.height * _renderScale));

			if (_scaledTexture != null && (_scaledTexture.width != width || _scaledTexture.height != height))
			{
				ReleaseRT();
			}

			if (_scaledTexture == null)
			{
				// Match camera HDR/sRGB settings so post-processing will hopefully behave correctly in BIRP
				bool hdrEnabled = TargetCamera != null && TargetCamera.allowHDR;
				var colorFormat = hdrEnabled ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
				var desc = new RenderTextureDescriptor(width, height, colorFormat)
				{
					depthBufferBits = 24,
					msaaSamples = 1,
					sRGB = (QualitySettings.activeColorSpace == ColorSpace.Linear)
				};
				_scaledTexture = new RenderTexture(desc);
				_scaledTexture.filterMode = FilterMode.Bilinear;
				_scaledTexture.useMipMap = false;
				_scaledTexture.autoGenerateMips = false;
				_scaledTexture.name = "AA_RenderScale_RT";
				_scaledTexture.Create();
				WKLog.Info($"RenderScaleHook: Created RT {width}x{height}");
			}
		}

		private void ReleaseRT()
		{
			if (_scaledTexture != null)
			{
				try
				{
					if (_scaledTexture.IsCreated()) _scaledTexture.Release();
				}
				catch {}
				Destroy(_scaledTexture);
				_scaledTexture = null;
			}
		}

		private void OnPreRender()
		{
			if (TargetCamera == null) return;

			if (_renderScale >= 0.999f)
			{
				TargetCamera.targetTexture = null;
				return;
			}

			EnsureRT();
			if (_scaledTexture != null)
			{
				TargetCamera.targetTexture = _scaledTexture;
			}
		}

		private void OnRenderImage(RenderTexture src, RenderTexture dest)
		{
			// Ensure post-processing runs into RT and then present it on the screen.
			Graphics.Blit(src, dest);
			if (_renderScale < 0.999f)
			{
				if (TargetCamera != null) TargetCamera.targetTexture = null;
				var prev = RenderTexture.active;
				RenderTexture.active = null;
				GL.Viewport(new Rect(0, 0, Screen.width, Screen.height));
				Graphics.Blit(dest, (RenderTexture)null!);
				RenderTexture.active = prev;
			}
		}
	}
}
