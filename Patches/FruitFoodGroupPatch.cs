using System;
using HarmonyLib;

namespace RndSlimeMod.Patches
{
    [HarmonyPatch(typeof(SlimeEat), "GetFoodGroupIds")]
    internal static class FruitFoodGroupPatch
    {
        private static void Postfix(SlimeEat.FoodGroup group, ref Identifiable.Id[] __result)
        {
            if (group != SlimeEat.FoodGroup.FRUIT || __result == null)
                return;
            if (Array.IndexOf(__result, Ids.DIFRUT_FRUIT) >= 0)
                return;

            Array.Resize(ref __result, __result.Length + 1);
            __result[__result.Length - 1] = Ids.DIFRUT_FRUIT;
        }
    }
}
