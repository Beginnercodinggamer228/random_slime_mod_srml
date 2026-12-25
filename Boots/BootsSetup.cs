using HarmonyLib;
using MonomiPark.SlimeRancher.DataModel;
using SRML.SR;
using SRML.SR.Translation;
using UnityEngine;

namespace RndSlimeMod.Boots
{
    internal static class BootsSetup
    {
        public static void RegisterUpgrades(Sprite fallbackIcon)
        {
            Register(UpgradeIds.RANDOM_BOOTS, "random_boots", fallbackIcon, 5000,
                "Random Boots",
                "Sometimes you just want to go ahead and squish a slime. But that might be a bad idea...\nPress K to toggle this.\n");

            Register(UpgradeIds.FUSE_RANDOM_BOOTS, "fuse_random_boots", fallbackIcon, 10000,
                "Fuse Random Boots",
                "Sometimes you just want to go ahead and crush a slime. With a 50% chance of avoiding a debuff. Isn't that cool?");
        }

        public static void Hook()
        {
            SRCallbacks.OnSaveGameLoaded += context =>
            {
                BootsState.Armed = false;

                GameObject player = SRSingleton<SceneContext>.Instance.Player;
                if (player != null && player.GetComponent<RandomBootsBehaviour>() == null)
                    player.AddComponent<RandomBootsBehaviour>();
            };
        }

        private static void Register(PlayerState.Upgrade upgrade, string iconName, Sprite fallback, int cost,
            string title, string description)
        {
            Sprite icon = ModAssets.LoadSprite(iconName, fallback);
            LookupRegistry.RegisterUpgradeEntry(upgrade, icon, cost);

            PersonalUpgradeTranslation text = PersonalUpgradeExtension.GetTranslation(upgrade);
            text.SetNameTranslation(title);
            text.SetDescriptionTranslation(description);
        }
    }

    [HarmonyPatch(typeof(PlayerState), "AddUpgrade")]
    internal static class UpgradePurchasePatch
    {
        private static void Postfix(PlayerState.Upgrade upgrade, bool isFirstTime)
        {
            if (!isFirstTime)
                return;

            if (upgrade == UpgradeIds.RANDOM_BOOTS)
                BootsState.Set(false);
            else if (upgrade == UpgradeIds.FUSE_RANDOM_BOOTS)
                RandomBootsBehaviour.Announce("Fuse Random Boots installed", true);
        }
    }

    [HarmonyPatch(typeof(PlayerState), "InitUpgradeLocks")]
    internal static class UpgradeLockPatch
    {
        private static void Postfix(PlayerState __instance, PlayerModel model)
        {
            var boots = new PlayerState.UpgradeLocker(__instance, () => false, 0f);
            var fuse = new PlayerState.UpgradeLocker(__instance, () => false, 0f);

            model.upgradeLocks[UpgradeIds.RANDOM_BOOTS] = boots;
            model.upgradeLocks[UpgradeIds.FUSE_RANDOM_BOOTS] = fuse;

            BootsProgress.Attach(boots, fuse);
        }
    }
}
