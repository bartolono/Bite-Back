using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace BiteBack.Prototype
{
    public sealed class BiteBackUI : MonoBehaviour
    {
        BiteBackGame game;
        Font font;
        RectTransform safe;
        GameObject menu, results, pause, hud;
        Text stats, ammo, notice, menuMoney, menuHint, resultText;
        Text[] weaponLabels = new Text[3];
        Image damageFlash;
        Sprite circle;
        float nextRefresh, noticeUntil;
        Rect lastSafe;
        int lastWidth, lastHeight;
        public BiteBackStick MoveStick { get; private set; }
        public BiteBackStick AimStick { get; private set; }
        static readonly Color Ink = new Color(.06f, .09f, .13f, .98f);
        static readonly Color Accent = new Color(.08f, .55f, .53f, 1);

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            safe = Full("Safe Area", canvasObject.transform);
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.transform.SetParent(transform);
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            circle = MakeCircle();
            hud = Full("HUD", safe).gameObject;
            var bar = Box("Top Bar", hud.transform, new Vector2(.5f, 1), Vector2.zero, new Vector2(1600, 85), new Color(.03f, .05f, .08f, .8f));
            bar.rectTransform.pivot = new Vector2(.5f, 1); bar.raycastTarget = false;
            stats = Label("Stats", hud.transform, new Vector2(0, 1), new Vector2(25, -28), new Vector2(1150, 45), 27, TextAnchor.MiddleLeft);
            stats.rectTransform.pivot = new Vector2(0, .5f);
            ammo = Label("Ammo", hud.transform, new Vector2(0, 1), new Vector2(25, -72), new Vector2(1200, 35), 22, TextAnchor.MiddleLeft);
            ammo.rectTransform.pivot = new Vector2(0, .5f);
            Button("Pauza", hud.transform, new Vector2(1, 1), new Vector2(-85, -42), new Vector2(125, 55), game.PauseRun);
            MoveStick = Stick("RUCH", hud.transform, new Vector2(0, 0), new Vector2(155, 150));
            AimStick = Stick("CEL I OGIEN", hud.transform, new Vector2(1, 0), new Vector2(-155, 150));
            Button("Przeladuj", hud.transform, new Vector2(1, 0), new Vector2(-370, 80), new Vector2(160, 65), game.Player.Reload);
            Button("Granat", hud.transform, new Vector2(1, 0), new Vector2(-370, 165), new Vector2(160, 65), game.ThrowGrenade);
            notice = Label("Notice", hud.transform, new Vector2(.5f, .75f), Vector2.zero, new Vector2(900, 50), 28, TextAnchor.MiddleCenter);
            damageFlash = Box("Damage Flash", safe, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, Color.clear);
            Stretch(damageFlash.rectTransform); damageFlash.raycastTarget = false;

            menu = Panel("Main Menu");
            var menuCard = Card(menu.transform, new Vector2(850, 550));
            TextAt(menuCard, "BITE BACK", -55, 44);
            TextAt(menuCard, "Przetrwaj w miescie opanowanym przez zombie", -110, 23);
            menuMoney = TextAt(menuCard, "", -170, 25);
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                weaponLabels[i] = Button("", menuCard, new Vector2(.5f, 1), new Vector2((i - 1) * 260, -260),
                    new Vector2(240, 90), () => game.SelectWeapon(index));
            }
            Button("GRAJ", menuCard, new Vector2(.5f, 1), new Vector2(0, -365), new Vector2(400, 72), game.BeginRun);
            menuHint = TextAt(menuCard, "Lewy joystick: ruch   |   Prawy joystick: cel i ogien\nPC: WASD + mysz, R przeladowanie, G granat, Esc pauza", -465, 21);

            pause = Panel("Pause");
            var pauseCard = Card(pause.transform, new Vector2(660, 370));
            TextAt(pauseCard, "PAUZA", -55, 40);
            Button("Wroc do gry", pauseCard, new Vector2(.5f, 1), new Vector2(0, -155), new Vector2(380, 65), game.ResumeRun);
            Button("Przerwij runde", pauseCard, new Vector2(.5f, 1), new Vector2(0, -250), new Vector2(380, 65), game.ReturnToMenu);
            TextAt(pauseCard, "Przerwana runda nie daje nagrody.", -325, 20);

            results = Panel("Results");
            var resultsCard = Card(results.transform, new Vector2(800, 580));
            TextAt(resultsCard, "KONIEC RUNDY", -55, 40);
            resultText = TextAt(resultsCard, "", -245, 28);
            resultText.rectTransform.sizeDelta = new Vector2(740, 270);
            Button("Jeszcze raz", resultsCard, new Vector2(.5f, 1), new Vector2(-180, -480), new Vector2(320, 70), game.BeginRun);
            Button("Menu i bronie", resultsCard, new Vector2(.5f, 1), new Vector2(180, -480), new Vector2(320, 70), game.ReturnToMenu);
            ApplySafeArea();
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
        Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
            text.rectTransform.anchoredPosition = pos; text.rectTransform.sizeDelta = size;
            text.font = font; text.fontSize = fontSize; text.color = Color.white; text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
        Text TextAt(Transform parent, string content, float y, int fontSize)
        {
            var label = Label(content, parent, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(800, 75), fontSize, TextAnchor.MiddleCenter);
            label.text = content; return label;
        }
        Text Button(string caption, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Action clicked)
        {
            var image = Box(caption, parent, anchor, position, size, Accent);
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(.8f, 1, 1); colors.pressedColor = new Color(.5f, .7f, .7f); button.colors = colors;
            var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
            button.onClick.AddListener(() => clicked());
            var label = Label(caption + " text", image.transform, new Vector2(.5f, .5f), Vector2.zero, size - Vector2.one * 12, 25, TextAnchor.MiddleCenter);
            label.text = caption; return label;
        }
        GameObject Panel(string name)
        {
            var image = Box(name, safe, Vector2.one * .5f, Vector2.zero, Vector2.zero, new Color(0, 0, 0, .65f));
            Stretch(image.rectTransform); return image.gameObject;
        }
        Transform Card(Transform parent, Vector2 size)
        { return Box("Panel", parent, Vector2.one * .5f, Vector2.zero, size, Ink).transform; }
        BiteBackStick Stick(string title, Transform parent, Vector2 anchor, Vector2 position)
        {
            var background = Box(title, parent, anchor, position, new Vector2(220, 220), new Color(.65f, .8f, .85f, .35f));
            background.sprite = circle;
            var handle = Box("Handle", background.transform, Vector2.one * .5f, Vector2.zero, new Vector2(82, 82), new Color(.25f, .85f, .8f, .9f));
            handle.sprite = circle; handle.raycastTarget = false;
            var label = Label(title, background.transform, new Vector2(.5f, 0), new Vector2(0, -26), new Vector2(250, 40), 22, TextAnchor.MiddleCenter);
            label.text = title;
            var stick = background.gameObject.AddComponent<BiteBackStick>(); stick.handle = handle.rectTransform;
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
        public void ResetSticks() { MoveStick.ResetStick(); AimStick.ResetStick(); }
        void SelectScreen(GameObject screen)
        {
            ResetSticks();
            menu.SetActive(screen == menu); pause.SetActive(screen == pause); results.SetActive(screen == results);
            hud.SetActive(screen == null);
            damageFlash.color = Color.clear;
        }
        public void ShowMenu() { SelectScreen(menu); RefreshMenu(); }
        public void ShowPause() { SelectScreen(pause); }
        public void ShowRun() { SelectScreen(null); notice.text = ""; nextRefresh = 0; }
        public void RefreshMenu()
        {
            menuMoney.text = "Dolary: " + game.Profile.money + " $     Rekord: " + game.Profile.bestScore;
            for (int i = 0; i < 3; i++)
            {
                var weapon = game.settings.weapons[i];
                weaponLabels[i].text = weapon.title + "\n" + (game.Profile.unlocked[i] ? (game.Profile.selected == i ? "WYBRANA" : "Wybierz") : "Odblokuj: " + weapon.price + " $");
            }
            MenuMessage("Lewy joystick: ruch   |   Prawy joystick: cel i ogien\nPC: WASD + mysz, R przeladowanie, G granat, Esc pauza");
        }
        public void MenuMessage(string text) { menuHint.text = text; }
        public void ShowResults()
        {
            SelectScreen(results);
            int seconds = (int)game.Score.Seconds;
            resultText.text = "Wynik: " + game.Score.Total + " pkt\nZombie: " + game.Score.Kills + "     Najlepsze combo: x" + game.Score.BestCombo +
                "\nCzas: " + (seconds / 60) + ":" + (seconds % 60).ToString("00") + "     Dystans: " + (int)game.Score.MaxDistance + " m" +
                "\n\nNagroda: +" + game.LastReward + " $\nPortfel: " + game.Profile.money + " $";
        }
        public void Notice(string text) { notice.text = text; noticeUntil = Time.time + 2.5f; }
        public void FlashDamage() { damageFlash.color = new Color(.9f, .05f, .03f, .25f); }
        void LateUpdate()
        {
            if (game == null) return;
            ApplySafeArea();
            Color flash = damageFlash.color;
            flash.a = Mathf.MoveTowards(flash.a, 0, Time.unscaledDeltaTime * 1.5f); damageFlash.color = flash;
            if (!game.IsPlaying || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .1f;
            int seconds = (int)game.Score.Seconds;
            stats.text = "HP " + game.Player.Health + " / 100     Punkty " + game.Score.Total + "     Combo x" + game.Score.Combo +
                "     " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "     " + (int)game.Score.MaxDistance + " m";
            ammo.text = (game.Player.Reloading ? "Przeladowanie..." : "Amunicja: " + game.Player.Ammo + "/" + game.Player.Magazine) +
                "     Granaty: " + game.Grenades + (game.Player.BoostRemaining > 0 ? "     Obrazenia x1.5: " + Mathf.CeilToInt(game.Player.BoostRemaining) + " s" : "");
            if (Time.time > noticeUntil) notice.text = "";
        }
        void ApplySafeArea()
        {
            Rect area = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0 || (area == lastSafe && Screen.width == lastWidth && Screen.height == lastHeight)) return;
            lastSafe = area; lastWidth = Screen.width; lastHeight = Screen.height;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }
        void OnDestroy()
        { if (circle != null) { Destroy(circle.texture); Destroy(circle); } }
    }
}
