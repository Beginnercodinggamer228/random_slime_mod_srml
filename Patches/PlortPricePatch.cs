using System;
using HarmonyLib;
using UnityEngine;

namespace RndSlimeMod.Patches
{
    [HarmonyPatch(typeof(EconomyDirector), "GetCurrValue")]
    internal static class PlortPricePatch
    {
        private const int Min = 100;
        private const int Max = 5000;

        private static void Postfix(Identifiable.Id id, ref int? __result)
        {
            if (id != Ids.RNG_PLORT || !__result.HasValue)
                return;

            int day = SRSingleton<SceneContext>.Instance.TimeDirector.CurrDay();
            int todaysBase = new System.Random(unchecked(day * 7919 + 104729)).Next(Min, Max + 1);

            float saturationFactor = __result.Value / Content.PlortContent.BasePrice;
            __result = Mathf.Max(1, Mathf.RoundToInt(todaysBase * saturationFactor));
        }
    }
}
