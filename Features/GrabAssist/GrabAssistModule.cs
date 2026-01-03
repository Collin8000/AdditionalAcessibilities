using HarmonyLib;
using UnityEngine;
using WKLib.Core;
using WKLib.UI;
using WKLib.UI.Components;
using WKLib.UI.Settings;
using WKLib.Utilities;

namespace AdditionalAccessibilities.Features.GrabAssist
{
	public class GrabAssistModule : IFeatureModule
	{
		// TODO: Deshitty this code if possible to do so. 
		public string Name => "Grab Assist";
		
		private const string GRAB_ASSIST_ENABLED = "accessibility.grabAssist.enabled";
		private const string GRAB_ASSIST_ANGLE = "accessibility.grabAssist.angle";

		private static Harmony? harmony;
		
		private static Transform? potentialTarget;
		private static RaycastHit potentialHitInfo;
		private static Vector3 potentialHitPoint;

		public void Initialize(ModContext modContext, WKLib.Assets.AssetService assetService)
		{
			CreateUI();
			ApplyHarmonyPatches();
		}
		
		private void CreateUI()
		{
			UIBuilder.CreateToggle(
				UIColumn.AccessibilityOther,
				GRAB_ASSIST_ENABLED,
				"Enable Grab Assist",
				false
			).SetListener(OnEnabledChanged);
			
			UIBuilder.CreateSlider(
				UIColumn.AccessibilityOther,
				GRAB_ASSIST_ANGLE,
				"Grab Assist Angle",
				15f, 10f, 25f
			);
		}

		private void OnEnabledChanged(WKToggle toggle)
		{
			// If enabled at any point during gameplay, disable leaderboard submissions
			if (WKSettings.GetSetting(GRAB_ASSIST_ENABLED, false) && CL_GameManager.gMan != null)
			{
				CL_GameManager.gMan.allowScores = false;
				WKLog.Info("GrabAssist: Leaderboards Disabled");
			}
		}
		
		private void ApplyHarmonyPatches()
		{
			try
			{
				harmony = new Harmony("additionalAccessibilities.grabAssist");

				var originalLateUpdate = AccessTools.Method(typeof(ENT_Player), "LateUpdate");
				var originalInteractCheck = AccessTools.Method(typeof(ENT_Player), "InteractCheck");
				
				if (originalLateUpdate != null && originalInteractCheck != null)
				{
					harmony.Patch(originalLateUpdate, postfix: new HarmonyMethod(typeof(GrabAssistModule), nameof(Player_LateUpdate_Postfix)));
					harmony.Patch(originalInteractCheck, prefix: new HarmonyMethod(typeof(GrabAssistModule), nameof(Player_InteractCheck_Prefix)));
				}
			}
			catch (System.Exception ex)
			{
				WKLog.Error($"GrabAssistModule: Failed to apply Harmony patches - {ex.Message}");
			}
		}

		/// <summary>
		/// Check for handholds within the FOV bubble every frame
		/// </summary>
		private static void Player_LateUpdate_Postfix(ENT_Player __instance)
		{
			// Reset state
			potentialTarget = null;

			// Always hide aim circle first, show if a target is found.
			if (__instance.aimCircle != null)
			{
				__instance.aimCircle.gameObject.SetActive(false);
			}
			
			if (!WKSettings.GetSetting(GRAB_ASSIST_ENABLED, false))
			{
				return;
			}
			
			// Check basic requirements
			if (__instance.IsLocked() || __instance.cam == null)
			{
				return;
			}

			var camTransform = __instance.cam.transform;
			float maxAngle = WKSettings.GetSetting(GRAB_ASSIST_ANGLE, 15f);
			float interactDist = __instance.interactDistance;
			
			Ray mouseRay = __instance.cam.ScreenPointToRay(Input.mousePosition);
			Vector3 mouseDirection = mouseRay.direction.normalized;

			try
			{
				Physics.queriesHitBackfaces = true;

				float castRadius = Mathf.Max(0.05f, Mathf.Tan(maxAngle * Mathf.Deg2Rad) * (interactDist * 0.5f));
				RaycastHit[] hits = Physics.SphereCastAll(mouseRay.origin, castRadius, mouseDirection, interactDist, __instance.interactMask, QueryTriggerInteraction.UseGlobal);
				
				float bestAngle = maxAngle; Transform? bestTarget = null; Vector3 bestHitPoint = Vector3.zero; RaycastHit bestHitInfo = default;
				
				foreach (var hit in hits)
				{
					Collider c = hit.collider;
					if (!c.CompareTag("Handhold"))
					{
						var around = Physics.OverlapSphere(hit.point, 0.1f, __instance.interactMask, QueryTriggerInteraction.UseGlobal);
						for (int j = 0; j < around.Length; j++) if (around[j].CompareTag("Handhold")) { c = around[j]; break; }
						if (!c.CompareTag("Handhold")) continue;
					}
					if (!c.GetComponent<CL_Handhold>()) continue;
					float angle = Vector3.Angle(mouseDirection, (hit.point - camTransform.position).normalized);
					if (angle > maxAngle) continue;
					if (Physics.Linecast(camTransform.position, hit.point, __instance.jumpMask)) continue;
					if (angle < bestAngle) { bestAngle = angle; bestTarget = c.transform; bestHitPoint = hit.point; bestHitInfo = hit; }
				}
				
				if (bestTarget != null)
				{
					potentialTarget = bestTarget; potentialHitPoint = bestHitPoint; potentialHitInfo = bestHitInfo;
					if (__instance.aimCircle != null)
					{
						__instance.aimCircle.gameObject.SetActive(true);
						Vector3 n = bestHitInfo.normal != Vector3.zero ? bestHitInfo.normal : (camTransform.position - bestHitPoint).normalized;
						__instance.aimCircle.transform.position = bestHitPoint + n * 0.05f;
						__instance.aimCircle.transform.rotation = Quaternion.LookRotation(-n);
					}
				}
			}
			finally { Physics.queriesHitBackfaces = false; }
		}

	
		private static bool Player_InteractCheck_Prefix(ENT_Player __instance, int hand)
		{
			if (!WKSettings.GetSetting(GRAB_ASSIST_ENABLED, false))
				return true;
			
			if (potentialTarget == null) 
				return true;
			
			var currentHand = __instance.hands[hand];
			
			// If player pressed grab and hand is free, assist with the grab
			if (InputManager.GetButton(currentHand.fireButton).Down && currentHand.interactState == ENT_Player.InteractType.none)
			{
				currentHand.interactState = ENT_Player.InteractType.hanging;
				currentHand.currentInteract = potentialTarget.GetComponent<Clickable>();
				if (currentHand.currentInteract == null) return true;
				currentHand.currentInteract.Interact(__instance, currentHand);
				currentHand.GrabHold(potentialHitInfo.collider.transform, potentialHitPoint);
				if (potentialTarget.TryGetComponent<CL_Handhold>(out var hh)) currentHand.dragMult = hh.dragMult;
				__instance.clipHandler.PlaySound("climbing:handhold", __instance.transform.position);
				return false;
			}

			// Let the game handle normal grabbing logic
			return true;
		}
		
		public void Unload()
		{
			try
			{
				harmony?.UnpatchSelf();
			}
			catch (System.Exception ex)
			{
				WKLog.Error($"GrabAssistModule: Error during unload - {ex.Message}");
			}
		}
	}
}