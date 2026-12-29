using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackUI
    {
        const float HudHeight = 148;
        Image healthFill, hordeFill, reloadFill;
        Text healthCaption, grenadeCaption, reloadCaption;
        int shownHealth = -1, shownGrenades = -1, shownReloadTenths = -1;
        BiteBackLanguage shownHudLanguage;
        static readonly Color EmptyControl = new Color(.26f, .29f, .32f, 1);

        void BuildHud()
        {
            hud = Full("HUD", safe).gameObject;
            var bar = Box("Top Bar", hud.transform, new Vector2(.5f, 1), Vector2.zero, Vector2.zero,
                new Color(.03f, .05f, .08f, .82f));
            bar.rectTransform.anchorMin = new Vector2(0, 1); bar.rectTransform.anchorMax = Vector2.one;
            bar.rectTransform.pivot = new Vector2(.5f, 1); bar.rectTransform.sizeDelta = new Vector2(0, HudHeight);
            bar.raycastTarget = false; hudBackground = bar.rectTransform;

            var healthTrack = BoxAt("Player health", hud.transform, 25, 24, 340, 32, EmptyControl);
            healthTrack.raycastTarget = false;
            healthFill = ProgressFill("Health fill", healthTrack.transform, Accent);
            healthCaption = Label("Health value", healthTrack.transform, Vector2.one * .5f, Vector2.zero,
                new Vector2(320, 30), 19, TextAnchor.MiddleCenter);
            ReadableBarCaption(healthCaption);

            stats = Label("Stats", hud.transform, new Vector2(0, 1), Vector2.zero, Vector2.zero, 24, TextAnchor.MiddleLeft);
            StretchHudText(stats, -40, 390, 125);
            ammo = Label("Ammo", hud.transform, new Vector2(0, 1), Vector2.zero, Vector2.zero, 22, TextAnchor.MiddleLeft);
            StretchHudText(ammo, -81, 25, 125);
            pacingStatus = Label("Run phase", hud.transform, new Vector2(0, 1), Vector2.zero, Vector2.zero, 19, TextAnchor.MiddleLeft);
            StretchHudText(pacingStatus, -111, 25, 125);
            var hordeTrack = Box("Horde countdown", hud.transform, Vector2.zero, Vector2.zero, Vector2.zero, EmptyControl);
            var trackRect = hordeTrack.rectTransform;
            trackRect.anchorMin = new Vector2(0, 1); trackRect.anchorMax = Vector2.one;
            trackRect.offsetMin = new Vector2(25, -140); trackRect.offsetMax = new Vector2(-25, -129);
            hordeTrack.raycastTarget = false;
            hordeFill = ProgressFill("Horde fill", hordeTrack.transform, Gold);

            var pauseButton = Button("", hud.transform, new Vector2(1, 1), new Vector2(-65, -48),
                new Vector2(80, 72), game.PauseRun, Surface);
            pauseButton.name = "Pause";
            for (int i = 0; i < 2; i++)
            {
                var line = Box("Pause icon " + i, pauseButton.transform, Vector2.one * .5f,
                    new Vector2(i == 0 ? -9 : 9, 0), new Vector2(9, 28), Color.white);
                line.raycastTarget = false;
            }

            MoveStick = Stick("RUCH", hud.transform, new Vector2(0, 0), new Vector2(155, 235),
                UnityEngine.Device.Application.isMobilePlatform);
            AimStick = Stick("CEL I OGIEŃ", hud.transform, new Vector2(1, 0), new Vector2(-155, 235),
                UnityEngine.Device.Application.isMobilePlatform);
            reloadButton = Button("Przeładuj", hud.transform, new Vector2(1, 0), new Vector2(-370, 80),
                new Vector2(160, 65), game.Player.Reload, EmptyControl);
            reloadFill = ProgressFill("Reload progress", reloadButton.transform, Accent);
            reloadFill.transform.SetAsFirstSibling();
            reloadCaption = reloadButton.GetComponentInChildren<Text>();
            ReadableBarCaption(reloadCaption);
            grenadeButton = Button("Granat", hud.transform, new Vector2(1, 0), new Vector2(-370, 165),
                new Vector2(160, 65), game.ThrowGrenade);
            grenadeCaption = grenadeButton.GetComponentInChildren<Text>();
            automaticLabel = Label("Automatic fire", hud.transform, new Vector2(1, 0), new Vector2(-155, 265),
                new Vector2(285, 60), 21, TextAnchor.MiddleCenter);
            Bind(automaticLabel, "AUTO\nCEL I OGIEŃ"); automaticLabel.color = Accent;
            RefreshControls();
            notice = Label("Notice", hud.transform, new Vector2(.5f, .75f), Vector2.zero, new Vector2(900, 50), 28, TextAnchor.MiddleCenter);
            damageFlash = Box("Damage Flash", safe, Vector2.one * .5f, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(damageFlash.rectTransform); damageFlash.raycastTarget = false;
            screenBackgrounds.Add(damageFlash.rectTransform);
            gameObject.AddComponent<BiteBackEnemyHealthBars>().Initialize(game, (RectTransform)hud.transform);
        }

        void StretchHudText(Text text, float y, float left, float right)
        {
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one * .5f;
            rect.offsetMin = new Vector2(left, y - 16); rect.offsetMax = new Vector2(-right, y + 16);
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 17; text.resizeTextMaxSize = text.fontSize;
        }

        Image ProgressFill(string name, Transform parent, Color color)
        {
            var fill = Box(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, color);
            Stretch(fill.rectTransform); fill.raycastTarget = false;
            return fill;
        }

        static void SetProgress(Image image, float progress)
        {
            // A stretched rectangle also works without a sprite (Image.Type.Filled does not).
            image.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1);
        }

        static void ReadableBarCaption(Text text)
        {
            text.color = Color.white; text.fontStyle = FontStyle.Bold;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .8f); outline.effectDistance = new Vector2(1, -1);
        }

        void RefreshHudBars(bool force = false)
        {
            bool languageChanged = force || shownHudLanguage != BiteBackText.Language;
            shownHudLanguage = BiteBackText.Language;
            int health = game.Player.Health;
            SetProgress(healthFill, BiteBackHudProgress.Fraction(health, 100));
            healthFill.color = health <= 25 ? new Color(.94f, .28f, .22f) : health <= 50 ? Gold : Accent;
            if (health != shownHealth || languageChanged)
            {
                shownHealth = health;
                healthCaption.text = L("ZDROWIE ") + health + " / 100";
            }

            bool hasGrenades = game.Grenades > 0;
            grenadeButton.interactable = hasGrenades;
            ((Image)grenadeButton.targetGraphic).color = hasGrenades ? Accent : EmptyControl;
            grenadeCaption.color = hasGrenades ? Ink : Muted;
            if (shownGrenades != game.Grenades || languageChanged)
            {
                shownGrenades = game.Grenades;
                grenadeCaption.text = L("Granat") + " ×" + shownGrenades;
            }

            bool reloading = game.Player.Reloading;
            reloadButton.interactable = !reloading;
            SetProgress(reloadFill, game.Player.ReloadProgress);
            int tenths = reloading ? Mathf.CeilToInt(game.Player.ReloadRemaining * 10) : -2;
            if (shownReloadTenths != tenths || languageChanged)
            {
                shownReloadTenths = tenths;
                reloadCaption.text = reloading ? L("Przeładowanie") + "\n" +
                    (tenths / 10f).ToString("0.0", BiteBackText.Culture) + " s" : L("Przeładuj");
            }

            SetProgress(hordeFill, BiteBackHudProgress.Horde(game.CurrentPacing));
            hordeFill.color = game.CurrentPacing.Phase == BiteBackRunPhase.Horde
                ? new Color(1, .34f, .22f) : Gold;
        }
    }
}
