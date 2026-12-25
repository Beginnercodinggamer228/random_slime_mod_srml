using SRML;
using RndSlimeMod.Boots;
using RndSlimeMod.Content;
using RndSlimeMod.Patches;
using UnityEngine;

namespace RndSlimeMod
{
    public class ModEntry : ModEntryPoint
    {
        private static Sprite slimeIcon;
        private static Sprite plortIcon;
        private static Sprite fruitIcon;
        private static Sprite scienceIcon;

        public override void PreLoad()
        {
            HarmonyInstance.PatchAll(typeof(ModEntry).Assembly);

            slimeIcon = ModAssets.LoadSprite("mg_slime");
            plortIcon = ModAssets.LoadSprite("mg_plort");
            fruitIcon = ModAssets.LoadSprite("difruit");
            scienceIcon = ModAssets.LoadSprite("pedia_chicken_cloner_danger", slimeIcon);

            PediaContent.Register(slimeIcon, fruitIcon, scienceIcon);
            BootsSetup.RegisterUpgrades(slimeIcon);
        }

        public override void Load()
        {
            PlortContent.Build(plortIcon);
            FruitContent.Build(fruitIcon);
            SlimeContent.Build(slimeIcon);
        }

        public override void PostLoad()
        {
            BootsSetup.Hook();
            WorldSpawnPatch.Hook();
        }
    }
}
