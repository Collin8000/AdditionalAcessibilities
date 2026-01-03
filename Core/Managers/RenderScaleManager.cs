using UnityEngine;
using UnityEngine.SceneManagement;
using WKLib.UI.Settings;
using WKLib.Utilities;

namespace AdditionalAccessibilities.Core.Managers
{
	public class RenderScaleManager : MonoBehaviour
	{
	public static RenderScaleManager? Instance { get; private set; }

	private Camera? _attachedCamera;
	private RenderScaleHook? _hook;
	private float _lastScale = 1f;

		public static void EnsureExists()
		{
			if (Instance != null) return;
			var go = new GameObject("RenderScaleManager");
			DontDestroyOnLoad(go);
			Instance = go.AddComponent<RenderScaleManager>();
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
			DontDestroyOnLoad(gameObject);
			SceneManager.activeSceneChanged += OnActiveSceneChanged;
		}

		private void OnDestroy()
		{
			SceneManager.activeSceneChanged -= OnActiveSceneChanged;
		}

		private void OnActiveSceneChanged(Scene a, Scene b)
		{
			// Reattach next frame
			Invoke(nameof(AttachIfNeeded), 0f);
		}

		public void ApplyScaleFromSettings(string settingKey)
		{
			float scale = WKSettings.GetSetting(settingKey, 1.0f);
			ApplyScale(scale);
		}

		public void ApplyScale(float scale)
		{
			AttachIfNeeded();
			if (_hook != null)
			{
				_hook.SetScale(scale);
				_lastScale = scale;
			}
		}

		public void DisableAndRelease()
		{
			if (_hook != null)
			{
				_hook.SetScale(1.0f);
				_hook.enabled = false;
			}
			if (_attachedCamera != null)
			{
				_attachedCamera.targetTexture = null;
			}
		}

		private void Update()
		{
			AttachIfNeeded();
		}

		private void AttachIfNeeded()
		{
			if (_attachedCamera == null)
			{
				_attachedCamera = Camera.main;
				if (_attachedCamera == null)
				{
					var all = Object.FindObjectsOfType<Camera>();
					for (int i = 0; i < all.Length; i++)
					{
						if (all[i] != null && all[i].enabled)
						{
							_attachedCamera = all[i];
							break;
						}
					}
				}
			}

			if (_attachedCamera == null) return;

			if (_hook == null || _hook.gameObject != _attachedCamera.gameObject)
			{
				if (_hook != null && _hook.TargetCamera != null)
				{
					_hook.TargetCamera.targetTexture = null;
				}
				_hook = _attachedCamera.gameObject.GetComponent<RenderScaleHook>();
				if (_hook == null)
				{
					_hook = _attachedCamera.gameObject.AddComponent<RenderScaleHook>();
				}
				_hook.Initialize(_attachedCamera);
				_hook.SetScale(_lastScale);
				WKLog.Info($"RenderScaleManager: Attached to camera '{_attachedCamera.name}'");
			}

		}
	}
}


