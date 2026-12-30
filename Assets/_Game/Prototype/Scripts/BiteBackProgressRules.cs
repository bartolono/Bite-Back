using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public static class BiteBackProgressRules
    {
        // Only the existing fulfilled-purchase ledger counts. Earned rewards never do.
        public static long PurchasedCash(LocalProfile profile)
        {
            long total = 0;
            if (profile == null || profile.purchases == null) return total;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stamp in profile.purchases)
            {
                if (stamp == null || string.IsNullOrWhiteSpace(stamp.transaction) ||
                    !seen.Add(stamp.transaction)) continue;
                var product = BiteBackShopCatalog.Find(stamp.product);
                if (product == null || product.RemovesAds || stamp.quantity != 1) continue;
                // Legacy records contain the product but not the granted amount.
                int cash = stamp.cashGranted > 0 ? stamp.cashGranted : product.Cash;
                total = total > long.MaxValue - cash ? long.MaxValue : total + cash;
            }
            return total;
        }

        public static LocalProfile Reset(LocalProfile current)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));
            var next = new LocalProfile {
                noForcedAds = current.noForcedAds,
                recoverablePurchasedCash = PurchasedCash(current)
            };
            // Copy records rather than sharing a mutable list with the pre-reset profile.
            if (current.purchases != null)
                foreach (var stamp in current.purchases)
                    if (stamp != null) next.purchases.Add(new BiteBackPurchaseStamp {
                        transaction = stamp.transaction, product = stamp.product,
                        quantity = stamp.quantity, cashGranted = stamp.cashGranted
                    });
            return next;
        }

        public static int Recover(LocalProfile profile)
        {
            if (profile == null) return 0;
            profile.Sanitize();
            int amount = (int)Math.Min(profile.recoverablePurchasedCash, (long)int.MaxValue - profile.money);
            profile.money += amount;
            profile.recoverablePurchasedCash -= amount;
            return amount;
        }
    }
}
