using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackUI
    {
        const float AnnouncementTop = HudHeight + 14, AnnouncementHeight = 120;
        readonly BiteBackAnnouncementQueue announcements = new BiteBackAnnouncementQueue();
        CanvasGroup announcementGroup;
        RectTransform announcementRect;
        Image announcementStripe;
        Text announcementTitle, announcementDetail;
        BiteBackAnnouncement shownAnnouncement;
        BiteBackLanguage announcementLanguage;

        void BuildAnnouncements()
        {
            var background = Box("Important announcement", hud.transform, new Vector2(.5f, 1),
                new Vector2(0, -(AnnouncementTop + AnnouncementHeight * .5f)), new Vector2(1000, AnnouncementHeight), new Color(.025f, .04f, .055f, .94f));
            background.raycastTarget = false;
            announcementRect = background.rectTransform;
            announcementGroup = background.gameObject.AddComponent<CanvasGroup>();
            announcementGroup.alpha = 0;
            announcementGroup.interactable = false; announcementGroup.blocksRaycasts = false;
            announcementStripe = BoxAt("Announcement stripe", background.transform, 0, 0, 7, 120, Gold);
            announcementStripe.raycastTarget = false;
            announcementTitle = TextAt(background.transform, "", 25, 13, 950, 54, 44, Gold, FontStyle.Bold);
            announcementTitle.alignment = TextAnchor.MiddleCenter;
            announcementTitle.resizeTextForBestFit = true;
            announcementTitle.resizeTextMinSize = 28; announcementTitle.resizeTextMaxSize = 44;
            announcementDetail = TextAt(background.transform, "", 25, 75, 950, 32, 24, Color.white);
            announcementDetail.alignment = TextAnchor.MiddleCenter;
            announcementDetail.resizeTextForBestFit = true;
            announcementDetail.resizeTextMinSize = 18; announcementDetail.resizeTextMaxSize = 24;
        }

        public void AnnounceHorde(int wave) { announcements.Add(BiteBackAnnouncementKind.Horde, wave); }
        public void AnnounceEnemy(BiteBackZombieType type)
        {
            if (type == BiteBackZombieType.Runner) announcements.Add(BiteBackAnnouncementKind.Runner);
            else if (type == BiteBackZombieType.Brute) announcements.Add(BiteBackAnnouncementKind.Brute);
        }
        public void ResetAnnouncements()
        {
            announcements.Clear(); shownAnnouncement = null;
            ResetPickupNotices();
            if (announcementGroup != null) announcementGroup.alpha = 0;
        }
        void UpdateAnnouncements()
        {
            if (announcementGroup == null) return;
            if (game.State == PrototypeState.Menu || game.State == PrototypeState.Results)
            { ResetAnnouncements(); return; }
            if (game.IsPlaying && !game.Ads.IsShowing && !game.IsTransitioning) announcements.Tick(Time.deltaTime);
            announcementGroup.alpha = announcements.Alpha;
            var current = announcements.Current;
            if (current == null) { shownAnnouncement = null; return; }
            float width = Mathf.Min(1000, Mathf.Max(260, safe.rect.width - 40));
            announcementRect.sizeDelta = new Vector2(width, 120);
            announcementTitle.rectTransform.sizeDelta = new Vector2(width - 50, 54);
            announcementDetail.rectTransform.sizeDelta = new Vector2(width - 50, 32);
            if (current == shownAnnouncement && announcementLanguage == BiteBackText.Language) return;
            shownAnnouncement = current; announcementLanguage = BiteBackText.Language;
            Color color;
            if (current.Kind == BiteBackAnnouncementKind.Horde)
            {
                announcementTitle.text = BiteBackText.Choose("NADCIĄGA HORDA ", "HORDE INCOMING: ") + current.Wave + "!";
                announcementDetail.text = BiteBackText.Choose("Przygotuj się na kolejną falę zombie.", "Get ready for the next wave of zombies.");
                color = Gold;
            }
            else if (current.Kind == BiteBackAnnouncementKind.Runner)
            {
                announcementTitle.text = BiteBackText.Choose("NOWY WRÓG: BIEGACZ", "NEW ENEMY: RUNNER");
                announcementDetail.text = BiteBackText.Choose("Szybki, ale mniej wytrzymały. Zachowaj dystans!", "Fast but fragile. Keep your distance!");
                color = new Color(1, .6f, .22f);
            }
            else
            {
                announcementTitle.text = BiteBackText.Choose("NOWY WRÓG: TWARDZIEL", "NEW ENEMY: BRUTE");
                announcementDetail.text = BiteBackText.Choose("Wolny, wytrzymały i mocno uderza!", "Slow, tough and hits hard!");
                color = new Color(.84f, .61f, 1);
            }
            announcementTitle.color = color; announcementStripe.color = color;
        }
    }
}
