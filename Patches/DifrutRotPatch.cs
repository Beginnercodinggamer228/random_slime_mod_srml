using HarmonyLib;
using RndSlimeMod.Content;

namespace RndSlimeMod.Patches
{
    [HarmonyPatch(typeof(ResourceCycle), "SetRotten")]
    internal static class DifrutRotPatch
    {
        private static void Postfix(ResourceCycle __instance)
        {
            DifrutVisual visual = __instance.GetComponentInChildren<DifrutVisual>(true);
            if (visual != null)
                visual.ShowDried();
        }
    }
}
