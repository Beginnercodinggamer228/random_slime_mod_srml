using UnityEngine;

namespace RndSlimeMod.Boots
{
    internal static class BootsProgress
    {
        public const int ContactsForBoots = 10;
        public const int DeathsForFuse = 5;

        private static PlayerState.UpgradeLocker bootsLock;
        private static PlayerState.UpgradeLocker fuseLock;
        private static int contacts;
        private static int deaths;
        private static bool bootsReleased;
        private static bool fuseReleased;

        public static void Attach(PlayerState.UpgradeLocker boots, PlayerState.UpgradeLocker fuse)
        {
            bootsLock = boots;
            fuseLock = fuse;
            Reset();
        }

        public static void Reset()
        {
            contacts = 0;
            deaths = 0;
            bootsReleased = false;
            fuseReleased = false;
        }

        public static void NoteContact(PlayerState player)
        {
            if (bootsReleased || player.HasUpgrade(UpgradeIds.RANDOM_BOOTS))
                return;

            contacts++;
            if (contacts < ContactsForBoots)
                return;

            bootsReleased = true;
            if (bootsLock != null)
                bootsLock.Unlock();
        }

        public static void NoteDeath(PlayerState player)
        {
            if (fuseReleased || !player.HasUpgrade(UpgradeIds.RANDOM_BOOTS) || player.HasUpgrade(UpgradeIds.FUSE_RANDOM_BOOTS))
                return;

            deaths++;
            if (deaths < DeathsForFuse)
                return;

            fuseReleased = true;
            if (fuseLock != null)
                fuseLock.Unlock();
        }
    }
}
