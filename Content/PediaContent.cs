using SRML.SR;
using SRML.SR.Translation;
using UnityEngine;

namespace RndSlimeMod.Content
{
    internal static class PediaContent
    {
        public static void Register(Sprite slimeIcon, Sprite fruitIcon, Sprite scienceIcon)
        {
            PediaRegistry.RegisterIdEntry(PediaIds.RNG_SLIME, slimeIcon);
            PediaRegistry.RegisterIdentifiableMapping(PediaIds.RNG_SLIME, Ids.RNG_SLIME);
            PediaRegistry.RegisterIdentifiableMapping(PediaIds.RNG_SLIME, Ids.RNG_PLORT);
            PediaRegistry.SetPediaCategory(PediaIds.RNG_SLIME, PediaRegistry.PediaCategory.SLIMES);

            PediaRegistry.RegisterIdEntry(PediaIds.DIFRUT_FRUIT, fruitIcon);
            PediaRegistry.RegisterIdentifiableMapping(PediaIds.DIFRUT_FRUIT, Ids.DIFRUT_FRUIT);
            PediaRegistry.SetPediaCategory(PediaIds.DIFRUT_FRUIT, PediaRegistry.PediaCategory.RESOURCES);

            PediaRegistry.RegisterIdEntry(PediaIds.SCIENCE_ID, scienceIcon);
            PediaRegistry.SetPediaCategory(PediaIds.SCIENCE_ID, PediaRegistry.PediaCategory.TUTORIALS);

            RegisterNames();
            RegisterSlimeText();
            RegisterFruitText();
            RegisterScienceText();
        }

        private static void RegisterNames()
        {
            TranslationPatcher.AddActorTranslation("l.rng_slime", "Random Slime");
            TranslationPatcher.AddActorTranslation("l.rng_plort", "Random Plort");
            TranslationPatcher.AddActorTranslation("l.difrut_fruit", "Difrut Fruit");
        }

        private static void RegisterSlimeText()
        {
            new SlimePediaEntryTranslation(PediaIds.RNG_SLIME)
                .SetTitleTranslation("Random Slime")
                .SetIntroTranslation("Every time... nothing happens... But hey, look to this dots!")
                .SetDietTranslation("Fruits")
                .SetFavoriteTranslation("Difrut Fruits")
                .SetSlimeologyTranslation("This slime... It’s quite interesting for its type. In addition to its creamy-white coloration, it has random black spots on its body!\nIt inhabits only ancient ruins, but it appears less frequently than it did at its previous spawn locations (according to research, the rate is less than 2/5 of what it once was-a reduction by a factor of 1.5).\nBut it seems that, by its very nature, it doesn't pose any threat? It’s not known for sure...\nCould something perhaps change him?")
                .SetRisksTranslation("This slime poses no danger. At least, none is known.")
                .SetPlortonomicsTranslation("The plorts from this slime are also interesting. In themselves, they are quite ordinary plorts; however, other slimes cannot consume them to become largos. Furthermore, their price is not fixed - it fluctuates daily, ranging anywhere from 100 to 5,000 Newbucks.");
        }

        private static void RegisterFruitText()
        {
            TranslationPatcher.AddPediaTranslation("t.difrut_fruit", "Difruit");
            TranslationPatcher.AddPediaTranslation("m.intro.difrut_fruit", "It doesn't look like a potato, but it grows in the ground.");
            TranslationPatcher.AddPediaTranslation("m.resource_type.difrut_fruit", "Fruit");
            TranslationPatcher.AddPediaTranslation("l.favored_by.difrut_fruit", "Favored By:");
            TranslationPatcher.AddPediaTranslation("m.favored_by.difrut_fruit", "Random Slimes");
            TranslationPatcher.AddPediaTranslation("m.how_to_use.difrut_fruit", "Can be planted in gardens or fed to Random Slimes.");
            TranslationPatcher.AddPediaTranslation("m.desc.difrut_fruit",
                "Difruit: a strange fruit? Obtained by putting an Oka-Oka into a Chicken Cloner. Its nature is absolute unclear.");
        }

        private static void RegisterScienceText()
        {
            TranslationPatcher.AddPediaTranslation("t.science_id", "Random Slime Risks");
            TranslationPatcher.AddPediaTranslation("m.intro.science_id", "Sometimes messing with your luck is very dangerous.");
            TranslationPatcher.AddPediaTranslation("m.instructions.science_id", "I decided to try putting a random slime/plort into the chicken cloner. And it... changed.");
            TranslationPatcher.AddPediaTranslation("m.desc.science_id", "I don't even know how Victor Humphries invention managed to change him. Maybe it has its own nature-altering component? I just can't know for sure... Although I could tell Victor about it, I'm fighting the consequences; it could literally become some kind of weapon. And so I'll just keep quiet and use it. (Even though it's not very profitable, but... I need Largo slimes).");
        }
    }
}
