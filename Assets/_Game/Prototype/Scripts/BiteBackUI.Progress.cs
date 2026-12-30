using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackUI
    {
        GameObject progressPanel;
        Text progressWallet, recoveryAmount, progressStatus;
        Button resetProgressButton, recoverCashButton;
        string progressMessage = "";

        void BuildProgressSettings()
        {
            progressPanel = Panel("Progress settings");
            var card = Card(progressPanel.transform, 1100, 700);
            TextAt(card, "POSTĘP GRY", 50, 28, 1000, 60, 42, Color.white, FontStyle.Bold);
            TextAt(card, "Reset usuwa rekord, bronie, ulepszenia i cały portfel.\nKupione dolary możesz potem odzyskać poniższym przyciskiem.\nHistoria zakupów i wyłączenie reklam pozostają zapisane.",
                50, 110, 1000, 100, 25, Color.white);
            progressWallet = TextAt(card, "", 50, 230, 1000, 40, 28, Gold);
            recoveryAmount = TextAt(card, "", 50, 280, 1000, 40, 26, Accent);
            resetProgressButton = ButtonAt("RESETUJ POSTĘP", card, 50, 345, 480, 65, RequestProgressReset, Danger);
            recoverCashButton = ButtonAt("ODZYSKAJ KUPIONE DOLARY", card, 570, 345, 480, 65, RecoverPurchasedCash, Accent);
            TextAt(card, "Odzyskiwanie działa po resecie w tej aplikacji.\nUsunięcie danych aplikacji usuwa również lokalną historię zakupów.",
                50, 435, 1000, 70, 23, Muted);
            progressStatus = TextAt(card, "", 50, 525, 1000, 76, 24, Color.white);
            ButtonAt("POWRÓT", card, 50, 620, 300, 55, CloseProgressSettings, Surface, BiteBackUISound.Back);
        }

        void ShowProgressSettings()
        { progressMessage = ""; SelectScreen(progressPanel); RefreshProgressSettings(); }
        void CloseProgressSettings() { SelectScreen(options); RefreshOptions(); }
        void RefreshProgressSettings()
        {
            if (progressPanel == null) return;
            progressWallet.text = L("Portfel: ") + game.Profile.money.ToString("N0", BiteBackText.Culture) + " $";
            recoveryAmount.text = L("Kupione dolary do odzyskania: ") +
                game.Profile.recoverablePurchasedCash.ToString("N0", BiteBackText.Culture) + " $";
            bool ready = game.CanManageProgress;
            resetProgressButton.interactable = ready;
            recoverCashButton.interactable = ready && game.Profile.recoverablePurchasedCash > 0 && game.Profile.money < int.MaxValue;
            progressStatus.text = !ready ? L(game.State != PrototypeState.Menu ?
                "Wróć do menu głównego, aby zarządzać postępem." : !game.ProfileStorageReady ?
                "Nie można zapisać zmian. Sprawdź wolne miejsce i uruchom grę ponownie." :
                "Poczekaj na zakończenie obsługi zakupów lub reklamy.") : progressMessage;
        }

        void RequestProgressReset()
        {
            if (!game.CanManageProgress) { RefreshProgressSettings(); return; }
            long cash = BiteBackProgressRules.PurchasedCash(game.Profile);
            Confirm(L("Zresetować postęp?\nZnikną rekord, bronie, ulepszenia i portfel.\nKupione dolary do odzyskania: ") +
                cash.ToString("N0", BiteBackText.Culture) + L(" $.\nHistoria zakupów i wyłączenie reklam pozostaną.\nTej operacji nie można cofnąć."), () =>
            {
                bool success = game.TryResetProgress();
                progressMessage = L(success ? "Postęp zresetowany. Kupione dolary możesz odzyskać przyciskiem powyżej." :
                    "Nie udało się zresetować postępu. Poprzedni zapis pozostał bez zmian.");
                menuAudio.Play(success ? BiteBackUISound.Confirm : BiteBackUISound.Error);
                RefreshProgressSettings();
            });
        }

        void RecoverPurchasedCash()
        {
            int amount;
            bool success = game.TryRecoverPurchasedCash(out amount);
            progressMessage = success ? L("Odzyskano ") + amount.ToString("N0", BiteBackText.Culture) + L(" $. Zapisano w portfelu.") :
                L("Nie udało się odzyskać dolarów. Rezerwa pozostaje dostępna; sprawdź zapis i miejsce w portfelu.");
            menuAudio.Play(success ? BiteBackUISound.Confirm : BiteBackUISound.Error);
            RefreshProgressSettings();
        }
    }
}
