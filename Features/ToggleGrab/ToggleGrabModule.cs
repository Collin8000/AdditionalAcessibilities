using HarmonyLib;
using WKLib.Core;
using WKLib.UI;
using WKLib.UI.Components;
using WKLib.UI.Settings;
using WKLib.Utilities;

namespace AdditionalAccessibilities.Features.ToggleGrab
{
    public class ToggleGrabModule : IFeatureModule
    {
        public string Name => "Toggle Grab";
        
        private const string TOGGLE_GRAB_SETTING = "accessibility.toggleGrab";
        private static Harmony? harmony;
        private static readonly bool[] isToggled = new bool[2];

        public void Initialize(ModContext modContext, WKLib.Assets.AssetService assetService)
        {
            WKLog.Info("ToggleGrabModule: Initializing...");
            CreateUI();
            ApplyHarmonyPatches();
            WKLog.Info("ToggleGrabModule: Initialized successfully");
        }
        
        private void CreateUI()
        {
            UIBuilder.CreateToggle(UIColumn.ControlsToggles, TOGGLE_GRAB_SETTING, "Toggle Grab", false)
                .SetListener(OnToggleGrabChanged);
        }
        
        private void OnToggleGrabChanged(WKToggle toggle)
        {
            if (!WKSettings.GetSetting(TOGGLE_GRAB_SETTING, false))
            {
                isToggled[0] = false;
                isToggled[1] = false;
            }
            WKLog.Info($"ToggleGrabModule: Toggle grab changed. State: {WKSettings.GetSetting(TOGGLE_GRAB_SETTING, false)}");
        }
        
        private void ApplyHarmonyPatches()
        {
            harmony = new Harmony("additionalAccessibilities.toggleGrab");
            var targets = new (System.Type type, string name, HarmonyMethod? prefix, HarmonyMethod? postfix)[]
            {
                (typeof(ENT_Player), "InteractCheck", null, new HarmonyMethod(typeof(ToggleGrabModule), nameof(InteractCheck_Postfix))),
                (typeof(ENT_Player), "StopInteraction", new HarmonyMethod(typeof(ToggleGrabModule), nameof(StopInteraction_Prefix)), null),
            };
            foreach (var (type, name, prefix, postfix) in targets)
            {
                var m = AccessTools.Method(type, name);
                if (m != null) harmony.Patch(m, prefix: prefix, postfix: postfix);
            }
        }
        
        /// <summary>
        /// This Postfix runs AFTER InteractCheck. Its only job is to release a toggled grab.
        /// </summary>
        public static void InteractCheck_Postfix(ENT_Player __instance, int hand)
        {
            if (!WKSettings.GetSetting(TOGGLE_GRAB_SETTING, false) || !isToggled[hand])
            {
                return;
            }

            var hand2 = __instance.hands[hand];
            string fireButton = hand2.fireButton;

            if (InputManager.GetButton(fireButton).Down)
            {
                WKLog.Info($"[ToggleGrab] Releasing toggled hand {hand} due to re-press.");
                isToggled[hand] = false; // We must untoggle grab BEFORE calling StopInteraction.
                __instance.StopInteraction(hand);
            }
        }
        
        public static bool StopInteraction_Prefix(ENT_Player __instance, int hand, string type)
        {
            // If the feature is off, let the game run normally.
            if (!WKSettings.GetSetting(TOGGLE_GRAB_SETTING, false))
            {
                return true; 
            }
            
            // If this hand is already toggled, a call to StopInteraction means it should be released.
            // Set the flag to false and let the original method run to clean up.
            if (isToggled[hand]) {
                isToggled[hand] = false;
                return true;
            }

            var hand2 = __instance.hands[hand];
            
            // The game calls StopInteraction with type "" when you let go of the button.
            // Check if we have a valid handhold target and the player is currently hanging
            if (type == "" && hand2.interactState == ENT_Player.InteractType.hanging && hand2.currentInteract != null)
            {
                // Check if the target is a handhold
                var handhold = hand2.currentInteract.GetGameObject().GetComponent<CL_Handhold>();
                if (handhold != null)
                {
                    WKLog.Info($"[ToggleGrab] Caught release for hand {hand} on handhold. Enabling toggle.");
                    isToggled[hand] = true; // Mark this hand as toggled ON.
                    return false; // false = SKIP the original StopInteraction method, keeping the grab active.
                }
            }

            // If it wasn't a handhold or we're not hanging, let the game run its normal release logic.
            return true;
        }

        public void Unload()
        {
            try
            {
                harmony?.UnpatchSelf();
                isToggled[0] = false;
                isToggled[1] = false;
                WKLog.Info("ToggleGrabModule: Unloaded successfully");
            }
            catch (System.Exception ex)
            {
                WKLog.Error($"ToggleGrabModule: Error during unload - {ex.Message}");
            }
        }
    }
}