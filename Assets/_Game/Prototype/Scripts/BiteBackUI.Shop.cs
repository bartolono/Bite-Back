using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackUI
    {
        GameObject shop;
        Text shopWallet, shopStatus;
        Button languagePL, languageEN, restorePurchases;
        readonly Button[] shopBuy = new Button[5];
        readonly Text[] shopNames = new Text[5];
        readonly Dictionary<Text, string> translatedLabels = new Dictionary<Text, string>();
        static string L(string source) { return BiteBackText.Get(source); }
        void Bind(Text label, string source)
        {
            label.text = L(source);
            if (!string.IsNullOrEmpty(source)) translatedLabels[label] = source;
        }
        void SetLanguage(BiteBackLanguage language)
        {
            game.Preferences.SetLanguage(language);
            game.Preferences.Save();
            foreach (var binding in translatedLabels)
                if (binding.Key != null) binding.Key.text = L(binding.Value);
            RefreshOptions(); RefreshMenu(); RefreshResults(); RefreshShop();
            notice.text = "";
        }
        void BuildShop()
        {
            shop = Panel("Shop");
            Transform card = Card(shop.transform, 1260, 840);
            TextAt(card, "SKLEP", 50, 30, 720, 65, 44, Color.white, FontStyle.Bold);
            shopWallet = TextAt(card, "", 870, 45, 340, 45, 28, Gold);
            TextAt(card, "Zakupy za prawdziwe pieniądze są opcjonalne.", 50, 92, 1160, 27, 20, Muted);
            for (int i = 0; i < BiteBackShopCatalog.Products.Length; i++)
            {
                var item = BiteBackShopCatalog.Products[i];
                string id = item.Id;
                float y = i < 4 ? 125 + 103 * i : 537;
                var row = BoxAt(id, card, 50, y, 1160, item.RemovesAds ? 126 : 93, Surface);
                shopNames[i] = TextAt(row.transform, "", 24, 10, 780, 40, 27, Color.white, FontStyle.Bold);
                TextAt(row.transform, item.RemovesAds ?
                    "Wyłącza reklamy automatyczne między rundami.\nDobrowolne reklamy za nagrodę pozostają dostępne." :
                    "Dolary do wydania na bronie i trwałe ulepszenia.", 24, 51, 800, item.RemovesAds ? 67 : 36, 21, Muted);
                shopBuy[i] = ButtonAt("", row.transform, 856, item.RemovesAds ? 33 : 17, 280, 60,
                    () => { game.Store.Buy(id); RefreshShop(); }, Accent);
            }
            shopStatus = TextAt(card, "", 50, 676, 1160, 48, 21, Muted);
            TextAt(card, "Dolary i postęp są zapisane na tym urządzeniu.", 50, 730, 1160, 28, 19, Muted);
            ButtonAt("POWRÓT", card, 50, 772, 250, 50, ShowMenu, Surface, BiteBackUISound.Back);
            restorePurchases = ButtonAt("ODŚWIEŻ / PRZYWRÓĆ ZAKUPY", card, 600, 772, 610, 50,
                () => { game.Store.Refresh(); RefreshShop(); }, Surface);
        }
        void ShowShop()
        {
            SelectScreen(shop);
            game.Store.Refresh();
            RefreshShop();
        }
        void RefreshShop()
        {
            if (shopWallet == null) return;
            shopWallet.text = game.Profile.money + " $";
            for (int i = 0; i < BiteBackShopCatalog.Products.Length; i++)
            {
                var item = BiteBackShopCatalog.Products[i];
                shopNames[i].text = BiteBackText.Choose(item.PolishName, item.EnglishName);
                bool owned = item.RemovesAds && game.Profile.noForcedAds;
                string price = game.Store.Price(item.Id);
                Caption(shopBuy[i], owned ? L("KUPIONE") : price.Length > 0 ? price :
                    game.Store.Working ? L("WCZYTYWANIE…") : L("NIEDOSTĘPNE"));
                shopBuy[i].interactable = !owned && game.Store.CanBuy(item.Id);
            }
            restorePurchases.interactable = !game.Store.Working;
            shopStatus.text = game.Store.Status;
        }
    }
}
