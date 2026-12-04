using HarmonyLib;
using PlayerStatsSystem;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace AutoEvent.Patches
{
    [HarmonyPatch]
    public class FriendlyFireHandlerPatch
    {
        public static bool PauseDetector { get; set; } = false;
        static MethodBase TargetMethod()
        {
            var ffdType = AccessTools.TypeByName("FriendlyFireHandler");
            var ffaType = AccessTools.TypeByName("IsFriendlyFire");
            return AccessTools.Method(ffdType, "IsFriendlyFire", new Type[]
            {
                typeof(ReferenceHub), //damagedPlayer
                typeof(DamageHandlerBase), // handler
                typeof(AttackerDamageHandler) // attackerHandler
            });
        }
        [HarmonyPrefix]
        static bool Prefix(ReferenceHub damagedPlayer, DamageHandlerBase handler, AttackerDamageHandler attackerHandler, ref bool __result)
        {
            if (PauseDetector)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

}
