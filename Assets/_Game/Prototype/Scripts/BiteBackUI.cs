using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UIButton = UnityEngine.UI.Button;
using Screen = UnityEngine.Device.Screen;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackUI : MonoBehaviour
    {
        BiteBackGame game;
        BiteBackMenuAudio menuAudio;
        Font font;
        RectTransform safe, canvasRect, hudBackground;
        GameObject menu, armory, options, help, credits, results, pause, hud, confirmation, adBlocker, modeSelection;
        GameObject activeScreen, optionsReturn, modeSelectionReturn;
        readonly List<GameObject> screens = new List<GameObject>();
        readonly List<RectTransform> cards = new List<RectTransform>();
        readonly List<RectTransform> screenBackgrounds = new List<RectTransform>();
        Text stats, ammo, notice, pacingStatus, menuMoney, bestScore, equipped, armoryMoney, armoryHint;
        Text resultScore, resultStats, resultReward, resultWallet, resultStatus, confirmationText, volumeText;
        readonly UIButton[] weaponButtons = new UIButton[3];
        readonly UIButton[] upgradeButtons = new UIButton[3];
        readonly Text[] weaponLevels = new Text[3], weaponCurrentStats = new Text[3], weaponNextStats = new Text[3];
        readonly BiteBackUpgradeOffer[] upgradeOffers = new BiteBackUpgradeOffer[3];
        readonly Image[] weaponStripes = new Image[3];
        UIButton rewardButton, fps30, fps60, fireManual, fireAutomatic, reloadButton, grenadeButton;
        Text fireModeHelp, automaticLabel, modeSelectionHint;
        Image manualModeStripe, automaticModeStripe;
        Image damageFlash;
        Slider volumeSlider;
        Sprite circle;
        Action confirmed;
        string resultMessage = "";
        float nextRefresh, noticeUntil;
        Rect lastSafe;
        Vector2 lastCanvasSize;
        int lastWidth, lastHeight;
        public BiteBackStick MoveStick { get; private set; }
        public BiteBackStick AimStick { get; private set; }
        static readonly Color Ink = new Color(.045f, .075f, .09f, .98f);
        static readonly Color Surface = new Color(.09f, .13f, .15f, 1);
        static readonly Color Accent = new Color(.15f, .77f, .65f, 1);
        static readonly Color Gold = new Color(1, .73f, .26f, 1);
        static readonly Color Muted = new Color(.65f, .73f, .76f, 1);
        static readonly Color Danger = new Color(.69f, .22f, .22f, 1);
        const string CreditsRepositoryUrl = "https://github.com/bartolono/Bite-Back";
        const string CreditsKenneyUrl = "https://kenney.nl/assets";
        const string CreditsAnimationsUrl = "https://www.keviniglesias.com/";

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            menuAudio = gameObject.AddComponent<BiteBackMenuAudio>();
            menuAudio.Initialize(game);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasRect = (RectTransform)canvasObject.transform;
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;
            safe = Full("Safe Area", canvasObject.transform);
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.transform.SetParent(transform, false);
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            circle = MakeCircle();
            BuildHud();
            BuildMenu();
            BuildArmory();
            BuildShop();
            BuildOptions();
            BuildHelp();
            BuildCredits();
            BuildPause();
            BuildResults();
            BuildModeSelection();
            BuildConfirmation();
            adBlocker = Overlay("Ad input blocker", .92f);
            var waiting = Label("Ad status", adBlocker.transform, Vector2.one * .5f, Vector2.zero,
                new Vector2(800, 90), 30, TextAnchor.MiddleCenter);
            Bind(waiting, "Trwa reklama…");
            adBlocker.SetActive(false);
            ApplySafeArea();
        }

        void BuildHud()
        {
            hud = Full("HUD", safe).gameObject;
            var bar = Box("Top Bar", hud.transform, new Vector2(.5f, 1), Vector2.zero, Vector2.zero, new Color(.03f, .05f, .08f, .8f));
            bar.rectTransform.anchorMin = new Vector2(0, 1); bar.rectTransform.anchorMax = Vector2.one;
            bar.rectTransform.pivot = new Vector2(.5f, 1); bar.rectTransform.sizeDelta = new Vector2(0, 140);
            bar.raycastTarget = false;
            hudBackground = bar.rectTransform;
            stats = Label("Stats", hud.transform, new Vector2(0, 1), new Vector2(25, -32), new Vector2(1150, 42), 26, TextAnchor.MiddleLeft);
            StretchHudText(stats, -32);
            ammo = Label("Ammo", hud.transform, new Vector2(0, 1), new Vector2(25, -77), new Vector2(1150, 35), 22, TextAnchor.MiddleLeft);
            StretchHudText(ammo, -77);
            pacingStatus = Label("Run phase", hud.transform, new Vector2(0, 1), new Vector2(25, -119), new Vector2(1150, 32), 20, TextAnchor.MiddleLeft);
            StretchHudText(pacingStatus, -119);
            Button("PAUZA", hud.transform, new Vector2(1, 1), new Vector2(-90, -50), new Vector2(130, 62), game.PauseRun);
            MoveStick = Stick("RUCH", hud.transform, new Vector2(0, 0), new Vector2(155, 235),
                UnityEngine.Device.Application.isMobilePlatform);
            AimStick = Stick("CEL I OGIEŃ", hud.transform, new Vector2(1, 0), new Vector2(-155, 235),
                UnityEngine.Device.Application.isMobilePlatform);
            reloadButton = Button("Przeładuj", hud.transform, new Vector2(1, 0), new Vector2(-370, 80), new Vector2(160, 65), game.Player.Reload);
            grenadeButton = Button("Granat", hud.transform, new Vector2(1, 0), new Vector2(-370, 165), new Vector2(160, 65), game.ThrowGrenade);
            automaticLabel = Label("Automatic fire", hud.transform, new Vector2(1, 0), new Vector2(-155, 265), new Vector2(285, 60), 21, TextAnchor.MiddleCenter);
            Bind(automaticLabel, "AUTO\nCEL I OGIEŃ");
            automaticLabel.color = Accent;
            RefreshControls();
            notice = Label("Notice", hud.transform, new Vector2(.5f, .75f), Vector2.zero, new Vector2(900, 50), 28, TextAnchor.MiddleCenter);
            damageFlash = Box("Damage Flash", safe, Vector2.one * .5f, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(damageFlash.rectTransform); damageFlash.raycastTarget = false;
            screenBackgrounds.Add(damageFlash.rectTransform);
            var enemyBars = gameObject.AddComponent<BiteBackEnemyHealthBars>();
            enemyBars.Initialize(game, (RectTransform)hud.transform);
        }

        void StretchHudText(Text text, float y)
        {
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(25, y - 21); rect.offsetMax = new Vector2(-175, y + 21);
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 17; text.resizeTextMaxSize = text.fontSize;
        }

        void BuildMenu()
        {
            menu = Panel("Main Menu");
            Transform card = Card(menu.transform, 1260, 700);
            TextAt(card, "MIASTO NALEŻY DO NICH. JESZCZE.", 60, 48, 690, 40, 21, Accent);
            TextAt(card, "BITE\nBACK", 55, 100, 680, 250, 104, Color.white, FontStyle.Bold);
            TextAt(card, "Przetrwaj kolejną ulicę.", 60, 355, 670, 55, 30, Muted);
            menuMoney = TextAt(card, "", 60, 440, 640, 60, 35, Gold);
            bestScore = TextAt(card, "", 60, 505, 640, 40, 24, Muted);
            equipped = TextAt(card, "", 60, 555, 650, 45, 24, Color.white);
            ButtonAt("GRAJ", card, 795, 90, 405, 78, ShowModeSelection, Accent);
            ButtonAt("ZBROJOWNIA", card, 795, 188, 405, 62, ShowArmory, Surface);
            ButtonAt("SKLEP", card, 795, 268, 405, 62, ShowShop, Accent);
            ButtonAt("USTAWIENIA", card, 795, 348, 405, 62, () => ShowOptions(menu), Surface);
            ButtonAt("JAK GRAĆ", card, 795, 428, 405, 62, () => SelectScreen(help), Surface);
            ButtonAt("CREDITSY", card, 795, 508, 405, 62, () => SelectScreen(credits), Surface);
            ButtonAt("WYJDŹ", card, 795, 588, 405, 62,
                () => Confirm("Zamknąć Bite Back?\nTwoje dolary i bronie są zapisane.", Quit), Surface);
            TextAt(card, "BITE BACK  /  " + Application.version, 60, 644, 640, 28, 17, Muted);
        }

        void BuildCredits()
        {
            credits = Panel("Credits");
            Transform card = Card(credits.transform, 1180, 770);
            TextAt(card, "CREDITSY", 50, 35, 1080, 70, 44, Color.white, FontStyle.Bold);

            TextAt(card, "AUTOR", 55, 132, 600, 32, 22, Accent, FontStyle.Bold);
            TextAt(card, "Bartosz Gmurkowski", 55, 176, 600, 62, 40, Color.white, FontStyle.Bold);
            ButtonAt("REPOZYTORIUM GITHUB", card, 55, 276, 530, 62,
                () => Application.OpenURL(CreditsRepositoryUrl), Accent);
            TextAt(card, CreditsRepositoryUrl, 55, 351, 600, 38, 21, Muted);

            var logoPanel = BoxAt("WSB Merito logo background", card, 700, 145, 425, 210, Color.white);
            logoPanel.raycastTarget = false;
            var logo = Resources.Load<Texture2D>("BiteBackCredits/WSBMeritoLogo");
            if (logo != null)
            {
                var picture = new GameObject("WSB Merito logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                picture.transform.SetParent(logoPanel.transform, false);
                picture.texture = logo;
                picture.raycastTarget = false;
                picture.color = Color.white;
                float fit = Mathf.Min(393f / logo.width, 178f / logo.height);
                var rect = picture.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(logo.width, logo.height) * fit;
            }
            else
            {
                var name = TextAt(logoPanel.transform, "WSB MERITO", 16, 75, 393, 60, 34, Ink, FontStyle.Bold);
                name.alignment = TextAnchor.MiddleCenter;
            }
            var projectLabel = TextAt(card, "PROJEKT STUDENCKI", 700, 380, 425, 38, 21, Muted);
            projectLabel.alignment = TextAnchor.MiddleCenter;

            TextAt(card, "MODELE I GRAFIKA • KENNEY", 55, 454, 520, 38, 24, Accent, FontStyle.Bold);
            TextAt(card, "Animated Characters Survivors • Blaster Kit\n" +
                "City Kit: Suburban, Commercial, Industrial, Roads\n" +
                "Car Kit • Mobile Controls • Fantasy UI Borders", 55, 508, 520, 85, 20, Color.white);
            TextAt(card, "ANIMACJE • KEVIN IGLESIAS", 635, 454, 490, 38, 24, Accent, FontStyle.Bold);
            TextAt(card, "Human Soldier Animations FREE\nZombie Monster Animations FREE",
                635, 508, 490, 85, 21, Color.white);
            ButtonAt("POWRÓT", card, 55, 680, 270, 60, ShowMenu, Surface, BiteBackUISound.Back);
            ButtonAt("ASSETY KENNEY", card, 55, 606, 320, 60,
                () => Application.OpenURL(CreditsKenneyUrl), Accent);
            ButtonAt("ANIMACJE KEVINA IGLESIAS", card, 635, 606, 490, 60,
                () => Application.OpenURL(CreditsAnimationsUrl), Accent);
        }

        void BuildArmory()
        {
            armory = Panel("Armory");
            Transform card = Card(armory.transform, 1260, 800);
            TextAt(card, "ZBROJOWNIA", 50, 35, 750, 70, 44, Color.white, FontStyle.Bold);
            armoryMoney = TextAt(card, "", 870, 48, 340, 45, 28, Gold);
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var weapon = game.settings.weapons[i];
                var tile = BoxAt("Weapon " + i, card, 50 + i * 390, 125, 370, 515, Surface);
                weaponStripes[i] = BoxAt("Selected stripe", tile.transform, 0, 0, 370, 5, Muted);
                weaponLevels[i] = TextAt(tile.transform, "", 24, 20, 322, 30, 20, Accent);
                TextAt(tile.transform, weapon.title, 24, 58, 322, 45, 28, Color.white, FontStyle.Bold);
                weaponCurrentStats[i] = TextAt(tile.transform, "", 24, 120, 322, 100, 22, Muted);
                weaponNextStats[i] = TextAt(tile.transform, "", 24, 235, 322, 80, 21, Gold);
                weaponButtons[i] = ButtonAt("", tile.transform, 24, 340, 322, 60, () => game.SelectWeapon(index), Surface);
                upgradeButtons[i] = ButtonAt("", tile.transform, 24, 417, 322, 66,
                    () => game.UpgradeWeapon(upgradeOffers[index]), Accent);
            }
            armoryHint = TextAt(card, "", 50, 660, 1160, 48, 22, Muted);
            ButtonAt("POWRÓT", card, 50, 730, 260, 58, ShowMenu, Surface, BiteBackUISound.Back);
            ButtonAt("GRAJ", card, 870, 730, 340, 58, ShowModeSelection, Accent);
        }

        void BuildOptions()
        {
            options = Panel("Options");
            Transform card = Card(options.transform, 1000, 840);
            TextAt(card, "USTAWIENIA", 50, 35, 900, 70, 44, Color.white, FontStyle.Bold);
            volumeText = TextAt(card, "", 60, 125, 880, 45, 28, Color.white);
            volumeSlider = MakeSlider(card, 60, 185, 880, 40);
            volumeSlider.SetValueWithoutNotify(game.Preferences.Volume);
            volumeSlider.onValueChanged.AddListener(value =>
            { game.Preferences.SetVolume(value); RefreshOptions(); menuAudio.PreviewVolume(); });
            TextAt(card, "Celowanie i strzelanie", 60, 260, 880, 45, 28, Color.white);
            fireManual = ButtonAt("RĘCZNE", card, 60, 320, 420, 65, () => SetFireMode(BiteBackFireMode.Manual), Surface);
            fireAutomatic = ButtonAt("AUTOMATYCZNE", card, 520, 320, 420, 65, () => SetFireMode(BiteBackFireMode.Automatic), Surface);
            fireModeHelp = TextAt(card, "", 60, 400, 880, 65, 22, Muted);
            TextAt(card, "Płynność gry", 60, 480, 880, 40, 28, Color.white);
            fps30 = ButtonAt("30 FPS", card, 60, 535, 260, 60, () => SetFPS(30), Surface);
            fps60 = ButtonAt("60 FPS", card, 340, 535, 260, 60, () => SetFPS(60), Surface);
            TextAt(card, "30 FPS: oszczędzanie baterii   •   60 FPS: płynniejszy ruch", 60, 610, 880, 35, 22, Muted);
            TextAt(card, "Język / Language", 60, 665, 370, 45, 28, Color.white);
            languageEN = ButtonAt("ENGLISH", card, 460, 665, 240, 55, () => SetLanguage(BiteBackLanguage.English), Surface);
            languagePL = ButtonAt("POLSKI", card, 720, 665, 220, 55, () => SetLanguage(BiteBackLanguage.Polish), Surface);
            ButtonAt("POWRÓT", card, 60, 755, 270, 60, CloseOptions, Surface, BiteBackUISound.Back);
            RefreshOptions();
        }

        void BuildHelp()
        {
            help = Panel("How To Play");
            Transform card = Card(help.transform, 1100, 710);
            TextAt(card, "JAK GRAĆ", 50, 35, 1000, 70, 44, Color.white, FontStyle.Bold);
            TextAt(card, "RUCH I WALKA", 55, 135, 990, 40, 24, Accent);
            TextAt(card, "Ruch: dotknij i przeciągnij po lewej stronie ekranu.\nRęczne: przeciągnij po prawej, aby celować i strzelać.\nAutomatyczne: broń sama celuje, strzela i przeładowuje.\nTryb wybierasz po GRAJ; zmienisz go też w ustawieniach.\nGranat pozostaje pod przyciskiem.", 55, 190, 990, 160, 25, Color.white);
            TextAt(card, "WYNIK I ROZWÓJ", 55, 365, 990, 40, 24, Accent);
            TextAt(card, "Każda horda trwa dłużej, a czas zwykłej pogoni maleje.\nZombie: zwykły • pomarańczowy biegacz • fioletowy twardziel.\nZabijaj zombie, łącz trafienia w serie i odkrywaj miasto.\n100 punktów = 1 dolar na bronie i ich trwałe ulepszenia.\nPo rundzie możesz podwoić dolary, oglądając reklamę.", 55, 415, 990, 130, 22, Color.white);
            TextAt(card, "PC: WASD; w trybie ręcznym także mysz   •   R: przeładuj   •   G: granat\nEsc: pauza / powrót", 55, 550, 990, 55, 20, Muted);
            ButtonAt("POWRÓT", card, 55, 635, 270, 55, ShowMenu, Surface, BiteBackUISound.Back);
        }

        void BuildPause()
        {
            pause = Panel("Pause");
            Transform card = Card(pause.transform, 720, 490);
            TextAt(card, "PAUZA", 50, 35, 620, 70, 46, Color.white, FontStyle.Bold);
            ButtonAt("WRÓĆ DO GRY", card, 60, 150, 600, 75, game.ResumeRun, Accent, BiteBackUISound.Confirm);
            ButtonAt("USTAWIENIA", card, 60, 250, 600, 65, () => ShowOptions(pause), Surface);
            ButtonAt("ZAKOŃCZ RUNDĘ", card, 60, 340, 600, 65,
                () => Confirm("Przerwać rundę?\nZa nieukończoną rundę nie otrzymasz dolarów.", game.ReturnToMenu), Danger);
        }

        void BuildResults()
        {
            results = Panel("Results");
            Transform card = Card(results.transform, 1000, 720);
            TextAt(card, "RUNDA ZAKOŃCZONA", 50, 28, 900, 65, 40, Color.white, FontStyle.Bold);
            resultScore = TextAt(card, "", 60, 102, 880, 80, 62, Gold, FontStyle.Bold);
            resultStats = TextAt(card, "", 60, 195, 880, 95, 26, Muted);
            resultReward = TextAt(card, "", 60, 310, 880, 45, 30, Accent);
            resultWallet = TextAt(card, "", 60, 362, 880, 40, 23, Color.white);
            rewardButton = ButtonAt("", card, 60, 427, 880, 78, game.WatchRewardAd, Accent);
            resultStatus = TextAt(card, "", 60, 517, 880, 65, 20, Muted);
            ButtonAt("JESZCZE RAZ", card, 60, 625, 425, 65, ShowModeSelection, Surface);
            ButtonAt("MENU", card, 515, 625, 425, 65, () => game.LeaveResults(false), Surface, BiteBackUISound.Back);
        }

        void BuildModeSelection()
        {
            modeSelection = Panel("Choose Controls");
            Transform card = Card(modeSelection.transform, 1100, 620);
            TextAt(card, "JAK CHCESZ GRAĆ?", 50, 30, 1000, 65, 42, Color.white, FontStyle.Bold);
            TextAt(card, "Wybierz sposób celowania i strzelania. Nagrody są takie same.", 55, 110, 990, 60, 24, Muted);

            var manual = BoxAt("Manual mode", card, 55, 185, 480, 275, Surface);
            manualModeStripe = BoxAt("Preferred mode", manual.transform, 0, 0, 480, 5, Muted);
            TextAt(manual.transform, "RĘCZNE", 24, 25, 432, 45, 30, Color.white, FontStyle.Bold);
            TextAt(manual.transform, "Ty celujesz i strzelasz,\nprzeciągając po prawej.\nNa PC: mysz.", 24, 85, 432, 100, 23, Muted);
            ButtonAt("GRAJ RĘCZNIE", manual.transform, 24, 200, 432, 55,
                () => StartWithMode(BiteBackFireMode.Manual), Accent, BiteBackUISound.Confirm);

            var automatic = BoxAt("Automatic mode", card, 565, 185, 480, 275, Surface);
            automaticModeStripe = BoxAt("Preferred mode", automatic.transform, 0, 0, 480, 5, Muted);
            TextAt(automatic.transform, "AUTOMATYCZNE", 24, 25, 432, 45, 30, Color.white, FontStyle.Bold);
            TextAt(automatic.transform, "Broń sama celuje, strzela\ni przeładowuje.\nTy sterujesz ruchem.", 24, 85, 432, 100, 23, Muted);
            ButtonAt("GRAJ AUTOMATYCZNIE", automatic.transform, 24, 200, 432, 55,
                () => StartWithMode(BiteBackFireMode.Automatic), Accent, BiteBackUISound.Confirm);

            modeSelectionHint = TextAt(card, "", 55, 480, 990, 50, 22, Muted);
            ButtonAt("ANULUJ", card, 55, 545, 270, 55, CloseModeSelection, Surface, BiteBackUISound.Back);
        }

        void ShowModeSelection()
        {
            if (game.Ads.IsShowing || game.IsTransitioning) return;
            if (activeScreen != menu && activeScreen != armory && activeScreen != results) return;
            if (game.State != PrototypeState.Menu && game.State != PrototypeState.Results) return;
            modeSelectionReturn = activeScreen;
            bool automatic = game.Preferences.AutomaticFire;
            manualModeStripe.color = automatic ? Muted : Accent;
            automaticModeStripe.color = automatic ? Accent : Muted;
            modeSelectionHint.text = L("Ostatnie ustawienie: ") + (automatic ? L("AUTOMATYCZNE") : L("RĘCZNE")) +
                L(". Granat w obu trybach uruchamiasz przyciskiem.");
            SelectScreen(modeSelection);
        }

        void CloseModeSelection()
        {
            if (activeScreen != modeSelection) return;
            GameObject previous = modeSelectionReturn;
            modeSelectionReturn = null;
            if (previous == results) { SelectScreen(results); RefreshResults(); }
            else if (previous == armory) ShowArmory();
            else ShowMenu();
        }

        void StartWithMode(BiteBackFireMode mode)
        {
            if (activeScreen != modeSelection || game.Ads.IsShowing || game.IsTransitioning) return;
            bool replay = modeSelectionReturn == results;
            if (game.State != (replay ? PrototypeState.Results : PrototypeState.Menu)) return;
            SetFireMode(mode);
            // Close before starting the round or ad, so queued clicks cannot start it twice.
            CloseModeSelection();
            if (replay) game.LeaveResults(true);
            else game.BeginRun();
        }

        void BuildConfirmation()
        {
            confirmation = Overlay("Confirmation", .8f);
            Transform card = Card(confirmation.transform, 780, 350);
            confirmationText = TextAt(card, "", 45, 35, 690, 145, 28, Color.white);
            ButtonAt(L("ANULUJ"), card, 45, 235, 330, 65, () => confirmation.SetActive(false), Surface, BiteBackUISound.Back);
            ButtonAt(L("TAK"), card, 405, 235, 330, 65, () =>
            {
                Action action = confirmed; confirmed = null; confirmation.SetActive(false); action?.Invoke();
            }, Danger, BiteBackUISound.Confirm);
            confirmation.SetActive(false);
        }

        void Confirm(string message, Action action)
        { confirmationText.text = L(message); confirmed = action; confirmation.SetActive(true); }

        void Quit()
        {
            game.SaveProfile();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ShowArmory() { SelectScreen(armory); RefreshMenu(); }
        void ShowOptions(GameObject returnTo) { optionsReturn = returnTo; SelectScreen(options); RefreshOptions(); }
        void CloseOptions()
        {
            game.Preferences.Save();
            if (optionsReturn == pause) ShowPause(); else ShowMenu();
        }
        void SetFPS(int value) { game.Preferences.SetFrameRate(value); RefreshOptions(); }
        void SetFireMode(BiteBackFireMode value)
        {
            game.Preferences.SetFireMode(value);
            game.Preferences.Save();
            game.AutoAim.Reset();
            ResetSticks();
            RefreshOptions();
            RefreshControls();
        }
        void RefreshOptions()
        {
            if (languagePL != null) languagePL.interactable = !BiteBackText.Polish;
            if (languageEN != null) languageEN.interactable = BiteBackText.Polish;
            volumeText.text = L("Głośność gry: ") + Mathf.RoundToInt(game.Preferences.Volume * 100) + "%";
            Caption(fps30, game.Preferences.FrameRate == 30 ? L("30 FPS  •  WYBRANE") : "30 FPS");
            Caption(fps60, game.Preferences.FrameRate == 60 ? L("60 FPS  •  WYBRANE") : "60 FPS");
            bool automatic = game.Preferences.AutomaticFire;
            Caption(fireManual, automatic ? L("RĘCZNE") : L("RĘCZNE  •  WYBRANE"));
            Caption(fireAutomatic, automatic ? L("AUTOMATYCZNE  •  WYBRANE") : L("AUTOMATYCZNE"));
            fireManual.interactable = automatic;
            fireAutomatic.interactable = !automatic;
            fireModeHelp.text = automatic ?
                L("Sterujesz ruchem. Broń wybiera zombie na ekranie, jeśli ma wolną linię strzału. Granat uruchamiasz przyciskiem.") :
                L("Ruch: przeciągnij po lewej stronie. Prawy joystick: cel i ogień. Na PC: WASD i mysz.");
        }

        void RefreshControls()
        {
            bool automatic = game.Preferences.AutomaticFire;
            AimStick.ResetStick();
            AimStick.gameObject.SetActive(!automatic);
            automaticLabel.gameObject.SetActive(automatic);
            float x = automatic ? -155 : -370;
            ((RectTransform)reloadButton.transform).anchoredPosition = new Vector2(x, 80);
            ((RectTransform)grenadeButton.transform).anchoredPosition = new Vector2(x, 165);
        }

        public void GoBack()
        {
            if (game.Ads.IsShowing || game.IsTransitioning) return;
            menuAudio.Play(BiteBackUISound.Back);
            if (confirmation.activeSelf) { confirmation.SetActive(false); return; }
            if (activeScreen == modeSelection) { CloseModeSelection(); return; }
            if (activeScreen == options) { CloseOptions(); return; }
            if (activeScreen == armory || activeScreen == shop || activeScreen == help || activeScreen == credits) { ShowMenu(); return; }
            if (game.IsPlaying) { game.PauseRun(); return; }
            if (game.State == PrototypeState.Paused) { game.ResumeRun(); return; }
            if (game.State == PrototypeState.Results) { game.LeaveResults(false); return; }
            Confirm(L("Zamknąć Bite Back?\nTwoje dolary i bronie są zapisane."), Quit);
        }

        public void ResetSticks() { if (MoveStick != null) MoveStick.ResetStick(); if (AimStick != null) AimStick.ResetStick(); }
        void SelectScreen(GameObject screen)
        {
            ResetSticks(); activeScreen = screen;
            foreach (var item in screens) item.SetActive(item == screen);
            hud.SetActive(screen == null);
            if (confirmation != null) confirmation.SetActive(false);
            damageFlash.color = Color.clear;
        }
        public void ShowMenu() { SelectScreen(menu); RefreshMenu(); }
        public void ShowPause() { SelectScreen(pause); }
        public void ShowRun() { RefreshControls(); SelectScreen(null); RefreshPacing(); notice.text = ""; nextRefresh = 0; }
        public void RefreshMenu()
        {
            menuMoney.text = L("PORTFEL   ") + game.Profile.money + " $";
            bestScore.text = L("Rekord: ") + game.Profile.bestScore + L(" pkt");
            equipped.text = L("Wyposażenie: ") + L(game.settings.weapons[game.Profile.selected].title) + "  •  " +
                L("Poziom ") + game.WeaponUpgrades.LevelOf(game.Profile, game.Profile.selected);
            armoryMoney.text = game.Profile.money + " $";
            for (int i = 0; i < 3; i++)
            {
                bool selected = game.Profile.selected == i;
                bool owned = game.Profile.unlocked[i];
                int unlockPrice = game.WeaponUnlockPrice(i);
                Caption(weaponButtons[i], owned ? (selected ? L("WYBRANA") : L("WYBIERZ")) : L("KUP ZA ") + unlockPrice + " $");
                weaponButtons[i].interactable = !selected && (owned || game.Profile.money >= unlockPrice);
                weaponStripes[i].color = selected ? Accent : Muted;
                var offer = game.WeaponUpgrades.Quote(game.Profile, i);
                upgradeOffers[i] = offer;
                var current = game.WeaponAtLevel(i, offer.Level);
                weaponLevels[i].text = owned ? L("ULEPSZENIA ") + offer.Level : L("ZABLOKOWANA");
                weaponCurrentStats[i].text = L("Obrażenia: ") + WeaponDamage(current) + L("\nMagazynek: ") + current.magazine +
                    L("\nPrzeładowanie: ") + current.reloadSeconds.ToString("0.00", BiteBackText.Culture) + " s";
                upgradeButtons[i].interactable = offer.State == BiteBackUpgradeState.Ready;
                if (!owned)
                {
                    weaponNextStats[i].text = L("Kup broń, aby ją ulepszać.\nKolejne poziomy są droższe.") +
                        (game.Profile.money < unlockPrice ? L("\nBrakuje ") + (unlockPrice - game.Profile.money) + " $" : "");
                    Caption(upgradeButtons[i], L("NAJPIERW KUP BROŃ"));
                }
                else if (offer.State == BiteBackUpgradeState.Maximum)
                {
                    weaponNextStats[i].text = L("Broń gotowa do walki!");
                    Caption(upgradeButtons[i], L("MAKSYMALNY POZIOM"));
                }
                else
                {
                    var next = game.WeaponAtLevel(i, offer.Level + 1);
                    weaponNextStats[i].text = L("Następne ulepszenie ") + (offer.Level + 1) +
                        L("\nObrażenia: ") + current.damage.ToString("0.#", BiteBackText.Culture) + " → " + next.damage.ToString("0.#", BiteBackText.Culture) +
                        (current.pellets > 1 ? L(" / śrut") : "") + L("\nPrzeład.: ") + current.reloadSeconds.ToString("0.00", BiteBackText.Culture) +
                        " → " + next.reloadSeconds.ToString("0.00", BiteBackText.Culture) + " s";
                    Caption(upgradeButtons[i], L("ULEPSZ ZA ") + offer.Cost + " $" +
                        (offer.State == BiteBackUpgradeState.NotEnoughMoney ? L("\nBrakuje ") + (offer.Cost - game.Profile.money) + " $" : ""));
                }
            }
            armoryHint.text = L("Ulepszaj dalej: koszty rosną, a przyrosty statystyk stopniowo maleją. Poziomy są trwałe.");
        }
        static string WeaponDamage(WeaponSpec weapon)
        { return weapon.damage.ToString("0.#", BiteBackText.Culture) + (weapon.pellets > 1 ? " × " + weapon.pellets : ""); }
        public void MenuMessage(string text, bool success = false)
        { armoryHint.text = L(text); menuAudio.Play(success ? BiteBackUISound.Confirm : BiteBackUISound.Error); }
        public void ShowResults() { resultMessage = ""; SelectScreen(results); RefreshResults(); }
        public void ResultMessage(string text) { resultMessage = text; }
        public void RefreshResults()
        {
            int seconds = (int)game.Score.Seconds;
            resultScore.text = game.Score.Total + L(" PKT");
            resultStats.text = "Zombie: " + game.Score.Kills + L("     Najlepsze combo: ×") + game.Score.BestCombo +
                L("\nCzas: ") + seconds / 60 + ":" + (seconds % 60).ToString("00") + L("     Dystans: ") + (int)game.Score.MaxDistance + " m";
            resultReward.text = L("Nagroda: +") + game.LastReward + " $" + (game.RewardBonusClaimed ? L("  +  bonus odebrany") : "");
            resultWallet.text = L("Portfel: ") + game.Profile.money + L(" $  •  Nagroda została zapisana");
            rewardButton.interactable = game.LastReward > 0 && !game.RewardBonusClaimed && game.Ads.RewardedReady && !game.IsTransitioning;
            Caption(rewardButton, game.RewardBonusClaimed ? L("BONUS ODEBRANY") : game.LastReward == 0 ? L("BRAK DOLARÓW DO PODWOJENIA") :
                L("OBEJRZYJ REKLAMĘ • PODWÓJ DOLARY\nDodatkowo +") + game.LastReward + " $");
            resultStatus.text = resultMessage.Length > 0 ? L(resultMessage) : game.LastReward == 0 ?
                L("Co 100 punktów otrzymujesz 1 dolara. Spróbuj kolejnej rundy.") :
                game.RewardBonusClaimed ? L("Bonus za tę rundę został już dodany do portfela.") : game.Ads.Status;
        }
        public void Notice(string text) { notice.text = L(text); noticeUntil = Time.time + 2.5f; }
        public void FlashDamage() { damageFlash.color = new Color(.9f, .05f, .03f, .25f); }

        void RefreshPacing()
        {
            var pacing = game.CurrentPacing;
            if (pacing.Phase == BiteBackRunPhase.Horde)
            {
                pacingStatus.text = L("HORDA ") + pacing.Wave + L(" • Pozostało ") + PacingTime(pacing.HordeRemaining) +
                    L(" • Czas hordy ") + PacingTime(pacing.HordeDuration);
                pacingStatus.color = new Color(1, .52f, .35f);
            }
            else
            {
                pacingStatus.text = L("Horda ") + pacing.Wave + L(" za ") + PacingTime(pacing.NextHordeIn) +
                    L(" • Potrwa ") + PacingTime(pacing.HordeDuration);
                pacingStatus.color = Muted;
            }
        }

        static string PacingTime(float seconds)
        {
            int total = (int)Math.Min(int.MaxValue, Math.Ceiling(Math.Max(0, (double)seconds)));
            return total / 60 + ":" + (total % 60).ToString("00");
        }

        void LateUpdate()
        {
            if (game == null) return;
            ApplySafeArea();
            bool busy = game.Ads.IsShowing || game.IsTransitioning;
            if (adBlocker.activeSelf != busy)
            {
                if (busy) ResetSticks();
                adBlocker.SetActive(busy);
            }
            Color flash = damageFlash.color;
            flash.a = Mathf.MoveTowards(flash.a, 0, Time.unscaledDeltaTime * 1.5f); damageFlash.color = flash;
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .15f;
            if (activeScreen == results) RefreshResults();
            if (activeScreen == shop) RefreshShop();
            if (!game.IsPlaying) return;
            RefreshPacing();
            int seconds = (int)game.Score.Seconds;
            stats.text = "HP " + game.Player.Health + L("/100    Punkty ") + game.Score.Total + "    Combo ×" + game.Score.Combo +
                "    " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "    " + (int)game.Score.MaxDistance + " m";
            ammo.text = (game.Player.Reloading ? L("Przeładowanie…") : L("Amunicja: ") + game.Player.Ammo + "/" + game.Player.Magazine) +
                L("    Granaty: ") + game.Grenades + (game.Player.BoostRemaining > 0 ? L("    Obrażenia ×1.5: ") + Mathf.CeilToInt(game.Player.BoostRemaining) + " s" : "");
            if (Time.time > noticeUntil) notice.text = "";
        }

        void ApplySafeArea()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Rect area = Screen.safeArea;
            area = Rect.MinMaxRect(Mathf.Clamp(area.xMin, 0, Screen.width), Mathf.Clamp(area.yMin, 0, Screen.height),
                Mathf.Clamp(area.xMax, 0, Screen.width), Mathf.Clamp(area.yMax, 0, Screen.height));
            if (area.width <= 0 || area.height <= 0) area = new Rect(0, 0, Screen.width, Screen.height);
            if (area == lastSafe && Screen.width == lastWidth && Screen.height == lastHeight && canvasRect.rect.size == lastCanvasSize) return;
            lastSafe = area; lastWidth = Screen.width; lastHeight = Screen.height;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            lastCanvasSize = canvasRect.rect.size;
            // Text, cards and controls stay in the safe area. Only their backgrounds
            // extend to the screen edges, in Canvas units rather than physical pixels.
            Vector2 lowerInset = new Vector2(area.xMin / Screen.width * lastCanvasSize.x,
                area.yMin / Screen.height * lastCanvasSize.y);
            Vector2 upperInset = new Vector2((Screen.width - area.xMax) / Screen.width * lastCanvasSize.x,
                (Screen.height - area.yMax) / Screen.height * lastCanvasSize.y);
            foreach (var background in screenBackgrounds)
            {
                background.offsetMin = -lowerInset;
                background.offsetMax = upperInset;
            }
            hudBackground.offsetMin = new Vector2(-lowerInset.x, -140);
            hudBackground.offsetMax = upperInset;
            foreach (var card in cards)
            {
                float scale = Mathf.Min(1, Mathf.Min((safe.rect.width - 30) / card.sizeDelta.x, (safe.rect.height - 30) / card.sizeDelta.y));
                card.localScale = Vector3.one * Mathf.Max(.1f, scale);
            }
            ResetSticks();
        }

        RectTransform Full(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); Stretch(r); return r;
        }
        static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        Image Box(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = pos; rect.sizeDelta = size;
            image.color = color;
            return image;
        }
        Image BoxAt(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var image = Box(name, parent, new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), color);
            image.rectTransform.pivot = new Vector2(0, 1); return image;
        }
        Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
            text.rectTransform.anchoredPosition = pos; text.rectTransform.sizeDelta = size;
            text.font = font; text.fontSize = fontSize; text.color = Color.white; text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }
        Text TextAt(Transform parent, string content, float x, float y, float width, float height, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var text = Label("Label", parent, new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), size, TextAnchor.UpperLeft);
            text.rectTransform.pivot = new Vector2(0, 1);
            Bind(text, content); text.color = color; text.fontStyle = style;
            return text;
        }
        UIButton Button(string caption, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Action clicked,
            Color? color = null, BiteBackUISound sound = BiteBackUISound.Click)
        {
            var image = Box(caption.Length == 0 ? "Button" : caption, parent, anchor, position, size, color ?? Accent);
            var button = image.gameObject.AddComponent<UIButton>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.85f, 1, .95f); colors.pressedColor = new Color(.6f, .8f, .75f);
            colors.disabledColor = new Color(.5f, .55f, .55f, .7f); button.colors = colors;
            var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
            button.onClick.AddListener(() =>
            {
                if (game.Ads.IsShowing || game.IsTransitioning || (game.Store != null && game.Store.CheckoutOpen)) return;
                menuAudio.Play(sound);
                clicked();
                if (game.Ads.IsShowing || AudioListener.pause) menuAudio.Stop();
            });
            var label = Label("Caption", image.transform, Vector2.one * .5f, Vector2.zero, size - Vector2.one * 20, 25, TextAnchor.MiddleCenter);
            label.color = (color ?? Accent) == Accent ? Ink : Color.white;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 25;
            label.fontStyle = FontStyle.Bold; Bind(label, caption);
            return button;
        }
        UIButton ButtonAt(string caption, Transform parent, float x, float y, float width, float height, Action clicked, Color color,
            BiteBackUISound sound = BiteBackUISound.Click)
        {
            var button = Button(caption, parent, new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), clicked, color, sound);
            ((RectTransform)button.transform).pivot = new Vector2(0, 1);
            return button;
        }
        static void Caption(UIButton button, string caption)
        { if (button != null) button.GetComponentInChildren<Text>().text = L(caption); }
        GameObject Overlay(string name, float alpha)
        {
            var panel = Full(name, safe);
            var image = Box("Screen Background", panel, Vector2.one * .5f, Vector2.zero, Vector2.zero, new Color(0, 0, 0, alpha));
            Stretch(image.rectTransform);
            screenBackgrounds.Add(image.rectTransform);
            return panel.gameObject;
        }
        GameObject Panel(string name) { var panel = Overlay(name, .63f); screens.Add(panel); return panel; }
        Transform Card(Transform parent, float width, float height)
        {
            var image = Box("Card", parent, Vector2.one * .5f, Vector2.zero, new Vector2(width, height), Ink);
            cards.Add(image.rectTransform); return image.transform;
        }
        Slider MakeSlider(Transform parent, float x, float y, float width, float height)
        {
            var background = BoxAt("Volume slider", parent, x, y, width, height, Surface);
            var slider = background.gameObject.AddComponent<Slider>();
            var handleArea = Full("Handle area", background.transform);
            handleArea.offsetMin = new Vector2(15, 0); handleArea.offsetMax = new Vector2(-15, 0);
            var handle = Box("Handle", handleArea, new Vector2(0, .5f), Vector2.zero, new Vector2(30, height + 10), Accent);
            slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.minValue = 0; slider.maxValue = 1; slider.wholeNumbers = false;
            var navigation = slider.navigation; navigation.mode = Navigation.Mode.None; slider.navigation = navigation;
            return slider;
        }
        BiteBackStick Stick(string title, Transform parent, Vector2 anchor, Vector2 position, bool floating = false)
        {
            RectTransform touchZone = null;
            if (floating)
            {
                bool rightSide = anchor.x > .5f;
                var area = Box(rightSide ? "Aim touch area" : "Movement touch area", parent,
                    Vector2.zero, Vector2.zero, Vector2.zero, Color.clear);
                touchZone = area.rectTransform;
                touchZone.anchorMin = new Vector2(rightSide ? .5f : 0, 0);
                touchZone.anchorMax = new Vector2(rightSide ? 1 : .5f, 1);
                touchZone.offsetMin = Vector2.zero; touchZone.offsetMax = new Vector2(0, -156);
                // Both zones stay below buttons in raycast order. A button press must
                // not also start moving or shooting, even inside the right touch zone.
                touchZone.SetAsFirstSibling();
                parent = touchZone;
            }
            var background = Box(title, parent, anchor, position, new Vector2(220, 220), new Color(.65f, .8f, .85f, .35f));
            background.sprite = circle;
            background.raycastTarget = !floating;
            var handle = Box("Handle", background.transform, Vector2.one * .5f, Vector2.zero, new Vector2(82, 82), Accent);
            handle.sprite = circle; handle.raycastTarget = false;
            var label = Label(title, background.transform, new Vector2(.5f, 0), new Vector2(0, -26), new Vector2(250, 40), 22, TextAnchor.MiddleCenter);
            Bind(label, title);
            var stick = (floating ? touchZone.gameObject : background.gameObject).AddComponent<BiteBackStick>();
            stick.handle = handle.rectTransform;
            if (floating) stick.ConfigureFloating(background.rectTransform);
            return stick;
        }
        Sprite MakeCircle()
        {
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float distance = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - distance)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.one * .5f);
        }
        void OnDestroy() { if (circle != null) { Destroy(circle.texture); Destroy(circle); } }
    }
}
