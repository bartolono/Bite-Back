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
            public float Width, NextSightCheck;
            public Color Tint;
            public bool HasSight;
        }

        const float Height = 10, Padding = 3, HudGap = 6, SightInterval = .12f;
        BiteBackGame game;
        RectTransform layer, topHud;
        RectTransform[] controls;
        Rect[] controlAreas;
        bool[] controlActive;
        readonly Vector3[] corners = new Vector3[4];
        Bar[] bars;

        public void Initialize(BiteBackGame owner, RectTransform hud, RectTransform topPanel,
            RectTransform[] protectedControls)
        {
            game = owner;
            topHud = topPanel;
            controls = protectedControls;
            controlAreas = new Rect[controls.Length];
            controlActive = new bool[controls.Length];
            var root = new GameObject("Enemy Health Bars", typeof(RectTransform), typeof(CanvasGroup));
            layer = root.GetComponent<RectTransform>();
            layer.SetParent(hud, false);
            layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            layer.SetAsFirstSibling();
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
            CacheControlAreas();
            var area = layer.rect;
            float top = topHud != null && topHud.gameObject.activeInHierarchy
                ? Mathf.Min(area.yMax, LocalRect(topHud).yMin - HudGap) : area.yMax;
            double gameTime = Time.time;
            float realTime = Time.unscaledTime;
            foreach (var bar in bars)
            {
                var enemy = bar.Enemy;
                var frame = enemy != null && enemy.IsAlive ? enemy.GetHealthBarFrame(gameTime) : default(BiteBackHealthBarFrame);
                if (!frame.Visible)
                { SetVisible(bar, false); bar.NextSightCheck = 0; continue; }
                if (bar.SpawnRevision != enemy.SpawnRevision)
                {
                    bar.SpawnRevision = enemy.SpawnRevision;
                    bar.NextSightCheck = 0;
                    bar.Width = enemy.Type == BiteBackZombieType.Brute ? 78 : 64;
                    bar.Rect.sizeDelta = new Vector2(bar.Width, Height);
                    bar.Tint = enemy.Type == BiteBackZombieType.Runner ? new Color(1, .6f, .22f) :
                        enemy.Type == BiteBackZombieType.Brute ? new Color(.73f, .43f, 1) : new Color(.28f, .85f, .66f);
                }
                Vector3 world = enemy.transform.position + Vector3.up * (enemy.ExpectedVisualHeight + .24f);
                Vector3 screen = camera.WorldToScreenPoint(world);
                Vector3 bodyScreen = camera.WorldToScreenPoint(BodyPoint(enemy));
                Vector2 local;
                // The body can remain visible while the bar's head anchor is already above the screen.
                if (bodyScreen.z < camera.nearClipPlane || bodyScreen.z > camera.farClipPlane ||
                    !camera.pixelRect.Contains(new Vector2(bodyScreen.x, bodyScreen.y)) ||
                    !RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, new Vector2(screen.x, screen.y), null, out local))
                { SetVisible(bar, false); bar.NextSightCheck = 0; continue; }
                float x, y;
                if (!BiteBackHealthBarPlacement.TryPlace(local.x, local.y, bar.Width, Height,
                    area.xMin, area.yMin, area.xMax, top, out x, out y))
                { SetVisible(bar, false); bar.NextSightCheck = 0; continue; }
                local = new Vector2(x, y);
                var bounds = new Rect(local.x - bar.Width * .5f, local.y - Height * .5f, bar.Width, Height);
                if (OverlapsControl(bounds))
                { SetVisible(bar, false); bar.NextSightCheck = 0; continue; }
                if (realTime >= bar.NextSightCheck)
                {
                    bar.HasSight = HasLineOfSight(camera, enemy);
                    bar.NextSightCheck = realTime + SightInterval;
                }
                if (!bar.HasSight) { SetVisible(bar, false); continue; }
                bar.Rect.anchoredPosition = local;
                bar.FillRect.sizeDelta = new Vector2((bar.Width - Padding * 2) * frame.Fraction, Height - 4);
                bar.Background.color = new Color(.025f, .035f, .045f, .9f * frame.Alpha);
                Color tint = bar.Tint; tint.a = frame.Alpha; bar.Fill.color = tint;
                SetVisible(bar, true);
            }
        }

        void CacheControlAreas()
        {
            for (int i = 0; i < controls.Length; i++)
            {
                var rect = controls[i];
                controlActive[i] = rect != null && rect.gameObject.activeInHierarchy;
                if (!controlActive[i]) continue;
                controlAreas[i] = LocalRect(rect);
            }
        }

        Rect LocalRect(RectTransform rect)
        {
            rect.GetWorldCorners(corners);
            var a = layer.InverseTransformPoint(corners[0]);
            var b = layer.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y),
                Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        bool OverlapsControl(Rect bounds)
        {
            for (int i = 0; i < controlAreas.Length; i++)
                if (controlActive[i] && controlAreas[i].Overlaps(bounds)) return true;
            return false;
        }

        static Vector3 BodyPoint(BiteBackZombie enemy)
        { return enemy.transform.position + Vector3.up * (enemy.ExpectedVisualHeight * .7f); }

        static bool HasLineOfSight(Camera camera, BiteBackZombie enemy)
        {
            Vector3 point = BodyPoint(enemy);
            // ScreenPointToRay also gives the correct parallel ray for the isometric orthographic camera.
            Ray ray = camera.ScreenPointToRay(camera.WorldToScreenPoint(point));
            float distance = Vector3.Distance(ray.origin, point);
            RaycastHit hit;
            return !Physics.Raycast(ray, out hit, distance, camera.cullingMask, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<BiteBackZombie>() == enemy;
        }

        void HideAll()
        {
            foreach (var bar in bars) { SetVisible(bar, false); bar.NextSightCheck = 0; }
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
