using Steamworks;

namespace CatQuarium.Core.Online
{
    /// Steam achievements and DLC ownership. Every call does nothing, or answers false, without Steam.
    public static class SteamStats
    {
        /// Unlocks an achievement by its API name from the Steamworks partner site.
        public static void Unlock(string achievementId)
        {
            if (!SteamPlatform.IsRunning) return;

            if (SteamUserStats.SetAchievement(achievementId))
            {
                SteamUserStats.StoreStats();
            }
        }

        /// Whether the player owns a DLC and has it installed.
        public static bool OwnsDlc(uint appId)
        {
            return SteamPlatform.IsRunning && SteamApps.BIsDlcInstalled(new AppId_t(appId));
        }
    }
}
