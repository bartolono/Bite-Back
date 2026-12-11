using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    // Follow the camera after BiteBackGame.LateUpdate. All bars share the existing HUD Canvas.
    [DefaultExecutionOrder(100)]
    public sealed class BiteBackEnemyHealthBars : MonoBehaviour
    {
        sealed class Bar
        {
            public BiteBackZombie Enemy;
            public Image Background, Fill;
            public RectTransform Rect, FillRect;
            public int SpawnRevision = -1;
            public float Width;
            public Color Tint;
        }

        const float Height = 10, Padding = 3;
        BiteBackGame game;
        RectTransform layer;
        Bar[] bars;

        public void Initialize(BiteBackGame owner, RectTransform hud)
        {
            game = owner;
            var root = new GameObject("Enemy Health Bars", typeof(RectTransform), typeof(CanvasGroup));
            layer = root.GetComponent<RectTransform>();
            layer.SetParent(hud, false);
            layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            // Draw over the HUD without moving anchors or intercepting its touch input.
            layer.SetAsLastSibling();
            var group = root.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            bars = new Bar[game.Zombies.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                var background = Image("Zombie HP " + i, layer);
                var rect = background.rectTransform;
                rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
                rect.pivot = Vector2.one * .5f;
                var fill = Image("Remaining health", rect);
                fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new Vector2(0, .5f);
                fill.rectTransform.pivot = new Vector2(0, .5f);
                fill.rectTransform.anchoredPosition = new Vector2(Padding, 0);
                bars[i] = new Bar { Enemy = game.Zombies[i], Background = background, Fill = fill,
                    Rect = rect, FillRect = fill.rectTransform };
                background.gameObject.SetActive(false);
            }
            root.SetActive(false);
        }

        void LateUpdate()
        {
            if (game == null || layer == null || bars == null) return;
            var camera = game.sceneCamera;
            bool show = game.IsPlaying && camera != null && camera.isActiveAndEnabled &&
                !game.Ads.IsShowing && !game.IsTransitioning;
            if (layer.gameObject.activeSelf != show) layer.gameObject.SetActive(show);
            if (!show) { HideAll(); return; }
            var area = layer.rect;
            double gameTime = Time.time;
            foreach (var bar in bars)
            {
                var enemy = bar.Enemy;
                var frame = enemy != null && enemy.IsAlive ? enemy.GetHealthBarFrame(gameTime) : default(BiteBackHealthBarFrame);
                if (!frame.Visible)
                { SetVisible(bar, false); continue; }
                if (bar.SpawnRevision != enemy.SpawnRevision)
                {
                    bar.SpawnRevision = enemy.SpawnRevision;
                    bar.Width = enemy.Type == BiteBackZombieType.Brute ? 78 : 64;
                    bar.Rect.sizeDelta = new Vector2(bar.Width, Height);
                    bar.Tint = enemy.Type == BiteBackZombieType.Runner ? new Color(1, .6f, .22f) :
                        enemy.Type == BiteBackZombieType.Brute ? new Color(.73f, .43f, 1) : new Color(.28f, .85f, .66f);
                }
                Vector3 world = enemy.transform.position + Vector3.up * (enemy.ExpectedVisualHeight + .24f);
                Vector3 screen = camera.WorldToScreenPoint(world);
                Vector3 bodyScreen = camera.WorldToScreenPoint(BodyPoint(enemy));
                Vector2 local;
                // Visibility follows the camera, not buildings or UI rectangles.
                if (bodyScreen.z < camera.nearClipPlane || bodyScreen.z > camera.farClipPlane ||
                    !camera.pixelRect.Contains(new Vector2(bodyScreen.x, bodyScreen.y)) ||
                    !RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, new Vector2(screen.x, screen.y), null, out local))
                { SetVisible(bar, false); continue; }
                float x, y;
                if (!BiteBackHealthBarPlacement.TryPlace(local.x, local.y, bar.Width, Height,
                    area.xMin, area.yMin, area.xMax, area.yMax, out x, out y))
                { SetVisible(bar, false); continue; }
                local = new Vector2(x, y);
                bar.Rect.anchoredPosition = local;
                bar.FillRect.sizeDelta = new Vector2((bar.Width - Padding * 2) * frame.Fraction, Height - 4);
                bar.Background.color = new Color(.025f, .035f, .045f, .9f * frame.Alpha);
                Color tint = bar.Tint; tint.a = frame.Alpha; bar.Fill.color = tint;
                SetVisible(bar, true);
            }
        }

        static Vector3 BodyPoint(BiteBackZombie enemy)
        { return enemy.transform.position + Vector3.up * (enemy.ExpectedVisualHeight * .7f); }

        void HideAll()
        {
            foreach (var bar in bars) SetVisible(bar, false);
        }
        static void SetVisible(Bar bar, bool value)
        { if (bar.Background.gameObject.activeSelf != value) bar.Background.gameObject.SetActive(value); }

        static Image Image(string name, Transform parent)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            return image;
        }

        void OnDisable()
        { if (layer != null) layer.gameObject.SetActive(false); }
    }
}
