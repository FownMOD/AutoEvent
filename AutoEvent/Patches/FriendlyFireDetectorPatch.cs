using Footprinting;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace AutoEvent.Patches
{
    [HarmonyPatch]
    public class FriendlyFireDetectorPatch
    {
        public static bool FriendlyFireDetectorIsDisabled { get; set; } = false;
        static MethodBase TargetMethod()
        {
            var ffdType = AccessTools.TypeByName("FriendlyFireDetector");
            var ffaType = AccessTools.TypeByName("FriendlyFireAction");
            return AccessTools.Method(ffdType, "TakeAction", new[]
            {
            typeof(Footprint),                    // fp
            ffaType.MakeByRefType(),              // ref FriendlyFireAction
            typeof(string),                       // detector
            typeof(long).MakeByRefType(),         // ref long banDuration
            typeof(string).MakeByRefType(),       // ref string banReason
            typeof(string).MakeByRefType(),       // ref string killReason
            typeof(string).MakeByRefType(),       // ref string adminchat
            typeof(string).MakeByRefType(),       // ref string broadcast
            typeof(bool).MakeByRefType()          // ref bool webhook
        });
        }
        [HarmonyPrefix]
        static bool Prefix(Footprint fp,
                       ref byte action,        
                       string detector,
                       ref long banDuration,
                       ref string banReason,
                       ref string killReason,
                       ref string adminchat,
                       ref string broadcast,
                       ref bool webhook)
        {
            if(FriendlyFireDetectorIsDisabled)
            {
                return false;
            }
            return true;
        }
    }
}
