using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace BiteBack.Prototype
{
    // Native Google Play, local catalog, Unity IAP 5.5.1. No fake-store grants in Editor.
    public sealed class BiteBackStore : MonoBehaviour
    {
        BiteBackGame game;
        PurchasingController controller;
        readonly Dictionary<string, Product> products = new Dictionary<string, Product>();
        readonly HashSet<string> confirming = new HashSet<string>();
        string status = "Łączenie ze sklepem…";
        bool connected, fetching, disposed, confirmationProblem;
        float operationStarted, checkoutStarted;
        public bool Ready { get; private set; }
        public bool CheckoutOpen { get; private set; }
        public bool BusyWithPurchases { get { return Working || confirming.Count > 0; } }
        public bool Working { get { return fetching || CheckoutOpen; } }
        public string Status { get { return BiteBackText.Get(status); } }

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
#if UNITY_ANDROID && !UNITY_EDITOR
            controller = new PurchasingController(GooglePlay.Name);
            controller.OnStoreConnected += Connected;
            controller.OnStoreDisconnected += Disconnected;
            controller.OnProductsFetched += ProductsFetched;
            controller.OnProductsFetchFailed += ProductsFailed;
            controller.OnPurchasesFetched += PurchasesFetched;
            controller.OnPurchasesFetchFailed += PurchasesFailed;
            controller.OnPurchasePending += PurchasePending;
            controller.OnPurchaseConfirmed += PurchaseConfirmed;
            controller.OnPurchaseFailed += PurchaseFailed;
            controller.OnPurchaseDeferred += PurchaseDeferred;
            // Handle the returned pending list ourselves; every grant is idempotent.
            controller.ProcessPendingOrdersOnPurchasesFetched(false, GooglePlay.Name);
            Refresh();
#else
            status = "Zakupy są dostępne w wersji na Androida z Google Play.";
#endif
        }

        public string Price(string id)
        {
            Product product;
            return products.TryGetValue(id, out product) && product.metadata != null ?
                product.metadata.localizedPriceString : "";
        }
        public bool CanBuy(string id)
        {
            Product product;
            var item = BiteBackShopCatalog.Find(id);
            return Ready && !Working && confirming.Count == 0 && game.ProfileStorageReady &&
                item != null && (!item.RemovesAds || !game.Profile.noForcedAds) &&
                (long)game.Profile.money + item.Cash <= int.MaxValue &&
                products.TryGetValue(id, out product) && product.availableToPurchase &&
                !string.IsNullOrEmpty(Price(id));
        }
        public void Buy(string id)
        {
            if (!CanBuy(id) || game.State != PrototypeState.Menu || game.Ads.IsShowing) return;
            CheckoutOpen = true; checkoutStarted = Time.realtimeSinceStartup;
            status = "Oczekiwanie na Google Play…";
            try { controller.PurchaseProduct(products[id]); }
            catch (Exception error) { CheckoutOpen = false; Fail("Nie udało się rozpocząć zakupu. Spróbuj ponownie.", error); }
        }
        public async void Refresh()
        {
            if (controller == null || Working || disposed) return;
            if (!game.ProfileStorageReady) { status = "Nie można zapisać zakupów. Sprawdź wolne miejsce i uruchom grę ponownie."; return; }
            Ready = false; fetching = true; operationStarted = Time.realtimeSinceStartup;
            confirming.Clear();
            confirmationProblem = false;
            status = "Łączenie ze sklepem…";
            try
            {
                if (!connected) await controller.Connect(GooglePlay.Name);
                else FetchCatalog();
            }
            catch (Exception error) { if (!disposed) Fail("Sklep jest niedostępny. Sprawdź połączenie i spróbuj ponownie.", error); }
        }
        void Connected(string store)
        {
            if (disposed || store != GooglePlay.Name) return;
            connected = true; FetchCatalog();
        }
        void FetchCatalog()
        {
            if (disposed) return;
            fetching = true; operationStarted = Time.realtimeSinceStartup;
            status = "Wczytywanie produktów…";
            var definitions = new List<ProductDefinition>();
            foreach (var item in BiteBackShopCatalog.Products)
                definitions.Add(new ProductDefinition(item.Id, item.RemovesAds ? ProductType.NonConsumable : ProductType.Consumable));
            controller.FetchProductsWithNoRetries(definitions, GooglePlay.Name);
        }
        void Disconnected(string store, StoreConnectionFailureDescription error)
        {
            if (disposed) return;
            connected = false; Ready = false; fetching = false;
            status = "Sklep jest niedostępny. Sprawdź połączenie i spróbuj ponownie.";
        }
        void ProductsFetched(string store, List<Product> fetched)
        {
            if (disposed || store != GooglePlay.Name) return;
            products.Clear();
            foreach (var item in fetched)
                if (item != null && item.definition != null && BiteBackShopCatalog.Find(item.definition.id) != null)
                    products[item.definition.id] = item;
            status = "Sprawdzanie zakupów…";
            controller.FetchPurchases(GooglePlay.Name);
        }
        void ProductsFailed(string store, ProductFetchFailed error)
        { if (!disposed) Fail("Nie udało się wczytać produktów. Spróbuj ponownie."); }
        void PurchasesFailed(string store, PurchasesFetchFailureDescription error)
        { if (!disposed) Fail("Nie udało się sprawdzić zakupów. Spróbuj ponownie."); }

        void PurchasesFetched(string store, Orders orders)
        {
            if (disposed || store != GooglePlay.Name) return;
            fetching = false; Ready = true;
            bool ownsNoAds = !products.ContainsKey(BiteBackShopCatalog.NoAds) && game.Profile.noForcedAds;
            bool delivered = true;
            foreach (var order in orders.ConfirmedOrders)
                if (HasNoAds(order)) ownsNoAds = true;
            foreach (var order in orders.PendingOrders)
            {
                bool granted = Deliver(order);
                delivered &= granted;
                if (granted && HasNoAds(order)) ownsNoAds = true;
            }
            // Only a successful store response changes cached ownership. Offline retains it.
            if (!game.TrySetNoForcedAds(ownsNoAds)) delivered = false;
            if (delivered && !confirmationProblem)
                status = products.Count == BiteBackShopCatalog.Products.Length ?
                    "Sklep jest gotowy. Ceny pochodzą z Google Play." :
                    "Część produktów jest niedostępna dla tego konta lub kraju.";
            else if (!delivered) status = "Zakup czeka na zapis. Sprawdź wolne miejsce i wybierz odświeżenie zakupów.";
        }
        static bool HasNoAds(Order order)
        {
            if (order == null || order.CartOrdered == null) return false;
            foreach (var item in order.CartOrdered.Items())
                if (item.Product != null && item.Product.definition != null &&
                    item.Product.definition.id == BiteBackShopCatalog.NoAds && item.Quantity == 1) return true;
            return false;
        }
        bool Deliver(PendingOrder order)
        {
            var items = order == null || order.CartOrdered == null ? null : order.CartOrdered.Items();
            if (items == null || items.Count != 1 || order.Info == null || string.IsNullOrWhiteSpace(order.Info.Receipt))
            { status = "Nie można potwierdzić zakupu. Odśwież zakupy lub skontaktuj się z autorem."; return false; }
            var item = items[0];
            if (item == null) return false;
            string id = item.Product == null || item.Product.definition == null ? null : item.Product.definition.id;
            string token = order.Info.TransactionID;
            if (string.IsNullOrWhiteSpace(token)) return false;
            if (!game.TryGrantPurchase(id, token, item.Quantity)) return false;
            if (confirming.Add(token))
            {
                try { controller.ConfirmPurchase(order); }
                catch (Exception error)
                { confirming.Remove(token); confirmationProblem = true; Fail("Zakup zapisany. Odśwież zakupy, aby dokończyć potwierdzanie.", error); }
            }
            return true;
        }
        void PurchasePending(string store, PendingOrder order)
        {
            if (disposed || store != GooglePlay.Name) return;
            CheckoutOpen = false;
            status = "Zakup zapisany. Dziękujemy!";
            if (!Deliver(order)) status = "Zakup czeka na zapis. Sprawdź wolne miejsce i wybierz odświeżenie zakupów.";
        }
        void PurchaseConfirmed(string store, Order order)
        {
            if (disposed) return;
            if (order.Info != null) confirming.Remove(order.Info.TransactionID);
            if (order is FailedOrder)
            {
                confirmationProblem = true;
                status = "Zakup zapisany. Odśwież zakupy, aby dokończyć potwierdzanie.";
            }
        }
        void PurchaseFailed(string store, FailedOrder order)
        {
            if (disposed) return;
            CheckoutOpen = false;
            if (order.FailureReason != PurchaseFailureReason.UserCancelled) Ready = false;
            status = order.FailureReason == PurchaseFailureReason.UserCancelled ?
                "Zakup anulowany." : "Zakup nie powiódł się. Odśwież zakupy przed kolejną próbą.";
        }
        void PurchaseDeferred(string store, DeferredOrder order)
        {
            if (disposed) return;
            CheckoutOpen = false;
            status = "Zakup oczekuje na płatność lub zgodę. Zawartość pojawi się po zatwierdzeniu.";
        }
        void Fail(string message, Exception error = null)
        {
            fetching = false; Ready = false; status = message;
            // Avoid logging receipts, tokens or account details.
            if (error != null) Debug.LogWarning("Bite Back Store: " + error.GetType().Name);
        }
        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (fetching && now - operationStarted > 45)
                Fail("Sklep nie odpowiedział. Sprawdź połączenie i odśwież zakupy.");
            if (CheckoutOpen && now - checkoutStarted > 120)
            {
                CheckoutOpen = false; Ready = false;
                status = "Sprawdź stan płatności, odświeżając zakupy.";
            }
        }
        void OnDestroy()
        {
            disposed = true;
            if (controller == null) return;
            controller.OnStoreConnected -= Connected;
            controller.OnStoreDisconnected -= Disconnected;
            controller.OnProductsFetched -= ProductsFetched;
            controller.OnProductsFetchFailed -= ProductsFailed;
            controller.OnPurchasesFetched -= PurchasesFetched;
            controller.OnPurchasesFetchFailed -= PurchasesFailed;
            controller.OnPurchasePending -= PurchasePending;
            controller.OnPurchaseConfirmed -= PurchaseConfirmed;
            controller.OnPurchaseFailed -= PurchaseFailed;
            controller.OnPurchaseDeferred -= PurchaseDeferred;
        }
    }
}
