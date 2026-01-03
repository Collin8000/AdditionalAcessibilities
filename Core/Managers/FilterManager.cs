using System.Collections;
using UnityEngine;
using WKLib.Utilities;

namespace AdditionalAccessibilities.Core.Managers
{
    public class FilterManager : MonoBehaviour
    {
        private static FilterManager? instance;
        private Material? activeMaterial;
        private float filterIntensity = 1.0f;
        
        //  Yeah, We still need a temporary texture to hold the screen's content
        private RenderTexture? screenBuffer;
        
        private Coroutine? renderCoroutine;

        public static FilterManager? Instance => instance;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
                WKLog.Info("FilterManager: Initialized successfully");
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            if (renderCoroutine == null)
            {
                renderCoroutine = StartCoroutine(RenderFilterCoroutine());
            }
        }

        private void OnDisable()
        {
            if (renderCoroutine != null)
            {
                StopCoroutine(renderCoroutine);
                renderCoroutine = null;
            }
        }
        
        private IEnumerator RenderFilterCoroutine()
        {
            while (true)
            {
                // Wait until all the rendering for the frame is complete
                yield return new WaitForEndOfFrame();
                
                if (activeMaterial != null)
                {
                    ApplyFullScreenFilter();
                }
            }
        }

        private void ApplyFullScreenFilter()
        {
            try
            {
                // Ensure temporary buffer is the correct size
                if (screenBuffer == null || screenBuffer.width != Screen.width || screenBuffer.height != Screen.height)
                {
                    if (screenBuffer != null) screenBuffer.Release();
                    screenBuffer = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                    screenBuffer.Create();
                }

                // Step 1: Copy the entire screen (including UI) into buffer.
                Graphics.Blit(null, screenBuffer!);

                // Step 2: Set any custom properties on our material.
                activeMaterial!.SetFloat("_Intensity", filterIntensity);

                // Step 3: Use Blit againn to draw the buffer back to the screen, applying our material.
                // source: screenBuffer
                // destination: null (the actual screen backbuffer)
                // material: activeMaterial (the filter to apply)
                Graphics.Blit(screenBuffer!, null, activeMaterial!);
            }
            catch (System.Exception ex)
            {
                WKLog.Error($"FilterManager: Error applying filter - {ex.Message}");
                activeMaterial = null; // Disable to stop spam of error.
            }
        }

        /// <summary>
        /// Set the colorblind filter material and intensity
        /// </summary>
        /// <param name="material">Filter material to apply, or null to disable</param>
        /// <param name="intensity">Filter intensity (0.0 to 2.0)</param>
        public void SetColorblindFilter(Material? material, float intensity)
        {
            try
            {
                activeMaterial = material;
                filterIntensity = Mathf.Clamp(intensity, 0f, 2f);

                if (material == null)
                {
                    WKLog.Info("FilterManager: Colorblind filter disabled");
                }
                else
                {
                    WKLog.Info($"FilterManager: Colorblind filter applied - Material: {material.name}, Intensity: {intensity:F2}");
                }
            }
            catch (System.Exception ex)
            {
                WKLog.Error($"FilterManager: Error setting colorblind filter - {ex.Message}");
            }
        }

        public Material? GetActiveMaterial() => activeMaterial;
        public float GetFilterIntensity() => filterIntensity;

        private void OnDestroy()
        {
            WKLog.Info("FilterManager: Cleanup starting");
            
            try
            {
                if (renderCoroutine != null)
                {
                    StopCoroutine(renderCoroutine);
                    renderCoroutine = null;
                }
                
                if (screenBuffer != null)
                {
                    screenBuffer.Release();
                    screenBuffer = null;
                }
                
                activeMaterial = null;
                
                if (instance == this)
                {
                    instance = null;
                }
            }
            catch (System.Exception ex)
            {
                WKLog.Error($"FilterManager: Error during cleanup - {ex.Message}");
            }
            
            WKLog.Info("FilterManager: Cleanup complete");
        }
    }
} 