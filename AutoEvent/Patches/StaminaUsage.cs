using HarmonyLib;
using InventorySystem;
using LabApi.Features.Wrappers;
using PlayerRoles.FirstPersonControl;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutoEvent.Patches
{
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.StaminaUsageMultiplier), MethodType.Getter)]
    public class StaminaUsage
    {
        public static Dictionary<Player, bool> PlayerIsUsingStamina = new Dictionary<Player, bool>();
        public static void SetPlayerStaminaUsage(Player player, bool isUsingStamina)
        {
            if (PlayerIsUsingStamina.ContainsKey(player))
            {
                PlayerIsUsingStamina[player] = isUsingStamina;
            }
            else
            {
                PlayerIsUsingStamina.Add(player, isUsingStamina);
            }
        }
        [HarmonyPostfix]
        private static void Postfix(Inventory __instance, ref float __result)
        {
            if (Player.TryGet(__instance.gameObject, out Player player))
            {
                bool isUsingStamina = PlayerIsUsingStamina.ContainsKey(player) ? PlayerIsUsingStamina[player] : true;
                __result *= isUsingStamina ? 1 : 0;
            }
        }
    }
}
