using System;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackGame
    {
        public bool CanManageProgress
        {
            get { return initialized && State == PrototypeState.Menu && ProfileStorageReady &&
                profileRepository != null && !IsTransitioning && !Ads.IsShowing &&
                (Store == null || !Store.BusyWithPurchases); }
        }

        public bool TryResetProgress()
        {
            if (!CanManageProgress) return false;
            try { profileRepository.ResetProgress(); }
            catch (Exception error) { PurchaseSaveFailed(error); return false; }
            RefreshShopProfile();
            currentRunId = null; LastReward = 0; Score = new RunScore();
            lastWeaponUpgradeFrame = -1;
            Player.ResetPlayer(WeaponFor(0));
            return true;
        }

        public bool TryRecoverPurchasedCash(out int recovered)
        {
            recovered = 0;
            if (!CanManageProgress) return false;
            try { recovered = profileRepository.RecoverPurchasedCash(); }
            catch (Exception error) { PurchaseSaveFailed(error); return false; }
            RefreshShopProfile();
            return recovered > 0;
        }
    }
}
