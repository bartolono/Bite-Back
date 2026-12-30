using System;

namespace BiteBack.Prototype
{
    public sealed class BiteBackShopProduct
    {
        public readonly string Id, PolishName, EnglishName;
        public readonly int Cash;
        public bool RemovesAds { get { return Id == BiteBackShopCatalog.NoAds; } }
        public BiteBackShopProduct(string id, int cash, string pl, string en)
        { Id = id; Cash = cash; PolishName = pl; EnglishName = en; }
    }

    public static class BiteBackShopCatalog
    {
        public const string NoAds = "biteback_no_ads";
        public static readonly BiteBackShopProduct[] Products = {
            new BiteBackShopProduct("biteback_cash_100", 100, "Garść dolarów (100)", "Handful of Dollars (100)"),
            new BiteBackShopProduct("biteback_cash_300", 300, "Sakiewka dolarów (300)", "Pouch of Dollars (300)"),
            new BiteBackShopProduct("biteback_cash_800", 800, "Skrzynia dolarów (800)", "Chest of Dollars (800)"),
            new BiteBackShopProduct("biteback_cash_2000", 2000, "Skarbiec ocalałego (2000)", "Survivor's Vault (2000)"),
            new BiteBackShopProduct(NoAds, 0, "Bez reklam automatycznych", "No Forced Ads")
        };
        public static BiteBackShopProduct Find(string id)
        { foreach (var item in Products) if (item.Id == id) return item; return null; }
    }

    [Serializable]
    public sealed class BiteBackPurchaseStamp
    {
        public string transaction, product;
        public int quantity;
        public int cashGranted;
    }

    public enum BiteBackGrantResult { Granted, AlreadyGranted, Invalid, WalletFull }

    // Call only for a paid PendingOrder. The caller must persist the resulting profile
    // before confirming it to Google Play. Deferred/failed/confirmed consumables never grant cash.
    public static class BiteBackShopRules
    {
        public static BiteBackGrantResult Grant(LocalProfile profile, string id, string transaction, int quantity)
        {
            var item = BiteBackShopCatalog.Find(id);
            if (profile == null || item == null || string.IsNullOrWhiteSpace(transaction) || quantity != 1)
                return BiteBackGrantResult.Invalid;
            profile.Sanitize();
            foreach (var stamp in profile.purchases)
            {
                if (stamp == null || stamp.transaction != transaction) continue;
                return stamp.product == id && stamp.quantity == quantity ?
                    BiteBackGrantResult.AlreadyGranted : BiteBackGrantResult.Invalid;
            }
            if ((long)profile.money + item.Cash > int.MaxValue) return BiteBackGrantResult.WalletFull;
            profile.money += item.Cash;
            if (item.RemovesAds) profile.noForcedAds = true;
            profile.purchases.Add(new BiteBackPurchaseStamp { transaction = transaction, product = id, quantity = quantity, cashGranted = item.Cash });
            return BiteBackGrantResult.Granted;
        }
    }
}
